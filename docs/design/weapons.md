# Weapons

**One weapon (the user's decision, 2026-11-30):** Ren carries one weapon, her longsword (`story/concept/ren-longsword.png`). The depth comes from many attacks and combos with it, not from switching weapons, so the move set is the crucial part. The other three weapons (two-handed sword, twin daggers, spear) and swapping at rest points are dropped. Their notes stay below for reference: their ideas (a heavy slow hit, fast flurries, reach) can become moves of the one sword.
- **The sword is part of her:** sheathed at her left hip in every movement clip; she draws it to attack, keeps it out in a combat stance for a few seconds, then sheathes it (proposal, 2026-11-30).

**Earlier status:** decided 2026-11-27. The user chose:
- four weapons: sword and shield, two-handed sword, twin daggers, spear;
- swapping at rest points;
- each weapon with its own attacks and a trait;
- the identities below, as proposed.

The numbers are starting values, tuned in play. They live in one asset per weapon (`Settings/Player/Weapons/`, D13).

## Rules

- **One weapon at a time.** The player changes it while resting at a rest point, in the rest menu (D14). Dying doesn't open the menu.
- **What changes per weapon:**
  - the forward, up and down attacks (speed, reach, damage);
  - the charged attack (hold Attack);
  - one trait.
- **What stays shared:** parry, ranged shots and healing. Some traits modify them (the shield, the daggers).
- **Starting weapon:** the one-handed sword (the sword and shield until 2026-11-29; the user dropped the shield, which doesn't fit the look).
- **Testing ground:** the other three are on a rack in the combat wing, next to a rest point. Walking past the rack picks them up. How weapons are found in the real game is decided with the areas.

## Sword: the duelist

*Redesigned 2026-11-29 by the user: no shield; a 3-hit combo with weight; rooted while swinging. The combo's shape follows a ChatGPT sketch the user brought (`story/concept/` has the hand-drawn sheets).* Numbers are starting values, tuned on the training dummy.

- **Forward on the ground: a 3-hit combo.** A pause resets to hit 1.

  | Hit | Move | Damage | Wind-up / hit / recovery (s) | Hit area (units) | Movement |
  |---|---|---|---|---|---|
  | 1 | heavy horizontal | 1 | 0.26 / 0.20 / 0.34 | 2.4 × 1.4 in front | lunges 0.9 |
  | 2 | reverse sweep | 1 | 0.16 / 0.20 / 0.44 | 2.4 × 1.6 in front | lunges 0.7 |
  | 3 | rising finisher, like an uppercut | 2 | 0.30 / 0.26 / 0.38 | 2.6 × 2.4 in front, rising | lunges 1.2, strong knockback |

  Hit 1's wind-up is slower on purpose. Pressing Attack at any point of a hit chains the next one. The clips (`sword_combo1–3`, from the user's frame sheet `story/concept/sword-combo-frames.png`) are timed to these numbers.

  *2026-11-29, after playing it:* the user found the combo far too fast and asked for half speed, so every timing doubled (preset v4). A hit now lasts about 0.8 s and the full combo about 2.5 s; before, it was 0.40, 0.40 and 0.47 s. The user also wanted her to lunge rather than stand in place, so the steps grew into lunges (0.9, 0.7 and 1.2 units; were 0.35, 0.25 and 0.6). A lunge starts 40% into the wind-up, is fastest at first and eases out by the end of the hit. It stops short of an enemy in front of her (0.3 units), since she'd otherwise pass through it. The finisher was then made more horizontal (the user: "way too up"): a heavy rising swing from low behind her to head height in front, like an uppercut, with its hit area moved forward (preset v5).

- **Up:** a wide rising swing over her head (the sketch's four beats: weight shift, rise, full sweep up, open follow-through, legs set wide).
- **In the air:** the two-hit air combo (Attack), and single swings up and down.

**The move set, sketched (2026-11-30, the user's list; numbers and details are Claude's proposal).** One weapon means she can swing it two-handed (the user): the ground combo is two-handed. The ground combo here replaces the one in the table above, which is what's in the game until it's rebuilt. polygon sketches with real timing and hit areas are made by `tools/art/attack_sketch.py` (`Logs/art-tests/attack-sketch/`: `sheet.png` and one GIF per move). Agree on them, then build the mechanics, then animate them in PixelLab.

| Move | Input | The swing | Wind-up / hit / recovery (s) | Hit area (units, from the feet) | Movement |
|---|---|---|---|---|---|
| Ground 1 | Attack on the ground | two-handed: she lunges in and chops from high overhead down to low in front | 0.24 / 0.13 / 0.27 (20% faster than first sketched, the user, 2026-11-30; the hit starts with the slash, 2026-12-01) | (0.95, 1.25), 1.3 × 2.5 | lunges 0.9 |
| Ground 2 | Attack again | two-handed, from that low position: a rising slash, low behind, under and up in front | 0.13 / 0.16 / 0.35 (20% faster, the same) | (0.8, 1.3), 1.6 × 2.6 | lunges 0.7 |
| Ground 3 | Attack again | one-handed, left hand (the user, 2026-11-30; motion in `tools/art/spin_sketch.py`): hit 2's rising arc carries on over her shoulder until the blade hangs behind it, and her right hand lets go there; her left holds the end of the hilt. Her right foot plants as the pivot and her left leg strides out in front while the sword stays back, loaded. Then a full-body swing like a baseball bat, firing in order (hips, shoulders, arm, the blade last): one full turn to her left round her right foot, the blade sweeping a flat circle at chest height (toward the camera, out in front for the hit, behind her) and slowing on its own behind her on her left. Loose: her body drives the sword and never brakes it. Then her right hand returns to the grip, in guard. That is the design; for now the game uses the best take so far (the user, 2026-11-30): a one-handed spin whose sweep crosses her front and wraps behind her back (`hit3_backhand` in `tools/art/hero.json`). Earlier takes with a left-to-right sweep are kept there as candidates for an attack of their own. | 0.34 / 0.24 / 0.50 (the recovery includes her return to guard) | (0.25, 1.2), 2.9 × 0.8: the blade's sweep at chest height, 1.7 in front and 1.2 behind | lunges 1.8 (the user, 2026-12-01: she spun almost in place; the reach comes from the lunge, not a bigger box) |
| Up | Up + Attack on the ground | she turns to face the camera, legs set wide sideways (so she sits lower); the sword in her right hand sweeps a fan over her head, from her right (screen left) to her left, then she flows into a side-on lunge (in the game since 2026-11-30, `sword_up`) | 0.16 / 0.18 / 0.28 | (0.2, 1.8), 2.6 × 1.8: above her, both sides; drawn facing the camera, so neither the clip nor the box mirrors when she faces left: the sword stays in her right hand (the user, 2026-12-02; `sword_up_left`) | none |
| Crouch | Down + Attack on the ground | from her crouch she flips the sword into a reverse grip in her right hand, blade pointing back and down from her fist, and sweeps it flat along the ground from behind her to in front (the user, 2026-12-02; `sword_crouch`; it was a normal-grip sweep rising to two o'clock) | 0.20 / 0.10 / 0.33 (it was 0.07 / 0.10 / 0.20; the user, 2026-12-02: "very fast and basically op". Now as long as a combo hit, its windup the blade swinging back over four frames) | (0.3, 0.3), 2.6 × 0.6: the drawn sweep, from 1 behind her to 1.6 in front, floor to shin | none |
| Down (air) | Down + Attack in the air | she turns her chest to the camera, draws with her right hand and slashes once in a crescent under her boots, from her left (the screen's right) to her right; not a plunge (the user, 2026-12-02; `sword_down`, `sword_down_left` facing left) | 0.08 / 0.08 / 0.16: the hit is out only while the crescent is drawn, so it takes timing | (0.33, −0.33), 2.35 × 1.25 below her knees, not mirrored | a hit on an enemy, a shot or spikes bounces her up 2.5, once per slash; the bounce counts as a fresh jump from the ground, giving back her double jump, air dash and air combo (the user, 2026-12-02) |
| Charged | hold Attack after a hit, release when full (0.6 s) | an overhead vertical slash (the user, 2026-12-02, from their reference sheet; take A seed 11): while charging she lifts the sword in both hands over her head and holds it (`sword_charge_raise`, `sword_charge`); on release it comes down at once in one huge crescent from over her head to the floor in front, and she follows through into a deep lunge (`sword_heavy`) | 0 / 0.30 / 0.40: the hit starts on the release and lasts while the crescent is drawn | the crescent, cut from its frames (D23): from over her head down to the floor in front | none |
| Air 1 | Attack in the air | she draws from her left hip into a crescent from over her shoulder to the front, then holds the arm out (the user picked take E of the examples, 2026-12-02; `sword_air_combo1`) | 0.08 / 0.12 / 0.20 | (0.6, 1.575), 2.2 × 0.85: the crescent's bulk, 0.5 behind to 1.7 in front, 1.15 to 2 up (head height) | her jump is cut; she nearly hangs: 2% of her forward speed and 1% of her top fall speed (about 0.24 units/s) |
| Air 2 | Attack again | the blade loops back over her head and down in a wide sweep in front, ending low by her hip, three-quarter to the camera (`sword_air_combo2`) | 0.08 / 0.16 / 0.24 | (0.3, 1.15), 2.7 × 1.7: the loop goes all round her, 1 behind to 1.7 in front, 0.3 to 2 up | still held; when it ends she carries on at 90% of the forward speed she came in with, then moves and falls normally |

**Next, decided by the user (2026-12-01):**
- **The downward attack bounces her off enemies** ("crucial for a good metroidvania"): Down + Attack in the air, a downward slash whose hit below her bounces her up, so she can chain bounces and cross hazards. The code already has a bounce for the spear's down thrust (`downHitBounces`, `TryBounce`, `bounceHeight`); the sword gets it, with its own clip, the slash drawn below her feet.
- **The air combo is two hits**, not the three sketched above: a normal two-hit combo in mid-air. Built 2026-12-02 (Air 1 and 2 above).

**Hit areas match the drawing** (the user, 2026-12-01: "hitboxes should match what it hits"). Every hit area above was measured on the frames its clip shows during the hit: the box covers the blade and its slash, and no more (preset v11). The single swing in the air is (0.6, 1.05), 1.3 × 1.5, and the charged release the same box a little taller (its slash reaches the same). Reach comes from lunges, not from boxes. Still wrong: the air up attack borrows the ground fan's clip, so it hits while she's still drawing; it needs its own clip.

- **The air combo holds her in the air** (the user, 2026-12-02). First a full stop ("it should cancel out jump... straight up suspended in that animation"); after playing it, the user found that overkill, and she fell straight down after it. Then half her forward speed and 15% of her fall speed, then 2% of her fall speed, then 50% of her speed after it. Now (the user: "air attack mostly suspends but not completely still but close, and after... you don't directly fall vertically"): the first hit cuts her jump's rise; through the combo she drifts at 2% of the forward speed she came in with (`airComboMomentum` 0.02) and sinks at 1% of her top fall speed (`airComboFallShare` 0.01, about 0.24 units/s); when it ends she carries on at 90% of the forward speed she came in with (`airComboExitMomentum` 0.9; the user's aim: a running jump over spikes with the combo at its top still clears them, as a plain jump does), and from there moves and falls normally (air deceleration then slows her as usual when no direction is held). Knockback still moves her and ends the hold. **One air combo per jump** ("spamming it is impossible"): after it, Attack in the air does nothing until she lands, touches a wall (Claude's reading: a new jump) or bounces off a down slash (the user, 2026-12-02: a bounce counts as a fresh jump from the ground). A double jump gives it back too (the user, 2026-12-02: "it refreshes of course"). Up and Down in the air are their own moves and still work, and don't hold her.
- **The up attack faces the camera**, so it's symmetric: it hits on both sides above her, whichever way she faces.
- **The crouch attack** keeps her standing-height body (the crouch is a pose only), unless the user wants it to duck.
- **Charged:** the overhead slash (the Charged row above), 3 damage and 3 posture, charged by holding Attack after any hit. It replaced a small slash mostly behind her (the user, 2026-12-02: "really low payoff, small hitbox"). Whether its numbers change too (damage, posture, the 0.6 s charge) is open, the user's call after playing it.
- **Trait:** a blade made for parrying: the perfect-block window is 0.2 s instead of 0.15. Blocking softens hits like any weapon (the shield's full block is gone).

## Two-handed sword: slow and heavy

- Swing: 0.5 s, reach 2.4, a taller arc, 2 damage. The player moves at half speed while swinging.
- Charged: a heavy swing, 5 damage, with a taller hitbox. It takes 0.9 s to charge.
- **Trait:** every hit is heavy, so normal swings break armour (the Armoured's front).

## Twin daggers: fast and mobile

- Swing: 0.18 s, reach 1.3, 1 damage. Full speed while attacking.
- Charged: a dash-strike. It carries the player 4 units forward and hits everything on the way for 2 damage. The damage is my default.
- **Trait:** hits fill the shot meter twice as fast.

## Spear: reach

- Thrust: 0.35 s, reach 3.0, narrow, 1 damage. The up and down thrusts are long too.
- Charged: a lunge thrust that carries the player 3 units forward, for 3 damage. The damage is my default.
- **Trait:** a down thrust that touches an enemy, a shot or spikes bounces the player up, about 2.5 units (my default height). It doesn't hurt the player, so the spear can cross spike floors.
