"""
Cuts the pictures made with Google Gemini (in Art) off their green backgrounds and fits
them to the sizes the game uses:

- stone.png: the seal stone, four frames from whole to badly cracked
- star.png: the star for the level results
- crater_fire.png: the fire pouring out of the crater's lava lake
- volcano_tileset.png: the volcanic rock ledges, with the road tiles copied from tileset.png
- volcano_tileset_crumbling.png and tileset_crumbling.png: the cracked ledges that crumble
- sky_hot.png and sky_cool.png: the view from the volcano, full of ash and once it is sealed
- background_calm.png: the castle painting with the volcano asleep, for the ending

The rock of the volcano and the inside of its crater are painted with Gemini textures too, but
they have to match the shape of the level, so Tools/generate_volcano_art.py draws those.

Needs Pillow, numpy and scipy: pip install pillow numpy scipy
Run from the project folder: python Tools/cut_gemini_art.py
"""

import os

import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
CONTENT = os.path.join(HERE, "..", "Content")
GEMINI = os.path.join(HERE, "..", "Art")

# a ledge tile, and how many tiles a ledge picture is cut into
TILE = 80


def load(name):
    """Opens one of the Gemini pictures."""
    return Image.open(os.path.join(GEMINI, name)).convert("RGB")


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


def key_green(image):
    """Takes out the flat green background, softening the edges and the green spill on them."""
    rgb = np.asarray(image).astype(np.float32)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    greenness = g - np.maximum(r, b)
    alpha = np.clip(1 - (greenness - 40) / 80, 0, 1)
    g = np.where(greenness > 0, np.minimum(g, np.maximum(r, b) + 10), g)
    return Image.fromarray(np.dstack([r, g, b, alpha * 255]).clip(0, 255).astype(np.uint8), "RGBA")


def pieces(keyed, min_area=2000):
    """The separate things in a keyed picture, as boxes, left to right then top to bottom."""
    solid = ndimage.binary_dilation(np.asarray(keyed)[..., 3] > 128, iterations=3)
    labels, _ = ndimage.label(solid)
    boxes = [(xs.start, ys.start, xs.stop, ys.stop) for ys, xs in ndimage.find_objects(labels)]
    return [box for box in boxes if (box[2] - box[0]) * (box[3] - box[1]) >= min_area]


def tight(keyed):
    """Crops a picture to the part that isn't see-through."""
    return keyed.crop(keyed.getchannel("A").point(lambda v: 255 if v > 20 else 0).getbbox())


def fit(piece, size, bottom=True, margin=0):
    """Scales a piece to fit a frame, keeping its shape, at the bottom middle or the middle."""
    scale = min((size[0] - 2 * margin) / piece.width, (size[1] - 2 * margin) / piece.height)
    piece = piece.resize((max(1, round(piece.width * scale)), max(1, round(piece.height * scale))), Image.LANCZOS)
    frame = Image.new("RGBA", size, (0, 0, 0, 0))
    y = size[1] - margin - piece.height if bottom else (size[1] - piece.height) // 2
    frame.alpha_composite(piece, ((size[0] - piece.width) // 2, y))
    return frame


def ledge_tiles(ledge, band=20):
    """
    Cuts a ledge into a left end, middle and right end, one tile each, with its top on the tiles'
    top edge. The left end's right edge is blended into the middle's, and the middle's left edge
    into the right end's, so the pieces join up in any order: end to end, or with middles between
    """
    ledge = tight(ledge)
    height = min(TILE, round(3 * TILE * ledge.height / ledge.width))
    strip = Image.new("RGBA", (3 * TILE, TILE), (0, 0, 0, 0))
    strip.alpha_composite(ledge.resize((3 * TILE, height), Image.LANCZOS), (0, 0))

    # blend with the colour premultiplied, so see-through pixels don't bleed into it
    a = np.asarray(strip).astype(np.float32)
    a[..., :3] *= a[..., 3:4] / 255
    left, middle, right = a[:, :TILE].copy(), a[:, TILE:2 * TILE].copy(), a[:, 2 * TILE:].copy()
    w = np.linspace(0, 1, band)[None, :, None]
    left[:, -band:] = left[:, -band:] * (1 - w) + middle[:, -band:] * w
    middle[:, :band] = middle[:, :band] * w + right[:, :band] * (1 - w)
    out = np.concatenate([left, middle, right], axis=1)
    out[..., :3] = np.where(out[..., 3:4] > 0, out[..., :3] * 255 / np.maximum(out[..., 3:4], 1e-3), 0)
    return Image.fromarray(out.clip(0, 255).astype(np.uint8), "RGBA")


def cut_stone():
    """Four stones in a row, from whole to badly cracked, each in a 100 x 84 frame."""
    keyed = key_green(load("stone.jpeg"))
    sheet = Image.new("RGBA", (400, 84), (0, 0, 0, 0))
    for i, box in enumerate(sorted(pieces(keyed))):
        sheet.alpha_composite(fit(tight(keyed.crop(box)), (100, 84), margin=2), (i * 100, 0))
    save(sheet, "stone.png")


def cut_star():
    """One gold star."""
    save(fit(tight(key_green(load("star.jpeg"))), (96, 96), bottom=False, margin=2), "star.png")


def cut_fire():
    """The fire fountain, its base at the bottom middle where it pours out of the lake."""
    save(fit(tight(key_green(load("fire.jpeg"))), (360, 240), margin=4), "crater_fire.png")


def cut_ledges():
    """The volcanic ledge, whole above and cracked below, and the cracked stone ledge."""
    keyed = key_green(load("volcano_ledges.jpeg"))
    whole, cracked = (keyed.crop(box) for box in sorted(pieces(keyed), key=lambda box: box[1]))
    sheet = Image.new("RGBA", (5 * TILE, TILE), (0, 0, 0, 0))
    road = Image.open(os.path.join(CONTENT, "tileset.png")).convert("RGBA").crop((0, 0, 2 * TILE, TILE))
    sheet.paste(road, (0, 0))
    sheet.alpha_composite(ledge_tiles(whole), (2 * TILE, 0))
    save(sheet, "volcano_tileset.png")
    save(ledge_tiles(cracked), "volcano_tileset_crumbling.png")

    keyed = key_green(load("stone_ledge_cracked.jpeg"))
    save(ledge_tiles(keyed.crop(pieces(keyed)[0])), "tileset_crumbling.png")


def cut_skies():
    """
    The two skies, scaled to cover what the camera can see of them. They scroll at half speed,
    so they are 2400 wide, and half as much taller than the screen as the volcano is
    """
    with open(os.path.join(CONTENT, "level4.txt")) as level:
        rows = int(level.read().split("\n")[2].split(",")[1])
    size = (2400, (rows * 40 - 600) // 2 + 620)
    for name in ("sky_hot", "sky_cool"):
        sky = load(name + ".jpeg")
        scale = max(size[0] / sky.width, size[1] / sky.height)
        sky = sky.resize((round(sky.width * scale), round(sky.height * scale)), Image.LANCZOS)
        left, top = (sky.width - size[0]) // 2, sky.height - size[1]
        save(sky.crop((left, top, left + size[0], top + size[1])), name + ".png")


def cut_calm_background():
    """The castle painting with the volcano asleep, at the size the game draws it."""
    save(load("background_calm.jpeg").resize((1200, 600), Image.LANCZOS), "background_calm.png")


if __name__ == "__main__":
    cut_stone()
    cut_star()
    cut_fire()
    cut_ledges()
    cut_skies()
    cut_calm_background()
