"""Turn a character's PixelLab animation jobs into clean, anchored frames for Unity (D16, D17).

Usage (from the repo root):
    python tools/art/build_character_frames.py tools/art/hero.json

For every clip in the manifest it:
  1. downloads the job's frames from PixelLab (no-auth download links), cached in Logs/art-cache/<job>/;
  2. cleans each frame: alpha is made fully on or off, and lone pixels with no opaque neighbour are removed; a clip
     with "keep_main_body": true also loses blobs detached from the figure (sparks the animator drew anyway);
  3. anchors it: the character's feet go to the bottom-centre of the canvas (the sprite pivot). Frames where the
     figure is in the air (bottom above `airborne_below_row`) are centred on the collider instead, because the game
     already moves the body up and down. A clip with "anchor_from": N moves every frame the way its job's frame N
     moves (a weapon reaching below an airborne body would fool the per-frame check). A frame can also be
     {"job": ..., "index": ...} to borrow it from another job;
  4. writes <out_dir>/Frames/<clip>/<clip>_NN.png, a <Name>.clips.json manifest for the Unity animation builder,
     and a preview GIF per clip in Logs/art-preview/<Name>/.

Needs Pillow (pip install pillow).
"""
import json
from collections import Counter, deque
import os
import sys
import urllib.error
import urllib.request

from PIL import Image

PREVIEW_BG = (40, 44, 58, 255)


def download(job, index, cache_root):
    folder = os.path.join(cache_root, job)
    os.makedirs(folder, exist_ok=True)
    path = os.path.join(folder, f"frame_{index:02d}.png")
    if not os.path.exists(path):
        url = f"https://api.pixellab.ai/mcp/images/{job}/download?index={index}"
        with urllib.request.urlopen(url, timeout=60) as response:
            data = response.read()
        with open(path, "wb") as f:
            f.write(data)
    return Image.open(path).convert("RGBA")


def clean(im):
    """Alpha fully on or off; remove opaque pixels with no opaque 8-neighbour."""
    w, h = im.size
    px = im.load()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            px[x, y] = (r, g, b, 255) if a >= 128 else (0, 0, 0, 0)
    lone = []
    for y in range(h):
        for x in range(w):
            if px[x, y][3] == 0:
                continue
            if not any(0 <= x + dx < w and 0 <= y + dy < h and px[x + dx, y + dy][3]
                       for dx in (-1, 0, 1) for dy in (-1, 0, 1) if dx or dy):
                lone.append((x, y))
    for x, y in lone:
        px[x, y] = (0, 0, 0, 0)
    return im


def keep_main_body(im, margin=2, small=12):
    """Drop effects the animator drew despite the prompt (sparks, particles): every 8-connected blob that doesn't
    touch the largest one is removed if it lies outside the largest blob's box (grown by `margin`) or is smaller
    than `small` pixels. Use it only on clips where loose bits of the character can't come apart from the body."""
    w, h = im.size
    px = im.load()
    seen = [[False] * w for _ in range(h)]
    blobs = []
    for y in range(h):
        for x in range(w):
            if seen[y][x] or px[x, y][3] == 0:
                continue
            stack, blob = [(x, y)], []
            seen[y][x] = True
            while stack:
                cx, cy = stack.pop()
                blob.append((cx, cy))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and px[nx, ny][3]:
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            blobs.append(blob)
    if len(blobs) < 2:
        return im
    main = max(blobs, key=len)
    x0 = min(p[0] for p in main) - margin
    x1 = max(p[0] for p in main) + margin
    y0 = min(p[1] for p in main) - margin
    y1 = max(p[1] for p in main) + margin
    for blob in blobs:
        if blob is main:
            continue
        inside = all(x0 <= x <= x1 and y0 <= y <= y1 for x, y in blob)
        if not inside or len(blob) < small:
            for x, y in blob:
                px[x, y] = (0, 0, 0, 0)
    return im


def canvas_size(cfg):
    """The output canvas, (width, height): "canvas" is a number (square) or [width, height]."""
    c = cfg["canvas"]
    return (c, c) if isinstance(c, int) else (c[0], c[1])


def offset(im, cfg):
    """How far to move a frame: feet to the bottom-centre; airborne frames centred on the collider instead."""
    width, height = canvas_size(cfg)
    ground = cfg["source_ground_row"]
    dx = width // 2 - cfg["source_feet_x"]
    # "pivot_below": rows of canvas under her feet, for a clip drawn with something below them (the down slash); the
    # importer moves the pivot up to match (pivotY in import.json)
    dy = (height - 1 - cfg.get("pivot_below", 0)) - ground
    bbox = im.getchannel("A").getbbox()
    if bbox is None:
        return dx, dy
    bottom = bbox[3] - 1
    if bottom < cfg["airborne_below_row"]:
        center = (bbox[1] + bottom) / 2
        dy += round((ground - cfg["air_center_above_feet"]) - center)
    return dx, dy


def place(im, cfg, shift):
    out = Image.new("RGBA", canvas_size(cfg), (0, 0, 0, 0))
    out.paste(im, shift, im)
    return out


def anchor(im, cfg):
    return place(im, cfg, offset(im, cfg))


def border_colours(im, share=0.02):
    """The flat background's colours: the colours making up at least `share` of the image border, pure black left out."""
    w, h = im.size
    px = im.convert("RGB").load()
    border = [px[x, y] for x in range(w) for y in (0, 1, h - 2, h - 1)] +              [px[x, y] for y in range(h) for x in (0, 1, w - 2, w - 1)]
    border = [c for c in border if c != (0, 0, 0)]
    counts = Counter(border)
    return [c for c, n in counts.items() if n >= share * len(border)]


def key_background(im, bg, tol=2, enclosed=25):
    """
    Clear the flat sheet background: flood from the border through pixels that are background, meaning pure black,
    within `tol` (per channel) of one of the `bg` colours, or a neutral grey no lighter than them (the sheet's dark
    smear halos). Converted sheets put the figure's darkest cloth only a few units off the background, so the
    tolerance stays tight. Background shut in by the figure (between the legs, inside a slash arc) is cleared too
    when it is a patch of at least `enclosed` pixels.
    """
    w, h = im.size
    px = im.load()
    darkest_bg = max(max(b) for b in bg) if bg else 0

    def near(c):
        if c[3] == 0 or c[:3] == (0, 0, 0):
            return True
        if max(c[:3]) <= darkest_bg and max(c[:3]) - min(c[:3]) <= tol:
            return True
        return any(max(abs(c[0] - b[0]), abs(c[1] - b[1]), abs(c[2] - b[2])) <= tol for b in bg)

    def flood(seeds):
        patch, stack = [], list(seeds)
        while stack:
            x, y = stack.pop()
            if (x, y) in seen or not (0 <= x < w and 0 <= y < h):
                continue
            seen.add((x, y))
            if not near(px[x, y]):
                continue
            patch.append((x, y))
            stack.extend(((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)))
        return patch

    seen = set()
    border = [(x, y) for x in range(w) for y in (0, h - 1)] + [(x, y) for y in range(h) for x in (0, w - 1)]
    for x, y in flood(border):
        px[x, y] = (0, 0, 0, 0)
    for y in range(h):
        for x in range(w):
            if (x, y) in seen or not near(px[x, y]):
                continue
            patch = flood([(x, y)])
            if len(patch) >= enclosed:
                for qx, qy in patch:
                    px[qx, qy] = (0, 0, 0, 0)
    return im


