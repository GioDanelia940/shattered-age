---
name: new-enemy
description: Add a new enemy type to Shattered Age, from a design brief through the behaviour component, generated placeholder prefab and sandbox placement to PlayMode tests and a live check. Use when the user asks for a new enemy, an enemy variant or a new enemy behaviour (walker, flyer, shooter, charger and so on), or wants to change how an existing enemy moves, attacks or reacts to hits.
---

# New enemy

The reference is the Crawler:
- `Scripts/Enemies/PatrolWalker.cs` for the behaviour;
- `SandboxBuilder.EnsureCrawlerPrefab` for the prefab;
- `CreateWalker` and the `Walker_*` tests in `CombatTests.cs`.

Use the `architecture` skill for the rules, `playmode-test` for tests, and `metroidvania-design` for the enemy's role.

## 1. Agree on a brief

Unless the user already specified the enemy, propose this brief and confirm it before building:
- **Role:** the one idea it adds (see the enemy roles in `metroidvania-design`).
- **Movement:** pattern, speed, and what it reacts to (walls, ledges, the player in range).
- **Threat:** contact damage only, or an attack with windup, active and recovery timings, plus damage.
- **When hit:** knockback, stun, or armour (no reaction); health measured in hits. The player's swing currently deals 1.
- **Death and test spot:** how it dies, and where in the sandbox it goes.

## 2. Reuse or new code

- **Same behaviour, different numbers or looks:** make another prefab of the existing component. No new code.
- **New behaviour:** write a new `sealed` component in `Scripts/Enemies/`, named for the behaviour (like `PatrolWalker`), one behaviour per component.
- **Shared pieces:** building blocks both player and enemies will use (projectiles, hitboxes) go in Combat, not Enemies.

## 3. Behaviour component

Copy `PatrolWalker`'s shape:
- **Attributes:** `[RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(Health))]`, `[DisallowMultipleComponent]`.
- **Hits and death:**
  - Subscribe to `Health.Damaged` and `Died` in `OnEnable`; unsubscribe in `OnDisable`.
  - In `OnDamaged`: knock it back away from `hit.HorizontalDirectionFrom(body.position, -Direction)` and start a stun timer.
  - In `OnDied`: zero the velocity, set `body.simulated = false`, and `Destroy` after a short delay.
- **Movement:** in `FixedUpdate`, through `body.linearVelocity`. Do nothing while dead or stunned.
- **Sensing the world:** raycasts against a serialized `groundLayers` mask. For a wall, check the hit normal; for a ledge, probe ahead and down.
- **Sensing the player:** a physics query on a serialized Player mask, such as `OverlapCircle` for range plus a raycast against ground for line of sight. Never reference Player types (`systems.md`).
- **Attacks:**
  - Second reference: `Lunger` (the Charger). It adds an attack to a `PatrolWalker` through the walker's `Paused`, `IsStunned` and `PathBlockedAhead` hooks, rather than copying its patrol.
  - A phase enum (Idle, Windup, Active, Recovery) advanced in `FixedUpdate`, like `PlayerCombat` and `Lunger`. End each timed phase when under half a step is left (`timer <= dt * 0.5f`).
  - The placeholder telegraph is a bright child sprite (inactive) that the behaviour turns on during the windup.
  - A visible telegraph during Windup.
  - Hits through `Physics2D.OverlapBox` with the Player mask and `new DamageInfo(damage, sourcePosition, gameObject)`, once per attack (a `HashSet<Health>`, as in `PlayerCombat`).
  - Projectiles get their own component on layer EnemyHitbox (11), which collides only with Player.
- **Facing:** mirror the `visual` child's `localScale.x`.
- **Tuning:** per-prefab `[SerializeField]` fields with tooltips and units (D2). If several enemy types end up sharing numbers, propose a settings asset.
- **Test hooks:** properties or `Configure(...)` for masks and numbers, like `PatrolWalker.GroundLayers`.
- **Bigger AI** (many states, phases): start with an enum and a switch. A state-machine framework needs an architecture decision first.

## 4. Placeholder prefab (generated)

Add `Ensure<Name>Prefab(Sprite square)`, mirroring `EnsureCrawlerPrefab` (in `Editor/SandboxBuilder.cs`) or `EnsureChargerPrefab` (in `Editor/TestingGroundBuilder.cs`, where new enemies go). Place it in a room with a `RoomBuild` method like `r.Charger(name, feet)`, which loads the prefab by path and sets its `PersistentId`. The prefab needs:
- **Root:** on the Enemy layer.
- **`Rigidbody2D`:** `gravityScale` 4 for walkers (0 for flyers), `freezeRotation`, `Interpolate`.
- **Body collider:** pivot at the feet, so the offset y is half the height.
- **Health:** `Health.Configure(hp, 0f)`. Enemies usually have no invulnerability.
- **`Visual` child:** `SpriteRenderer`s on the `Characters` sorting layer, a placeholder colour distinct from other enemies and readable against the ground and platform colours, plus a small facing marker.
- **`ContactDamage`:** `TargetLayers = LayerMask.GetMask("Player")`, with `area` set to the body collider. Private fields are set through `SerializedObject`, as the Crawler's are.
- **`HitFlash`.**
- **Core loop parts:** `CurrencyReward` (its amount is the enemy's value), `PersistentId` and `StayDefeatedUntilRest` (`Permanent` for bosses). Placed instances need unique ids. The testing-ground builder's `RoomBuild.Enemy` sets "<room>/<name>"; follow that.
- **The behaviour component,** with its masks (`LayerMask.GetMask("Ground", "OneWayPlatform")`) and the `visual` reference.
- **Save to:** `Prefabs/Enemies/<Name>.prefab`.

The builder keeps prefabs that already exist. After changing the `Ensure…` method, delete the prefab so it regenerates.

Place it in `BuildSandboxScene` with `PlaceEnemy`, at a spot that shows off its behaviour. Keep the player's start, (0, 0), clear. Then rebuild the sandbox (step 5 of `verify`).

Enemies collide with ground and one-way platforms, and pass through the player and each other (`PhysicsLayerSetup`). Don't change that matrix without going through `architecture`.

This generated path is for placeholders. Once real art and room authoring exist, enemy prefabs will be built by hand with real sprites.

## 5. Tests

Follow `playmode-test`. Build the enemy in code, the way `CreateWalker` does, in `<Name>Tests.cs`. Cover:
- its movement pattern and how it reacts to walls, ledges and range;
- that it hurts the player when it should (contact, the attack's active phase) and not when it shouldn't (windup, recovery, out of range);
- its reaction to being hit;
- that it dies once and is removed;
- that it never hurts other enemies.

## 6. Verify and record

- **Run the `verify` skill:** compile, tests and console, then the live check in the sandbox. Bring the player near the enemy (teleport through `script eval` and keep `PlayerInputReader` disabled). Capture its telegraph or attack and its hit reaction with `job wait ... --on-met capture`, and look at the captures.
- **Update** the Enemies section of `systems.md`, and `docs/design/enemies.md` once that file exists.
