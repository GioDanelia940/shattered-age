# Abilities

One entry per ability, in the order the player gets them. Numbers are *starting values*: they go into a settings asset and get tuned by playing. Reach figures come from the current movement tuning (`metroidvania-design`): run 7.2 units/s, a full jump about 3.0 units high and about 4.8 units across at top speed (6 before the run slowed from 9 to 7.2 on 2026-11-29; the ability rooms' gaps were sized for 6 and need re-checking).

Already built: run, variable jump, coyote time, jump buffer, the directional melee attack (forward, up, down in the air), and healing.

**Status:** decided 2026-11-26. The user made the four marked choices; the rest are starting values.

## What's next (the user's direction, 2026-11-29)

The game has movement mechanics and abilities, and the abilities include combat moves: an air launcher, air moves, a downward slash from the air, and so forth. Each prime's core gives one (`story/premise.md`).

Already built from that family: the down attack in the air, the spear's bouncing down thrust, and the down slam. The full list is still to be chosen: Claude can propose candidates for the user to pick from. Each one gets tried on the training dummy in the combat wing.

## Testing ground

- Unlock state lives in `GameSession` (saved later with D8).
- Each ability has a room off the movement wing, with its pickup and the obstacles it opens.
- The debug menu can grant or remove any ability.

## Dash: a quick horizontal burst

*Built 2026-11-26* (`PlayerDash`, tuned in `Settings/Player/PlayerDashSettings.asset`). Its room is `TestingGround_Dash`, off the movement wing.

- **Input:** Dash (Left Shift; right trigger on a gamepad). Jump is on K or Space.
- **Numbers:**
  - 4 units in 0.225 s (about 18 units/s), with gravity off during the burst (the user, 2026-12-02: first 20% shorter and 20% slower, 4 units at 22 units/s, then 20% slower again, "way too overpowered"; it was 5 units at 28 units/s);
  - 0.8 s cooldown from the end of a dash, so at most about one a second (the user, 2026-12-02: "we shouldn't be able to spam so often"; it was 0.4 s);
  - one dash per jump in the air, refilled on landing, on touching a wall, and by a down-attack bounce (a fresh jump, the user, 2026-12-02).
- **Opens:** gaps of 6–8 units, too wide for a jump alone (a running jump carries about 4.8); long runs of floor spikes.
- **Combat use:** repositioning and escaping. The dash is a dodge (user's choice): the player is invulnerable for its first 0.15 s, so they can dash through attacks and enemies. Hazards still hurt: spikes ignore every invulnerability window and always send the player back to safe ground.
- **Combos:** a running jump plus a dash at the top carries about 8.8 units (the dash holds her height while it runs), so the dash room's 7-unit pit is comfortable and its 8-unit one is tight.
- **Taught in:** the dash room. Its first gap is too wide to jump, with safe ground below.
- **Feedback:** a short afterimage trail (placeholder) and a whoosh later.

## Walk: the slow pace

*Built 2026-11-29* from the user's spec: running is the default; holding Walk (Left Ctrl) or tilting the stick only a little walks, at 2 units/s (`walkSpeed`; a tilt under `walkTiltThreshold`, 0.6, walks). Walking never turns into a sprint. Its clip is `walk` (16 fps, matched to the speed). Tests: `WalkTests`. Walking is silent (2026-12-02): enemies that hear (the Husk's `Senses`) hear her run, dash and land, but not walk, so walking is how she sneaks up on them (`PlayerNoise`; tests: `NoiseTests`).

## Slide: drop low while running

*Built 2026-11-30*, the user's request. Available from the start (the user's choice).
- **Input:** Down while running (at least 60% of run speed). Down standing still is still the crouch; walking never slides.
- **Numbers:** starts at 12 units/s (or her own speed if faster) and slows evenly to 4 over 0.45 s, about 3.6 units. 0.2 s before the next.
- **Low body (the user's choice):** her body drops from 1.9 to 0.9 units, so she fits through gaps about 1 unit high, and high attacks and shots pass over her.
- **Low ceilings:** if the slide ends under something too low to stand in, she stays low and crawls (2 units/s, move input) until she can stand. Jump does nothing there.
- **Ends** at the end of its burst, by jumping out (on open ground), sliding off a ledge, dashing, attacking or getting hit. Sprinting stops for it.
- **Opens:** low gaps: shortcuts, secrets, ducking under attacks.
- **Clip:** `slide`, PixelLab from her mid-run frame. Crawling holds its last frame for now.
- **Tests:** `SlideTests`.

## Crouch and look up

*Built 2026-11-30*, the user's request. Not an unlock; she always can.
- **Input:** standing still on the ground, hold Down (S) to crouch or Up (W) to look up. Down + Jump still drops through platforms, Up/Down + Attack still aims, and Down + Dash in the air still slams.
- **Camera:** after 0.35 s of holding, the camera pans 4 units down or up, and comes back when she stops (`PlayerLook`).
- **Ends** when she moves, jumps, attacks, charges, blocks, heals or gets knocked about.
- **Crouching is a pose only:** her hitbox doesn't shrink, so she can't duck under shots. That would be a gameplay mechanic for the user to decide.
- **Clips:** `crouch` and `look_up`, PixelLab from the base frame.
- **Tests:** `PlayerLookTests`.

## Sprint: running turns into a faster sprint

**Off since 2026-12-02** (the user: "deactivate sprint all together, we might archive that feature"): the builder takes `PlayerSprint` off the player, so running never turns into a sprint. Its code, settings and tests stay until the user decides whether to archive it.

*Built 2026-11-29* (`PlayerSprint`, tuned in `Settings/Player/PlayerSprintSettings.asset`), from the user's spec. No room or pickup yet: the user wants only her on the plain stage for now. Unlock it with the debug menu.

- **Input:** none of its own. Running is the default movement; sprint is an unlockable upgrade of it.
- **Numbers:**
  - before it's unlocked, running never turns into a sprint;
  - once unlocked, it starts after 2 s of unbroken running on the ground, or at once when a dash ends with its direction still held;
  - top speed ×1.5 while sprinting (7.2 → 10.8 units/s; it was 9 → 13.5 until the run slowed on 2026-11-29).
- **Ends** when she lets go, turns round, stops against something (she has to actually move; pushing on a wall doesn't count), attacks, charges, blocks, heals, dashes or gets hit. The 2 s count starts over. A jump keeps it, so she carries the speed through the air.
- **Opens:** longer jumps from the sprint speed (not measured yet); later, timed runs and chases.
- **Animation:** its own hand-drawn clip, `sprint` (22 fps), over the run (16 fps). How fast a clip plays is its fps in `tools/art/hero.json`, apart from the movement numbers.
- **Tests:** `SprintTests`, plus the sprint state in `PlayerAnimatorTests`.

## Wall jump: stick to walls, slide down them and kick off them

*Built 2026-11-26* (in `PlayerController2D`, tuned in the Wall Jump section of `PlayerMovementSettings`). Its room is `TestingGround_WallJump`.

**Where it comes from (the user, 2026-11-30):** clinging to walls is a gift of her porcelain transformation. As her hands turn porcelain-like they become sticky, almost adhesive, so she can hold on to sheer stone. So it unlocks with a transformation stage, not as a found item, and like every gain it costs her something human. What she loses with it, and which stage or prime brings it, is still open (`story/premise.md`, `story/areas.md`).
- **Its art is a placeholder:** the current wall slide (one hand flat on the wall, one boot braced) shows her human. Once the transformation art exists, the clinging hand should show the porcelain change.

- **Input:** Jump while on a wall.
- **Sticking** (the user's direction, 2026-11-26, replacing their earlier "two walls only" choice):
  - Touching a wall in the air sticks to it automatically: the player stops, hangs for 0.12 s, then slides down at up to 3 units/s.
  - They don't need to hold toward the wall to stay on it; pressing away for 0.12 s lets go.
  - The player faces away from the wall, ready to kick off.
- **Numbers:**
  - The kick-off sends the player away at 9 units/s, at full jump speed upward.
  - Steering is locked for 0.1 s after a kick-off, and the wall can't be re-grabbed for 0.15 s.
  - Being on a wall refills the air dash and the air jump.
- **Climbing:**
  - Zigzagging between two facing walls is the easy, fast way up: about 3 units per kick.
  - A single wall can be climbed too, but it's slower and needs steering straight back after each kick: past 7 units in 4 s, against at least 1.5 times that for two walls (both checked by tests).
- **Opens:** anything taller than a jump (about 3 units) that has a wall: shafts, cliffs, tall ledges beside walls.
- **Combat use:** escaping upward and attacking from walls.
- **Combos:** dash off a wall across a gap.
- **Taught in:** the wall-jump room: a shaft to zigzag up (fast) to a top ledge with a rest point, plus a single-wall climb on the room's left wall to a ledge at 18.
- **Feedback:** dust while sliding, a puff at the kick-off.

## Double jump: a second jump in mid-air

*Built 2026-11-26* (in `PlayerController2D`, Double Jump section of `PlayerMovementSettings`). Its room is `TestingGround_DoubleJump`.

- **Input:** Jump again in the air.
- **Numbers:**
  - One extra jump per time in the air, refilled on landing, on touching a wall, and by a down-attack bounce (it counts as a fresh jump from the ground, the user, 2026-12-02).
  - Releasing early cuts it short, like the normal jump.
  - Full jump height, about 3 units (user's choice), for about 6 units of total reach.
- **Opens:** ledges of about 3.5–5.5 units (out of reach today) and higher routes in old rooms. It overlaps wall jump a little; wall jump still owns tall shafts.
- **Combat use:** dodging over ground attacks; staying in the air to keep using the down attack.
- **Combos:** jump, double jump and dash for the longest reach.
- **Taught in:** the double-jump room: a step 5 units tall (one jump reaches about 3), then a platform at 9 that only a double jump from the step reaches.
- **Feedback:** a small burst under the feet.

## Down slam: plunge straight down

*Built 2026-11-26* (`PlayerDownSlam`, tuned in `Settings/Player/PlayerDownSlamSettings.asset`). Its room is `TestingGround_DownSlam`. Weak floors are `WeakFloor` blocks: Ground layer, 1 HP, and they stay broken.

- **Input:** Down + Dash in the air (user's choice): the dash button plunges while Down is held in the air.
- **Numbers:**
  - The plunge falls at 30 units/s and can't be steered.
  - On landing it deals 2 damage to what's below, in an area 3 units wide.
  - It breaks weak floors.
  - 0.2 s recovery after landing.
- **Opens:** weak floors, leading to routes down and secrets; heavy pressure plates later.
- **Combat use:** a big hit from above, and a quick way down out of trouble.
- **Combos:** double jump for height, then slam for more force (later, damage could grow with fall height).
- **Taught in:** the down-slam room: steps up to a deck over a closed chamber, with part of the deck a weak floor. A Crawler waits inside, and a step under the hole is the way back up.
- **Feedback:** screen shake and a dust ring on landing.

## Memory sight: see the past held in things

*Concept decided by the user 2026-11-29; the details are Claude's proposal. Not built.* Story context: `story/premise.md` and `story/areas.md`.

- **The idea (the user's):**
  - in metroidvania fashion, some things in the world hold a memory she can only see once she has this ability;
  - seeing it flashes out lore;
  - it also opens new areas.
- **Proposed source:** the City of Preservation's core. Its people kept everything, so the past soaks every object there. It's the ability's first and richest area.
- **Proposed in play:**
  - Before she has it, a memory-holding thing looks ordinary.
  - With it, the thing gives off a faint shimmer, and Interact shows the memory (the interact prompt reads "Remember"). Pale porcelain-white figures replay a moment where it happened, a few seconds long, while the room around them stays as it is now.
  - **Lore:** what the people did and said there, shown as it happened, never explained.
  - **Opening areas:**
    - a memory shows the place as it was: a collapsed bridge stands whole for as long as the memory lasts, so she can cross;
    - a figure in the memory walks through a door that has since been bricked up, which shows where the hidden passage is;
    - a memory of the key, the lever or the password is how she learns to open the way now.
  - **Once seen, stays seen:** a memory that opened something leaves the way open (saved per room, like broken walls).
- **The irony** (Claude's note): she can read everyone's past except her own, which is fading. Her own flashbacks could use the same look, so the player sees the contrast. Some of her own memories could be found this way, in objects from her past, so the ability that erodes her memory is also how she finds it again. That ties memory sight to the true ending.
- **Feedback:** a soft chime, the porcelain ring, as a memory surfaces; the shimmer on memory-holding things only once she has the ability.
- **Testing ground:** a memory room off the world wing, with one lore memory, one bridge that stands only inside its memory, and one bricked-up door that a memory reveals.
