"""Polygon sketches of Ren's attacks, to agree on the moves before animating them (2026-11-30).

Usage (from the repo root):
    python tools/art/attack_sketch.py

A stick-and-capsule rig, posed with key frames per move. Writes, to Logs/art-tests/attack-sketch/:
  - sheet.png: every move's key poses, with the sword's swept arc and the hit area (game units, from the feet);
  - <move>.gif: an animatic at the move's real timing (wind-up, hit, recovery), with lunges shown against the ground.

Angles are in degrees, 0 = forward (the way she faces), 90 = up. Lengths are in game units: she is about 2 tall.
"""
import math
import os

from PIL import Image, ImageDraw

OUT = os.path.join("Logs", "art-tests", "attack-sketch")
PPU = 100  # pixels per unit in the drawings

# Segment lengths (units)
THIGH, SHIN, FOOT = 0.46, 0.46, 0.13
TORSO, NECK, HEAD_R = 0.62, 0.08, 0.14
UPPER, FORE = 0.30, 0.27
GRIP, BLADE = 0.12, 0.80

BODY = (196, 176, 160)
BACK = (120, 106, 98)
SWORD = (230, 232, 240)
HILT = (150, 60, 50)
FAN = (255, 255, 255, 70)
HITBOX = (230, 60, 60, 70)
HITBOX_EDGE = (240, 80, 80, 255)
GROUND = (90, 96, 116)
BG = (30, 33, 44)


def d(angle):
    a = math.radians(angle)
    return math.cos(a), math.sin(a)


def add(p, angle, length):
    dx, dy = d(angle)
    return p[0] + dx * length, p[1] + dy * length


def reach(shoulder, target, a, b):
    """Two-bone inverse kinematics: the elbow and hand for an arm reaching `target`, elbow bent downward."""
    dx, dy = target[0] - shoulder[0], target[1] - shoulder[1]
    dist = max(1e-6, min(math.hypot(dx, dy), a + b - 1e-6))
    base = math.degrees(math.atan2(dy, dx))
    bend = math.degrees(math.acos(max(-1.0, min(1.0, (a * a + dist * dist - b * b) / (2 * a * dist)))))
    options = [add(shoulder, base + bend, a), add(shoulder, base - bend, a)]
    elbow = min(options, key=lambda e: e[1])
    hand = add(elbow, math.degrees(math.atan2(target[1] - elbow[1], target[0] - elbow[0])), b)
    return elbow, hand


def solve(pose):
    """Joint positions (units, feet origin) for a pose dict."""
    hip = (pose.get("x", 0.0), pose.get("y", 0.0))
    j = {"hip": hip}
    j["shoulder"] = add(hip, pose["torso"], TORSO - 0.06)
    j["neck"] = add(hip, pose["torso"], TORSO)
    j["head"] = add(j["neck"], pose.get("head", pose["torso"]), NECK + HEAD_R)
    # Facing the camera, her right shoulder and hip (the sword side) are on the screen's left.
    wide = 0.17 if pose.get("front") else 0.0
    j["fshoulder"] = (j["shoulder"][0] - wide, j["shoulder"][1])
    j["bshoulder"] = (j["shoulder"][0] + wide, j["shoulder"][1])
    j["fhip"] = (hip[0] - wide * 0.55, hip[1])
    j["bhip"] = (hip[0] + wide * 0.55, hip[1])
    for side in ("f", "b"):  # front (sword) arm and back arm; "alen" < 1 foreshortens the sword arm
        k = pose.get("alen", 1.0) if side == "f" else 1.0
        j[side + "elbow"] = add(j[side + "shoulder"], pose[side + "ua"], UPPER * k)
        j[side + "hand"] = add(j[side + "elbow"], pose[side + "fa"], FORE * k)
    for side in ("f", "b"):  # front and back leg
        j[side + "knee"] = add(j[side + "hip"], pose[side + "th"], THIGH)
        j[side + "ankle"] = add(j[side + "knee"], pose[side + "sh"], SHIN)
        j[side + "toe"] = add(j[side + "ankle"], pose.get(side + "ft", 0 if not pose.get("front") else (-90)), FOOT)
    # "slen": how much of the blade shows; under 1 it points toward the camera (foreshortened)
    j["pommel"] = add(j["fhand"], pose["sword"], -GRIP * pose.get("slen", 1.0))
    j["tip"] = add(j["fhand"], pose["sword"], BLADE * pose.get("slen", 1.0))
    if pose.get("two"):  # both hands on the grip: the back hand just below the front one
        grip = add(j["fhand"], pose["sword"], -0.09 * pose.get("slen", 1.0))
        j["belbow"], j["bhand"] = reach(j["bshoulder"], grip, UPPER, FORE)
    head_angle = pose.get("head", pose["torso"])
    j["nose"] = add(j["head"], head_angle - 80, HEAD_R + 0.04)
    j["tail0"] = add(j["head"], head_angle + 60, 0.1)
    j["tail1"] = add(j["head"], head_angle + 100, 0.42)
    j["tail2"] = add(j["head"], head_angle + 85, 0.12)
    # "turn": 1 faces the way she faces, 0 side-on to the camera, -1 turned the other way (a spin squashes her
    # around her hip, which reads as turning)
    turn = pose.get("turn", 1.0)
    if turn != 1.0:
        cx = hip[0]
        j = {k: (cx + (v[0] - cx) * turn, v[1]) for k, v in j.items()}
    return j


