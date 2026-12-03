"""
Cuts the game's sprites out of the art made with Google Gemini (kept in Art/), and draws the
ledge pieces to match:

  Content/gate.png     - the castle gatehouse at the left end of the road
  Content/tileset.png  - five 80x80 tiles in a row: two pieces of road, and the left end, middle
                         and right end of a stone ledge. In a map file they are numbered 1 to 5
  Content/villager.png - two frames of a villager, one standing and one waving for help
  Content/rock.png     - the falling lava rock, which the game spins as it falls

Everything is cut out of its white background and drawn at twice the size the game shows it,
so it stays sharp when the camera zooms in. The road and ledge tiles fade into each other at
their edges so any two of them can sit side by side without a seam.

Needs Pillow (pip install pillow):

    python3 Tools/cut_sprites.py
"""

import os
from collections import deque

from PIL import Image, ImageDraw

HERE = os.path.dirname(__file__)
ART = os.path.join(HERE, "..", "Art")
CONTENT = os.path.join(HERE, "..", "Content")

TILE = 80

# Sizes in the art files, in pixels: twice the size the game draws them
GATE_HEIGHT = 520
VILLAGER_HEIGHT = 120
ROCK_SIZE = 128

# How many pixels at each tile edge fade into the shared edge, so tiles join without a seam
SEAM_BLEND = 16

# Anything this close to white and touching the edge of the picture is background
WHITE = 236


def load(name):
    """Opens one of the Gemini pictures"""
    return Image.open(os.path.join(ART, name)).convert("RGB")