def is_body(c):
    """A pixel of the figure itself: dark and not the red scarf (slash arcs and steel are light)."""
    r, g, b, a = c
    return a > 0 and 0.3 * r + 0.59 * g + 0.11 * b < 95 and r - g < 35


def is_figure(c):
    """A body pixel that isn't the near-black grey of a slash's smear (the figure's own darks are warm)."""
    if not is_body(c):
        return False
    r, g, b, _ = c
    return not (max(r, g, b) - min(r, g, b) <= 2 and 0.3 * r + 0.59 * g + 0.11 * b < 35)


def stitch_row(clip, cache):
    """
    Put the converted sheet windows back together as one row. Each window (`window` sheet pixels wide, centred on
    `cells[i]`) was converted with its neighbours' edges in it; every column of the row comes from the window whose
    centre is nearest. The background is keyed per job first.
    """
    per_pair, tol = clip.get("per_pair", 2), clip.get("key_tolerance", 2)
    cells = []
    for job in clip["pairs"]:
        pair = download(job, 0, cache)
        bg = border_colours(pair)
        cw = pair.width // per_pair
        for i in range(per_pair):
            cells.append(key_background(pair.crop((i * cw, 0, (i + 1) * cw, pair.height)).convert("RGBA"), bg, tol))
    centres = clip["cells"]
    cells = cells[:len(centres)]
    cw, ch = cells[0].size
    scale = cw / clip["window"]
    x0 = centres[0] - clip["window"] / 2
    at = [(c - x0) * scale for c in centres]
    width = round((centres[-1] + clip["window"] / 2 - x0) * scale)
    row = Image.new("RGBA", (width, ch), (0, 0, 0, 0))
    for i, cell in enumerate(cells):
        left = round(at[i] - cw / 2)
        lo = 0 if i == 0 else round((at[i - 1] + at[i]) / 2)
        hi = width if i == len(cells) - 1 else round((at[i] + at[i + 1]) / 2)
        row.paste(cell.crop((lo - left, 0, hi - left, ch)), (lo, 0))
    return row


def clear_ruled_lines(im, feet, top_band=25, min_run=30):
    """
    Remove the sheet's ruled lines: the baseline at the feet (pixels of long runs there without a boot above them,
    meaning fewer than three opaque pixels in the four rows above) and long one- or two-pixel lines near the top
    (row separators).
    """
    w, h = im.size
    px = im.load()
    for y in range(max(feet - 2, 0), min(feet + 4, h)):
        x = 0
        while x < w:
            if not px[x, y][3]:
                x += 1
                continue
            end = x
            while end < w and px[end, y][3]:
                end += 1
            if end - x >= 15:
                for q in range(x, end):
                    if sum(1 for d in range(1, 5) if y - d >= 0 and px[q, y - d][3]) < 3:
                        px[q, y] = (0, 0, 0, 0)
            x = end
    for y in range(min(top_band, h)):
        x = 0
        while x < w:
            if not px[x, y][3]:
                x += 1
                continue
            end = x
            while end < w and px[end, y][3]:
                end += 1
            if end - x >= min_run:
                for q in range(x, end):
                    if all(not (0 <= y + d < h) or px[q, y + d][3] == 0 for d in (-2, 2)):
                        px[q, y] = (0, 0, 0, 0)
            x = end
    return im


def find_figures(row, feet, min_gap=100):
    """The figures' x positions: peaks of body pixels between hips and chest, at least `min_gap` apart."""
    w, h = row.size
    px = row.load()
    top, bottom = max(feet - 75, 0), max(feet - 30, 1)
    column = [sum(is_body(px[x, y]) for y in range(top, bottom)) for x in range(w)]
    k = 12
    smooth = [sum(column[max(0, x - k):x + k + 1]) for x in range(w)]
    peaks = []
    for x in sorted(range(w), key=lambda x: -smooth[x]):
        if smooth[x] < 0.25 * max(smooth):
            break
        if all(abs(x - p) >= min_gap for p in peaks):
            peaks.append(x)
    return sorted(peaks)


def blobs_of(im, part=lambda c: c[3] > 0):
    """8-connected blobs of the pixels `part` accepts (by default every opaque one), as pixel lists."""
    w, h = im.size
    px = im.load()
    seen = [[False] * w for _ in range(h)]
    blobs = []
    for y in range(h):
        for x in range(w):
            if seen[y][x] or not part(px[x, y]):
                continue
            stack, blob = [(x, y)], []
            seen[y][x] = True
            while stack:
                cx, cy = stack.pop()
                blob.append((cx, cy))
                for dx in (-1, 0, 1):
                    for dy in (-1, 0, 1):
                        nx, ny = cx + dx, cy + dy
                        if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and part(px[nx, ny]):
                            seen[ny][nx] = True
                            stack.append((nx, ny))
            blobs.append(blob)
    return blobs


def drop_loose_bits(im, big=120, near=8):
    """Keep blobs of at least `big` pixels and the smaller ones within `near` pixels of them; drop the rest
    (numbers, title letters, a neighbour's stray sword tip)."""
    w, h = im.size
    px = im.load()
    blobs = blobs_of(im)
    grid = [[False] * w for _ in range(h)]
    for blob in blobs:
        if len(blob) >= big:
            for x, y in blob:
                grid[y][x] = True
    for blob in blobs:
        if len(blob) >= big:
            continue
        close = any(grid[ny][nx] for x, y in blob
                    for ny in range(max(y - near, 0), min(y + near + 1, h))
                    for nx in range(max(x - near, 0), min(x + near + 1, w)))
        if not close:
            for x, y in blob:
                px[x, y] = (0, 0, 0, 0)
    return im


def rear_heel(im, feet, lo, hi, rows=5):
    """The leftmost body pixel in the last `rows` rows above the feet line, between columns lo and hi."""
    px = im.load()
    xs = [x for y in range(max(feet - rows, 0), feet + 1) for x in range(max(lo, 0), min(hi, im.width))
          if is_body(px[x, y])]
    return min(xs) if xs else None


