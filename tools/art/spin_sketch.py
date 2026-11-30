"""A 3D polygon sketch of Ren's combo finisher, the left-handed spin (2026-11-30), drawn in the game's side view.

Usage (from the repo root):
    python tools/art/spin_sketch.py

The move (docs/design/weapons.md, ground 3; the user's spiral, 2026-11-30): hit 2's rising slash ends with both hands
up by her near shoulder, the blade raised back over it (pointing back, a little toward the camera). Still two-handed,
elbows bent, she lets that arc carry on round behind her shoulder until the blade hangs down behind her: the
redirect. As it passes behind her, her right hand lets go (it
can't follow), her left keeps the back of the grip, and the blade swings out wide into one full turn to her left (counterclockwise seen from above): toward the camera, out in
front (the hit), behind her, and back to her left, slowing on its own. One spiral, small loop into big. Her hips lead,
her shoulders follow, the arm is loose and the blade lags like the end of a whip; knees bend, she leans away from the
sword's pull, cloak and ponytail trail.

A flat rig (attack_sketch.py) can't show a spin, so this one is 3D: x east (the way she faces at the start, the
screen's right), y north (away from the camera), z up. The side view drops y (it only sets what's drawn on top);
an inset shows the turn from above.

Writes, to Logs/art-tests/attack-sketch/: finisher.gif (an animatic at about the move's timing), finisher-keys.png
(the key poses, labelled) and finisher-guides/pose-<n>.png (each key pose alone, to brief stills from:
archive/tools/briefs/finisher-keys.md).
"""
import math
import os

from PIL import Image, ImageDraw

OUT = os.path.join("Logs", "art-tests", "attack-sketch")
PPU = 110
NEAR, FAR = (214, 194, 178), (112, 98, 92)  # near the camera lighter, far darker
SWORD, HILT, CLOAK, TAIL = (232, 234, 242), (150, 60, 50), (70, 58, 60), (150, 80, 70)
TRAIL = (255, 255, 255, 60)
BG, GROUND = (30, 33, 44), (90, 96, 116)

# timing (seconds). Three parts, one flowing motion (the user, 2026-11-30): the redirect, two-handed, hit 2's rising
# arc carrying on over her shoulder until the blade hangs behind it, where her right hand lets go; the stride, her right
# foot planted as the pivot and her left leg stepping out in front while the sword stays back, loaded; then the swing,
# like a baseball bat, the whole body firing in order (hips, shoulders, arm, blade last), one full turn to her left
# around her right foot, the blade slowing to a stop behind her on her left.
REDIRECT = 0.30        # the roll over the shoulder
STRIDE = 0.22          # the step, the sword held back
TURN_LEN = 0.85        # the swing, until the blade has stopped
PEAK_AT = 0.35         # share of the swing where the blade is fastest (near the hit)
END = REDIRECT + STRIDE + TURN_LEN + 0.2
PIVOT = (-0.20, -0.07)          # her right foot: planted from start to end, everything turns round it
LEFT_FOOT_START = (0.24, 0.07)  # her left foot before the stride
LEFT_FOOT_STRIDE = (0.62, 0.04) # where the stride plants it, out in front


def _turn_table(steps=2000):
    """The wide turn's angle over time: the blade comes off the shoulder already moving, speeds up to a peak near the
    hit, then slows on its own (a long tail, no hard stop). Integrated numerically."""
    def v(u):
        if u < PEAK_AT:
            return 0.45 + 0.55 * math.sin(math.pi / 2 * u / PEAK_AT)
        return (1 - (u - PEAK_AT) / (1 - PEAK_AT)) ** 1.6
    acc, out = 0.0, [0.0]
    for k in range(steps):
        acc += v((k + 0.5) / steps)
        out.append(acc)
    return [360 * x / acc for x in out], max(v(k / steps) for k in range(steps + 1)), v


TURN_TABLE, V_MAX, V = _turn_table()
CONTACT = 0.42  # share of the swing at the hit