def cut_out(picture):
    """
    Makes the white background around a drawing see-through. Only white that touches the edge
    of the picture is removed, so white inside the drawing (eyes, highlights) stays. The soft
    edge between the white and the black outline becomes a soft edge of the outline
    """
    width, height = picture.size
    pixels = picture.load()

    def whiteish(x, y):
        return min(pixels[x, y]) >= 200

    # flood the background in from the edges
    background = bytearray(width * height)
    queue = deque()
    for x in range(width):
        queue.extend([(x, 0), (x, height - 1)])
    for y in range(height):
        queue.extend([(0, y), (width - 1, y)])
    while queue:
        x, y = queue.popleft()
        if not (0 <= x < width and 0 <= y < height) or background[y * width + x] or not whiteish(x, y):
            continue
        background[y * width + x] = 1
        queue.extend([(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)])

    result = Image.new("RGBA", picture.size)
    out = result.load()
    for y in range(height):
        for x in range(width):
            r, g, b = pixels[x, y]
            if not background[y * width + x]:
                out[x, y] = (r, g, b, 255)
                continue
            darkness = WHITE - min(r, g, b)
            alpha = 0 if darkness <= 0 else min(255, darkness * 255 // (WHITE - 40))
            out[x, y] = (0, 0, 0, alpha)
    return result


def shrink(image, size):
    """Resizes with the colors premultiplied, so see-through edges don't go dark or light"""
    return image.convert("RGBa").resize(size, Image.LANCZOS).convert("RGBA")


def crop_to_drawing(image):
    """Crops away the see-through space around a drawing"""
    return image.crop(image.getchannel("A").point(lambda a: 255 if a > 8 else 0).getbbox())


def scale_to_height(image, height):
    return shrink(image, (round(image.width * height / image.height), height))


def gate():
    """The gatehouse, cropped to the drawing and sized so its doorway is taller than the knight"""
    drawing = crop_to_drawing(cut_out(load("gate.jpeg")))
    return scale_to_height(drawing, GATE_HEIGHT)


def villager_frames():
    """The two villagers, the same scale, feet on the bottom edge of two same-sized frames"""
    picture = cut_out(load("villager.jpeg"))
    half = picture.width // 2
    standing = crop_to_drawing(picture.crop((0, 0, half, picture.height)))
    waving = crop_to_drawing(picture.crop((half, 0, picture.width, picture.height)))

    scale = VILLAGER_HEIGHT / standing.height
    standing = shrink(standing, (round(standing.width * scale), VILLAGER_HEIGHT))
    waving = shrink(waving, (round(waving.width * scale), round(waving.height * scale)))

    frame_width = max(standing.width, waving.width) + 4
    frame_height = max(standing.height, waving.height) + 2
    sheet = Image.new("RGBA", (frame_width * 2, frame_height))
    for i, figure in enumerate((standing, waving)):
        x = i * frame_width + (frame_width - figure.width) // 2
        sheet.alpha_composite(figure, (x, frame_height - figure.height))
    print(f"villager frames are {frame_width} x {frame_height}")
    return sheet


def rock():
    drawing = crop_to_drawing(cut_out(load("rock.jpeg")))
    side = max(drawing.size)
    square = Image.new("RGBA", (side, side))
    square.alpha_composite(drawing, ((side - drawing.width) // 2, (side - drawing.height) // 2))
    return shrink(square, (ROCK_SIZE - 4, ROCK_SIZE - 4)).crop((-2, -2, ROCK_SIZE - 2, ROCK_SIZE - 2))


def road_strip():
    """The solid part of the road, from its flat top down to just above its jagged underside"""
    picture = load("road.jpeg")
    width, height = picture.size
    pixels = picture.load()

    def dark_row(y):
        return sum(1 for x in range(0, width, 16) if min(pixels[x, y]) < 200) > width // 16 * 0.97

    top = next(y for y in range(height) if dark_row(y))
    bottom = next(y for y in range(top, height) if not dark_row(y)) - 8
    strip = picture.crop((0, top, width, bottom)).convert("RGBA")
    return shrink(strip, (round(strip.width * TILE / strip.height), TILE))


def seamless(tile, seam):
    """
    Fades a tile's edges into a shared seam: its left edge into the seam's right half and its
    right edge into the seam's left half. The two halves were next to each other in the strip,
    so any tile's right edge flows into any tile's left edge
    """
    seam_left = seam.crop((0, 0, SEAM_BLEND, TILE))
    seam_right = seam.crop((SEAM_BLEND, 0, SEAM_BLEND * 2, TILE))
    for i in range(SEAM_BLEND):
        weight = 1 - (i + 0.5) / SEAM_BLEND

        left = (i, 0, i + 1, TILE)
        tile.paste(Image.blend(tile.crop(left), seam_right.crop((i, 0, i + 1, TILE)), weight), left[:2])

        x = TILE - 1 - i
        right = (x, 0, x + 1, TILE)
        column = SEAM_BLEND - 1 - i
        tile.paste(Image.blend(tile.crop(right), seam_left.crop((column, 0, column + 1, TILE)), weight), right[:2])
    return tile


def road_tiles():
    """Two road tiles cut from different parts of the strip, sharing a seam so they join anywhere"""
    strip = road_strip()
    seam = strip.crop((600, 0, 600 + SEAM_BLEND * 2, TILE))
    first = seamless(strip.crop((200, 0, 200 + TILE, TILE)), seam)
    second = seamless(strip.crop((420, 0, 420 + TILE, TILE)), seam)
    return first, second


# The ledge is drawn to match the Gemini ledge: a pale stone slab with a black outline, a
# dusting of ash on top, and rounded ends
LEDGE_THICKNESS = 46
OUTLINE = (24, 20, 24, 255)
STONE_TOP = (224, 216, 214, 255)
STONE_BOTTOM = (150, 136, 140, 255)
ASH = (238, 236, 234, 255)
CRACK = (110, 98, 104, 255)


def ledge_strip():
    """A long ledge slab, drawn four times too big and shrunk for smooth edges"""
    big = 4
    length = TILE * 5
    image = Image.new("RGBA", (length * big, TILE * big))
    draw = ImageDraw.Draw(image)
    thickness = LEDGE_THICKNESS * big
    outline = 3 * big

    # the slab, shaded from light at the top to darker underneath
    slab = Image.new("RGBA", image.size)
    for y in range(thickness):
        t = y / thickness
        color = tuple(round(STONE_TOP[i] + (STONE_BOTTOM[i] - STONE_TOP[i]) * t) for i in range(3)) + (255,)
        ImageDraw.Draw(slab).line([(0, y), (image.width, y)], fill=color)
    mask = Image.new("L", image.size)
    ImageDraw.Draw(mask).rounded_rectangle((outline, outline // 2, image.width - outline, thickness),
                                           radius=thickness // 2, fill=255)
    image.paste(slab, (0, 0), mask)

    # ash along the top, and a few cracks
    # kept inside each tile, so the tiles still join cleanly
    for x0 in range(20 * big, image.width - 30 * big, 80 * big):
        draw.ellipse((x0, outline // 2 - 2 * big, x0 + 34 * big, outline // 2 + 7 * big), fill=ASH)
    # only on the end pieces, since the middle piece repeats
    for x0 in (40, 330):
        x0 *= big
        draw.line([(x0, 14 * big), (x0 + 8 * big, 24 * big), (x0 + 4 * big, 34 * big)], fill=CRACK, width=2 * big)

    draw.rounded_rectangle((outline, outline // 2, image.width - outline, thickness),
                           radius=thickness // 2, outline=OUTLINE, width=outline)
    return shrink(image, (length, TILE))


def ledge_tiles():
    strip = ledge_strip()
    left = strip.crop((0, 0, TILE, TILE))
    middle = strip.crop((2 * TILE, 0, 3 * TILE, TILE))
    right = strip.crop((strip.width - TILE, 0, strip.width, TILE))

    # the slab is the same from side to side away from its ends, so these join without a seam
    return left, middle, right


def tileset():
    tiles = list(road_tiles()) + list(ledge_tiles())
    sheet = Image.new("RGBA", (TILE * len(tiles), TILE))
    for i, tile in enumerate(tiles):
        sheet.paste(tile, (i * TILE, 0))
    return sheet


if __name__ == "__main__":
    gate().save(os.path.join(CONTENT, "gate.png"))
    tileset().save(os.path.join(CONTENT, "tileset.png"))
    villager_frames().save(os.path.join(CONTENT, "villager.png"))
    rock().save(os.path.join(CONTENT, "rock.png"))
    print("wrote gate.png, tileset.png, villager.png and rock.png to Content/")