def grounded(pose):
    """Lift or lower the hip so the lowest foot touches the ground (y 0)."""
    p = dict(pose)
    p["y"] = 0.0
    j = solve(p)
    low = min(j["fankle"][1], j["bankle"][1], j["ftoe"][1], j["btoe"][1])
    p["y"] = -low + 0.04
    return p


def lerp_pose(a, b, t):
    out = {}
    for k in a:
        if isinstance(a[k], (int, float)) and k in b:
            out[k] = a[k] + (b[k] - a[k]) * t
        else:
            out[k] = a[k]
    return out


def ease(t):
    return t * t * (3 - 2 * t)


class Canvas:
    def __init__(self, w_units, h_units, origin):
        self.w, self.h = int(w_units * PPU), int(h_units * PPU)
        self.ox, self.oy = origin  # where (0, 0) sits, in units from the left / bottom
        self.img = Image.new("RGBA", (self.w, self.h), BG + (255,))
        self.over = Image.new("RGBA", (self.w, self.h), (0, 0, 0, 0))

    def px(self, p, facing=1):
        return (self.ox * PPU + p[0] * PPU * facing, self.h - (self.oy * PPU + p[1] * PPU))

    def capsule(self, a, b, width, colour, draw):
        draw.line([a, b], fill=colour, width=int(width * PPU))
        r = width * PPU / 2
        for p in (a, b):
            draw.ellipse([p[0] - r, p[1] - r, p[0] + r, p[1] + r], fill=colour)