def _hips_table(steps=2000):
    def v(u):
        return math.sin(math.pi / 2 * min(u / 0.18, 1.0)) * (1 - u) ** 1.4
    acc, out = 0.0, [0.0]
    for k in range(steps):
        acc += v((k + 0.5) / steps)
        out.append(acc)
    peak = max(v(k / steps) for k in range(steps + 1))
    return [x / acc for x in out], (lambda u: v(clamp(u)) / peak)


HIPS_TABLE, HIPS_SPEED = _hips_table()


def clamp(v, lo=0.0, hi=1.0):
    return max(lo, min(hi, v))


def turn_profile(u):
    """Share of the turn done at u (0..1): quick to speed up, peak at a third, then a long, natural slow-down."""
    u = clamp(u)
    return 6 * u ** 2 - 8 * u ** 3 + 3 * u ** 4


def turn_speed(u):
    u = clamp(u)
    return 12 * u * (1 - u) ** 2 / (12 * (1 / 3) * (2 / 3) ** 2)  # 0..1, 1 at the peak


def v3(yaw, elev=0.0, length=1.0):
    a, e = math.radians(yaw), math.radians(elev)
    return (math.cos(a) * math.cos(e) * length, math.sin(a) * math.cos(e) * length, math.sin(e) * length)


def plus(*ps):
    return tuple(sum(c) for c in zip(*ps))


def scale(p, k):
    return tuple(c * k for c in p)


def mix(a, b, t):
    return tuple(int(x + (y - x) * t) for x, y in zip(a, b))


def smooth(x):
    x = clamp(x)
    return x * x * (3 - 2 * x)


def norm(p):
    n = math.sqrt(sum(c * c for c in p)) or 1.0
    return tuple(c / n for c in p)


def rot(p, yaw):
    """(x, y) turned counterclockwise by yaw degrees."""
    c, n = math.cos(math.radians(yaw)), math.sin(math.radians(yaw))
    return (p[0] * c - p[1] * n, p[0] * n + p[1] * c)


def state(t):
    """Angles (degrees, counterclockwise from above, 0 = east, where she faces at the start), the blade's direction
    (a unit vector), where her feet and hips are, and amounts at time t."""
    stride_vec = (LEFT_FOOT_STRIDE[0] - PIVOT[0], LEFT_FOOT_STRIDE[1] - PIVOT[1])
    if t < REDIRECT:
        # hit 2's rising arc carries on: the blade, raised back over her near shoulder (pointing back, up, a little
        # toward the camera), drops on round behind her shoulder until it hangs down behind her
        r = (t / REDIRECT + smooth(t / REDIRECT)) / 2       # keeps hit 2's motion going, no stop at the start
        direction = v3(195 - 15 * r, 32 - 87 * r)            # back-up (yaw 195, 32 up) -> hanging behind (180, 55 down)
        blade, speed, out = 180.0, 0.35 + 0.25 * r, 0.0
        hips = shoulders = orbit_hips = orbit_feet = 0.0
        left, lift, crouch = LEFT_FOOT_START, 0.0, 0.05 * r
    elif t < REDIRECT + STRIDE:
        # the stride: her right foot stays put, her left leg steps out in front; her hips open a little, her shoulders
        # stay back (coiled) and the sword trails low behind her, the arm starting to let it out
        u = smooth((t - REDIRECT) / STRIDE)
        blade, speed, out = 180 + 5 * u, 0.3, 0.6 * u
        direction = v3(blade, -55 + 35 * u)
        hips, shoulders = 25 * u, -10 * u  # the hips open, the shoulders stay back: 35 of coil
        orbit_hips = orbit_feet = 0.0
        left = (LEFT_FOOT_START[0] + (LEFT_FOOT_STRIDE[0] - LEFT_FOOT_START[0]) * u,
                LEFT_FOOT_START[1] + (LEFT_FOOT_STRIDE[1] - LEFT_FOOT_START[1]) * u)
        lift = 0.13 * math.sin(math.pi * u)
        crouch = 0.05 + 0.17 * u
    else:
        # the swing: everything turns round her right foot. Her hips drive it: they turn once and slow down. The blade,
        # seen from her, swings from behind her left shoulder out to her left side while she turns: that's the hit, the
        # blade pointing at the enemy as she faces the camera. Then she slows, the blade overtakes her and wraps round
        # her left side to behind her. The shoulders trail the hips a little while they drive.
        u = clamp((t - REDIRECT - STRIDE) / TURN_LEN)
        hips = 25 + 340 * HIPS_TABLE[int(u * (len(HIPS_TABLE) - 1))]
        if u < CONTACT:
            rel = 160 - 75 * smooth(u / CONTACT)
        else:
            rel = 85 + 95 * smooth((u - CONTACT) / (1 - CONTACT))
        blade = hips + rel
        speed = max(0.3 * (1 - smooth(u / 0.1)), HIPS_SPEED(u))
        out = 0.6 + 0.4 * smooth(u / 0.25)
        direction = v3(blade, -20 + 12 * smooth(u / 0.25))
        shoulders = hips - 35 * (1 - smooth(u / CONTACT))  # coiled 35 behind at the stride, square at the hit
        orbit_hips = orbit_feet = (hips - 25) * 360 / 340
        orbit_feet = max(0.0, orbit_feet - 25 * speed)
        left = rot(stride_vec, orbit_feet)
        left = (PIVOT[0] + left[0], PIVOT[1] + left[1])
        lift = 0.14 * speed * (1 - smooth((u - 0.6) / 0.2))
        crouch = 0.22 * (1 - smooth((u - 0.65) / 0.35))
    pelvis = rot((stride_vec[0] * 0.45, stride_vec[1] * 0.45), orbit_hips)
    if t < REDIRECT + STRIDE:  # between her feet, nearer the planted one
        pelvis = (PIVOT[0] + (left[0] - PIVOT[0]) * 0.45, PIVOT[1] + (left[1] - PIVOT[1]) * 0.45)
    else:
        pelvis = (PIVOT[0] + pelvis[0], PIVOT[1] + pelvis[1])
    return dict(blade=blade, dir=direction, hips=hips, shoulders=shoulders, feet=hips - 20 * speed * out,
                speed=speed, out=out, crouch=crouch, pelvis=pelvis, left=left, lift=lift, drift=0.0,
                let_go=smooth((t - REDIRECT + 0.03) / 0.12))


