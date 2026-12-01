"""
The Burnished Husk's shards (docs/design/enemies.md): the porcelain pieces that break off him when he's hit. Each shard
is cut from his own built idle frame (already recoloured and softened), so it has his colour and cracks: a random
triangle or quad, every pixel part of him and most of them light porcelain (a crack line may cross it), its broken edge
a little darker. They're laid out on one sheet, a grid of COLS x ROWS square cells, which the shard particle system
(ShardBurst, set up in TestingGroundBuilder) reads in its texture sheet animation's Grid mode. A 24 px cell at his 105.2 px
per unit is 0.23 units, so a particle that size shows its shard at his own scale. Seeded, so a rerun gives the same sheet.

Usage (from the repo root): python tools/art/husk_shards.py, then rebuild the testing ground.
"""
import math
import os
import random

from PIL import Image, ImageChops, ImageDraw, ImageFilter

SOURCE = "Assets/_Project/Art/Characters/Husk/HandDrawn/Cream/idle/idle_00.png"
OUT_DIR = "Assets/_Project/Art/Characters/Husk/HandDrawn/Cream/shards"
CELL, COLS, ROWS = 24, 4, 2
LIGHT_SHARE = 0.75  # of a shard's pixels, at least this share light porcelain
SEED = 7


def porcelain(c):
    """A light, opaque pixel of his body (not the rags or the sash)."""
    r, g, b, a = c
    return a == 255 and (r + g + b) / 3 >= 150


def opaque(c):
    return c[3] == 255


def cut(frame, rng):
    px = frame.load()
    w, h = frame.size
    candidates = [(x, y) for y in range(h) for x in range(w) if porcelain(px[x, y])]
    for _ in range(20000):
        cx, cy = rng.choice(candidates)
        radius = rng.uniform(7.0, 12.5)
        corners = rng.choice((3, 3, 4))
        start = rng.uniform(0, math.tau)
        points = []
        for k in range(corners):
            angle = start + k * math.tau / corners + rng.uniform(-0.5, 0.5)
            dist = radius * rng.uniform(0.55, 1.0)
            points.append((cx + math.cos(angle) * dist, cy + math.sin(angle) * dist))
        mask = Image.new("L", frame.size, 0)
        ImageDraw.Draw(mask).polygon(points, fill=255)
        box = mask.getbbox()
        if box is None or box[2] - box[0] > CELL - 2 or box[3] - box[1] > CELL - 2:
            continue
        inside = [(x, y) for y in range(box[1], box[3]) for x in range(box[0], box[2]) if mask.getpixel((x, y))]
        if len(inside) < 40 or not all(opaque(px[x, y]) for x, y in inside):
            continue
        if sum(1 for x, y in inside if porcelain(px[x, y])) < LIGHT_SHARE * len(inside):
            continue
        piece = Image.new("RGBA", frame.size, (0, 0, 0, 0))
        piece.paste(frame, (0, 0), mask)
        piece = piece.crop(box)
        m = mask.crop(box)
        # the broken edge: the outermost ring of the piece, a little darker
        edge = ImageChops.subtract(m, m.filter(ImageFilter.MinFilter(3)))
        pp, ep = piece.load(), edge.load()
        for y in range(piece.height):
            for x in range(piece.width):
                if ep[x, y]:
                    r, g, b, a = pp[x, y]
                    pp[x, y] = (round(r * 0.72), round(g * 0.7), round(b * 0.68), a)
        return piece
    raise SystemExit("no shard fits: check SOURCE")


def main():
    rng = random.Random(SEED)
    frame = Image.open(SOURCE).convert("RGBA")
    sheet = Image.new("RGBA", (CELL * COLS, CELL * ROWS), (0, 0, 0, 0))
    for n in range(COLS * ROWS):
        piece = cut(frame, rng)
        if rng.random() < 0.5:
            piece = piece.transpose(Image.FLIP_LEFT_RIGHT)
        x = (n % COLS) * CELL + (CELL - piece.width) // 2
        y = (n // COLS) * CELL + (CELL - piece.height) // 2
        sheet.paste(piece, (x, y), piece)
    os.makedirs(OUT_DIR, exist_ok=True)
    path = os.path.join(OUT_DIR, "shards.png")
    sheet.save(path)
    print("wrote", path, sheet.size)


if __name__ == "__main__":
    main()
