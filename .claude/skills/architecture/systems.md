# Systems map

Modules, what each owns, what each may depend on, and their public surface. Update this file whenever a module gains a type, an event or a status change. Decisions referenced (D1–D11) are in `docs/architecture/decisions.md`.

## Dependency rules

```
UI, Audio ──(read only)──▶ Player, Enemies, World, Combat, Core
Player  ──▶ Combat ──▶ Core
Enemies ──▶ Combat
World   ──▶ Combat
every runtime module ──▶ Core
Editor tools, Tests ──▶ anything
```

- Combat knows nothing about Player, Enemies or World.
- Nothing depends on Player except UI and Audio (read only). Others reach the player through layers, physics queries and event channels.
- Enemies find the player with physics queries on the Player layer, never through Player types.
- UI and Audio observe (events, `GameSession`) and change gameplay only through event channels (pause, menu choices).
- All of this is one assembly for now (D10), so the compiler doesn't enforce it. Review does.

## Modules

### Core (planned)
`Scripts/Core/`, `ShatteredAge.Core`
- Owns: event channels (D7), `GameSession` with progress state and save/load (D8, D9), `PersistentId`, room loading and the Core scene bootstrap (D6).
- Depends on: nothing in our code.

### Combat (built)
`Scripts/Combat/`, `ShatteredAge.Combat`
- `Health`: hit points and invulnerability window. `TryTakeDamage(in DamageInfo)`, `Heal`, `ResetToFull`, `Configure(max, invuln)`. Events: `Damaged(DamageInfo)`, `Died`, `Changed(current, max)`.
- `DamageInfo`: amount, source position, source object. `HorizontalDirectionFrom(position, fallback)` gives the knockback direction.
- `ContactDamage`: hurts overlapping targets each physics step (bodies, spikes). `TargetLayers`.
- `HitFlash`: tints sprites on `Damaged`. Placeholder until a flash shader exists.
- `CombatQueries.FindHealth(Collider2D)`: the collider's Health (on its body, else a parent).
- Depends on: Core only.

### Player (built: movement, attack, damage response; planned: abilities)
`Scripts/Player/`, `ShatteredAge.Player`
- `PlayerController2D`: run, variable jump, coyote time, jump buffer. Intent: `MoveInput`, `JumpHeld`, `PressJump()`. Also `ApplyKnockback`, `ApplyRecoil`, `IsGrounded`, `FacingDirection`, `Velocity`, `IsControlLocked`. Events: `Jumped`, `Landed`. Settings: `PlayerMovementSettings`.
- `PlayerCombat`: melee with startup, active and recovery phases; aims forward, up, or down in the air. Intent: `PressAttack()`. Events: `AttackStarted(AttackDirection)`, `HitLanded(Health)`. Settings: `PlayerCombatSettings`.
- `PlayerDamageResponse`: knockback on hurt; on death disables control, then respawns at `RespawnPoint` with full health. Event: `Respawned`. Checkpoints will set `RespawnPoint`, through a channel once World exists.
- `PlayerInputReader`: the only device reader (D1). Reads the `Gameplay` map: Move, Jump, Attack. Dash, Interact, Map and Pause exist but aren't wired yet.
- Abilities (planned): unlock state lives in `GameSession` progress. Behaviour is components or controller methods on the player, gated by unlock state.
- Depends on: Combat, Core.

### Enemies (built: one walker)
`Scripts/Enemies/`, `ShatteredAge.Enemies`
- `PatrolWalker`: walks, turns at walls and ledges, knocked back and stunned when hit, destroyed after dying. Needs `Health`. Prefab: `Prefabs/Enemies/Crawler.prefab` (with `ContactDamage` and `HitFlash`).
- Depends on: Combat, Core.

### World (planned)
`Scripts/World/`, `ShatteredAge.World`
- Will own: room bounds and transitions, doors and gates, checkpoints and save points, hazards (built on `ContactDamage`), pickups, interactables (layer 13), breakable walls.
- Depends on: Combat, Core. Talks to Player through channels.

### UI (built: placeholder)
`Scripts/UI/`, `ShatteredAge.UI`
- `DebugHud`: IMGUI health readout and controls hint. To be replaced by real UI (probably UI Toolkit; the `ui-uitk` skill applies).
- Will own: HUD, map screen, pause and menus.
- Depends on: anything runtime, read only.

### Audio (planned)
`Scripts/Audio/`, `ShatteredAge.Audio`
- Will own: mixer setup and reacting to gameplay events with sound. Plays, never decides gameplay.

### Editor tools (built)
`Editor/`, `ShatteredAge.EditorTools` (assembly `ShatteredAge.Editor`)
- `SandboxBuilder` (rebuilds `MovementSandbox` and generates missing placeholder assets), `PhysicsLayerSetup` (collision matrix), `LightingTools`, `BatchTools` (headless screenshots).
- Menu items live under *Tools > Shattered Age*.

### Tests (built)
`Tests/PlayMode/`, `ShatteredAge.Tests` (assembly `ShatteredAge.Tests.PlayMode`)
- `PlayerMovementTests`, `CombatTests`. Conventions in D11.