def skeleton(t):
    s = state(t)
    j = {}
    f_hip, l_hip = v3(s["hips"]), v3(s["hips"] + 90)
    f_sh, l_sh = v3(s["shoulders"]), v3(s["shoulders"] + 90)
    pelvis = (s["pelvis"][0], s["pelvis"][1], 0.94 - s["crouch"])
    lean = scale(v3(s["blade"] + 180), 0.17 * s["speed"] * s["out"])  # leans away from the sword's pull
    neck = plus(pelvis, (0, 0, 0.62), lean)
    j["pelvis"], j["neck"] = pelvis, neck
    j["lhip"], j["rhip"] = plus(pelvis, scale(l_hip, 0.11)), plus(pelvis, scale(l_hip, -0.11))
    shoulder_c = plus(pelvis, (0, 0, 0.56), lean)
    j["lsh"], j["rsh"] = plus(shoulder_c, scale(l_sh, 0.17)), plus(shoulder_c, scale(l_sh, -0.17))
    j["head"] = plus(neck, (0, 0, 0.2), scale(lean, 0.4))
    j["face"] = plus(j["head"], scale(f_sh, 0.15))
    # feet: the right one planted at the pivot (it only turns), the left one where the stride and the turn put it
    f_ft, l_ft = v3(s["feet"]), v3(s["feet"] + 90)
    j["rfoot"] = (PIVOT[0], PIVOT[1], 0.0)
    j["lfoot"] = (s["left"][0], s["left"][1], s["lift"])
    for side in ("l", "r"):  # knees bend forward, over the toes
        hip, foot = j[side + "hip"], j[side + "foot"]
        mid = scale(plus(hip, foot), 0.5)
        j[side + "knee"] = plus(mid, scale(f_ft, 0.06 + 1.1 * s["crouch"]))
        j[side + "toe"] = plus(foot, scale(f_ft, 0.13))
    # the sword hand, the left at the back of the grip. In the redirect both hands stay up by her shoulder, elbows bent,
    # while the blade rolls back over it; then the arm lets out, loose, along the blade
    up = (s["dir"][0], s["dir"][1], s["dir"][2])
    close = plus(j["lsh"], (0.06, 0.0, 0.16), scale(up, -0.12))
    wide = plus(j["lsh"], v3(s["blade"], -20, 0.55))
    j["lhand"] = plus(scale(close, 1 - s["out"]), scale(wide, s["out"]))
    j["lelbow"] = plus(scale(plus(j["lsh"], j["lhand"]), 0.5), (0.05 * (1 - s["out"]), 0, -0.12 + 0.07 * s["out"]))
    j["pommel"] = plus(j["lhand"], scale(up, -0.08))
    j["tip"] = plus(j["lhand"], scale(up, 1.0))
    # the right hand: on the grip above the left until the blade passes behind her, then let go and flung out
    # against the turn, coming back in as it settles
    on_grip = plus(j["lhand"], scale(up, 0.09))
    flung = plus(j["rsh"], v3(s["blade"] + 180 - 30, -25, 0.5 * (0.3 + 0.7 * s["speed"])))
    j["rhand"] = plus(scale(on_grip, 1 - s["let_go"]), scale(flung, s["let_go"]))
    j["relbow"] = plus(scale(plus(j["rsh"], j["rhand"]), 0.5), (0.04 * (1 - s["let_go"]), 0, -0.1))
    # cloak and ponytail: trail behind the shoulders, more and wider with speed
    trail = s["shoulders"] + 180 - 50 * s["speed"]
    flare = 0.18 + 0.45 * s["speed"]
    j["cloak_l"] = plus(j["lhip"], v3(trail - 25, -10, flare), (0, 0, -0.18))
    j["cloak_r"] = plus(j["rhip"], v3(trail + 25, -10, flare), (0, 0, -0.18))
    j["tail_root"] = plus(j["head"], v3(s["shoulders"] + 180, 25, 0.12))
    j["tail_mid"] = plus(j["tail_root"], v3(trail + 15, -35 + 35 * s["speed"], 0.2))
    j["tail"] = plus(j["tail_mid"], v3(trail - 10, -55 + 45 * s["speed"], 0.22 + 0.1 * s["speed"]))
    return j, s


