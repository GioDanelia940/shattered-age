# Weapons

**Status:** decided 2026-11-27. The user chose:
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
- **In the air:** single swings, forward, up and down. Air combos come with the air abilities.
- **Charged:** a heavy swing (3 damage, 1.5 times the reach), charged by holding Attack after any hit.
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