def draw_pose(cv, pose, sweep=None, hitbox=None, label=None, ground_shift=0.0, feet_y=0.0):
    draw = ImageDraw.Draw(cv.img)
    odraw = ImageDraw.Draw(cv.over)
    # ground with ticks fixed to the world, so a lunge shows as the ticks sliding back
    gy = cv.px((0, 0))[1]
    draw.line([(0, gy), (cv.w, gy)], fill=GROUND, width=3)
    for k in range(-10, 30):
        x = (cv.ox + k * 0.5 - ground_shift) * PPU
        if 0 <= x <= cv.w:
            draw.line([(x, gy), (x, gy + 8)], fill=GROUND, width=2)
    j = solve(pose)
    P = lambda name: cv.px(j[name])
    if hitbox:  # from her feet, as in the game; drawn under her
        hb = Image.new("RGBA", (cv.w, cv.h), (0, 0, 0, 0))
        (ox, oy), (sx, sy) = hitbox
        x0, y1 = cv.px((ox - sx / 2, feet_y + oy - sy / 2))
        x1, y0 = cv.px((ox + sx / 2, feet_y + oy + sy / 2))
        ImageDraw.Draw(hb).rectangle([x0, y0, x1, y1], fill=HITBOX, outline=HITBOX_EDGE, width=2)
        cv.img.alpha_composite(hb)
    if sweep:  # where the blade passed: quads between successive (hand, tip) positions
        for (h0, t0), (h1, t1) in zip(sweep, sweep[1:]):
            odraw.polygon([cv.px(h0), cv.px(t0), cv.px(t1), cv.px(h1)], fill=FAN)
    # back limbs, then body, then front limbs and the sword
    cv.capsule(P("bhip"), P("bknee"), 0.13, BACK, draw)
    cv.capsule(P("bknee"), P("bankle"), 0.11, BACK, draw)
    cv.capsule(P("bankle"), P("btoe"), 0.08, BACK, draw)
    cv.capsule(P("bshoulder"), P("belbow"), 0.09, BACK, draw)
    cv.capsule(P("belbow"), P("bhand"), 0.08, BACK, draw)
    cv.capsule(P("hip"), P("neck"), 0.36 if pose.get("front") else 0.22, BODY, draw)
    hx, hy = P("head")
    r = HEAD_R * PPU
    draw.ellipse([hx - r, hy - r, hx + r, hy + r], fill=BODY)
    if pose.get("front"):  # facing the camera: two eyes
        for ex in (-0.05, 0.05):
            e = cv.px((j["head"][0] + ex, j["head"][1] + 0.02))
            draw.ellipse([e[0] - 3, e[1] - 3, e[0] + 3, e[1] + 3], fill=(40, 40, 50))
    else:  # side view: a nose shows which way she faces, a ponytail behind
        nose = P("nose")
        draw.ellipse([nose[0] - 4, nose[1] - 4, nose[0] + 4, nose[1] + 4], fill=BODY)
        draw.polygon([P("tail0"), P("tail1"), P("tail2")], fill=(150, 80, 70))
    cv.capsule(P("fhip"), P("fknee"), 0.14, BODY, draw)
    cv.capsule(P("fknee"), P("fankle"), 0.12, BODY, draw)
    cv.capsule(P("fankle"), P("ftoe"), 0.09, BODY, draw)
    draw.line([P("pommel"), P("tip")], fill=SWORD, width=6)
    hand, tip = j["fhand"], j["tip"]
    ang = math.degrees(math.atan2(tip[1] - hand[1], tip[0] - hand[0]))
    gl, gr = cv.px(add(hand, ang + 90, 0.09)), cv.px(add(hand, ang - 90, 0.09))
    draw.line([gl, gr], fill=SWORD, width=5)
    cv.capsule(P("fhand"), P("pommel"), 0.05, HILT, draw)
    cv.capsule(P("fshoulder"), P("felbow"), 0.1, BODY, draw)
    cv.capsule(P("felbow"), P("fhand"), 0.09, BODY, draw)
    if pose.get("two"):  # the back hand on the grip shows in front of the hilt
        cv.capsule(P("belbow"), P("bhand"), 0.08, BACK, draw)
    cv.img.alpha_composite(cv.over)
    cv.over = Image.new("RGBA", (cv.w, cv.h), (0, 0, 0, 0))
    if label:
        ImageDraw.Draw(cv.img).text((8, 6), label, fill=(255, 230, 120))


# ---------- the moves ----------
# Each move: key poses with the time each is reached, the hit window (start, end, in seconds) with its swept
# arc (sword angles) and hit area ((offset), (size)) from the feet, the total lunge (units) over the wind-up and
# hit, and whether she's on the ground (the hip is placed so a foot touches it) or held in the air.

STANCE = dict(torso=95, head=90, fua=-60, ffa=-10, sword=10, bua=-110, bfa=-80,
              fth=-65, fsh=-100, bth=-120, bsh=-95)
CROUCH = dict(torso=72, head=82, fua=-60, ffa=-5, sword=5, bua=-130, bfa=-80,
              fth=10, fsh=-95, bth=-170, bsh=-95, fft=0, bft=-20)
AIR = dict(torso=92, head=88, fua=-50, ffa=-10, sword=15, bua=-120, bfa=-70,
           fth=-5, fsh=-120, bth=-80, bsh=-150)
FRONT = dict(front=True, torso=90, head=90, fua=245, ffa=255, sword=250, bua=-65, bfa=-75,
             fth=-132, fsh=-108, bth=-48, bsh=-72, fft=-90, bft=-90)  # legs set wide sideways: she sits lower
