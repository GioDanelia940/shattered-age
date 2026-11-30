"""Poses PixelLab's custom skeleton of Ren from the 3D finisher sketch (spin_sketch.py), for animate_with_skeleton_v3.

Usage (from the repo root):
    python tools/art/spin_skeleton.py <estimate.json> <out.json> [t1 t2 ...]

<estimate.json>: estimate_custom_skeleton's result on the reference frame (hit 2's last frame, the sword raised back
over her shoulder): {"rig": [...], "frames": [[...]]}. The script:
  - moves the sword onto her far (left) hand and adds a nose and eyes, so a turn reads as front or back;
  - fits the sketch's pose at t=0 to the reference (one scale and offset) so every pose lands at her size and place;
  - writes the rig, the reference keypoints and one skeleton per time (seconds of the sketch), with depth and draw
    order from the sketch's 3D, to <out.json>; and a preview of the skeletons next to it (<out>.png).
"""
import json
import math
import os
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import spin_sketch as sk  # noqa: E402

# her face on the reference frame (pixels of the 256 canvas), placed by eye
FACE_ON_REFERENCE = {"nose": (164, 92), "eye_near": (152, 88), "eye_far": (160, 87)}
ANKLE = 0.15  # PixelLab's rig puts the ankle above the toe; ours had the foot on the ground
SHIFT = 26    # pixels, at most
BODY = ["hips", "neck", "head", "shoulder_near", "shoulder_far", "hip_near", "hip_far", "knee_near", "knee_far",
        "ankle_near", "ankle_far"]


def joints3d(t):
    """The sketch's pose at t as the rig's joints, in sketch units (x east, y north, z up)."""
    j, s = sk.skeleton(t)
    d = s["dir"]
    f_sh, l_sh = sk.v3(s["shoulders"]), sk.v3(s["shoulders"] + 90)
    back = sk.v3(s["shoulders"] + 180)
    out = {
        "hips": j["pelvis"], "chest": sk.plus(j["pelvis"], sk.scale(sk.plus(j["neck"], sk.scale(j["pelvis"], -1)), 0.6)),
        "neck": j["neck"], "head": j["head"],
        "shoulder_near": j["rsh"], "elbow_near": j["relbow"], "wrist_near": j["rhand"],
        "shoulder_far": j["lsh"], "elbow_far": j["lelbow"], "wrist_far": j["lhand"],
        "sword_hilt": sk.plus(j["lhand"], sk.scale(d, 0.06 + 0.08 * (1 - s["let_go"]))),
        "sword_mid": sk.plus(j["lhand"], sk.scale(d, 0.55)), "sword_tip": j["tip"],
        "hip_near": j["rhip"], "knee_near": j["rknee"], "ankle_near": sk.plus(j["rfoot"], (0, 0, ANKLE)),
        "toe_near": j["rtoe"],
        "hip_far": j["lhip"], "knee_far": j["lknee"], "ankle_far": sk.plus(j["lfoot"], (0, 0, ANKLE)),
        "toe_far": j["ltoe"],
        "hair_1": j["tail_root"], "hair_2": j["tail_mid"], "hair_tip": j["tail"],
        "nose": j["face"],
        "eye_near": sk.plus(j["head"], sk.scale(f_sh, 0.11), sk.scale(l_sh, -0.05), (0, 0, 0.03)),
        "eye_far": sk.plus(j["head"], sk.scale(f_sh, 0.11), sk.scale(l_sh, 0.05), (0, 0, 0.03)),
    }
    # the cloak: from the small of her back, a chain streaming the way the turn trails it, longer and flatter with speed
    trail = s["shoulders"] + 180 - 50 * s["speed"]
    start = sk.plus(j["pelvis"], (0, 0, 0.42), sk.scale(back, 0.12))
    length = 0.45 + 0.75 * s["speed"]
    droop = -60 + 45 * s["speed"]
    for k, name in enumerate(["cloak_1", "cloak_2", "cloak_3", "cloak_4", "cloak_tip"]):
        out[name] = sk.plus(start, sk.v3(trail + 6 * k, droop - 4 * k, length * k / 4))
    # she turns on the spot here: in the game her body is moved by code, so the sketch's forward drift comes out
    return {name: (p[0] - s["drift"], p[1], p[2]) for name, p in out.items()}


def canvas_shift(t):
    """Pixels to move her left around the hit, so her arm and the blade stay inside PixelLab's 256 canvas (the
    import lines every frame up by her feet, so this doesn't show in the game)."""
    hit = min((k / 400 for k in range(int(sk.END * 400))), key=lambda tt: abs(sk.state(tt)["blade"] - 360))
    return -SHIFT * math.exp(-((t - hit) / 0.18) ** 2)


