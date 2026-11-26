---
name: new-ability
description: Add a player ability to Shattered Age (dash, wall jump, double jump, down slam, later ones), from the agreed spec through unlocking, the behaviour component or controller change, input, settings asset, the testing-ground room with its pickup and obstacles, PlayMode tests and a live check. Use when building or changing a player ability or movement mechanic, or when the user asks for a new one.
---

# New ability

The reference is dash:
- `Scripts/Player/PlayerDash.cs` and `PlayerDashSettings.cs`;
- `PlayerAbilities`, `AbilityId` and `GameSession` unlocks;
- `AbilityPickup`;
- `TestingGroundBuilder.BuildDashRoom`;
- `AbilityTests`.

Use `metroidvania-design` for what the ability should do, `architecture` for the rules, and `playmode-test` and `verify` for the checks.

## 1. Spec first

- Every ability gets an entry in `docs/design/abilities.md` (template in `metroidvania-design`) before any code: input, numbers, what it opens, combat use, combos, where it's taught, feedback.
- Ask the user only the one or two choices that change how it plays (for dash: invulnerable or not). Record their answers in the entry.
- Work out the new reach from `metrics` (jump about 3.0 high and 6 across; dash 5). Note it in the entry, because rooms are built from it.

## 2. Unlocking

- Add the ability to `Core/AbilityId.cs`, **at the end** (saves store names; never renumber).
- Gate the behaviour on `PlayerAbilities.Has(AbilityId.X)`. With a `GameSession` the session's unlocks count; without one (sandbox, tests) the component's own list counts.
- The debug menu toggles and the HUD's ability line iterate the enum, so they need no change.
- The builder's `AddMissingPlayerRoomParts` gives the prefab's `PlayerAbilities` every ability for the no-session case. It only does this when it first adds the component, so for a new ability on an existing prefab, add it to the list there as well.

## 3. Where the behaviour goes

- **Bursts that take over movement (dash, down slam; both built):** a separate `sealed` component `Player<Name>` with a `Player<Name>Settings` asset. Copy `PlayerDash`, or `PlayerDownSlam` for one that ends on landing:
  - Intent `Press<Name>()` with a short buffer; logic in `FixedUpdate`.
  - Drive the body with `PlayerController2D.BeginOverride(velocity)` and `EndOverride(exitVelocity)`. While overridden there's no gravity, input is ignored, `IsControlLocked` is true (no attack or heal), and a jump press stays buffered.
  - End on a timer counted in physics steps. Treat under half a step left as done (`timer <= dt * 0.5f`); float rounding otherwise adds a whole extra step, about 0.56 units on dash.
  - Leave a sensible exit velocity (dash leaves run speed in its direction).
  - Stop on `Health.Damaged`, so knockback or the hazard return takes over.
  - Don't start while dead, control-locked or attacking.
- **Jump-family abilities (wall jump, double jump; built):** they change which jump happens when Jump is pressed, so they live in `PlayerController2D`'s jump logic, gated by `PlayerAbilities`. Copy them:
  - The priority is ground jump (or coyote), then wall jump, then air jump.
  - The jump buffer feeds ground and wall jumps only; air jumps need a fresh press.
  - Their numbers are sections of `PlayerMovementSettings`.
  - `UpdateWall` runs after `UpdateGrounded` each step; wall state (`IsOnWall`, `WallSide`) refills air jumps, and `PlayerDash` reads `WallSide` to refill the air dash.
  - Test both feel claims ("single wall slower than zigzag") with two players side by side in one test.
- **Invulnerability:** use `Health.MakeInvulnerable(seconds)`. Hazards ignore it on purpose. `HitFlash` already blinks the player while invulnerable.
- **Refills:** air uses refill on landing. Expose `Refill...()` for other triggers, such as wall contact.

## 4. Input

- Wire the action in `PlayerInputReader` only (D1). The `Gameplay` map already has Dash. When two abilities share a button (Down + Dash in the air slams), the reader picks one, checking `PlayerAbilities`, as in `PressDashOrSlam`. For a new action, edit `Input/GameControls.inputactions` as JSON:
  - copy an existing action block and its bindings;
  - give every new id a fresh GUID;
  - keep the file's CRLF line endings;
  - check that the JSON still parses.
- Don't edit the actions file while the user is in play mode. After any change, the open editor logs a burst of Input System errors once ("Binding index out of range", a NullReferenceException on `Mouse/position`); they're gone on the next run.
- Current keys: Jump K or Space; Attack J; Dash Left Shift; Interact E; Heal Q. Ask the user before taking a key.

## 5. Settings and prefab

- Add `Ensure<Name>Settings()` to `TestingGroundBuilder`, next to the dash one; the asset goes in `Settings/Player/`.
- In `AddMissingPlayerRoomParts`, add the component and assign its settings if missing.
- Add the component with default settings to `TestWorld.CreatePlayer`, and expose it on `TestPlayer`.

## 6. Testing-ground room

- Name it `TestingGround_<Ability>`. Build it with `BuildRoom` and a `Build<Ability>Room(RoomBuild r)` method, and add it to `Build()`'s scene list.
- Add a door in `BuildMovementWing`, in the next free slot (x = 16, 22, 28), with a matching `from-<ability>` spawn.
- **Contents:**
  - the pickup (`r.Pickup(x, AbilityId.X)`) right after the entrance;
  - then the obstacles it opens, sized from the spec's reach numbers: the first one forgiving, the second a challenge;
  - hazards under every place a miss lands, built with `Shell(..., floorGaps)` plus `r.Pit(left, right)`, so failing returns the player to safe ground;
  - a way back that works with the ability, and no softlocks.
- Rebuild in the live editor (`script eval` calling `TestingGroundBuilder.Build()`), but only when play mode is stopped and the open scene isn't dirty.

## 7. Tests

In `AbilityTests` (or `<Ability>Tests` once that file gets long), built with `TestWorld`. Cover:
- the main number against settings, with a tolerance (dash: distance covered, height kept);
- the held direction, and facing;
- limits and refills (per air time, cooldown);
- that it needs the ability: `player.Abilities.SetWithoutSession(id, false)`;
- walls and ceilings stop it;
- its interaction with damage (invulnerability, cancel on hit), and that hazards still hurt;
- unlocking through a pickup with a `GameSession`.

## 8. Live check

- Use the `verify` skill. Check `editor status` first; if `playMode` isn't `stopped`, the user is playing, so don't run tests, builders or play mode.
- Jumps followed by dashes are too fast to drive from separate CLI calls. Run the whole sequence as a coroutine inside the game. `script eval` accepts a local iterator function: `System.Collections.IEnumerator Run() { ... yield return new UnityEngine.WaitForFixedUpdate(); ... } p.StartCoroutine(Run());`.
- Capture the moment with an async `job wait` on the ability's state (for example `IsDashing`) with `--on-met capture`.
- Walk the room for real: pickup, the first obstacle, then the way back.

## 9. Record

- Update `abilities.md` (status: built, any tuning changes), `docs/design/testing-ground.md`, and `metroidvania-design`'s level-design numbers if reach changed.
- Update the Player section of `systems.md`.