GUARD = dict(STANCE, two=True, torso=92, fua=-40, ffa=20, sword=45, fth=-62, bth=-122)  # two-handed guard


def P(base, **kw):
    p = dict(base)
    p.update(kw)
    return p


MOVES = [
    {
        "name": "combo1", "title": "Ground combo 1: a lunging two-handed chop, high to low (lunges 0.9)", "ground": True,
        "startup": 0.26, "active": 0.20, "recovery": 0.34, "lunge": 0.9,
        "keys": [
            (0.00, P(GUARD)),
            (0.24, P(GUARD, torso=100, head=92, fua=115, ffa=110, sword=150, fth=-50, bth=-122)),
            (0.33, P(GUARD, torso=88, fua=40, ffa=20, sword=35, fth=-40, fsh=-100, bth=-135)),
            (0.46, P(GUARD, torso=72, head=78, fua=-45, ffa=-65, sword=-75, fth=-25, fsh=-100, bth=-152, bsh=-112)),
            (0.80, P(GUARD, torso=78, head=82, fua=-40, ffa=-60, sword=-65, fth=-30, fsh=-100, bth=-148, bsh=-110)),
        ],
        "hitbox": ((1.4, 1.1), (2.0, 2.4)),
    },
    {
        "name": "combo2", "title": "Ground combo 2: from low, a two-handed rising slash (lunges 0.7)", "ground": True,
        "startup": 0.16, "active": 0.20, "recovery": 0.44, "lunge": 0.7,
        "keys": [
            (0.00, P(GUARD, torso=78, head=82, fua=-40, ffa=-60, sword=-65, fth=-30, fsh=-100, bth=-148, bsh=-110)),
            (0.14, P(GUARD, torso=76, head=80, fua=-115, ffa=-135, sword=-150, fth=-28, fsh=-100, bth=-150, bsh=-110)),
            (0.25, P(GUARD, torso=90, fua=-15, ffa=5, sword=25, fth=-45, bth=-135)),
            (0.36, P(GUARD, torso=102, head=95, fua=80, ffa=95, sword=105, fth=-55, bth=-120, bsh=-100)),
            (0.80, P(GUARD, torso=98, fua=85, ffa=100, sword=115)),
        ],
        "hitbox": ((1.3, 1.3), (2.2, 2.4)),
    },
    {
        "name": "combo3", "title": "Ground combo 3: a spin, then a full horizontal slash (steps 0.4)", "ground": True,
        "startup": 0.34, "active": 0.24, "recovery": 0.38, "lunge": 0.4,
        "keys": [
            (0.00, P(GUARD, torso=98, fua=85, ffa=100, sword=115)),
            (0.12, P(GUARD, torso=95, fua=170, ffa=175, sword=178, slen=0.85, turn=0.55)),
            (0.22, P(GUARD, torso=93, fua=-5, ffa=0, sword=2, slen=0.75, turn=-0.7)),
            (0.30, P(GUARD, torso=92, fua=170, ffa=175, sword=176, slen=0.6, turn=-0.05)),
            (0.340, P(GUARD, torso=92, fua=178, ffa=182, sword=180, slen=0.3, alen=0.4, turn=0.7)),
            (0.355, P(GUARD, torso=91, fua=182, ffa=184, sword=182, slen=0.15, alen=0.3, turn=0.9)),
            (0.356, P(GUARD, torso=91, fua=-2, ffa=2, sword=3, slen=0.15, alen=0.3, turn=0.9)),
            (0.46, P(GUARD, torso=88, fua=2, ffa=4, sword=2, fth=-48, bth=-132)),
            (0.58, P(GUARD, torso=86, fua=-8, ffa=-12, sword=-10, slen=0.8, fth=-48, bth=-132)),
            (0.96, P(GUARD)),
        ],
        "hitbox": ((0.5, 1.05), (3.8, 1.4)),
    },
    {
        "name": "up", "title": "Up attack: facing the camera, a fan over her head, her right to her left", "ground": True,
        "startup": 0.16, "active": 0.18, "recovery": 0.28, "lunge": 0.0,
        "keys": [
            (0.00, P(FRONT)),
            (0.14, P(FRONT, fua=200, ffa=190, sword=185, fth=-138, bth=-42)),
            (0.25, P(FRONT, fua=100, ffa=95, sword=92)),
            (0.34, P(FRONT, fua=20, ffa=5, sword=-5, fth=-128, bth=-52)),
            (0.45, P(FRONT, fua=-40, ffa=-60, sword=-70)),
            (0.62, P(FRONT, fua=-115, ffa=-105, sword=-110)),
        ],
        "hitbox": ((0.0, 1.75), (2.8, 1.7)), "front": True,
    },
    {
        "name": "crouch", "title": "Crouch attack: a low sweep at knee height, staying down", "ground": True,
        "startup": 0.10, "active": 0.12, "recovery": 0.22, "lunge": 0.0,
        "keys": [
            (0.00, P(CROUCH)),
            (0.09, P(CROUCH, fua=200, ffa=190, sword=185)),
            (0.120, P(CROUCH, fua=190, ffa=185, sword=182, slen=0.25, alen=0.35)),
            (0.125, P(CROUCH, fua=185, ffa=182, sword=181, slen=0.15, alen=0.3)),
            (0.126, P(CROUCH, fua=-12, ffa=-5, sword=-3, slen=0.15, alen=0.3)),
            (0.14, P(CROUCH, fua=-18, ffa=-8, sword=-5, slen=0.45, alen=0.6)),
            (0.19, P(CROUCH, fua=-20, ffa=-10, sword=-6)),
            (0.22, P(CROUCH, fua=-15, ffa=-5, sword=-2)),
            (0.44, P(CROUCH)),
        ],
        "hitbox": ((1.25, 0.5), (2.3, 0.9)),
    },
    {
        "name": "air1", "title": "Air combo 1: a quick horizontal slash, she stops in the air", "ground": False, "height": 1.8,
        "startup": 0.08, "active": 0.12, "recovery": 0.16, "lunge": 0.0,
        "keys": [
            (0.00, P(AIR)),
            (0.07, P(AIR, fua=160, ffa=172, sword=176)),
            (0.100, P(AIR, fua=178, ffa=182, sword=180, slen=0.25, alen=0.35)),
            (0.105, P(AIR, fua=182, ffa=184, sword=182, slen=0.15, alen=0.3)),
            (0.106, P(AIR, fua=-3, ffa=0, sword=2, slen=0.15, alen=0.3)),
            (0.12, P(AIR, fua=-4, ffa=0, sword=3, slen=0.45, alen=0.6)),
            (0.17, P(AIR, fua=0, ffa=-3, sword=-2)),
            (0.22, P(AIR, fua=-30, ffa=-50, sword=-55)),
            (0.36, P(AIR, fua=-40, ffa=-60, sword=-60)),
        ],
        "hitbox": ((1.1, 1.0), (2.2, 1.2)),
    },
    {
        "name": "air2", "title": "Air combo 2: a backhand rising sweep, still hanging", "ground": False, "height": 1.8,
        "startup": 0.06, "active": 0.12, "recovery": 0.16, "lunge": 0.0,
        "keys": [
            (0.00, P(AIR, fua=-40, ffa=-60, sword=-60)),
            (0.05, P(AIR, fua=-60, ffa=-80, sword=-75)),
            (0.13, P(AIR, fua=60, ffa=80, sword=95)),
            (0.20, P(AIR, fua=115, ffa=135, sword=145)),
            (0.34, P(AIR, fua=115, ffa=135, sword=145)),
        ],
        "hitbox": ((1.0, 1.3), (2.2, 1.6)),
    },
    {
        "name": "air3", "title": "Air combo 3: an overhead cleave down and forward; then she falls", "ground": False, "height": 1.8,
        "startup": 0.10, "active": 0.14, "recovery": 0.22, "lunge": 0.0,
        "keys": [
            (0.00, P(AIR, fua=115, ffa=135, sword=145)),
            (0.09, P(AIR, torso=100, fua=120, ffa=110, sword=110, fth=-40, bth=-130)),
            (0.17, P(AIR, torso=80, fua=-20, ffa=-30, sword=-30)),
            (0.24, P(AIR, torso=75, fua=-70, ffa=-80, sword=-80)),
            (0.46, P(AIR, fua=-70, ffa=-80, sword=-80)),
        ],
        "hitbox": ((1.1, 0.7), (2.2, 1.8)), "fall_after": True,
    },
]


