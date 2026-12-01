"""
Hit areas cut from attack frames (D23; the user, 2026-12-02: "most attacks shouldn't have hitbox outside its last pixel,
getting hit even something not touching you or hitting something despite not touching is bad"). For each attack clip a
manifest names, for each 1/fps tick of the clip (its <Name>.clips.json, holds included), the boxes covering what that
frame draws of the attack: units from the character's feet, x toward where they face, y up. A tick that draws none of it
has no boxes, so the attack hits nothing then. The game (PlayerCombat, MeleeAttacker) tests the boxes of the tick on
screen; the hitbox overlay draws them.

What counts as the attack, per manifest ("hit_shapes": {"pixels": ...}):
  "light": light pixels (darkest channel at least "light_min") more than "body_half" units either side of the feet: a
           blade and its slash, not the body (her face and hands are the same pale tones as the slash, but in her middle).
  "ahead": opaque pixels more than "ahead" units in front of the feet and at least "min_height" up: an arm thrown
           forward, not the body, the rags behind or a foot stepping forward.
Pixels are gathered in square cells of "cell" units (a cell with at least "cell_pixels" of them counts), and the cells
merged into boxes: runs along each row, then runs of the same span stacked.

Usage (repo root): python tools/art/hit_shapes.py tools/art/hero.json [preview.png]
Writes <out_dir>/<Name>.hitshapes.json. Rerun after rebuilding a character's frames.
"""
import json
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFont


def import_options(frame_path):
    side = os.path.join(os.path.dirname(frame_path), "import.json")
    o = json.load(open(side)) if os.path.exists(side) else {}
    return (o.get("pixelsPerUnit") or 111), o.get("pivotY", 0.0)


def attack_mask(im, ppu, pivot_y, cfg):
    """The frame's attack pixels as a set of (x, y) image pixels."""
    W, H = im.size
    fx, fy = W / 2, H * (1 - pivot_y)
    px = im.load()
    kind = cfg["pixels"]
    out = set()
    if kind == "light":
        body_half, light_min = cfg.get("body_half", 0.2) * ppu, cfg.get("light_min", 125)
        for y in range(H):
            for x in range(W):
                r, g, b, a = px[x, y]
                if a >= 128 and min(r, g, b) >= light_min and abs(x - fx) > body_half:
                    out.add((x, y))
    elif kind == "ahead":
        ahead, min_height = cfg.get("ahead", 0.3) * ppu, cfg.get("min_height", 0.6) * ppu
        for y in range(H):
            for x in range(W):
                if px[x, y][3] >= 128 and x - fx > ahead and fy - y >= min_height:
                    out.add((x, y))
    else:
        sys.exit(f"unknown hit_shapes pixels: {kind}")
    return out, fx, fy


def boxes(mask, ppu, fx, fy, cfg):
    """Cells holding enough attack pixels, merged into boxes in units from the feet."""
    cell = max(2, round(cfg.get("cell", 0.08) * ppu))
    need = cfg.get("cell_pixels", 4)
    counts = {}
    for x, y in mask:
        key = (int((x - fx) // cell), int((fy - y) // cell))  # cell column from the feet, cell row up from the feet
        counts[key] = counts.get(key, 0) + 1
    return merge_cells({k for k, n in counts.items() if n >= need}, cell / ppu)


def merge_cells(on, unit):
    """Cells (column, row from the feet) merged into boxes of units: runs along each row, then runs of the same span
    stacked. Each box: {"x", "y" (bottom-left), "w", "h"}."""
    rows = {}
    for cx, cy in on:
        rows.setdefault(cy, []).append(cx)
    runs = []  # (x0, x1, y) in cells, x1 exclusive
    for cy, xs in rows.items():
        xs.sort()
        start = prev = xs[0]
        for cx in xs[1:] + [None]:
            if cx is not None and cx == prev + 1:
                prev = cx
                continue
            runs.append((start, prev + 1, cy))
            if cx is not None:
                start = prev = cx
    merged = {}  # (x0, x1) -> list of [y0, y1)
    for x0, x1, cy in sorted(runs, key=lambda r: (r[0], r[1], r[2])):
        spans = merged.setdefault((x0, x1), [])
        if spans and spans[-1][1] == cy:
            spans[-1][1] = cy + 1
        else:
            spans.append([cy, cy + 1])
    out = []
    for (x0, x1), spans in merged.items():
        for y0, y1 in spans:
            out.append({"x": round(x0 * unit, 3), "y": round(y0 * unit, 3), "w": round((x1 - x0) * unit, 3),
                        "h": round((y1 - y0) * unit, 3)})
    return out


def main():
    manifest = sys.argv[1]
    cfg = json.load(open(manifest, encoding="utf-8"))
    hs = cfg["hit_shapes"]
    out_dir = cfg["out_dir"]
    clips = {c["name"]: c for c in json.load(open(os.path.join(out_dir, f"{cfg['name']}.clips.json")))["clips"]}
    result, previews, cache = [], [], {}
    for name in hs["clips"]:
        clip = clips[name]
        ticks = []
        for frame in clip["frames"]:
            path = frame.replace("\\", "/")
            if path not in cache:
                im = Image.open(path).convert("RGBA")
                ppu, pivot_y = import_options(path)
                mask, fx, fy = attack_mask(im, ppu, pivot_y, hs)
                cache[path] = (boxes(mask, ppu, fx, fy, hs), im, ppu, fx, fy)
            ticks.append({"rects": cache[path][0]})
        result.append({"name": name, "fps": clip["fps"], "ticks": ticks})
        if len(sys.argv) > 2:
            previews.append((name, [cache[f.replace("\\", "/")] for f in dict.fromkeys(clip["frames"])]))
    path = os.path.join(out_dir, f"{cfg['name']}.hitshapes.json")
    with open(path, "w", encoding="utf-8") as f:
        json.dump({"clips": result}, f, separators=(",", ":"))
    print("wrote", path, sum(len(t["rects"]) for c in result for t in c["ticks"]), "boxes over", sum(len(c["ticks"]) for c in result), "ticks")
    if previews:
        preview(previews, sys.argv[2])


def preview(previews, out_path):
    """Each clip's frames with their boxes drawn on, for checking by eye."""
    font = ImageFont.truetype("arial.ttf", 13)
    rows = []
    for name, frames in previews:
        tiles = []
        for rects, im, ppu, fx, fy in frames:
            c = Image.new("RGBA", im.size, (46, 42, 64, 255)); c.alpha_composite(im)
            d = ImageDraw.Draw(c)
            for r in rects:
                d.rectangle([fx + r["x"] * ppu, fy - (r["y"] + r["h"]) * ppu, fx + (r["x"] + r["w"]) * ppu, fy - r["y"] * ppu],
                            outline=(255, 40, 40))
            d.line([(fx, 0), (fx, im.height)], fill=(80, 200, 255))
            tiles.append(c.convert("RGB").resize((im.width // 2, im.height // 2)))
        row = Image.new("RGB", (sum(t.width for t in tiles), tiles[0].height + 18), (20, 20, 24))
        x = 0
        for t in tiles:
            row.paste(t, (x, 18)); x += t.width
        ImageDraw.Draw(row).text((4, 2), name, fill=(255, 255, 255), font=font)
        rows.append(row)
    W = max(r.width for r in rows)
    sheet = Image.new("RGB", (W, sum(r.height for r in rows)), (20, 20, 24))
    y = 0
    for r in rows:
        sheet.paste(r, (0, y)); y += r.height
    sheet.save(out_path)


if __name__ == "__main__":
    main()
