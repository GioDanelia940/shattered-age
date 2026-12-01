"""
Each animation's hurtbox (D24; the user, 2026-12-02: "give me different animation capsules ... we crouch yet we still have
full hitbox, we run and capsule is way behind"): for every clip of a character, one capsule where the body is in that
clip: its torso's place, the top of the head and the lowest point, typical over the clip's frames (the median). The
same capsule for all of a clip's frames, so it never flickers. Units from the feet, x toward where the clip faces as
drawn, y up. ClipHurtbox in the game picks the capsule of the clip whose sprite is on screen.

The body is found from the silhouette, not from colours (her cape, outfit and hair are the same dark browns, and the
Husk's rags the same creams as his porcelain):
  1. the slash smear is taken out: connected blobs of light pixels (darkest channel at least "smear_min") of at least
     "smear_pixels" (a face or a hand is smaller), grown by "smear_grow" pixels to take its darker rim;
  2. thin parts are taken out (an opening of "open" units): hair strands, tatters, a blade;
  3. the feet are the clusters of the bottom "feet_band" units; the head, her face where it shows (the biggest patch
     of skin colour, "skin_red" and the rest; see find_face), or else the top within "head_reach" of the feet;
  4. the torso runs from the hips ("hip_share" of the way up from the feet) to the head; its middle is the capsule's x.
The capsule is "width" units wide, from the lowest point of the body to the top of the head. "overrides" sets a
clip's capsule by hand ({"clip": {"x", "y", "h"}}), where the measuring goes wrong.

Usage (repo root): python tools/art/hurtboxes.py tools/art/hero.json [--preview sheet.png] [--out file.json]
Writes <out_dir>/<Name>.hurtboxes.json (or --out). Rerun after rebuilding a character's frames.
"""
import json
import math
import os
import sys

from PIL import Image, ImageDraw, ImageFilter, ImageFont

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import build_character_frames as bcf  # noqa: E402
from hit_shapes import import_options  # noqa: E402