def sheet_frames(clip, cache):
    """
    A clip converted from a frame sheet: image_to_pixelart jobs, each holding `per_pair` sheet windows side by side
    (window i centred on `cells[i]` in sheet pixels, `window` wide). The windows are stitched back into the sheet's
    row, the sheet's ruled lines cleared, and the figures found where they really are: a generated sheet doesn't put
    every figure over its number, and two numbers can share one figure. The dark figures and the light slashes and
    steel are split apart, and every piece goes to the figure in whose half its centre lies (a piece reaching across
    a neighbour's centre is cut at the halfway line). Loose bits (numbers, titles) are dropped, figures listed in
    `skip` (indices, for frames the conversion ruined) are left out, and each frame is placed so the figure's rear
    heel stays at one spot (the swing roots her) and the feet are on the canvas's bottom row. The canvas grows if a
    slash reaches past it.
    """
    row = stitch_row(clip, cache)
    w, h = row.size
    px = row.load()
    # The baseline: the lowest row at least 30% as full as the fullest (numbers under it are sparse).
    counts = [sum(1 for x in range(w) if px[x, y][3]) for y in range(h)]
    feet = max(y for y in range(h) if counts[y] >= 0.3 * max(counts))
    row = clear_ruled_lines(row, feet)
    figures = find_figures(row, feet, clip.get("min_figure_gap", 100))
    if "count" in clip:
        figures = figures[:clip["count"]]
    halves = [0] + [round((a + b) / 2) for a, b in zip(figures, figures[1:])] + [w]

    def half_of(x):
        return next(i for i in range(len(figures)) if x < halves[i + 1] or i == len(figures) - 1)

    def by_position(blob):
        xs = [x for x, _ in blob]
        home = half_of(sum(xs) / len(xs))
        if not any(min(xs) <= f <= max(xs) for i, f in enumerate(figures) if i != home):
            owned[home].extend(blob)
        else:
            for x, y in blob:
                owned[half_of(x)].append((x, y))

    # The figures' dark pieces go by position. Everything else (slashes and their smears, steel, skin, the scarf)
    # goes to the figure whose dark pixels it touches most, so a slash stays whole with the figure swinging it; a
    # small piece touching no figure is a loose end of some slash and is dropped, a big one goes by position.
    owned = [[] for _ in figures]
    for blob in blobs_of(row, is_figure):
        by_position(blob)
    owner = {}
    for i, pixels in enumerate(owned):
        for p in pixels:
            owner[p] = i
    for blob in blobs_of(row, lambda c: c[3] > 0 and not is_figure(c)):
        touches = Counter(owner[(x + dx, y + dy)] for x, y in blob for dx in (-1, 0, 1) for dy in (-1, 0, 1)
                          if (x + dx, y + dy) in owner)
        if touches:
            owned[touches.most_common(1)[0][0]].extend(blob)
        elif len(blob) >= clip.get("loose_effect_pixels", 300):
            by_position(blob)
    raw = []
    for i, pixels in enumerate(owned):
        frame = Image.new("RGBA", (w, h), (0, 0, 0, 0))
        fp = frame.load()
        for x, y in pixels:
            fp[x, y] = px[x, y]
        frame = clean(drop_loose_bits(frame))
        heel = rear_heel(frame, feet, halves[i], halves[i + 1])
        raw.append((frame, heel if heel is not None else figures[i] - 30, frame.getchannel("A").getbbox()))
    skip = set(clip.get("skip", []))
    raw = [r for i, r in enumerate(raw) if r[2] and i not in skip]
    # The ground: the median lowest row with a few body pixels (soles may sit a row or two below the ruled line).
    soles = []
    for f, _, _ in raw:
        fp = f.load()
        rows = [y for y in range(h) if sum(is_body(fp[x, y]) for x in range(w)) >= 3]
        if rows:
            soles.append(max(rows))
    feet = sorted(soles)[len(soles) // 2]
    # The first frame's stance is centred; every frame keeps its rear heel where the first one's is.
    first, first_heel, first_box = raw[0]
    width, height = clip["canvas"]
    spot = width // 2 - (first_box[2] - first_heel) // 2
    reach_left = max(heel - box[0] for _, heel, box in raw)
    reach_right = max(box[2] - heel for _, heel, box in raw)
    spot = max(spot, reach_left)
    width = max(width, spot + reach_right)
    width += width % 2
    height = max(height, feet + 1 - min(box[1] for _, _, box in raw))
    out = []
    for f, heel, _ in raw:
        canvas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
        canvas.paste(f, (spot - heel, (height - 1) - feet), f)
        out.append(canvas)
    # Hand fixes: "erase" lists [frame, x0, y0, x1, y1] boxes (output pixels, end exclusive) to clear, for a
    # neighbour's slash end that touches the figure and so can't be told apart automatically.
    for index, x0, y0, x1, y1 in clip.get("erase", []):
        out[index].paste((0, 0, 0, 0), (x0, y0, x1, y1))
    return out


def matte_dark_background(win, cfg):
    """
    Cut a figure out of a near-black sheet background (a generated hand-drawn sheet). The figure's darkest cloth is
    only a little brighter than the background, so plain keying eats holes into it. Instead:
      - the background floods in from the window's edge through dark pixels (max channel <= "background"), but only
        where a (2*"open"+1)-pixel square of dark fits, then grows back "open" px: the flood can't seep into the thin
        dark gaps between cloak and legs;
      - big enclosed patches darker still ("pocket", at least "pocket_min" px) are background too;
      - the figure is the biggest blob plus loose bits of 40 px or more (ribbon ends) that don't touch the window's
        sides (those are the neighbouring frames);
      - its outline gets a soft edge: alpha ramps with brightness over "edge" [low, high], and the edge colours are
        un-darkened (the background is black, so colour / alpha).
    Returns the window as RGBA, same size: no resampling.
    """
    t_bg, t_pocket = cfg.get("background", 22), cfg.get("pocket", 14)
    pocket_min, r = cfg.get("pocket_min", 150), cfg.get("open", 3)
    edge_lo, edge_hi = cfg.get("edge", [8, 40])
    w, h = win.size
    px = win.load()
    m = [[max(px[x, y]) for x in range(w)] for y in range(h)]
    dark = [[m[y][x] <= t_bg for x in range(w)] for y in range(h)]
    across = [[all(0 <= x + d < w and dark[y][x + d] for d in range(-r, r + 1)) for x in range(w)] for y in range(h)]
    wide = [[all(0 <= y + d < h and across[y + d][x] for d in range(-r, r + 1)) for x in range(w)] for y in range(h)]
    bg = [[False] * w for _ in range(h)]
    queue = deque((x, y) for x in range(w) for y in (r, h - 1 - r))
    queue.extend((x, y) for y in range(h) for x in (r, w - 1 - r))
    while queue:
        x, y = queue.popleft()
        if bg[y][x] or not wide[y][x]:
            continue
        bg[y][x] = True
        for nx, ny in ((x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)):
            if 0 <= nx < w and 0 <= ny < h and not bg[ny][nx]:
                queue.append((nx, ny))
    for _ in range(r + 1):
        grow = [(x, y) for y in range(h) for x in range(w)
                if not bg[y][x] and dark[y][x] and any(0 <= x + dx < w and 0 <= y + dy < h and bg[y + dy][x + dx]
                                                       for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1)))]
        for x, y in grow:
            bg[y][x] = True
    seen = [[False] * w for _ in range(h)]
    for y in range(h):
        for x in range(w):
            if bg[y][x] or seen[y][x] or m[y][x] > t_pocket:
                continue
            patch, queue = [], deque([(x, y)])
            seen[y][x] = True
            while queue:
                cx, cy = queue.popleft()
                patch.append((cx, cy))
                for nx, ny in ((cx + 1, cy), (cx - 1, cy), (cx, cy + 1), (cx, cy - 1)):
                    if 0 <= nx < w and 0 <= ny < h and not seen[ny][nx] and not bg[ny][nx] and m[ny][nx] <= t_pocket:
                        seen[ny][nx] = True
                        queue.append((nx, ny))
            if len(patch) >= pocket_min:
                for cx, cy in patch:
                    bg[cy][cx] = True

    mask = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    mp = mask.load()
    for y in range(h):
        for x in range(w):
            if not bg[y][x]:
                mp[x, y] = (255, 255, 255, 255)
    blobs = blobs_of(mask)
    main = max(blobs, key=len)
    keep = set(main)
    for blob in blobs:
        if blob is not main and len(blob) >= 40 and not any(x in (0, w - 1) for x, _ in blob):
            keep.update(blob)

    out = Image.new("RGBA", (w, h), (0, 0, 0, 0))
    op = out.load()
    for x, y in keep:
        alpha = 1.0
        if any(0 <= x + dx < w and 0 <= y + dy < h and (x + dx, y + dy) not in keep
               for dx, dy in ((1, 0), (-1, 0), (0, 1), (0, -1))):
            alpha = min(1.0, max(0.0, (m[y][x] - edge_lo) / (edge_hi - edge_lo)))
        if alpha <= 0.05:
            continue
        cr, cg, cb = px[x, y][:3]
        op[x, y] = tuple(min(255, round(v / alpha)) for v in (cr, cg, cb)) + (round(alpha * 255),)
    return out