class View:
    def __init__(self, w, h, ox, oy):
        self.w, self.h, self.ox, self.oy = int(w * PPU), int(h * PPU), ox, oy

    def px(self, p):
        return (self.ox * PPU + p[0] * PPU, self.h - (self.oy * PPU + p[2] * PPU))


def shade(*ps):
    """Colour by depth: what's nearer the camera (y negative) is lighter."""
    y = sum(p[1] for p in ps) / len(ps)
    return mix(NEAR, FAR, clamp((y + 0.25) / 0.5))


def draw_frame(t, trail_from=None, label=None, guide=False):
    v = View(5.4, 3.2, 2.4, 0.25)
    img = Image.new("RGBA", (v.w, v.h), BG + (255,))
    d = ImageDraw.Draw(img)
    gy = v.px((0, 0, 0))[1]
    d.line([(0, gy), (v.w, gy)], fill=GROUND, width=3)
    j, s = skeleton(t)
    items = []  # (depth, kind, points, width, colour)

    def cap(a, b, w, colour=None):
        items.append(((j[a][1] + j[b][1]) / 2, "cap", (j[a], j[b]), w, colour or shade(j[a], j[b])))

    cap("lhip", "lknee", 0.14), cap("lknee", "lfoot", 0.12), cap("lfoot", "ltoe", 0.08)
    cap("rhip", "rknee", 0.14), cap("rknee", "rfoot", 0.12), cap("rfoot", "rtoe", 0.08)
    torso_w = 0.22 + 0.14 * abs(math.sin(math.radians(s["shoulders"])))  # wide facing or backing the camera
    items.append(((j["pelvis"][1] + j["neck"][1]) / 2, "cap", (j["pelvis"], j["neck"]), torso_w, shade(j["pelvis"])))
    items.append((max(j["cloak_l"][1], j["cloak_r"][1]) + 0.05, "poly",
                  (j["lsh"], j["cloak_l"], j["cloak_r"], j["rsh"]), 0, CLOAK))
    cap("lsh", "lelbow", 0.1), cap("lelbow", "lhand", 0.09)
    cap("rsh", "relbow", 0.1), cap("relbow", "rhand", 0.09)
    items.append(((j["lhand"][1] + j["tip"][1]) / 2 - 0.01, "sword", (j["pommel"], j["lhand"], j["tip"]), 0, SWORD))
    items.append((j["head"][1], "head", (j["head"], j["face"], j["tail"]), 0, None))
    tail_depth = j["head"][1] + (0.02 if j["tail_root"][1] > j["head"][1] else -0.02)
    items.append((tail_depth, "tail", (j["tail_root"], j["tail_mid"], j["tail"]), 0, TAIL))
    over = Image.new("RGBA", img.size, (0, 0, 0, 0))
    if trail_from is not None:  # where the blade passed over the last moment
        od = ImageDraw.Draw(over)
        steps = 14
        pts = []
        for k in range(steps + 1):
            jj, _ = skeleton(trail_from + (t - trail_from) * k / steps)
            pts.append((v.px(jj["lhand"]), v.px(jj["tip"])))
        for (h0, t0), (h1, t1) in zip(pts, pts[1:]):
            od.polygon([h0, t0, t1, h1], fill=TRAIL)
    for depth, kind, pts, w, colour in sorted(items, key=lambda it: -it[0]):
        if kind == "cap":
            a, b = v.px(pts[0]), v.px(pts[1])
            d.line([a, b], fill=colour, width=int(w * PPU))
            r = w * PPU / 2
            for p in (a, b):
                d.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=colour)
        elif kind == "poly":
            d.polygon([v.px(p) for p in pts], fill=colour)
        elif kind == "sword":
            pommel, hand, tip = (v.px(p) for p in pts)
            d.line([hand, tip], fill=SWORD, width=6)
            d.line([pommel, hand], fill=HILT, width=7)
            img.alpha_composite(over)
            over = Image.new("RGBA", img.size, (0, 0, 0, 0))
            d = ImageDraw.Draw(img)
        elif kind == "tail":
            a, b, c = (v.px(p) for p in pts)
            d.line([a, b], fill=TAIL, width=12)
            d.line([b, c], fill=TAIL, width=7)
            d.ellipse([a[0] - 6, a[1] - 6, a[0] + 6, a[1] + 6], fill=TAIL)
        elif kind == "head":
            head, face, tail = pts
            h = v.px(head)
            r = 0.15 * PPU
            d.ellipse([h[0] - r, h[1] - r, h[0] + r, h[1] + r], fill=shade(head))
            facing = s["shoulders"] % 360
            if 225 < facing < 315:  # toward the camera: two eyes
                for ex in (-0.05, 0.05):
                    e = v.px(plus(head, (ex, 0, 0.02)))
                    d.ellipse([e[0] - 3, e[1] - 3, e[0] + 3, e[1] + 3], fill=(40, 40, 50))
            elif not (45 < facing < 135):  # side-on: a nose and an eye; from behind (45-135): nothing
                n = v.px(face)
                d.ellipse([n[0] - 4, n[1] - 4, n[0] + 4, n[1] + 4], fill=shade(head))
                e = v.px(plus(head, scale(v3(facing), 0.08), (0, 0, 0.03)))
                d.ellipse([e[0] - 3, e[1] - 3, e[0] + 3, e[1] + 3], fill=(40, 40, 50))
    img.alpha_composite(over)
    if guide:  # a clean pose guide: no labels, no inset
        return img
    if 250 <= s["blade"] <= 470:  # the hit: the blade at speed, sweeping the front and round behind her
        ImageDraw.Draw(img).text((8, 22), "HIT", fill=(240, 90, 80))
    inset(img, s)
    if label:
        ImageDraw.Draw(img).text((8, 6), label, fill=(255, 230, 120))
    return img


