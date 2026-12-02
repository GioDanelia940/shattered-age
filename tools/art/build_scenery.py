"""Turn PixelLab scenery images (building fronts, interiors, props, tiles, backgrounds) into clean sprites for Unity.

Usage (from the repo root):
    python tools/art/build_scenery.py tools/art/hub_scenery.json

Every entry in the manifest's "sprites" list makes one PNG under the manifest's "out_dir":
  1. the source is downloaded and cached in Logs/art-cache/: a raw image job ("job", optional "index") or a
     side-scroller tileset sheet ("tileset", with "tile" naming the tile, e.g. "wang_12");
  2. "crop": [left, top, right, bottom] in source pixels (right and bottom exclusive);
  3. "key": "flood" removes the flat background the image was generated on: pixels close to the background colour
     (sampled at "bg_at", default the top-left corner) connected to the border, plus any pixel very close to it
     anywhere (pockets the flood can't reach), plus pinkish haze (smoke drawn over the background). "key": "edges"
     is for a near-black background, whose colour the image's own outlines share: it only clears solid dark areas
     reached from the border, plus a 2-pixel fringe;
  4. "patches": [{"polygon": [[x, y], ...], "from": [dx, dy]}, ...] (after the crop) paint over a shape with the
     image's own pixels from (x + dx, y + dy), e.g. a post on a staircase painted out with the flight further down;
     they apply in order, each copying from the image as the ones before it left it;
     "repeat": {"line": [m, b], "above", "below", "from_x", "template_x", "period": [dx, dy], "clean_vines"} rebuilds a
     sloping band (from "above" px over the line y = m x + b to "below" px under it) for x from "from_x" to "template_x"
     out of copies of one period of it starting at "template_x", stepped "period" apart (a staircase drawn with uneven
     steps made regular); with "clean_vines", vine-green pixels in the copied period are first filled from two steps
     over (half the period), so no clump repeats;
     "erase": rectangles [left, top, right, bottom] (after the crop) cleared to transparent; "erase_polygons": polygons
     [[x, y], ...] (after the crop) cleared too, e.g. to cut a staircase's arch down to the stringer under its treads;
  5. "mask_from": another entry's output: this image keeps only the pixels where that one is opaque, so an
     interior can never show outside its building's front, and fills its own gaps inside that shape with that one's
     pixels, so it never shows the sky through the building either;
  6. "saturation" (0 grey .. 1 unchanged) and "darken" (multiplies the colours, 0..1) tone an image down, e.g. ground
     that should recede behind what stands on it; "fade": {"to": [r, g, b], "amount": 0..1} blends it toward a colour
     (a distant layer toward the sky, so it sits back in the haze);
  7. alpha is made fully on or off, and specks smaller than "min_speck" pixels (default 6) not touching the rest
     are removed;
  8. "trim": true crops to the opaque pixels (props, so they stand on their bottom-centre pivot).
A "cells" entry instead packs small crops into one sheet, left to right, each centred in a "cell" of [width, height]
pixels: [{"job", "index", "crop"}, ...] (a particle system's sprites, which must share one texture); with "columns", it
wraps into rows of that many cells (one row per animated sprite). A cell without "crop" takes the whole image.
Opaque images (cellars, the sky) skip "key" and keep every pixel.
It also writes a preview sheet of everything in Logs/art-preview/<manifest name>/.

Needs Pillow (pip install pillow). Rebuild the testing ground afterwards to place the new sprites.
"""
import json
import os
import sys
import urllib.request
from collections import deque

from PIL import Image

CACHE = os.path.join("Logs", "art-cache")
HEADERS = {"User-Agent": "art-pipeline/1.0"}  # the tileset storage refuses Python's default agent


def get(url):
    with urllib.request.urlopen(urllib.request.Request(url, headers=HEADERS), timeout=60) as response:
        return response.read()


def fetch(url, path):
    if not os.path.exists(path):
        os.makedirs(os.path.dirname(path), exist_ok=True)
        data = get(url)
        with open(path, "wb") as f:
            f.write(data)
    return Image.open(path).convert("RGBA")


