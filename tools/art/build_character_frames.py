"""Turn a character's PixelLab animation jobs into clean, anchored frames for Unity (D16, D17).

Usage (from the repo root):
    python tools/art/build_character_frames.py tools/art/hero.json

For every clip in the manifest it:
  1. downloads the job's frames from PixelLab (no-auth download links), cached in Logs/art-cache/<job>/;
  2. cleans each frame: alpha is made fully on or off, and lone pixels with no opaque neighbour are removed; a clip
     with "keep_main_body": true also loses blobs detached from the figure (sparks the animator drew anyway);
  3. anchors it: the character's feet go to the bottom-centre of the canvas (the sprite pivot). Frames where the
     figure is in the air (bottom above `airborne_below_row`) are centred on the collider instead, because the game
     already moves the body up and down;
  4. writes <out_dir>/Frames/<clip>/<clip>_NN.png, a <Name>.clips.json manifest for the Unity animation builder,
     and a preview GIF per clip in Logs/art-preview/<Name>/.

Needs Pillow (pip install pillow).
"""
import json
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


def anchor(im, cfg):
    """Feet to the bottom-centre; airborne frames centred on the collider instead."""
    size = cfg["canvas"]
    bbox = im.getchannel("A").getbbox()
    if bbox is None:
        return im
    ground = cfg["source_ground_row"]
    dx = size // 2 - cfg["source_feet_x"]
    dy = (size - 1) - ground
    bottom = bbox[3] - 1
    if bottom < cfg["airborne_below_row"]:
        center = (bbox[1] + bottom) / 2
        dy += round((ground - cfg["air_center_above_feet"]) - center)
    out = Image.new("RGBA", (size, size), (0, 0, 0, 0))
    out.paste(im, (dx, dy), im)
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
        clip_dir = os.path.join(out_dir, "Frames", name)
        os.makedirs(clip_dir, exist_ok=True)
        for old in os.listdir(clip_dir):
            if old.endswith(".png"):
                os.remove(os.path.join(clip_dir, old))
        frames, paths = [], []
        for n, index in enumerate(clip["frames"]):
            im = clean(download(clip["job"], index, cache))
            if clip.get("keep_main_body"):
                im = keep_main_body(im)
            im = anchor(im, cfg)
            path = os.path.join(clip_dir, f"{name}_{n:02d}.png")
            im.save(path)
            frames.append(im)
            paths.append(path.replace("\\", "/"))
        preview(frames, os.path.join(preview_dir, f"{name}.gif"), clip["fps"])
        unity_clips.append({"name": name, "fps": clip["fps"], "loop": clip["loop"], "frames": paths})
        print(f"{name}: {len(frames)} frames")

    with open(os.path.join(out_dir, f"{cfg['name']}.clips.json"), "w", encoding="utf-8") as f:
        json.dump({"clips": unity_clips}, f, indent=2)
    print("wrote", os.path.join(out_dir, f"{cfg['name']}.clips.json"))


if __name__ == "__main__":
    main()