def inset(img, s):
    """From above: her hips (a bar, the nose shows her front), the blade, and the camera below."""
    d = ImageDraw.Draw(img)
    cx, cy, r = img.width - 70, 70, 52
    d.ellipse([cx - r, cy - r, cx + r, cy + r], outline=(80, 86, 104), width=2)
    to = lambda yaw, k: (cx + math.cos(math.radians(yaw)) * r * k, cy - math.sin(math.radians(yaw)) * r * k)
    d.line([to(s["hips"] + 90, 0.35), to(s["hips"] - 90, 0.35)], fill=NEAR, width=6)
    d.ellipse([to(s["hips"], 0.3)[0] - 4, to(s["hips"], 0.3)[1] - 4, to(s["hips"], 0.3)[0] + 4,
               to(s["hips"], 0.3)[1] + 4], fill=NEAR)
    bx, by, _ = s["dir"]  # the blade itself, from above: shorter when it points up or down
    d.line([(cx, cy), (cx + bx * r, cy - by * r)], fill=SWORD, width=3)
    d.text((cx - 22, cy + r + 4), "camera", fill=(120, 126, 150))
    d.text((cx - r - 4, cy - r - 14), "from above", fill=(120, 126, 150))


def save(img, path):
    """Saves, or beside the path when the file is locked (Windows: open in a viewer)."""
    try:
        img.save(path)
        return path
    except OSError:
        root, ext = os.path.splitext(path)
        img.save(root + "-new" + ext)
        print("locked:", path, "-> wrote", root + "-new" + ext)
        return root + "-new" + ext