def pose_at(move, t):
    keys = move["keys"]
    if t <= keys[0][0]:
        p = keys[0][1]
    elif t >= keys[-1][0]:
        p = keys[-1][1]
    else:
        for (t0, a), (t1, b) in zip(keys, keys[1:]):
            if t0 <= t <= t1:
                p = lerp_pose(a, b, ease((t - t0) / (t1 - t0)))
                break
    p = dict(p)
    hit_end = move["startup"] + move["active"]
    shift = move["lunge"] * ease(min(1.0, t / hit_end)) if move["lunge"] else 0.0
    p["x"] = 0.0
    if move["ground"]:
        p = grounded(p)
    else:
        p["y"] = move["height"]
        if move.get("fall_after") and t > hit_end:
            p["y"] = move["height"] - 4.0 * (t - hit_end) ** 2 * 6  # falls once the suspension ends
    return p, shift


def sweep_between(move, t0, t1, steps=120):
    """The blade's (hand, tip) positions between two times."""
    out = []
    for k in range(steps + 1):
        p, _ = pose_at(move, t0 + (t1 - t0) * k / steps)
        j = solve(p)
        out.append((j["fhand"], j["tip"]))
    return out


def feet_of(p, move):
    """Her feet's height (the pivot): the ground while grounded, else her lowest foot."""
    if move["ground"]:
        return 0.0
    j = solve(p)
    return min(j["fankle"][1], j["bankle"][1], j["ftoe"][1], j["btoe"][1])


