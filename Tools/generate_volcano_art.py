"""
Paints the parts of the volcano climb, the last level, that have to match its shape, using the
textures made with Google Gemini in Art:

- volcano_ground.png and volcano_ground_lava.png: the mountain itself, read from the ground line in
  Content/level4.txt so the painting always matches where the knight walks. It is painted with
  Gemini's lava rock, split into the rock and the glow in its cracks, which the game fades out
  once the crater is sealed
- crater_lake.png, crater_lake_cool.png and crater_lid.png: the inside of the crater's huge mouth
  at the top, which runs off the edge of the world: its lava lake, the lake once it cools, and
  the slab the seal stone grows into to close it

The other Gemini pictures only need cutting out and resizing: see Tools/cut_gemini_art.py.
Big pictures are drawn at 2x, then shrunk, so the edges come out smooth.

Needs Pillow and numpy: pip install pillow numpy
Run from the project folder: python Tools/generate_volcano_art.py
"""

import math
import os
import random

import numpy as np
from PIL import Image, ImageChops, ImageDraw, ImageFilter

CONTENT = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Content")
GEMINI = os.path.join(os.path.dirname(os.path.abspath(__file__)), "..", "Art")

# the dark outline the Gemini art uses
OUTLINE = (32, 20, 22, 255)

# the colour the glowing cracks cool to once the volcano is sealed
COOLED_CRACK = (46, 30, 40)


# ---------------------------------------------------------------- helpers

def save(image, name):
    """
    Saves a finished picture to Content. The content pipeline makes pure magenta see-through, so
    any pixel that happens to be exactly that is nudged off it
    """
    a = np.array(image.convert("RGBA"))
    magenta = (a[..., 0] == 255) & (a[..., 1] == 0) & (a[..., 2] == 255)
    a[magenta, 0] = 254
    image = Image.fromarray(a, "RGBA") if image.mode == "RGBA" else Image.fromarray(a[..., :3], "RGB")
    image.save(os.path.join(CONTENT, name))
    print("wrote", name, image.size)


