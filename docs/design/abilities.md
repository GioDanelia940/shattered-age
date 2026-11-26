# Abilities

One entry per ability, in the order the player gets them. Numbers are *starting values*: they go into a settings asset and get tuned by playing. Reach figures come from the current movement tuning (`metroidvania-design`): run 9 units/s, a full jump about 3.0 units high and about 6 units across at top speed.

Already built: run, variable jump, coyote time, jump buffer, the directional melee attack (forward, up, down in the air), and healing.

**Status:** decided 2026-11-26. The user made the four marked choices; the rest are starting values.

## Testing ground

- Unlock state lives in `GameSession` (saved later with D8).
- Each ability has a room off the movement wing, with its pickup and the obstacles it opens.
- The debug menu can grant or remove any ability.

## Dash: a quick horizontal burst

*Built 2026-11-26* (`PlayerDash`, tuned in `Settings/Player/PlayerDashSettings.asset`). Its room is `TestingGround_Dash`, off the movement wing.

- **Input:** Dash (Left Shift; right trigger on a gamepad). Jump is on K or Space.
- **Numbers:**
  - 5 units in 0.18 s (about 28 units/s), with gravity off during the burst;
  - 0.4 s cooldown;
  - one dash per jump in the air, refilled on landing (and on touching a wall once wall jump exists).
- **Opens:** gaps of 7–9 units, too wide for a jump alone (about 6); long runs of floor spikes.
- **Combat use:** repositioning and escaping. The dash is a dodge (user's choice): the player is invulnerable for its first 0.15 s, so they can dash through attacks and enemies. Hazards still hurt: spikes ignore every invulnerability window and always send the player back to safe ground.
- **Combos:** a jump plus a dash at the top carries about 9.4 units, so gaps up to 8 are comfortable.
- **Taught in:** the dash room. Its first gap is too wide to jump, with safe ground below.
- **Feedback:** a short afterimage trail (placeholder) and a whoosh later.

## Wall jump: slide down walls and kick off them

- **Input:** Jump while sliding on a wall.
- **Numbers:**
  - Pressing toward a wall in the air slides you down it at 3 units/s at most.
  - The kick-off sends you away from the wall at 9 units/s, at full jump speed upward.
  - Steering is locked for 0.15 s after the kick-off so you clear the wall.
  - Touching a wall refills the air dash.
- **Opens:** vertical shafts taller than about 3 units (a jump's limit), built with two facing walls.
- **Two walls to zigzag** (user's choice): a single wall can't be climbed. After kicking off one wall, the player can only wall-jump again from a wall on the other side, until they land.
- **Combat use:** escaping upward and attacking from walls.
- **Combos:** dash off a wall across a gap.
- **Taught in:** the wall-jump room, a shaft with the exit at the top.
- **Feedback:** dust while sliding, a puff at the kick-off.

## Double jump: a second jump in mid-air

- **Input:** Jump again in the air.
- **Numbers:**
  - One extra jump per time in the air, refilled on landing and on touching a wall.
  - Releasing early cuts it short, like the normal jump.
  - Full jump height, about 3 units (user's choice), for about 6 units of total reach.
- **Opens:** ledges of about 3.5–5.5 units (out of reach today) and higher routes in old rooms. It overlaps wall jump a little; wall jump still owns tall shafts.
- **Combat use:** dodging over ground attacks; staying in the air to keep using the down attack.
- **Combos:** jump, double jump and dash for the longest reach.
- **Taught in:** the double-jump room, with a ledge too high for one jump.
- **Feedback:** a small burst under the feet.

## Down slam: plunge straight down

- **Input:** Down + Dash in the air (user's choice): the dash button plunges while Down is held in the air.
- **Numbers:**
  - The plunge falls at 30 units/s and can't be steered.
  - On landing it deals 2 damage to what's below, in an area 3 units wide.
  - It breaks weak floors.
  - 0.2 s recovery after landing.
- **Opens:** weak floors, leading to routes down and secrets; heavy pressure plates later.
- **Combat use:** a big hit from above, and a quick way down out of trouble.
- **Combos:** double jump for height, then slam for more force (later, damage could grow with fall height).
- **Taught in:** the down-slam room, which has a weak floor over the way on.
- **Feedback:** screen shake and a dust ring on landing.