def body_cells(im, ppu, pivot_y, cfg):
    """The body's cells (column, row from the feet), and the geometry used, for previews."""
    W, H = im.size
    fx, fy = W / 2, H * (1 - pivot_y)
    alpha = im.getchannel("A").point(lambda v: 255 if v >= 128 else 0)

    # 1. the smear
    light = Image.new("RGBA", im.size, (0, 0, 0, 0))
    lp, src = light.load(), im.load()
    smear_min = cfg.get("smear_min", 140)
    for y in range(H):
        for x in range(W):
            r, g, b, a = src[x, y]
            if a >= 128 and min(r, g, b) >= smear_min:
                lp[x, y] = (255, 255, 255, 255)
    smear = Image.new("L", im.size, 0)
    sp = smear.load()
    for blob in bcf.blobs_of(light):
        if len(blob) >= cfg.get("smear_pixels", 500):
            for x, y in blob:
                sp[x, y] = 255
    grow = cfg.get("smear_grow", 2)  # its darker rim too
    if grow:
        smear = smear.filter(ImageFilter.MaxFilter(2 * grow + 1))
    alpha = Image.composite(Image.new("L", im.size, 0), alpha, smear)

    # 2. thin parts
    r = max(1, round(cfg.get("open", 0.04) * ppu))
    opened = alpha.filter(ImageFilter.MinFilter(2 * r + 1)).filter(ImageFilter.MaxFilter(2 * r + 1))
    op = opened.load()
    box = opened.getbbox()
    if box is None:
        return set(), None
    pts = [(x, y) for y in range(box[1], box[3]) for x in range(box[0], box[2]) if op[x, y]]

    # 3. feet and head
    bottom = max(y for _, y in pts)
    band = sorted(x for x, y in pts if y >= bottom - cfg.get("feet_band", 0.12) * ppu)
    feet, start, prev = [], band[0], band[0]
    for x in band[1:] + [None]:
        if x is not None and x - prev <= 4:
            prev = x
            continue
        feet.append((start + prev) / 2)
        if x is not None:
            start = prev = x
    feet_mid = (min(feet) + max(feet)) / 2
    reach = cfg.get("head_reach", 0.7) * ppu
    near = [(x, y) for x, y in pts if abs(x - feet_mid) <= reach]
    top = min(y for _, y in near)
    crown = [x for x, y in near if y <= top + 6]
    head = (sum(crown) / len(crown), top)
    face = find_face(im, smear_free=alpha, cfg=cfg, ppu=ppu)
    if face is not None:  # her face, where it shows, is a surer head than the silhouette's top (hair and cape fly higher)
        head = (face[0], min(face[1] - cfg.get("crown_above_face", 0.12) * ppu, bottom))
        top = head[1]
    share = cfg.get("hip_share", 0.48)
    hip = (feet_mid + (head[0] - feet_mid) * share, bottom - (bottom - top) * share)

    # 4. the body: near the spine, or near a leg
    def dist(p, a, b):
        dx, dy = b[0] - a[0], b[1] - a[1]
        length = dx * dx + dy * dy
        t = 0.0 if length == 0 else max(0.0, min(1.0, ((p[0] - a[0]) * dx + (p[1] - a[1]) * dy) / length))
        return math.hypot(p[0] - (a[0] + t * dx), p[1] - (a[1] + t * dy))

    torso, leg = cfg.get("torso_half", 0.2) * ppu, cfg.get("leg_half", 0.11) * ppu
    legs = [(f, bottom) for f in feet]
    cell = max(2, round(cfg.get("cell", 0.08) * ppu))
    counts = {}
    for p in pts:
        if dist(p, hip, head) <= torso or any(dist(p, hip, foot) <= leg for foot in legs):
            key = (int((p[0] - fx) // cell), int((fy - p[1]) // cell))
            counts[key] = counts.get(key, 0) + 1
    on = {k for k, n in counts.items() if n >= cfg.get("cell_pixels", 4)}
    return on, (head, hip, legs, cell, fx, fy)


def find_face(im, smear_free, cfg, ppu):
    """The centre of the biggest patch of skin (warm, light: red at least "skin_red", red over blue by "skin_warm",
    darkest channel at least "skin_min") of at least "face_pixels", among the pixels left after the smear; or None.
    Off (None) without "skin_red" in the settings. Wrong where her hands on a hilt make a bigger patch than her face
    (the guard poses): the manifest's "overrides" set those clips."""
    if "skin_red" not in cfg:
        return None
    W, H = im.size
    src, keep = im.load(), smear_free.load()
    skin = Image.new("RGBA", im.size, (0, 0, 0, 0))
    kp = skin.load()
    for y in range(H):
        for x in range(W):
            r, g, b, a = src[x, y]
            if keep[x, y] and r >= cfg["skin_red"] and r - b >= cfg.get("skin_warm", 30) and r >= g >= b                     and min(r, g, b) >= cfg.get("skin_min", 110):
                kp[x, y] = (255, 255, 255, 255)
    blobs = [b for b in bcf.blobs_of(skin) if len(b) >= cfg.get("face_pixels", 40)]
    if not blobs:
        return None
    face = max(blobs, key=len)
    return sum(x for x, _ in face) / len(face), sum(y for _, y in face) / len(face)


def frame_body(path, cfg):
    """(torso middle x, lowest y, head top y) in units from the feet, the image, and the geometry; or None."""
    im = Image.open(path).convert("RGBA")
    ppu, pivot_y = import_options(path)
    on, geo = body_cells(im, ppu, pivot_y, cfg)
    if geo is None:
        return None, im, None, ppu
    head, hip, legs, cell, fx, fy = geo
    x = ((hip[0] + head[0]) / 2 - fx) / ppu
    bottom = (fy - max(f[1] for f in legs)) / ppu
    top = (fy - head[1]) / ppu
    return (x, bottom, top), im, geo, ppu


def median(values):
    values = sorted(values)
    n = len(values)
    return values[n // 2] if n % 2 else (values[n // 2 - 1] + values[n // 2]) / 2


def main():
    args = sys.argv[1:]
    manifest = args[0]
    preview_path = args[args.index("--preview") + 1] if "--preview" in args else None
    out_override = args[args.index("--out") + 1] if "--out" in args else None
    cfg = json.load(open(manifest, encoding="utf-8"))
    hb = cfg["hurtboxes"]
    out_dir = cfg["out_dir"]
    clips = json.load(open(os.path.join(out_dir, f"{cfg['name']}.clips.json")))["clips"]
    width = hb.get("width", 0.38)
    result, previews = [], []
    for clip in clips:
        paths = list(dict.fromkeys(f.replace("\\", "/") for f in clip["frames"]))
        bodies = []
        for path in paths:
            body, im, geo, ppu = frame_body(path, hb)
            if body is not None:
                bodies.append(body)
        if not bodies:
            continue
        x = median(b[0] for b in bodies)
        bottom = max(0.0, median(b[1] for b in bodies))
        top = median(b[2] for b in bodies)
        height = max(top - bottom, width)
        entry = {"clip": clip["name"], "x": round(x, 3), "y": round(bottom, 3), "w": round(width, 3), "h": round(height, 3)}
        entry.update(hb.get("overrides", {}).get(clip["name"], {}))
        result.append(entry)
        if preview_path:
            mid = paths[len(paths) // 2]
            _, im, geo, ppu = frame_body(mid, hb)
            previews.append((clip["name"], im, result[-1], ppu, import_options(mid)[1]))
    out_path = out_override or os.path.join(out_dir, f"{cfg['name']}.hurtboxes.json")
    with open(out_path, "w", encoding="utf-8") as f:
        json.dump({"clips": result}, f, indent=1)
    print("wrote", out_path, len(result), "clips")
    for r in result:
        print(f"  {r['clip']:24s} x {r['x']:6.2f}  y {r['y']:5.2f}..{r['y'] + r['h']:5.2f}")
    if previews:
        preview(previews, preview_path)


def preview(previews, out_path):
    """A middle frame of each clip with its capsule drawn on."""
    font = ImageFont.truetype("arial.ttf", 12)
    tiles = []
    for name, im, r, ppu, pivot_y in previews:
        W, H = im.size
        fx, fy = W / 2, H * (1 - pivot_y)
        c = Image.new("RGBA", im.size, (46, 42, 64, 255)); c.alpha_composite(im)
        d = ImageDraw.Draw(c)
        x0, x1 = fx + (r["x"] - r["w"] / 2) * ppu, fx + (r["x"] + r["w"] / 2) * ppu
        y0, y1 = fy - (r["y"] + r["h"]) * ppu, fy - r["y"] * ppu
        d.rounded_rectangle([x0, y0, x1, y1], radius=(x1 - x0) / 2, outline=(80, 255, 120), width=2)
        d.text((4, 4), name, fill=(255, 255, 255), font=font)
        tiles.append(c.convert("RGB").crop((max(0, int(fx - 140)), 0, min(W, int(fx + 140)), H)))
    cols = 9
    w, h = max(t.width for t in tiles), max(t.height for t in tiles)
    sheet = Image.new("RGB", (w * cols, h * ((len(tiles) + cols - 1) // cols)), (20, 20, 24))
    for n, t in enumerate(tiles):
        sheet.paste(t, ((n % cols) * w, (n // cols) * h))
    sheet.save(out_path)


if __name__ == "__main__":
    main()