def shrink(image, factor):
    """Shrinks a picture drawn at a bigger size down to its real size."""
    return image.resize((image.width // factor, image.height // factor), Image.LANCZOS)


def scaled(points, factor):
    """Scales points up by a factor."""
    return [(x * factor, y * factor) for x, y in points]


def vertical_gradient(size, colors, top=0, bottom=None):
    """A gradient down through several colors, solid above top and below bottom."""
    width, height = size
    bottom = height if bottom is None else bottom
    column = Image.new("RGBA", (1, height))
    pixels = []
    for y in range(height):
        f = min(max((y - top) / max(bottom - top, 1), 0), 1) * (len(colors) - 1)
        a = min(int(f), len(colors) - 2)
        t = f - a
        pixels.append(tuple(int(colors[a][c] + (colors[a + 1][c] - colors[a][c]) * t) for c in range(3)) + (255,))
    column.putdata(pixels)
    return column.resize(size)


def fill(canvas, mask, color_or_image):
    """Paints a color or picture onto the canvas through a mask."""
    source = color_or_image if isinstance(color_or_image, Image.Image) else Image.new("RGBA", canvas.size, color_or_image)
    canvas.paste(source, (0, 0), mask)


def polygon_mask(size, points, factor):
    """An antialiased mask of a shape, drawn bigger and shrunk."""
    mask = Image.new("L", (size[0] * factor, size[1] * factor), 0)
    ImageDraw.Draw(mask).polygon(scaled(points, factor), fill=255)
    return mask.resize(size, Image.LANCZOS)


def line_mask(size, points, width, factor, closed=False):
    """An antialiased mask of a line, drawn bigger and shrunk."""
    mask = Image.new("L", (size[0] * factor, size[1] * factor), 0)
    line = points + [points[0]] if closed else points
    ImageDraw.Draw(mask).line(scaled(line, factor), fill=255, width=int(width * factor), joint="curve")
    return mask.resize(size, Image.LANCZOS)


def outline_of(mask, width):
    """A ring around the outside of a mask's shape."""
    return ImageChops.subtract(mask.filter(ImageFilter.MaxFilter(width * 2 + 1)), mask)


def smooth_noise(size, cell, seed):
    """Soft blotches from 0 to 1, about a cell across."""
    rng = np.random.default_rng(seed)
    coarse = rng.uniform(0, 255, (size[1] // cell + 2, size[0] // cell + 2)).astype(np.uint8)
    blotches = Image.fromarray(coarse, "L").resize((size[0] + 2 * cell, size[1] + 2 * cell), Image.BICUBIC)
    return np.asarray(blotches.crop((cell, cell, cell + size[0], cell + size[1])), np.float32) / 255


def to_mask(values):
    """Turns 0 to 1 values into a mask."""
    return Image.fromarray((np.clip(values, 0, 1) * 255).astype(np.uint8), "L")


# ---------------------------------------------------------------- the Gemini textures

def gemini(name):
    """Opens one of the Gemini pictures."""
    return Image.open(os.path.join(GEMINI, name)).convert("RGB")


def seamless(texture):
    """Blends a texture with a copy of itself shifted by half, so it repeats without seams."""
    a = np.asarray(texture).astype(np.float32)
    h, w = a.shape[:2]
    shifted = np.roll(a, (h // 2, w // 2), axis=(0, 1))
    edge = np.maximum(np.abs(np.arange(h) - h / 2)[:, None] / (h / 2), np.abs(np.arange(w) - w / 2)[None, :] / (w / 2))
    weight = np.clip((edge - 0.6) / 0.35, 0, 1)[..., None]
    return Image.fromarray((a * (1 - weight) + shifted * weight).astype(np.uint8))


def tiled(texture, size, offset=(0, 0)):
    """Repeats a texture across a picture of the given size."""
    canvas = Image.new(texture.mode, size)
    for y in range(-offset[1], size[1], texture.height):
        for x in range(-offset[0], size[0], texture.width):
            canvas.paste(texture, (x, y))
    return canvas


def rock_textures(width):
    """
    Gemini's lava rock, repeating every so many pixels: the rock with its cracks cooled dark, the
    rock as it is, glowing, and how much of each pixel is glowing lava
    """
    texture = seamless(gemini("volcano_rock.jpeg")).resize((width, width), Image.LANCZOS)
    a = np.asarray(texture).astype(np.float32)
    lava = np.clip((a[..., 0] - a[..., 2] - 70) / 70, 0, 1) * np.clip((a[..., 0] - 140) / 60, 0, 1)
    cooled = a * (1 - lava[..., None]) + np.array(COOLED_CRACK, np.float32) * lava[..., None]
    return Image.fromarray(cooled.astype(np.uint8)), texture, to_mask(lava)


def shaded(image, amount):
    """Darkens a picture by multiplying it by an amount, or by an array of amounts."""
    a = np.asarray(image).astype(np.float32)
    amount = np.asarray(amount, np.float32)
    if amount.ndim == 2:
        amount = amount[..., None]
    return Image.fromarray((a * amount).clip(0, 255).astype(np.uint8))


# ---------------------------------------------------------------- the level's ground line

# the crater's mouth: an oval running from its left rim off the right edge of the world
MOUTH_RADIUS_X = 700
MOUTH_RADIUS_Y = 60

# the part of the mouth the inside pictures cover, from the left rim
INSIDE_SIZE = (640, 140)
INSIDE_TOP = 70


def read_world_size():
    """Reads how big the climb is, in pixels, from the level file's columns and rows of 40 px tiles."""
    with open(os.path.join(CONTENT, "level4.txt")) as level:
        columns, rows = (int(v) for v in level.read().split("\n")[2].split(","))
    return (columns * 40, rows * 40)


def read_rim():
    """Reads where the crater's left rim is from the level file: the tile marked 8 stands on it."""
    with open(os.path.join(CONTENT, "level4.txt")) as level:
        lines = level.read().split("\n")
    rows = int(lines[2].split(",")[1])
    for row in range(rows):
        cells = lines[3 + row].split(",")
        if "8" in [c.strip() for c in cells]:
            column = [c.strip() for c in cells].index("8")
            return (column * 40 + 20, (row + 1) * 40)
    raise ValueError("level4.txt has no crater")


def mouth_points(rim, steps=80):
    """The outline of the crater's mouth, as far as the edge of the world."""
    cx, cy = rim[0] + MOUTH_RADIUS_X, rim[1]
    return [(cx + MOUTH_RADIUS_X * math.cos(a), cy + MOUTH_RADIUS_Y * math.sin(a))
            for a in np.linspace(math.pi * 0.45, math.pi * 1.55, steps)]


def read_ground_line():
    """Reads the ground line from the level file: the top of the rock, left to right."""
    with open(os.path.join(CONTENT, "level4.txt")) as level:
        for line in level:
            if line.startswith("terrain"):
                points = next(level).split()
                return [tuple(float(v) for v in point.split(",")) for point in points]
    raise ValueError("level4.txt has no terrain line")


# ---------------------------------------------------------------- the mountain

def height_along(ground, xs):
    """The ground line's height at each X."""
    return np.interp(xs, [p[0] for p in ground], [p[1] for p in ground])


def ridge_line(ground, size, rng):
    """
    The jagged top of the crags behind the path: ridges, with tall spires here and there, kept
    lower than the summit near the top so the crater is always the highest point
    """
    summit = min(p[1] for p in ground)
    spires = [(x, rng.uniform(140, 230), rng.uniform(30, 60)) for x in range(220, 2400, 330)]
    xs = [-20]
    while xs[-1] < size[0] + 40:
        xs.append(xs[-1] + rng.uniform(14, 40))
    surface = height_along(ground, xs)
    points = []
    for i, x in enumerate(xs):
        height = 70 + 60 * math.sin(x / 210) ** 2 + rng.uniform(0, 34)
        for sx, sh, sw in spires:
            height += sh * max(0, 1 - abs(x - sx) / sw)
        top = surface[i] - height
        if x > 2450:
            top = max(top, summit + 40 + (x - 2450) * 0.15)
        if x > 2900:
            top = surface[i] + 20
        points.append((float(x), float(top)))
    return points


def draw_crags(size, ground, rng, rock):
    """The craggy ridges and spires behind the path, painted with the rock but darker, so they don't look like somewhere to walk."""
    ridge = ridge_line(ground, size, rng)
    shape = ridge + [(size[0] + 40, size[1] + 10), (-20, size[1] + 10)]
    mask = polygon_mask(size, shape, 2)
    crags = Image.new("RGBA", size, (0, 0, 0, 0))
    fill(crags, mask, shaded(tiled(rock, size, (180, 120)), (0.5, 0.42, 0.52)).convert("RGBA"))

    # dark creases running down from the dips
    draw = ImageDraw.Draw(crags)
    for (x0, y0), (x1, y1) in zip(ridge, ridge[1:]):
        if y1 >= y0:
            draw.line([(x1, y1 + 4), (x1 + rng.uniform(-10, 10), y1 + rng.uniform(50, 110))], fill=(28, 18, 26, 255), width=3)
    crags.putalpha(ImageChops.multiply(crags.getchannel("A"), mask))
    fill(crags, line_mask(size, ridge, 3.5, 2), OUTLINE)
    return crags, ridge


def cliffs_of(ground):
    """The cliffs in the ground line: tall rises over a few pixels, as (bottom, top) pairs."""
    cliffs = []
    i = 0
    while i < len(ground) - 1:
        j = i
        while j < len(ground) - 1 and ground[j + 1][0] - ground[j][0] <= 12 and ground[j][1] - ground[j + 1][1] > 0:
            j += 1
        if ground[i][1] - ground[j][1] >= 60:
            cliffs.append((ground[i], ground[j]))
        i = max(j, i + 1)
    return cliffs


def draw_cliff_faces(base, ground, rng):
    """Jagged slabs of rock jutting out of each cliff face, so they aren't flat walls."""
    for (x0, y0), (x1, y1) in cliffs_of(ground):
        y = y0
        while y > y1 + 16:
            height = rng.uniform(26, 46)
            top = max(y - height, y1 + 4)
            out = rng.uniform(10, 20)
            slab = [(x0 + 6, y), (x0 - out * 0.6, y - 4), (x0 - out, (y + top) / 2 + rng.uniform(-6, 6)),
                    (x0 - out * 0.7, top + 3), (x1 + 6, top)]
            mask = polygon_mask(base.size, slab, 2)
            fill(base, mask, vertical_gradient(base.size, [(112, 90, 104), (70, 54, 64)], int(top), int(y)))
            fill(base, outline_of(mask, 1), OUTLINE)
            y = top + rng.uniform(-4, 2)


def draw_mouth(base, size, rng, rock):
    """
    Cuts the crater's mouth out of the mountain, so the lava lake drawn behind it shows through,
    and draws the far side of the crater beyond it and the lip in front. Returns the hole's mask
    """
    rim = read_rim()
    outline = mouth_points(rim)
    hole = polygon_mask(size, outline, 2)
    base.putalpha(ImageChops.subtract(base.getchannel("A"), hole))

    # the far wall of the crater, rising behind the lake with a jagged top
    top_arc = [p for p in outline if p[1] <= rim[1]]
    top_arc.sort()
    jagged = [(x, y - 34 - 16 * math.sin(x / 37) - rng.uniform(0, 14)) for x, y in top_arc]
    wall = [(rim[0] - 4, rim[1])] + jagged + [(size[0] + 20, jagged[-1][1]), (size[0] + 20, top_arc[-1][1])] + top_arc[::-1]
    wall_mask = polygon_mask(size, wall, 2)
    fill(base, wall_mask, shaded(tiled(rock, size, (90, 40)), 0.75).convert("RGBA"))
    fill(base, line_mask(size, jagged, 3.5, 2), OUTLINE)

    # the lip in front: grey crust along the bottom of the hole, and its outline
    bottom_arc = sorted(p for p in outline if p[1] >= rim[1])
    lip = line_mask(size, [(x, y + 7) for x, y in bottom_arc], 12, 2)
    fill(base, ImageChops.subtract(lip, hole), vertical_gradient(size, [(160, 154, 160), (110, 104, 114)], rim[1], rim[1] + 80))
    fill(base, line_mask(size, outline, 4, 2), OUTLINE)
    return hole


def covering(texture, size):
    """Scales a picture to cover a size, keeping its shape, and crops it to the middle."""
    scale = max(size[0] / texture.width, size[1] / texture.height)
    texture = texture.resize((round(texture.width * scale), round(texture.height * scale)), Image.LANCZOS)
    left, top = (texture.width - size[0]) // 2, (texture.height - size[1]) // 2
    return texture.crop((left, top, left + size[0], top + size[1]))


def draw_crater_inside(state):
    """
    The inside of the crater's mouth, for the part the screen shows: the far inner wall above
    Gemini's lava lake, the lake once it cools, or Gemini's stone slab sealing it
    """
    factor = 2
    size = (INSIDE_SIZE[0] * factor, INSIDE_SIZE[1] * factor)
    image = Image.new("RGBA", size, (0, 0, 0, 0))
    cx, cy = MOUTH_RADIUS_X * factor, INSIDE_TOP * factor
    oval = Image.new("L", size, 0)
    ImageDraw.Draw(oval).ellipse((cx - MOUTH_RADIUS_X * factor, cy - MOUTH_RADIUS_Y * factor,
                                  cx + MOUTH_RADIUS_X * factor, cy + MOUTH_RADIUS_Y * factor), fill=255)

    if state == "lid":
        # the slab fills the whole hole, flattened more by the low angle, with its gold ring where
        # the screen shows it, and mirrored copies either side so it reaches across the hole
        lid = gemini("crater_lid.jpeg")
        a = np.asarray(lid).astype(np.float32)
        gold = (a[..., 0] > 170) & (a[..., 1] > 120) & (a[..., 2] < 110)
        ys, xs = np.nonzero(gold)
        scale_x = 380 / (xs.max() - xs.min())
        scale_y = 130 / (ys.max() - ys.min())
        lid = lid.resize((round(lid.width * scale_x), round(lid.height * scale_y)), Image.LANCZOS)
        ring = (xs.mean() * scale_x, ys.mean() * scale_y)
        mirrored = lid.transpose(Image.FLIP_LEFT_RIGHT)
        wide = Image.new("RGB", (lid.width * 3, lid.height))
        for i, piece in enumerate((mirrored, lid, mirrored)):
            wide.paste(piece, (i * lid.width, 0))
        canvas = Image.new("RGB", size)
        canvas.paste(wide, (round(760 - lid.width - ring[0]), round(cy - ring[1])))
        fill(image, oval, shaded(canvas, 0.85).convert("RGBA"))
        fill(image, outline_of(oval, 3), OUTLINE)
        save(shrink(image, factor), "crater_lid.png")
        return

    hot = state == "hot"
    rock, _, _ = rock_textures(360 * factor)
    surface = [(x, cy - 8 + 6 * math.sin(x / 40)) for x in range(0, size[0] + 20, 20)]
    wall = surface + [(size[0], 0), (0, 0)]
    lake = surface + [(size[0], size[1]), (0, size[1])]
    wall_mask = ImageChops.multiply(polygon_mask(size, wall, 1), oval)
    lake_mask = ImageChops.multiply(polygon_mask(size, lake, 1), oval)
    fill(image, wall_mask, shaded(tiled(rock, size), 0.6 if hot else 0.45).convert("RGBA"))
    if hot:
        glow = vertical_gradient(size, [(0, 0, 0), (150, 60, 40)], 0, cy)
        glow.putalpha(140)
        image.paste(glow, (0, 0), ImageChops.multiply(glow.getchannel("A"), wall_mask))
    lake_picture = covering(gemini("lava_lake.jpeg" if hot else "lava_lake_cool.jpeg"), (size[0], size[1] - cy + 20))
    lake_canvas = Image.new("RGB", size)
    lake_canvas.paste(lake_picture, (0, cy - 20))
    fill(image, lake_mask, lake_canvas.convert("RGBA"))
    fill(image, ImageChops.multiply(line_mask(size, surface, 3, 1), oval), OUTLINE)
    save(shrink(image, factor), "crater_lake.png" if hot else "crater_lake_cool.png")


def draw_ground():
    """The volcano under the knight's feet: a broken grey crust on Gemini's lava rock, with crags behind."""
    ground = read_ground_line()
    size = read_world_size()
    rng = random.Random(12)
    body_points = ground + [(size[0], size[1] + 10), (0, size[1] + 10)]
    body = polygon_mask(size, body_points, 2)
    rock, glowing, lava = rock_textures(360)

    # how far below the surface each pixel is
    xs = np.arange(size[0])
    surface = height_along(ground, xs)
    depth = np.arange(size[1], dtype=np.float32)[:, None] - surface[None, :]

    # the crags behind, then the rock in front of them, darker the deeper it goes
    base, ridge = draw_crags(size, ground, rng, rock)
    fill(base, body, shaded(tiled(rock, size), 1 - 0.45 * np.clip(depth / 500, 0, 1)).convert("RGBA"))

    # a band of grey crust along the walkable top, broken and uneven underneath
    crust_depth = 12 + 10 * smooth_noise((size[0], 1), 40, 7)[0]
    crust = to_mask(np.clip(1 - (depth - crust_depth[None, :]) / 2, 0, 1) * (depth > -2))
    for start, end in cliffs_of(ground):
        crust = ImageChops.subtract(crust, polygon_mask(size, [(start[0] - 30, start[1] + 40), (end[0] - 30, end[1] + 6),
                                                                (end[0] + 2, end[1] + 6), (start[0] + 2, start[1] + 40)], 1))
    crust = ImageChops.multiply(crust, body)
    fill(base, crust, vertical_gradient(size, [(150, 144, 150), (98, 92, 102)], 0, size[1]))
    fill(base, outline_of(crust, 1), (40, 30, 38, 200))
    edge = to_mask(np.clip(1 - np.abs(depth - 4) / 1.5, 0, 1))
    fill(base, ImageChops.multiply(edge, crust), (196, 190, 196, 255))
    draw_cliff_faces(base, ground, rng)
    fill(base, line_mask(size, [p for p in ground if p[0] <= read_rim()[0]], 4, 2), OUTLINE)
    mouth = draw_mouth(base, size, rng, rock)
    save(base, "volcano_ground.png")

    # the glow in the rock's cracks, lined up with the rock, and dimmer just under the crust
    heat = to_mask(np.clip((depth - 24) / 120, 0, 1) * (0.5 + 0.5 * xs / size[0]))
    amount = ImageChops.multiply(ImageChops.multiply(tiled(lava, size), heat), body)
    lava_layer = Image.new("RGBA", size, (0, 0, 0, 0))
    fill(lava_layer, amount.filter(ImageFilter.GaussianBlur(5)).point(lambda v: v * 0.6), (255, 110, 30, 255))
    fill(lava_layer, amount, tiled(glowing, size).convert("RGBA"))

    # lava trickling down the crags from their peaks, behind the path
    crag_mask = ImageChops.subtract(polygon_mask(size, ridge + [(size[0] + 40, size[1] + 10), (-20, size[1] + 10)], 2), body)
    trickles = Image.new("L", size, 0)
    draw = ImageDraw.Draw(trickles)
    peaks = [p for i, p in enumerate(ridge[1:-1], 1) if p[1] < ridge[i - 1][1] and p[1] < ridge[i + 1][1]]
    for x, y in peaks[::3]:
        line = [(x, y + 6)]
        for _ in range(8):
            line.append((line[-1][0] + rng.uniform(-14, 14), line[-1][1] + rng.uniform(16, 30)))
        draw.line(line, fill=255, width=5, joint="curve")
    trickles = ImageChops.multiply(trickles, crag_mask)
    fill(lava_layer, trickles.filter(ImageFilter.GaussianBlur(4)), (255, 110, 30, 180))
    fill(lava_layer, trickles, (255, 170, 60, 255))
    lava_layer.putalpha(ImageChops.subtract(lava_layer.getchannel("A"), mouth))
    save(lava_layer, "volcano_ground_lava.png")


if __name__ == "__main__":
    draw_ground()
    draw_crater_inside("hot")
    draw_crater_inside("cool")
    draw_crater_inside("lid")
