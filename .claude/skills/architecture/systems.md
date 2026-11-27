# Systems map

Modules, what each owns, what each may depend on, and their public surface. Update this file whenever a module gains a type, an event or a status change. Decisions referenced (D1–D12) are in `docs/architecture/decisions.md`.

## Dependency rules

```
UI, Audio ──(read only)──▶ Player, Enemies, World, Combat, Core
Player  ──▶ Combat ──▶ Core
Enemies ──▶ Combat
World   ──▶ Combat
every runtime module ──▶ Core
DebugTools (dev builds only), Editor tools, Tests ──▶ anything
```

- Combat knows nothing about Player, Enemies or World.
- Nothing depends on Player except UI and Audio (read only). Others reach the player through layers, physics queries and event channels.
- Enemies find the player with physics queries on the Player layer, never through Player types.
- UI and Audio observe (events, `GameSession`) and change gameplay only through event channels (pause, menu choices).
- All of this is one assembly for now (D10), so the compiler doesn't enforce it. Review does.

## Modules

### Core (built: rooms, session, channels, persistent ids; planned: saving)
`Scripts/Core/`, `ShatteredAge.Core`
- `EventChannel` (no payload) and `EventChannel<T>` (base `EventChannelBase`): channel assets (D7). Event `Raised`, `Raise(...)`. All listeners are dropped at `SubsystemRegistration`. For a payload, make a sealed subclass per type. Assets: `Settings/Events/RoomTransitions.asset`, `Settings/Events/Rested.asset` (an `EventChannel` the session raises on every rest or death).
- `RoomTransitionChannel` carrying `RoomTransitionRequest`: room scene name plus spawn id (an empty spawn means the room's default), plus `Reload` / `WithReload()` to load a room fresh even when the player is already in it (respawning). Raised by exits, doors, death and the debug menu.
- `GameSession`: the one global accessor, `GameSession.Current` (D9). In memory only until saving (D8). It holds:
  - `CurrentRoom` and `Respawn` (the last rest point);
  - `Currency` (also exp) and `Dropped` (a `DroppedCurrency`: room, position, amount);
  - defeated ids, until the next rest or forever;
  - unlocked abilities (`HasAbility`, `UnlockAbility`, `RemoveAbility` for debug).

  Methods: `AddCurrency`, `RecoverDroppedCurrency`, `IsDefeated`/`MarkDefeated(id, forever)`, `Rest(at)` (sets the respawn, forgets regular kills, raises the rested channel), `HandlePlayerDeath(dropAt)` (drops currency, rests at the respawn, returns the respawn with a reload), `NotifyRoomEntered`, `Configure`.
- `Room`: root of a room scene. `Id` (the scene name), `Bounds` (trigger on RoomBounds, used by the camera confiner), `DefaultSpawn`, `FindSpawn(id)`, and static `FindIn(scene)`. `RoomSpawnPoint`: `Id`, feet position.
- `RoomLoader` (Core scene): handles transition requests. It freezes the player (Rigidbody2D constraints), fades out, unloads the old room, loads the new one additively and makes it the active scene, then places the player, re-targets `CinemachineConfiner2D` and snaps the camera, and fades in. A same-room request only moves the player. If loading fails, it goes back to the previous room. `CurrentRoom`, `IsTransitioning`, event `RoomEntered(Room)`, `SceneSource` (`IRoomSceneSource`; tests swap it). Pressing Play in a room scene starts in that room.
- `ScreenFader`: IMGUI full-screen fade (placeholder), `Alpha`, `FadeTo(target, seconds)`.
- `CoreSceneBootstrap`: when the first scene loaded is a room, loads `Core` additively.
- `IInteractable`: `Interact(GameObject interactor)`. Implemented by World objects; triggers sit on the Interactable layer.
- `IUnstableGround`: a marker for ground that moves or can vanish (moving and crumbling platforms). `PlayerSafeGround` never records it as safe.
- `AbilityId`: the unlockable abilities (Dash, WallJump, DoubleJump, DownSlam). Add new ones at the end.
- `PersistentId`: a stable string `Id` for objects the session remembers (D8). Generated rooms use "<room>/<object name>". Without an id, an object isn't remembered. There's no editor tool yet for ids on hand-placed objects.
- Depends on: nothing in our code (Cinemachine for the camera hooks).

### Combat (built)
`Scripts/Combat/`, `ShatteredAge.Combat`
- `Health`: hit points, invulnerability window, `MakeInvulnerable(seconds)` (dodges), `MakeVulnerable(seconds, multiplier)` (stunned by a parry), `Invincible` (debug). Hazard hits ignore invulnerability windows.
  - `TakeHit(hit)` returns a `HitOutcome`: Ignored, Landed, Blocked, Chipped or Parried.
  - An optional `Guard` delegate (the player's `PlayerGuard`) sees each non-hazard hit first and answers with a `GuardResult`: none, `Block(damageThatGetsThrough)` or `Parry`.
  - `TryTakeDamage` is true when damage was applied.
- `IParryable`: `OnParried(by, stunSeconds)`, implemented by `PatrolWalker`, `Lunger` and `Shooter`. The guard calls it on a parried hit's source. `TryTakeDamage(in DamageInfo)`, `Heal`, `ResetToFull`, `Configure(max, invuln)`. Events: `Damaged(DamageInfo)`, `Died`, `Changed(current, max)`.
- `DamageInfo`: amount, source position, source object, `ReturnsToSafeGround` (hazard hits), `Tags` (`HitTags`: Heavy, FromAbove; `Has(tag)`), `WithAmount(n)`. `HorizontalDirectionFrom(position, fallback)` gives the knockback direction.
- `ContactDamage`: hurts overlapping targets each physics step (bodies, spikes). `TargetLayers`, `ReturnsToSafeGround`. A hazard is a trigger on the Hazard layer with `ContactDamage` and `ReturnsToSafeGround` set.
- `HitFlash`: tints sprites on `Damaged`. Placeholder until a flash shader exists.
- `CombatQueries.FindHealth(Collider2D)`: the collider's Health (on its body, else a parent).
- `Projectile`: a straight-flying shot (a trigger on EnemyHitbox, kinematic body, 1-HP `Health` so attacks destroy it).
  - `Launch(velocity, source, targets, blockers)`.
  - Each step it moves, then uses physics queries: blockers break it; the first Health on its target layers takes `damage`, and the shot is used up.
  - When a hit on a target comes back `Parried`, the shot reflects (`Reflect(newTargets, reflector)`) at the layer of whoever fired it. `Velocity`, `Source`, `IsReflected`.
  - Its lifetime ends it. `Configure(damage, lifetime)` for builders and tests.
- Depends on: Core only.

### Player (built: movement, attack, healing, damage response; planned: abilities)
`Scripts/Player/`, `ShatteredAge.Player`
- `PlayerController2D`: run, variable jump, coyote time, jump buffer, and the jump-family abilities, gated by `PlayerAbilities`:
  - Wall jump: auto-stick on wall contact in the air (a brief hang, then a slide; pressing away lets go), and Jump kicks off. Two walls are fast to climb, a single wall slower.
  - Double jump (`airJumps`, refilled on landing and on walls).
  - A jump press picks ground jump (or coyote), then wall jump, then air jump.
  - State: `IsOnWall`, `WallSide`, `AirJumpsLeft`; events `WallJumped`, `AirJumped`.
  - Moving ground: each step it takes off `CarriedVelocity` (what it added last step), works in its own velocity, then adds the velocity of the kinematic body under the feet. Nothing in World is referenced; any kinematic body moved by its velocity carries the player. In the air it keeps the sideways part until landing or touching a wall. A zero velocity at the start of a step (a teleport) clears it. `ApplyKnockback` and `ApplyRecoil` are relative to the moving ground.

  Intent: `MoveInput`, `JumpHeld`, `PressJump()`. Also `ApplyKnockback`, `ApplyRecoil`, `IsGrounded`, `FacingDirection`, `Velocity`, `IsControlLocked`, `InputLocked` (roots the player: no move, jump or attack), `Face(direction)`, and the movement override for bursts: `BeginOverride(velocity)`, `EndOverride(exitVelocity)` and `IsOverridden` (no gravity or input; a jump press stays buffered). Events: `Jumped`, `Landed`. Settings: `PlayerMovementSettings`.
- `PlayerCombat`: melee with startup, active and recovery phases; aims forward, up, or down in the air. Its query includes triggers and targets Enemy plus EnemyHitbox, so swings destroy shots.
  - Charged attack: `AttackHeld` (set each frame by the reader). Holding while idle after a swing charges (`IsCharging`, `ChargeProgress`, `IsCharged`). Releasing a full charge swings a heavy forward hit (`IsHeavy`, `heavyDamage`, `heavyReachMultiplier`, heavy timings; event `HeavyStarted`).
  - Charging sets `controller.AttackSpeedMultiplier`.
  - Hits are tagged `Heavy` (charged) or `FromAbove` (down attack).
  - Uses `Health.TakeHit`; a `Blocked` outcome (armour) raises `HitBlocked` and bounces the player back by `blockedHitRecoil`. Intent: `PressAttack()`. Events: `AttackStarted(AttackDirection)`, `HitLanded(Health)`. Settings: `PlayerCombatSettings`.
- `PlayerDamageResponse`: knockback on hurt. A hazard hit (`ReturnsToSafeGround`) instead freezes the player briefly and puts them on `PlayerSafeGround.LastSafePosition`. On death it disables control; then, with `RoomTransitions` set and a `GameSession` running, it raises `session.HandlePlayerDeath(lastSafe)` on the channel; otherwise it returns to `RespawnPoint` (the sandbox, tests). `SetPlayable(true)` re-enables `PlayerInputReader`. Event: `Respawned`.
- `PlayerHealing`: heal charges. Intent `PressHeal()`. Healing needs the player grounded and below max health; they stand still for `useSeconds` (`InputLocked`), then heal. A hit cancels it and keeps the charge. Refills health and charges on the rested channel. `Charges`, `MaxCharges`, `IsHealing`; events `HealStarted`, `Healed`, `HealCancelled`. Settings: `PlayerHealingSettings` (`Settings/Player/PlayerHealingSettings.asset`).
- `PlayerGuard`: block and perfect parry. Intent: `ParryHeld` (hold to block) and `PressParry()`. Settings: `PlayerGuardSettings`.
  - **Blocking** sets `controller.SpeedMultiplier` and `combat.Suppressed`. Front hits are reduced by `blockDamageReduction`, with a push back.
  - **Perfect parry:** a press within `parryWindow` before a front hit parries it. The source's `IParryable`s are stunned, and its `Health` is made vulnerable (`stunnedDamageMultiplier`).
  - Events `Blocked`, `Parried`. It sets `Health.Guard`.
- `PlayerRanged`: intent `PressShoot()`. Fires a clone of `ShotPrefab` (`Prefabs/Combat/PlayerShot.prefab`, PlayerHitbox layer) the way the player faces.
  - The `Meter` (0 to 1) fills by `meterPerHit` on `PlayerCombat.HitLanded`; a shot costs `meterPerShot`.
  - `ShotsAvailable`, `ShotsMax`, `AddMeter`; event `Fired`. Settings: `PlayerRangedSettings`.
- `PlayerSafeGround`: `LastSafePosition`, updated while grounded, with ground under the centre that isn't `IUnstableGround`, and no hazard overlap.
- `PlayerAbilities`: `Has(AbilityId)`. It uses the session's unlocks when a `GameSession` runs, otherwise its own list (`SetWithoutSession`; the prefab lists every ability, for the sandbox).
- `PlayerDash`: intent `PressDash()`. Dashes `distance` in `duration` (no gravity, held direction or facing), invulnerable for `invulnerableSeconds`, with a cooldown, and `airDashes` per time in the air (refilled on landing or with `RefillAirDashes()`). It needs the Dash ability and stops when hit. `IsDashing`, `AirDashesLeft`, `Direction`; events `DashStarted`, `DashEnded`. Settings: `PlayerDashSettings` (`Settings/Player/PlayerDashSettings.asset`).
- `PlayerDownSlam`: intent `PressSlam()`, in the air only. Plunges at `plungeSpeed` through the controller override. On landing, everything in `impactSize` on `targetLayers` (Enemy, plus Ground for weak floors) takes `damage` once, then the input locks for `recoverySeconds`. It needs the DownSlam ability and stops when hit. `IsSlamming`, `IsRecovering`; events `SlamStarted`, `SlamLanded(count)`. Settings: `PlayerDownSlamSettings`. Its hits are tagged `Heavy | FromAbove`. `PlayerInputReader` sends Down + Dash in the air here when the player has the slam, and to the dash otherwise.
- `PlayerInteractor`: intent `PressInteract()`. On the next physics step it uses the nearest `IInteractable` trigger it overlaps on `InteractableLayers`.
- `PlayerInputReader`: the only device reader (D1). Reads the `Gameplay` map: Move, Jump (K / Space / south button), Attack (J), Dash (Left Shift / right trigger), Parry (L / left trigger), Ranged (I / right shoulder), Interact (E), Heal (Q / left shoulder). Map and Pause exist but aren't wired yet.
- Abilities: unlocks live in `GameSession`. Bursts (dash, slam) are separate components that use the controller override; jump-family abilities (wall jump, double jump) go in the controller's jump logic. The `new-ability` skill has the recipe.
- Depends on: Combat, Core.

### Enemies (built: Crawler, Charger, Shooter, Armoured, Flyer)
`Scripts/Enemies/`, `ShatteredAge.Enemies`
- `PatrolWalker`: walks, turns at walls and ledges, knocked back and stunned when hit, destroyed after dying. Needs `Health`. Hooks for other behaviours: `Paused`, `IsStunned`, `PathBlockedAhead`.
- `Lunger` (the Charger, `Prefabs/Enemies/Charger.prefab`): added to a `PatrolWalker`. It senses the player in front (a box on `playerLayers`, plus a line of sight against `sightBlockers`), pauses the walker, shows the `telegraph` during `windupSeconds`, lunges `lungeDistance` at `lungeSpeed` (stopping at walls and ledges), recovers, then cools down. `CurrentPhase` is Patrol, Windup, Lunge or Recovery. Its damage is the body's `ContactDamage`.
- `ArmouredFront` (the Armoured, `Prefabs/Enemies/Armoured.prefab`): added to a `PatrolWalker`; sets `Health.Guard` so hits from the side it faces are blocked unless tagged `Heavy` or `FromAbove`. `PatrolWalker.MoveSpeed` is settable.
- `Shooter` (`Prefabs/Enemies/Shooter.prefab`): stands still and faces the visible player within `detectRadius` (with line of sight).
  - Cycle: windup (shows the `telegraph`), then it fires a clone of `projectilePrefab` at the player's centre (`EnemyShot.prefab`), then cools down.
  - A hit during the windup interrupts the shot.
  - Event `Fired(Projectile)`; `CurrentPhase` is Idle, Windup or Cooldown; `Facing`. Prefab: `Prefabs/Enemies/Crawler.prefab` (with `ContactDamage`, `HitFlash`, `CurrencyReward`, `PersistentId` and `StayDefeatedUntilRest`; the builder sets each placed instance's id).
- `Diver` (the Flyer, `Prefabs/Enemies/Flyer.prefab`): no gravity; moves only by setting its velocity. Its pivot is its centre (`RoomBuild.Flyer` takes a centre, not feet).
  - Hovers at home until it sees the player (`playerLayers`, with a line of sight against `sightBlockers`), then drifts to a point above and beside them.
  - Cycle: windup (shows the `telegraph` and shakes `visual`), a straight dive at the player's centre (it ends when time runs out or the body stops moving, meaning it hit something), recovery, then a climb back up and a cooldown.
  - A hit knocks it away and cancels a windup or dive; a parry puts it in recovery for the stun. `CurrentPhase` is Hover, Windup, Dive, Recovery or Climb; also `IsTracking`, `IsStunned`, `DiveTarget`. Its damage is the body's `ContactDamage`.
- Depends on: Combat, Core.

### World (built: exits, doors, rest points, rewards, hazards, platforms; planned: secrets)
`Scripts/World/`, `ShatteredAge.World`
- `RoomExit`: an open room edge. When the player enters its box (a Player-layer query, no collider), it raises its `Destination` once per entry. A player who arrives inside doesn't trigger it.
- `Door`: `IInteractable` with a trigger on the Interactable layer; raises its `Destination`.
- `RestPoint`: `IInteractable`; calls `GameSession.Rest` with its scene and its `SpawnPoint`. Event `Rested`.
- `CurrencyReward`: adds `Amount` to the session when its `Health` dies.
- `StayDefeatedUntilRest`: with a `PersistentId`, deactivates itself in `Awake` if the session remembers it as defeated, and records the kill on death (`Permanent` for bosses).
- `CurrencyMarker` (Core scene): shows `GameSession.Dropped` when it's in the current room, and gives it back when the player walks in (not during a transition, and not when the player arrives inside it).
- `WeakFloor`: a Ground-layer block with `Health` that deactivates when it dies; only the slam reaches it. The builder adds `PersistentId` and a permanent `StayDefeatedUntilRest` so it stays broken.
- `AbilityPickup`: unlocks its `AbilityId` in the session when the player walks in. It's hidden while the player has the ability.
- `MovingPlatform`: a kinematic Ground-layer body that shuttles forever between its start and `travel` away, at `speed` with `pauseSeconds` at each end. It moves by velocity and runs early (`DefaultExecutionOrder(-100)`), so the controller reads this step's velocity. `IUnstableGround`.
- `CrumblingPlatform`: a static Ground-layer block. While the player stands on it (a thin box query above its top, on `playerLayers`), `StandTime` grows and the `visual` shakes; at `shakeSeconds` it falls (collider off, visual drops and fades). Stepping off resets `StandTime`. It returns after `returnSeconds` once its space is clear of the player. `Crumble()`, events `Crumbled` and `Restored`. `IUnstableGround`.
- Will own: gates, item pickups, levers, breakable walls, platforms.
- Depends on: Combat, Core. Talks to Player through channels and physics layers.

### DebugTools (built; development builds only)
`Scripts/DebugTools/`, `ShatteredAge.DebugTools`
- `DebugMenu`: IMGUI menu at the top right. Jumps to any room in the build list under `/Scenes/Rooms/`, refills health, toggles `Health.Invincible`, adds 100 currency, toggles each ability. Disables itself outside development builds (D12).
- Depends on: anything runtime. Nothing depends on it.

### UI (built: placeholder)
`Scripts/UI/`, `ShatteredAge.UI`
- `DebugHud`: IMGUI health readout, current room (from `GameSession`) and controls hint. To be replaced by real UI (probably UI Toolkit; the `ui-uitk` skill applies).
- Will own: HUD, map screen, pause and menus.
- Depends on: anything runtime, read only.

### Audio (planned)
`Scripts/Audio/`, `ShatteredAge.Audio`
- Will own: mixer setup and reacting to gameplay events with sound. Plays, never decides gameplay.

### Editor tools (built)
`Editor/`, `ShatteredAge.EditorTools` (assembly `ShatteredAge.Editor`)
- `SandboxBuilder` (rebuilds `MovementSandbox`; `EnsureSharedAssets()` generates missing placeholder art, settings and prefabs), `TestingGroundBuilder` (rebuilds the Core scene and the testing-ground rooms, puts them first in the build list), `BuildList` (edits the build list without dropping scenes), `PhysicsLayerSetup` (collision matrix), `LightingTools`, `BatchTools` (headless screenshots).
- Menu items live under *Tools > Shattered Age*.

### Tests (built)
`Tests/PlayMode/`, `ShatteredAge.Tests` (assembly `ShatteredAge.Tests.PlayMode`)
- `TestWorld` (shared builders and physics-step waits), `PlayerMovementTests`, `CombatTests`, `RoomTransitionTests` (rooms built as runtime scenes through a fake `IRoomSceneSource`). Conventions in D11 and the `playmode-test` skill.