def source(entry):
    if "job" in entry:
        index = entry.get("index", 0)
        url = f"https://api.pixellab.ai/mcp/images/{entry['job']}/download?index={index}"
        return fetch(url, os.path.join(CACHE, entry["job"], f"image_{index:02d}.png"))
    if "tileset" in entry:
        sheet_url = f"https://api.pixellab.ai/mcp/sidescroller-tilesets/{entry['tileset']}/image"
        meta_url = f"https://api.pixellab.ai/mcp/sidescroller-tilesets/{entry['tileset']}/metadata"
        sheet = fetch(sheet_url, os.path.join(CACHE, entry["tileset"], "sheet.png"))
        meta_path = os.path.join(CACHE, entry["tileset"], "metadata.json")
        if not os.path.exists(meta_path):
            data = get(meta_url)
            with open(meta_path, "wb") as f:
                f.write(data)
        with open(meta_path, encoding="utf-8") as f:
            tiles = json.load(f)["tileset_data"]["tiles"]
        tile = next(t for t in tiles if t["name"] == entry["tile"])
        box = tile["bounding_box"]
        return sheet.crop((box["x"], box["y"], box["x"] + box["width"], box["y"] + box["height"]))
    raise ValueError(f"{entry['name']}: needs a job or a tileset")


def close(c, ref, tol):
    return abs(c[0] - ref[0]) + abs(c[1] - ref[1]) + abs(c[2] - ref[2]) < tol


def hazy(c):
    """Grey smoke drawn over the pink background picks up its tint: red above green, blue not below green. Smoke is
    light, so dark pixels never count (dark reddish outlines would otherwise lead the flood into the art)."""
    r, g, b = c[0], c[1], c[2]
    return r - g > 15 and b >= g - 4 and 110 < r < 210