def strip_frames(clip):
    """
    A clip drawn as a row of equal cells on a near-black sheet ("strip", "cells", "cell_width"), e.g. a hand-drawn
    sheet from ChatGPT. Each cell is cut with a window reaching "pad" [left, right] px past it (cloak tips cross the
    cell line) and matted (matte_dark_background). All frames get one shift, so the sheet's own alignment is kept:
    the feet (the median bottom row and middle of the boots) go to the bottom centre of the canvas. Nothing is
    resampled. Prints how far each frame's feet sit from the shared spot, the jitter check.
    """
    sheet = Image.open(clip["strip"]).convert("RGB")
    count, cell = clip["cells"], clip["cell_width"]
    pad_left, pad_right = clip.get("pad", [60, 20])
    raw = []
    for i in range(count):
        # crop past the sheet's edge pads with black, which is background
        win = sheet.crop((i * cell - pad_left, 0, (i + 1) * cell + pad_right, sheet.height))
        raw.append(matte_dark_background(win, clip.get("matte", {})))
    feet = []
    for f in raw:
        fp = f.load()
        w, h = f.size
        rows = [y for y in range(h) if sum(1 for x in range(w) if fp[x, y][3] > 128) >= 3]
        bottom = max(rows)
        xs = [x for y in range(bottom - 12, bottom + 1) for x in range(w) if fp[x, y][3] > 128]
        feet.append((bottom, (min(xs) + max(xs)) / 2))
    feet_row = sorted(b for b, _ in feet)[len(feet) // 2]
    feet_x = round(sorted(c for _, c in feet)[len(feet) // 2])
    for i, (b, c) in enumerate(feet):
        if abs(b - feet_row) > 1 or abs(c - feet_x) > 2:
            print(f"  {clip['name']} frame {i}: feet {c - feet_x:+.0f} px across, {b - feet_row:+d} px down from the rest")
    boxes = [f.getchannel("A").getbbox() for f in raw]
    reach = max(max(feet_x - b[0], b[2] - feet_x) for b in boxes)
    width = 2 * reach
    height = feet_row + 1 - min(b[1] for b in boxes)
    out = []
    for f in raw:
        canvas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
        canvas.paste(f, (width // 2 - feet_x, (height - 1) - feet_row), f)
        out.append(canvas)
    return out


def drop_effects(im, ground_row, keep_big=300, near_ground=14, spark_band=60, dust_band=24):
    """
    Remove what the animator draws despite "no effects" in the prompt:
      - sparks: bright, saturated warm pixels (yellow, orange) in the `spark_band` rows above the ground, where only
        her boots are (their browns are much darker);
      - dust: light pixels in the `dust_band` rows above the ground, where only her dark boots are (a puff kicked up
        at her feet, or the bottom of a slash that reaches the ground);
      - dust puffs and specks: blobs not joined to her that are small, or that reach the ground;
    Big blobs off the ground stay: a slash smear can come apart from the blade.
    """
    w, h = im.size
    px = im.load()
    for y in range(max(ground_row - spark_band, 0), h):
        for x in range(w):
            r, g, b, a = px[x, y]
            if a and max(r, g, b) >= 190 and min(r, g, b) <= 120 and r >= g >= b and r - b >= 110:
                px[x, y] = (0, 0, 0, 0)
            elif a and y >= ground_row - dust_band and min(r, g, b) >= 140:
                px[x, y] = (0, 0, 0, 0)
    blobs = blobs_of(im)
    if len(blobs) < 2:
        return im
    main = max(blobs, key=len)
    for blob in blobs:
        if blob is main:
            continue
        lowest = max(y for _, y in blob)
        if len(blob) < keep_big or lowest >= ground_row - near_ground:
            for x, y in blob:
                px[x, y] = (0, 0, 0, 0)
    return im


def plant_foot(im, cfg, ground_row):
    """
    Puts a foot that floats a little above the ground back on it (a three-quarter view draws the far foot higher).
    cfg: {"x": [x0, x1], "from_y": y, "max": n}. In columns x0..x1, everything from row `from_y` down moves down so its
    lowest pixel sits on `ground_row`, and the gap it leaves is filled by stretching row `from_y` (the shin), so the
    leg stays joined. Frames where the foot is more than `max` px up are left alone: that's a step, not a float.
    """
    x0, x1 = cfg["x"]
    top = cfg["from_y"]
    px = im.load()
    lows = [y for x in range(x0, x1 + 1) for y in range(top, im.height) if px[x, y][3] > 128]
    if not lows:
        return im
    gap = ground_row - max(lows)
    if gap <= 0 or gap > cfg.get("max", 4):
        return im
    for x in range(x0, x1 + 1):
        column = [px[x, y] for y in range(top, im.height)]
        for y in range(top, im.height):
            src = y - gap
            px[x, y] = column[src - top] if src >= top else column[0]
    return im


def erase_thin_columns(im, columns):
    """
    Erases a 1-pixel vertical line the animator drew (a wall it was told not to draw): in columns [x0, x1], pixels
    with clear space on both sides, and dark pixels (the line's colour) with clear space on one side, where the line
    runs along a ribbon's edge. Where it crosses her body it's hidden in her art, and stays.
    """
    px = im.load()
    x0, x1 = columns
    for _ in range(3):  # repeated: each pass exposes the line's next pixels
        clear = [(x, y) for x in range(max(x0, 1), min(x1, im.width - 2) + 1) for y in range(im.height)
                 if px[x, y][3] and (px[x - 1, y][3] == 0 and px[x + 1, y][3] == 0
                                     or (max(px[x, y][:3]) < 70 and (px[x - 1, y][3] == 0 or px[x + 1, y][3] == 0)))]
        for x, y in clear:
            px[x, y] = (0, 0, 0, 0)
    return im


def drop_sparks_anywhere(im):
    """
    Removes a spark drawn anywhere on her (not only near the ground): bright yellow-orange pixels (red at least 90
    above blue, green at least 120, brightest channel at least 190; her skin is redder and darker) and the near-white
    core next to them. Her ribbons are darker reds and stay.
    """
    px = im.load()
    w, h = im.size
    gone = set()
    for y in range(h):
        for x in range(w):
            r, g, b, a = px[x, y]
            # yellow-orange, or a pale yellow core (254, 251, 170): green well above blue; smears are peach (green near blue)
            if a and (max(r, g, b) >= 190 and g >= 120 and r - b >= 90 or r >= 200 and g >= 170 and g - b >= 40 and r - b >= 60):
                px[x, y] = (0, 0, 0, 0)
                gone.add((x, y))
    for _ in range(4):  # the pale core, from the edge of what was removed inwards
        core = [(x, y) for y in range(h) for x in range(w)
                if px[x, y][3] and min(px[x, y][:3]) >= 200
                and any((x + dx, y + dy) in gone for dx in (-1, 0, 1) for dy in (-1, 0, 1))]
        for x, y in core:
            px[x, y] = (0, 0, 0, 0)
            gone.add((x, y))
    return keep_main_body(im, margin=2, small=40)


def erase_near_black(im, cfg):
    """
    Erases near-black pixels (brightest channel at most cfg["max"]) in columns cfg["x"] = [x0, x1]: a line the
    animator drew for a wall it was told not to draw (the wall slide). Her darkest outlines are warmer and lighter,
    so they stay. Runs after mirroring, so the columns are in the frame as the game shows it.
    """
    px = im.load()
    x0, x1 = cfg["x"]
    limit = cfg.get("max", 24)
    for y in range(im.height):
        for x in range(max(x0, 0), min(x1, im.width - 1) + 1):
            if px[x, y][3] and max(px[x, y][:3]) <= limit:
                px[x, y] = (0, 0, 0, 0)
    return im


def drop_blood(im):
    """Removes a pure, saturated red the animator paints on the ground (the death clip's pool): red at least 100 with
    green and blue under 30. Her ribbons and cloak reds are muted (green 40 and up), so they stay."""
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and r >= 100 and g < 30 and b < 30:
                px[x, y] = (0, 0, 0, 0)
    return im


SMEAR_PEACH = [(200, 152, 135), (220, 173, 154), (234, 186, 166), (244, 218, 206)]  # the combo's other smears


def warm_smear(im):
    """
    Recolours an orange slash smear (and the sparks the animator draws with it) in the peach of the combo's other
    smears, shade by lightness (green), so the hits match. The spark filter would hole such a smear instead. Her skin
    and ribbons are darker or less saturated, so they stay.
    """
    px = im.load()
    for y in range(im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and r >= 190 and g >= 90 and r - b >= 90:
                px[x, y] = SMEAR_PEACH[0 if g < 130 else 1 if g < 150 else 2 if g < 180 else 3] + (a,)
    return im


def clear_warm_dust(im, ground_row, rows=30):
    """After warm_smear: dust puffs at her feet are peach now too. Clears light, warm pixels in the bottom `rows` rows
    above the ground (her boots are darker), then specks left loose."""
    px = im.load()
    for y in range(max(ground_row - rows, 0), im.height):
        for x in range(im.width):
            r, g, b, a = px[x, y]
            if a and min(r, g, b) >= 120 and r - b >= 40:
                px[x, y] = (0, 0, 0, 0)
    return keep_main_body(im, margin=2, small=60)


def clear_floor_dust(im, ground_row, rows=26, max_px=600):
    """
    Erases the dust the animator kicks up at her feet (pale peach curls and puffs, white specks; the user, 2026-11-30:
    no sparks or dust at her feet): clumps of dust-coloured pixels (warm and light, or near-white) that lie entirely
    within `rows` rows of the ground and are smaller than `max_px`. The blade and slash smears reach higher, and her
    cloak's greys aren't warm, so they stay.
    """
    def dusty(c):  # warm and light (her boot highlights reach about (156, 112, 99)), or near-white
        r, g, b, a = c
        return a > 0 and ((r >= 165 and g >= 100 and r - b >= 40) or min(r, g, b) >= 200)
    px = im.load()
    w, h = im.size
    removed = set()
    for blob in blobs_of(im, part=dusty):
        xs, ys = [x for x, _ in blob], [y for _, y in blob]
        long_side, short_side = sorted((max(xs) - min(xs) + 1, max(ys) - min(ys) + 1), reverse=True)
        if long_side > 30 and long_side > 5 * short_side:
            continue  # long and thin: the blade lying low, not dust
        if min(ys) >= ground_row - rows and len(blob) <= max_px:
            removed.update(blob)
    for x, y in removed:
        px[x, y] = (0, 0, 0, 0)
    # the puffs' thin dark outlines: near what was removed, drop pixels a 3x3 opening wouldn't keep (boots are solid)
    near = {(x + dx, y + dy) for x, y in removed for dx in range(-3, 4) for dy in range(-3, 4)
            if 0 <= x + dx < w and 0 <= y + dy < h}
    opaque = lambda x, y: 0 <= x < w and 0 <= y < h and px[x, y][3] > 0
    core = {(x, y) for x, y in near if opaque(x, y)
            and all(opaque(x + dx, y + dy) for dx in (-1, 0, 1) for dy in (-1, 0, 1))}
    kept = {(x + dx, y + dy) for x, y in core for dx in (-1, 0, 1) for dy in (-1, 0, 1)}
    for x, y in near:
        if opaque(x, y) and (x, y) not in kept:
            px[x, y] = (0, 0, 0, 0)
    return keep_main_body(im, margin=2, small=40)


def fill_smear_holes(im, reach=10, sides=5):
    """
    Fills holes, pockets and bites in a slash smear (the user, 2026-11-30: black artifacts): a transparent or
    near-black pixel that meets smear within `reach` pixels in at least `sides` of the 8 directions takes the average
    colour of what it meets. Just outside a smear's edge, straight or along the inside of a crescent, only about 3
    directions meet it, so the outline isn't fattened.
    """
    from PIL import ImageFilter
    px = im.load()
    w, h = im.size
    light = lambda c: c[3] > 0 and min(c[:3]) >= 160
    gap = lambda c: c[3] == 0 or max(c[:3]) <= 60
    mask = Image.new("L", im.size, 0)
    mp = mask.load()
    for y in range(h):
        for x in range(w):
            if light(px[x, y]):
                mp[x, y] = 255
    near = mask.filter(ImageFilter.MaxFilter(2 * 3 + 1)).load()  # within 3 px of smear: the only places to look
    dirs = [(1, 0), (-1, 0), (0, 1), (0, -1), (1, 1), (1, -1), (-1, 1), (-1, -1)]
    fills = []
    for y in range(h):
        for x in range(w):
            if not near[x, y] or not gap(px[x, y]):
                continue
            met = []
            for dx, dy in dirs:
                for k in range(1, reach + 1):
                    nx, ny = x + dx * k, y + dy * k
                    if not (0 <= nx < w and 0 <= ny < h):
                        break
                    c = px[nx, ny]
                    if gap(c):
                        continue
                    if light(c):
                        met.append(c)
                    break
            if len(met) >= sides:
                fills.append((x, y, tuple(sum(c[i] for c in met) // len(met) for i in range(3)) + (255,)))
    for x, y, c in fills:
        px[x, y] = c
    return im


def drop_flat_dust(im, cfg, ground_row):
    """
    Removes a dust puff drawn in flat colours that touch her boots (so the loose-bits filter can't separate it):
    the exact colours in cfg["colors"], only in the cfg["rows"] rows above the ground, where nothing else of hers is.
    Her cloak uses the same greys higher up, so they stay.
    """
    colors = {tuple(c) for c in cfg["colors"]}
    px = im.load()
    for y in range(max(ground_row - cfg.get("rows", 16), 0), im.height):
        for x in range(min(cfg.get("x_max", im.width), im.width)):  # "x_max": only behind her (source columns)
            if px[x, y][3] and px[x, y][:3] in colors:
                px[x, y] = (0, 0, 0, 0)
    return keep_main_body(im, margin=2, small=40)


def warm_cream(c, light_hue=36, light_sat=0.24, lift=0.04, rag_hue=24, rag_sat=0.30, dark_hue=18, dark_sat=0.36,
               keep_red_hue=9, keep_red_sat=0.5):
    """
    One colour of the Burnished Husk, recoloured (the user, 2026-12-02: warm cream porcelain, not white and without
    the red tint PixelLab's frames came out with). Its brightness stays; its hue and saturation go by brightness: the
    light tones (the porcelain) to a cream hue and lifted a little, the mid tones (the rags) to a brown, the darks to a
    deeper brown, blended between light and rag. The dark red sash (red and saturated) is kept as drawn.
    """
    import colorsys
    h, s, v = colorsys.rgb_to_hsv(*(x / 255 for x in c))
    if h * 360 <= keep_red_hue and s >= keep_red_sat:
        return c
    if v >= 0.6:
        hh, ss = light_hue, light_sat
    elif v >= 0.42:
        t = (0.6 - v) / 0.18
        hh, ss = light_hue + (rag_hue - light_hue) * t, light_sat + (rag_sat - light_sat) * t
    elif v >= 0.3:
        hh, ss = rag_hue, rag_sat
    else:
        hh, ss = dark_hue, dark_sat
    v2 = v + (1 - v) * lift if v >= 0.55 else v
    r, g, b = colorsys.hsv_to_rgb(hh / 360, ss, v2)
    return round(r * 255), round(g * 255), round(b * 255)


def recolour(im, options):
    """"recolour": {"palette": "warm_cream", ...its numbers}: every opaque pixel through that palette (see warm_cream)."""
    palettes = {"warm_cream": warm_cream}
    options = dict(options)
    fn = palettes[options.pop("palette")]
    px, cache = im.load(), {}
    for y in range(im.height):
        for x in range(im.width):
            p = px[x, y]
            if p[3]:
                if p[:3] not in cache:
                    cache[p[:3]] = fn(p[:3], **options)
                px[x, y] = cache[p[:3]] + (p[3],)
    return im


def soften(im, share):
    """
    "soften": share (on the clip or the whole manifest): the placed frame redrawn at that share of its detail, then
    scaled back up smoothly, so fine lines blur a little and the outline gets a soft edge (the Husk at 0.92; the user,
    2026-12-02: he looked "too crispy and sharp"; 0.6 in a mock-up was "overkilling it", 0.85 a little too much). Edge colours are spread
    into the empty pixels around the figure first, so the soft edge doesn't pick up black.
    """
    from PIL import ImageFilter
    alpha = im.getchannel("A")
    rgb, grown_alpha = im.convert("RGB"), alpha
    for _ in range(3):
        rgb = Image.composite(rgb, rgb.filter(ImageFilter.MaxFilter(3)), grown_alpha)
        grown_alpha = grown_alpha.filter(ImageFilter.MaxFilter(3))
    bled = rgb.convert("RGBA")
    bled.putalpha(alpha)
    small = bled.resize((round(im.width * share), round(im.height * share)), Image.LANCZOS)
    return small.resize(im.size, Image.BILINEAR)


def prepare_job_frame(im, clip, cfg, ccfg, key=None):
    """
    A job frame's cleanup, before it's placed: stray pixels, loose bits, effects, drawn lines, floating feet.
    "mirror": true flips it first, for a pose drawn facing the other way from how the game faces her (the wall
    slide: she's drawn facing the wall, but on a wall the game faces her away from it, ready to kick off).
    "recolour" (on the clip or the whole manifest) recolours it last (see recolour).
    """
    im = prepare_job_frame_shape(im, clip, cfg, ccfg, key)
    palette = clip.get("recolour", cfg.get("recolour"))
    return recolour(im, palette) if palette else im


def prepare_job_frame_shape(im, clip, cfg, ccfg, key=None):
    if clip.get("mirror"):
        im = im.transpose(Image.FLIP_LEFT_RIGHT)
    im = clean(im)
    # "erase_boxes": {"<index>" (a frame of the clip's job) or "<job>:<index>" (a borrowed frame): [[x0, y0, x1, y1],
    # ...]}: hand-placed boxes (source pixels, end exclusive) erased on that frame, for what no filter can tell from
    # her (dust the colour of her boots)
    for box in clip.get("erase_boxes", {}).get(key, []) if key is not None else []:
        im.paste((0, 0, 0, 0), tuple(box))
    # "warm_smear": true, or a list of the job's frame indices it applies to (when the same cleanup would wipe a thin
    # smear on the clip's other frames)
    warm = clip.get("warm_smear")
    warm = warm is True or (isinstance(warm, list) and key is not None and key in [str(i) for i in warm])
    if warm:  # an orange smear, recoloured like the other hits' (before the spark filters see it)
        im = warm_smear(im)
    if "erase_columns" in clip:  # a solid wall the animator drew: trim it, and set the wall line at the new edge
        x0, x1 = clip["erase_columns"]
        im.paste((0, 0, 0, 0), (x0, 0, x1 + 1, im.height))
    if "erase_near_black" in clip:
        im = erase_near_black(im, clip["erase_near_black"])
    if clip.get("keep_main_body"):
        im = keep_main_body(im)
    if "loose_bits" in clip:  # {"big": n, "near": n}: specks away from her and her smears (see drop_loose_bits)
        im = drop_loose_bits(im, **clip["loose_bits"])
    if "erase_thin_columns" in clip:
        im = erase_thin_columns(im, clip["erase_thin_columns"])  # before the effects pass, so loose bits come apart
    if clip.get("drop_effects", cfg.get("drop_effects", False)):
        im = drop_effects(im, ccfg["source_ground_row"], dust_band=clip.get("dust_band", 24))
    if warm:
        im = clear_warm_dust(im, ccfg["source_ground_row"], clip.get("warm_dust_rows", 30))
    if "floor_dust" in clip:  # {"rows": n, "max_px": n}: dust and specks at her feet (see clear_floor_dust)
        im = clear_floor_dust(im, ccfg["source_ground_row"], **clip["floor_dust"])
    if clip.get("sparks_anywhere"):
        im = drop_sparks_anywhere(im)
    if clip.get("drop_blood"):
        im = drop_blood(im)
    if "flat_dust" in clip:
        im = drop_flat_dust(im, clip["flat_dust"], ccfg["source_ground_row"])
    if "plant" in clip:
        im = plant_foot(im, clip["plant"], ccfg["source_ground_row"])
    # "feet_from": {"index": n, "rows": n, "frames": [...]}: on those frames of the clip's job, the bottom rows (her
    # feet) come from frame n, cleaned the same way; for dust the colour of her boots, piled round her feet where no
    # box can reach it. Smear pixels (light) stay. Only for frames where her feet are where they are in frame n.
    feet = clip.get("feet_from")
    if feet and key in [str(i) for i in feet["frames"]]:
        source = {k: v for k, v in clip.items() if k != "feet_from"}
        ref = prepare_job_frame_shape(download(clip["job"], feet["index"], os.path.join("Logs", "art-cache")), source,
                                      cfg, ccfg, str(feet["index"]))
        px, rp = im.load(), ref.load()
        for y in range(max(ccfg["source_ground_row"] - feet["rows"], 0), im.height):
            for x in range(im.width):
                c = px[x, y]
                if not (c[3] > 0 and min(c[:3]) >= 150):
                    px[x, y] = rp[x, y]
    if clip.get("fill_smear_holes"):  # last, so it also closes what the spark filters cut out of a smear
        im = fill_smear_holes(im)
    return im


def clear_dust_behind(im, cfg):
    """
    Clears a dust puff the animator drew behind her (a dash's kicked-up curl): warm, light pixels (darkest channel
    at least 125, red at least 40 above blue) left of column cfg["x_max"] in the bottom cfg["rows"] rows of the placed
    frame. Her boots' highlights are darker, so they stay. Leftover specks come off with keep_main_body.
    """
    px = im.load()
    w, h = im.size
    for y in range(max(h - cfg.get("rows", 70), 0), h):
        for x in range(min(cfg["x_max"], w)):
            r, g, b, a = px[x, y]
            if a and min(r, g, b) >= 125 and r - b >= 40:
                px[x, y] = (0, 0, 0, 0)
    return keep_main_body(im, margin=2, small=60)


def defringe(im, reach=3):
    """
    Soft edge pixels take the colour of the nearest solid pixel (within `reach`), keeping their alpha: a figure cut
    from a white sheet otherwise keeps a light halo. See-through pixels with no solid art that close are dropped
    (haze left by the background).
    """
    w, h = im.size
    px = im.load()
    solid = lambda x, y: 0 <= x < w and 0 <= y < h and px[x, y][3] >= 250
    fixes = []
    for y in range(h):
        for x in range(w):
            a = px[x, y][3]
            if a == 0 or a >= 250:
                continue
            found = None
            for r in range(1, reach + 1):
                ring = [(x + dx, y + dy) for dx in range(-r, r + 1) for dy in range(-r, r + 1)
                        if max(abs(dx), abs(dy)) == r and solid(x + dx, y + dy)]
                if ring:
                    found = tuple(round(sum(px[q][c] for q in ring) / len(ring)) for c in range(3))
                    break
            fixes.append((x, y, found + (a,) if found else (0, 0, 0, 0)))
    for x, y, c in fixes:
        px[x, y] = c
    return im


def torso_x(im):
    """The middle of her torso: the mean x of solid pixels between 30% and 60% down her bounding box."""
    box = im.getchannel("A").getbbox()
    px = im.load()
    top, bottom = box[1] + (box[3] - box[1]) * 0.3, box[1] + (box[3] - box[1]) * 0.6
    xs = [x for y in range(int(top), int(bottom)) for x in range(box[0], box[2]) if px[x, y][3] > 200]
    return sum(xs) / len(xs)


def file_frames(clip):
    """
    A clip given as separate PNG frames ("files": a folder, frames in name order), such as ChatGPT's exported frames.
    "defringe": true cleans edges cut from a light sheet (see defringe). "align": "torso" lines every frame up on the
    middle of her torso, because generated frames drift inside their cells; the drawn bob up and down stays. The
    ground (the lowest foot of the clip) goes to the canvas's bottom row and the torso to its centre, so the pivot is
    under her body on the ground. Whole-pixel moves only: nothing is resampled.
    """
    folder = clip["files"]
    raw = [Image.open(os.path.join(folder, f)).convert("RGBA") for f in sorted(os.listdir(folder)) if f.endswith(".png")]
    if clip.get("defringe"):
        raw = [defringe(f) for f in raw]
    centres = [torso_x(f) for f in raw]
    target = sorted(centres)[len(centres) // 2]
    shifts = [round(target - c) if clip.get("align") == "torso" else 0 for c in centres]
    drift = max(abs(s) for s in shifts)
    if drift:
        print(f"  {clip['name']}: lined up on the torso, frames moved up to {drift} px sideways")
    grounds = []
    for f in raw:
        px = f.load()
        w, h = f.size
        rows = [y for y in range(h) if sum(1 for x in range(w) if px[x, y][3] > 128) >= 3]
        grounds.append(max(rows))
    ground = max(grounds)
    boxes = [f.getchannel("A").getbbox() for f in raw]
    pivot = round(target)
    reach = max(max(pivot - (b[0] + s), (b[2] + s) - pivot) for b, s in zip(boxes, shifts))
    width = 2 * reach
    height = ground + 1 - min(b[1] for b in boxes)
    out = []
    for f, s in zip(raw, shifts):
        canvas = Image.new("RGBA", (width, height), (0, 0, 0, 0))
        canvas.paste(f, (width // 2 - pivot + s, (height - 1) - ground), f)
        out.append(canvas)
    return out


def preview(frames, path, fps, scale=3):
    imgs = []
    for f in frames:
        c = Image.new("RGBA", f.size, PREVIEW_BG)
        c.alpha_composite(f)
        imgs.append(c.resize((f.width * scale, f.height * scale), Image.NEAREST)
                    .convert("P", palette=Image.ADAPTIVE, colors=255))
    imgs[0].save(path, save_all=True, append_images=imgs[1:], duration=round(1000 / fps), loop=0, disposal=2)


def main():
    manifest_path = sys.argv[1]
    with open(manifest_path, encoding="utf-8") as f:
        cfg = json.load(f)
    out_dir = cfg["out_dir"]
    cache = os.path.join("Logs", "art-cache")
    preview_dir = os.path.join("Logs", "art-preview", cfg["name"])
    os.makedirs(preview_dir, exist_ok=True)

    unity_clips = []
    for clip in cfg["clips"]:
        name = clip["name"]
        clip_dir = os.path.join(out_dir, clip.get("folder", "Frames"), name)  # "folder": e.g. HandDrawn/Human
        os.makedirs(clip_dir, exist_ok=True)
        for old in os.listdir(clip_dir):
            if old.endswith(".png"):
                os.remove(os.path.join(clip_dir, old))
        frames, paths = [], []
        # "pixels_per_unit": the clip's own scale, for art drawn at a different size from the rest of the character;
        # the importer reads it from import.json next to the frames (HandDrawnArtImporter), so nothing is resampled.
        sidecar = os.path.join(clip_dir, "import.json")
        if "pixels_per_unit" in clip or "pivot_below" in clip:
            options = {"pixelsPerUnit": clip.get("pixels_per_unit", 0)}
            if "pivot_below" in clip:
                options["pivotY"] = round(clip["pivot_below"] / canvas_size(ccfg)[1], 4)
            with open(sidecar, "w", encoding="utf-8") as f:
                json.dump(options, f)
        elif os.path.exists(sidecar):
            os.remove(sidecar)
        if "files" in clip:  # separate PNG frames (see file_frames)
            for n, im in enumerate(file_frames(clip)):
                path = os.path.join(clip_dir, f"{name}_{n:02d}.png")
                im.save(path)
                frames.append(im)
                paths.append(path.replace("\\", "/"))
            preview(frames, os.path.join(preview_dir, f"{name}.gif"), clip["fps"], scale=1)
            unity_clips.append({"name": name, "fps": clip["fps"], "loop": clip["loop"], "frames": paths})
            print(f"{name}: {len(frames)} frames from files, {frames[0].width}x{frames[0].height}")
            continue
        if "strip" in clip:  # a hand-drawn strip (see strip_frames)
            for n, im in enumerate(strip_frames(clip)):
                path = os.path.join(clip_dir, f"{name}_{n:02d}.png")
                im.save(path)
                frames.append(im)
                paths.append(path.replace("\\", "/"))
            preview(frames, os.path.join(preview_dir, f"{name}.gif"), clip["fps"], scale=1)
            unity_clips.append({"name": name, "fps": clip["fps"], "loop": clip["loop"], "frames": paths})
            print(f"{name}: {len(frames)} frames from a strip, {frames[0].width}x{frames[0].height}")
            continue
        if "pairs" in clip:  # converted from a frame sheet (see sheet_frames)
            # "holds": how many 1/fps ticks each frame shows (0 leaves it out), so a clip can match a move's
            # startup, active and recovery times. The Unity manifest lists a frame once per tick.
            made = sheet_frames(clip, cache)
            holds = clip.get("holds", [1] * len(made))
            if len(holds) != len(made):
                sys.exit(f"{name}: {len(holds)} holds for {len(made)} frames")
            for n, (im, hold) in enumerate(zip(made, holds)):
                if hold == 0:
                    continue
                path = os.path.join(clip_dir, f"{name}_{n:02d}.png")
                im.save(path)
                frames.extend([im] * hold)
                paths.extend([path.replace("\\", "/")] * hold)
            preview(frames, os.path.join(preview_dir, f"{name}.gif"), clip["fps"])
            unity_clips.append({"name": name, "fps": clip["fps"], "loop": clip["loop"], "frames": paths})
            print(f"{name}: {sum(1 for h in holds if h)} frames from a sheet, {len(paths)} ticks at {clip['fps']} fps")
            continue
        # A clip from a bigger job canvas (room for a sword) sets its own "canvas", "source_ground_row",
        # "source_feet_x" and "airborne_below_row"; the rest come from the manifest's top level.
        ccfg = dict(cfg)
        for key in ("canvas", "source_ground_row", "source_feet_x", "airborne_below_row", "air_center_above_feet", "pivot_below"):
            if key in clip:
                ccfg[key] = clip[key]
        # "anchor_from": a frame index of the clip's job whose shift every frame uses, for clips where a weapon
        # reaching below the body would fool the per-frame airborne check (a down slash in the air).
        fixed = None
        if "anchor_from" in clip:
            fixed = offset(prepare_job_frame(download(clip["job"], clip["anchor_from"], cache), clip, cfg, ccfg), ccfg)
        holds = clip.get("holds", [1] * len(clip["frames"]))
        if len(holds) != len(clip["frames"]):
            sys.exit(f"{name}: {len(holds)} holds for {len(clip['frames'])} frames")
        for n, (ref, hold) in enumerate(zip(clip["frames"], holds)):
            if hold == 0:
                continue
            # A frame is an index into the clip's job, or {"job": ..., "index": ...} to borrow one from another job;
            # "flip": true mirrors it once placed (her feet stay on the pivot), for a _left variant of a clip drawn facing
            # the camera: the game mirrors her facing left, so a flipped frame shows as drawn, sword in her right hand.
            job, index = (ref.get("job", clip["job"]), ref["index"]) if isinstance(ref, dict) else (clip["job"], ref)
            im = prepare_job_frame(download(job, index, cache), clip, cfg, ccfg,
                                   str(index) if job == clip["job"] else f"{job}:{index}")
            im = place(im, ccfg, fixed) if fixed is not None else anchor(im, ccfg)
            if isinstance(ref, dict) and ref.get("flip"):
                im = im.transpose(Image.FLIP_LEFT_RIGHT)
            if "dust_behind" in clip:
                im = clear_dust_behind(im, clip["dust_behind"])
            if clip.get("soften", cfg.get("soften")):
                im = soften(im, clip.get("soften", cfg.get("soften")))
            path = os.path.join(clip_dir, f"{name}_{n:02d}.png")
            im.save(path)
            frames.extend([im] * hold)
            paths.extend([path.replace("\\", "/")] * hold)
        preview(frames, os.path.join(preview_dir, f"{name}.gif"), clip["fps"])
        unity_clips.append({"name": name, "fps": clip["fps"], "loop": clip["loop"], "frames": paths})
        print(f"{name}: {sum(1 for h in holds if h)} frames" + (f", {len(paths)} ticks" if "holds" in clip else ""))

    # A clip that lost frames leaves .meta files with no image; Unity warns about those, so remove them. Metas of
    # rewritten frames stay, so the frames keep their ids.
    for clip in cfg["clips"]:
        clip_dir = os.path.join(out_dir, clip.get("folder", "Frames"), clip["name"])
        for meta in os.listdir(clip_dir) if os.path.isdir(clip_dir) else []:
            if meta.endswith(".png.meta") and not os.path.exists(os.path.join(clip_dir, meta[:-5])):
                os.remove(os.path.join(clip_dir, meta))

    with open(os.path.join(out_dir, f"{cfg['name']}.clips.json"), "w", encoding="utf-8") as f:
        json.dump({"clips": unity_clips}, f, indent=2)
    print("wrote", os.path.join(out_dir, f"{cfg['name']}.clips.json"))


if __name__ == "__main__":
    main()