def frame(move, t, full=False, w=5.2, h=4.6):
    cv = Canvas(w, h, (2.6 if move.get("front") else 1.6, 0.3))
    p, shift = pose_at(move, t)
    s, a = move["startup"], move["active"]
    in_hit = s <= t <= s + a
    sweep = None
    if full:
        sweep = sweep_between(move, s, s + a)
    elif s <= t <= s + a + 0.08:
        sweep = sweep_between(move, s, min(t, s + a))
    phase = "wind-up" if t < s else "HIT" if in_hit else "recovery"
    label = move["title"] + "\n" + ("whole swing + hit area" if full else f"{t:.2f} s  {phase}")
    draw_pose(cv, p, sweep=sweep, hitbox=move["hitbox"] if (in_hit or full) else None,
              label=label, ground_shift=shift, feet_y=feet_of(p, move))
    return cv.img


def main():
    os.makedirs(OUT, exist_ok=True)
    rows = []
    for m in MOVES:
        total = m["startup"] + m["active"] + m["recovery"]
        # the GIF: 30 fps at the real timing, then a short pause
        frames = [frame(m, t / 30) for t in range(int(total * 30) + 1)]
        frames += [frames[-1]] * 12
        frames[0].save(os.path.join(OUT, f"{m['name']}.gif"), save_all=True, append_images=frames[1:],
                       duration=33, loop=0, disposal=2)
        # the sheet row: start, end of wind-up, the whole swing with its hit area, end of hit, recovered
        s, a = m["startup"], m["active"]
        cells = [frame(m, 0.0), frame(m, s * 0.97), frame(m, s + a * 0.5, full=True), frame(m, s + a), frame(m, total)]
        row = Image.new("RGBA", (cells[0].width * len(cells), cells[0].height), (0, 0, 0, 255))
        for i, c in enumerate(cells):
            row.paste(c, (i * c.width, 0))
        rows.append(row)
    sheet = Image.new("RGBA", (rows[0].width, sum(r.height for r in rows)), (0, 0, 0, 255))
    y = 0
    for r in rows:
        sheet.paste(r, (0, y))
        y += r.height
    sheet.save(os.path.join(OUT, "sheet.png"))
    print("wrote", OUT, sheet.size)


if __name__ == "__main__":
    main()