def key_solid_edges(im, bg, tol, fringe=2):
    """Clear a dark background from the border in: the flood only crosses pixels whose whole 5x5 block is near `bg`,
    so it can't run along the image's own thin dark outlines; then it trims `fringe` pixels of near-`bg` edge."""
    w, h = im.size
    px = im.load()
    near = [[close(px[x, y], bg, tol) for x in range(w)] for y in range(h)]

    def solid(x, y):
        return all(near[yy][xx] for yy in range(max(0, y - 2), min(h, y + 3)) for xx in range(max(0, x - 2), min(w, x + 3)))

    cleared = [[False] * w for _ in range(h)]
    queue = deque((x, y) for x in range(w) for y in (0, h - 1))
    queue.extend((x, y) for y in range(h) for x in (0, w - 1))
    seen = bytearray(w * h)
    while queue:
        x, y = queue.popleft()
        if not (0 <= x < w and 0 <= y < h) or seen[y * w + x]:
            continue
        seen[y * w + x] = 1
        if not solid(x, y):
            continue
        cleared[y][x] = True
        queue.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
    for _ in range(fringe):
        edge = [(x, y) for y in range(h) for x in range(w) if not cleared[y][x] and near[y][x] and any(
            0 <= x + dx < w and 0 <= y + dy < h and cleared[y + dy][x + dx] for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
        for x, y in edge:
            cleared[y][x] = True
    for y in range(h):
        for x in range(w):
            if cleared[y][x]:
                px[x, y] = (0, 0, 0, 0)


def key_flood(im, bg, tol=24, tight=16):
    """Clear the background: pixels near `bg` (or pinkish haze) connected to the border, then pixels very near `bg`
    anywhere (pockets the flood can't reach)."""
    w, h = im.size
    px = im.load()
    seen = bytearray(w * h)
    queue = deque()
    for x in range(w):
        queue.append((x, 0))
        queue.append((x, h - 1))
    for y in range(h):
        queue.append((0, y))
        queue.append((w - 1, y))
    while queue:
        x, y = queue.popleft()
        if not (0 <= x < w and 0 <= y < h) or seen[y * w + x]:
            continue
        seen[y * w + x] = 1
        c = px[x, y]
        if c[3] and not close(c, bg, tol) and not hazy(c):
            continue
        px[x, y] = (0, 0, 0, 0)
        queue.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
    for y in range(h):
        for x in range(w):
            if px[x, y][3] and close(px[x, y], bg, tight):
                px[x, y] = (0, 0, 0, 0)


def binary_alpha(im):
    px = im.load()
    w, h = im.size
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a >= 128 else (0, 0, 0, 0)


def remove_specks(im, min_size):
    w, h = im.size
    px = im.load()
    seen = bytearray(w * h)
    for sy in range(h):
        for sx in range(w):
            if seen[sy * w + sx] or not px[sx, sy][3]:
                continue
            group = []
            queue = deque([(sx, sy)])
            seen[sy * w + sx] = 1
            while queue:
                x, y = queue.popleft()
                group.append((x, y))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = x + dx, y + dy
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny * w + nx] and px[nx, ny][3]:
                            seen[ny * w + nx] = 1
                            queue.append((nx, ny))
            if len(group) < min_size:
                for x, y in group:
                    px[x, y] = (0, 0, 0, 0)


def trim(im):
    """Crop to the opaque pixels, so a prop stands on its bottom-centre pivot; pad to an even width so that pivot
    falls on a pixel edge."""
    im = im.crop(im.getbbox())
    if im.width % 2:
        padded = Image.new("RGBA", (im.width + 1, im.height), (0, 0, 0, 0))
        padded.paste(im, (0, 0))
        im = padded
    return im


def build(entry, out_dir, built):
    if "cells" in entry:
        cw, ch = entry["cell"]
        columns = entry.get("columns", len(entry["cells"]))
        rows = (len(entry["cells"]) + columns - 1) // columns
        im = Image.new("RGBA", (cw * columns, ch * rows), (0, 0, 0, 0))
        for k, cell in enumerate(entry["cells"]):
            piece = source(cell)
            if "crop" in cell:
                piece = piece.crop(tuple(cell["crop"]))
            col, row = k % columns, k // columns
            im.alpha_composite(piece, (col * cw + (cw - piece.width) // 2, row * ch + (ch - piece.height) // 2))
        binary_alpha(im)
        path = os.path.join(out_dir, entry["out"])
        os.makedirs(os.path.dirname(path), exist_ok=True)
        im.save(path)
        built[entry["out"]] = im
        print(f"{entry['name']}: {im.width}x{im.height} -> {path}")
        return im
    im = source(entry)
    if "crop" in entry:
        im = im.crop(tuple(entry["crop"]))
    if entry.get("key") in ("flood", "edges"):
        bg = im.getpixel(tuple(entry.get("bg_at", [0, 0])))
        if entry["key"] == "edges":
            key_solid_edges(im, bg, entry.get("key_tolerance", 24))
        else:
            before = im.copy()
            key_flood(im, bg, entry.get("key_tolerance", 24))
            # Guard: the key should only take background and smoke. Art-coloured pixels it took mean a leak.
            bpx, apx = before.load(), im.load()
            taken = sum(1 for y in range(im.height) for x in range(im.width)
                        if bpx[x, y][3] and not apx[x, y][3] and not close(bpx[x, y], bg, 40) and not hazy(bpx[x, y]))
            if taken:
                print(f"  warning: {entry['name']}: the key took {taken} pixels that don't look like background")
    px = im.load()
    if entry.get("patches"):
        from PIL import ImageDraw
        for patch_ in entry["patches"]:
            original = im.copy()
            opx = original.load()
            shape = Image.new("L", im.size, 0)
            ImageDraw.Draw(shape).polygon([tuple(v) for v in patch_["polygon"]], fill=255)
            spx = shape.load()
            dx, dy = patch_["from"]
            for y in range(im.height):
                for x in range(im.width):
                    if spx[x, y] and 0 <= x + dx < im.width and 0 <= y + dy < im.height:
                        px[x, y] = opx[x + dx, y + dy]
    if "repeat" in entry:
        rep = entry["repeat"]
        m, b = rep["line"]
        pdx, pdy = rep["period"]
        start = rep["template_x"]
        source_im = im.copy()
        spx = source_im.load()

        def band(x):
            return range(max(0, int(m * x + b - rep["above"])), min(im.height, int(m * x + b + rep["below"])))

        if rep.get("clean_vines"):
            def vine(p):
                return p[3] > 128 and p[1] >= p[0] - 8 and p[1] > p[2] + 12
            hx, hy = pdx // 2, round(pdy * (pdx // 2) / pdx)
            for x in range(start, start + pdx):
                for y in band(x):
                    if vine(spx[x, y]):
                        for ox, oy in ((-hx, hy), (hx, -hy), (-2 * hx, 2 * hy), (2 * hx, -2 * hy)):
                            if 0 <= x + ox < im.width and 0 <= y + oy < im.height and not vine(px[x + ox, y + oy]):
                                spx[x, y] = px[x + ox, y + oy]
                                break
        for x in range(rep["from_x"], start):
            k = -(-(start - x) // pdx)
            for y in band(x):
                sy = y - k * pdy
                if 0 <= sy < im.height:
                    px[x, y] = spx[x + k * pdx, sy]
    for left, top, right, bottom in entry.get("erase", []):
        for y in range(max(0, top), min(im.height, bottom)):
            for x in range(max(0, left), min(im.width, right)):
                px[x, y] = (0, 0, 0, 0)
    if entry.get("erase_polygons"):
        from PIL import ImageDraw
        cut = Image.new("L", im.size, 0)
        for polygon in entry["erase_polygons"]:
            ImageDraw.Draw(cut).polygon([tuple(point) for point in polygon], fill=255)
        cpx = cut.load()
        for y in range(im.height):
            for x in range(im.width):
                if cpx[x, y]:
                    px[x, y] = (0, 0, 0, 0)
    if "mask_from" in entry:
        mask = built[entry["mask_from"]]
        if mask.size != im.size:
            raise ValueError(f"{entry['name']}: size {im.size} differs from its mask {mask.size}")
        mpx = mask.load()
        for y in range(im.height):
            for x in range(im.width):
                if not mpx[x, y][3]:
                    px[x, y] = (0, 0, 0, 0)
                elif px[x, y][3] < 128:
                    # Where the front is solid but this isn't, borrow the front's pixel: once the front fades, a gap
                    # here would show the sky through the building.
                    px[x, y] = mpx[x, y]
    if "darken" in entry or "saturation" in entry:
        k = entry.get("darken", 1.0)
        s = entry.get("saturation", 1.0)
        for y in range(im.height):
            for x in range(im.width):
                r, g, b, a = px[x, y]
                grey = 0.299 * r + 0.587 * g + 0.114 * b
                r, g, b = (grey + (c - grey) * s for c in (r, g, b))
                px[x, y] = (int(r * k), int(g * k), int(b * k), a)
    if "fade" in entry:
        to, amount = entry["fade"]["to"], entry["fade"]["amount"]
        for y in range(im.height):
            for x in range(im.width):
                r, g, b, a = px[x, y]
                px[x, y] = (round(r + (to[0] - r) * amount), round(g + (to[1] - g) * amount), round(b + (to[2] - b) * amount), a)
    binary_alpha(im)
    remove_specks(im, entry.get("min_speck", 6))
    if entry.get("trim"):
        im = trim(im)
    path = os.path.join(out_dir, entry["out"])
    os.makedirs(os.path.dirname(path), exist_ok=True)
    im.save(path)
    built[entry["out"]] = im
    print(f"{entry['name']}: {im.width}x{im.height} -> {path}")
    return im


def preview(images, path):
    pad = 8
    width = sum(im.width for im in images) + pad * (len(images) + 1)
    height = max(im.height for im in images) + pad * 2
    sheet = Image.new("RGBA", (width, height), (92, 96, 104, 255))
    x = pad
    for im in images:
        sheet.alpha_composite(im, (x, height - pad - im.height))
        x += im.width + pad
    os.makedirs(os.path.dirname(path), exist_ok=True)
    sheet.save(path)


def main():
    manifest_path = sys.argv[1]
    with open(manifest_path, encoding="utf-8") as f:
        manifest = json.load(f)
    out_dir = manifest["out_dir"]
    built = {}
    images = [build(entry, out_dir, built) for entry in manifest["sprites"]]
    name = os.path.splitext(os.path.basename(manifest_path))[0]
    preview(images, os.path.join("Logs", "art-preview", name, "sheet.png"))


if __name__ == "__main__":
    main()