def main():
    os.makedirs(OUT, exist_ok=True)
    fps = 30
    frames = []
    n = int(END * fps) + 1
    for i in range(n):
        t = i / fps
        s = state(t)
        phase = ("redirect, behind the shoulder" if t < REDIRECT else "stride, sword held back" if t < REDIRECT + STRIDE else "let go, turning" if s["blade"] < 400
                 or s["speed"] > 0.5 else "slowing" if t < REDIRECT + TURN_LEN else "settled")
        frames.append(draw_frame(t, trail_from=max(0.0, t - 0.1), label=f"{t:.2f} s  {phase}  blade {s['blade'] % 360:.0f} deg"))
    frames += [frames[-1]] * 12
    big = [f.convert("P", palette=Image.ADAPTIVE) for f in frames]
    big[0].save(os.path.join(OUT, "finisher.gif"), save_all=True, append_images=big[1:], duration=int(1000 / fps), loop=0)
    # key poses: the start, then the blade every quarter turn, and settled
    keys = [0.0, REDIRECT, REDIRECT + STRIDE]
    targets = [270, 360, 450]
    for target in targets:
        t = min((i / 200 for i in range(int(END * 200))), key=lambda tt: abs(state(tt)["blade"] - target))
        keys.append(t)
    keys.append(END)
    names = ["1 end of hit 2: blade raised back over her shoulder", "2 behind her shoulder: right hand lets go",
             "3 stride: left leg in front, sword still back",
             "4 swing: blade toward the camera", "5 in front: the hit", "6 behind her", "7 settled, on her left"]
    cells = [draw_frame(t, trail_from=max(0.0, t - 0.12), label=f"{name}  ({t:.2f} s)") for t, name in zip(keys, names)]
    sheet = Image.new("RGBA", (cells[0].width * 4, cells[0].height * 2), BG + (255,))
    for k, c in enumerate(cells):
        sheet.paste(c, ((k % 4) * c.width, (k // 4) * c.height))
    save(sheet, os.path.join(OUT, "finisher-keys.png"))
    # one clean pose guide per key, 2x, to brief stills from (key 1 is hit 2's new last pose)
    guides = os.path.join(OUT, "finisher-guides")
    os.makedirs(guides, exist_ok=True)
    for k, t in enumerate(keys, 1):
        g = draw_frame(t, trail_from=max(0.0, t - 0.12), guide=True)
        save(g.resize((g.width * 2, g.height * 2), Image.LANCZOS).convert("RGB"), os.path.join(guides, f"pose-{k}.png"))
    print("wrote", os.path.join(OUT, "finisher.gif"), "and finisher-keys.png;", len(frames), "frames")


if __name__ == "__main__":
    main()