def fit(ref_px, ours):
    """Scale s and offset (tx, ty) so that (s*x + tx, -s*z + ty) best matches the reference (least squares)."""
    names = [n for n in BODY if n in ref_px]
    xs = [ours[n][0] for n in names] + [ours[n][2] for n in names]
    n = len(names)
    # unknowns s, tx, ty: x_img = s*x + tx ; y_img = -s*z + ty
    rows, rhs = [], []
    for k, name in enumerate(names):
        rows.append((ours[name][0], 1.0, 0.0)), rhs.append(ref_px[name][0])
        rows.append((-ours[name][2], 0.0, 1.0)), rhs.append(ref_px[name][1])
    # normal equations, 3x3
    ata = [[sum(r[i] * r[j] for r in rows) for j in range(3)] for i in range(3)]
    atb = [sum(r[i] * b for r, b in zip(rows, rhs)) for i in range(3)]
    return solve3(ata, atb)


def solve3(a, b):
    m = [row[:] + [v] for row, v in zip(a, b)]
    for c in range(3):
        p = max(range(c, 3), key=lambda r: abs(m[r][c]))
        m[c], m[p] = m[p], m[c]
        for r in range(3):
            if r != c:
                f = m[r][c] / m[c][c]
                m[r] = [x - f * y for x, y in zip(m[r], m[c])]
    return [m[i][3] / m[i][i] for i in range(3)]


def main():
    est_path, out_path = sys.argv[1], sys.argv[2]
    times = [float(v) for v in sys.argv[3:]] or [0.30, 0.47, 0.58, 0.71, 1.35]
    est = json.load(open(est_path, encoding="utf-8"))
    rig = [dict(joint) for joint in est["rig"]]
    for joint in rig:
        if joint["name"] == "sword_hilt":
            joint["parent"] = "wrist_far"  # the finisher is in her left hand
    rig += [{"name": "nose", "parent": "head", "side": "mid", "estimate": "NOSE"},
            {"name": "eye_near", "parent": "head", "side": "near", "estimate": "RIGHT EYE"},
            {"name": "eye_far", "parent": "head", "side": "far", "estimate": "LEFT EYE"}]
    ref = [dict(k) for k in est["frames"][0]]
    for name, (x, y) in FACE_ON_REFERENCE.items():
        ref.append({"label": name, "x": round(x / 256, 4), "y": round(y / 256, 4), "z_index": 1})
    ref_px = {k["label"]: (k["x"] * 256, k["y"] * 256) for k in ref}
    s, tx, ty = fit(ref_px, joints3d(0.0))
    print(f"fit: {s:.1f} px per unit, feet at ({tx:.1f}, {ty:.1f})")
    names = [joint["name"] for joint in rig]
    frames = []
    for t in times:
        pose = joints3d(t)
        frame = []
        for name in names:
            x, y, z = pose[name]
            px, py = s * x + tx + canvas_shift(t), -s * z + ty
            frame.append({"label": name, "x": round(min(max(px / 256, 0.0), 1.0), 4),
                          "y": round(min(max(py / 256, 0.0), 1.0), 4),
                          "z_index": int(round(-y * 10)),                         # nearer the camera on top
                          "depth": int(min(max(128 - y * 260, 0), 255))})          # 128 = the body's middle
        frames.append(frame)
    json.dump({"rig": rig, "reference": ref, "times": times, "frames": frames}, open(out_path, "w", encoding="utf-8"))
    # preview: the reference with its skeleton, then each pose's skeleton
    parent = {joint["name"]: joint["parent"] for joint in rig}
    cells = []
    base = Image.open(os.path.join("Logs", "art-tests", "anim-test", "key-high.png")).convert("RGBA")
    for k, frame in enumerate([ref] + frames):
        cell = Image.new("RGBA", (256, 256), (30, 33, 44, 255))
        if k == 0:
            cell.alpha_composite(base)
        d = ImageDraw.Draw(cell)
        at = {p["label"]: (p["x"] * 256, p["y"] * 256) for p in frame}
        for name, par in parent.items():
            if par and name in at and par in at:
                colour = (255, 220, 90) if "sword" in name else (120, 200, 255) if "far" in name else \
                    (255, 120, 120) if "near" in name else (200, 200, 200)
                d.line([at[par], at[name]], fill=colour, width=2)
        for name in ("nose", "eye_near", "eye_far"):
            if name in at:
                d.ellipse([at[name][0] - 2, at[name][1] - 2, at[name][0] + 2, at[name][1] + 2], fill=(255, 255, 255))
        d.text((3, 3), "reference" if k == 0 else f"t {times[k - 1]:.2f}", fill=(255, 230, 120))
        cells.append(cell)
    sheet = Image.new("RGBA", (256 * len(cells), 256))
    for k, c in enumerate(cells):
        sheet.paste(c, (k * 256, 0))
    sheet.resize((sheet.width * 2, 512), Image.NEAREST).save(os.path.splitext(out_path)[0] + ".png")
    print("wrote", out_path, len(frames), "frames")


if __name__ == "__main__":
    main()
