---
name: architecture
description: Shattered Age architecture, covering the module map, dependency rules, where data lives, how systems talk, code patterns and the decision log. Use before designing or adding a system, script, module or folder; when a change crosses modules (Player, Combat, Enemies, World, UI, Audio, Core); when choosing between events, references, event channels or statics, or between a ScriptableObject and a serialized field; when planning rooms, saving, abilities or other new systems; and when reviewing code for structure.
---

# Architecture

Three sources, in order of authority:
1. `docs/architecture/decisions.md`: the decisions (D1–D12) and why. Binding until superseded.
2. [systems.md](systems.md): modules, their status, allowed dependencies, public types and events.
3. `CLAUDE.md`: the short conventions loaded every session.

## Workflow

1. **Read** the decisions that touch the change, and the `systems.md` entries for every module involved.
2. **Place it.** Decide the module, folder (`Scripts/<Module>/`) and namespace (`ShatteredAge.<Module>`). Check each new dependency against the rules in `systems.md`. A new module is a structural decision (step 4).
3. **Wire it** using the tables below.
4. **Stop on structural questions.** If the work needs a choice that no decision covers, or it conflicts with a decision, don't improvise. Give the user 2–3 options with a recommendation. Once they choose, add a decision to `decisions.md` using its template. To change an old decision, add a new one that supersedes it.
5. **Build** it with the patterns below. Read the referenced file when unsure; it's the example to copy.
6. **Review** against the checklist, then run the `verify` skill.
7. **Update** `systems.md` (status, new types, events). Update `CLAUDE.md` if the layout or a convention changed.

## How systems talk

| Situation | Use | Example |
|---|---|---|
| A component reacts to something on the same object or prefab | C# event on the source; subscribe in `OnEnable`, unsubscribe in `OnDisable` (D3) | `PlayerDamageResponse` on `Health.Damaged` |
| Many systems, possibly in other scenes, react to a game-wide moment | Event channel asset (D7) | `RoomTransitionChannel`: exits, doors, death and the debug menu ask the `RoomLoader` to move the player |
| A component commands a sibling or something it owns | Direct call through a reference cached in `Awake` | `controller.ApplyKnockback(...)` |
| Input, AI, a test or a cutscene drives a controller | Intent API: properties and `PressX()` (D1) | `PressJump()`, `PressAttack()` |
| An object in a room scene needs progress state | `GameSession.Current` (D9) | planned: is this door already open |
| Finding what got hit | Physics query with an explicit mask, then `CombatQueries.FindHealth` (D4) | `PlayerCombat.DealHits` |

Never in runtime code: `FindAnyObjectByType` / `FindObjectsByType` / `GameObject.Find` lookups (they're fine in tests, editor tools and verify scripts), singletons other than `GameSession.Current`, `SendMessage`, or trigger callbacks for damage.

## Where data lives

| Data | Home |
|---|---|
| Tuning numbers shared between instances | Settings asset in `Settings/<Module>/` (D2) |
| Per-prefab or per-instance configuration | `[SerializeField]` with `[Tooltip]` (units) and `[Min]`/`[Range]` |
| Progress that survives quitting | `GameSession` save data, keyed by `PersistentId` (D8) |
| Transient runtime state | Private fields on the component |
| Never | Runtime state in a ScriptableObject; mutable statics (D2, D5) |

## Code patterns

- **Component shape:** `public sealed class`, `[DisallowMultipleComponent]`, `[RequireComponent]` for hard dependencies. Cache components in `Awake`, use `TryGetComponent` for optional siblings, and `Debug.LogError(..., this)` when a required asset is missing. Example: `Scripts/Player/PlayerCombat.cs`.
- **Intent with buffering:** `PressX()` sets a flag and a buffer timer; `FixedUpdate` consumes them. Examples: `PlayerController2D.PressJump`, `PlayerCombat.PressAttack`.
- **Timing:** read devices in `Update`; do physics and gameplay timers in `FixedUpdate` with `Time.fixedDeltaTime`. Move bodies through `Rigidbody2D.linearVelocity`.
- **Setup from code:** give tests and spawners a way in, such as `Configure(...)` or a property setter. Examples: `Health.Configure`, `PatrolWalker.GroundLayers`.
- **Settings asset:** `[CreateAssetMenu(menuName = "Shattered Age/<Module>/<Name>")]`, `[Header]` groups, tooltips with units, and derived values as properties. Defaults must be playable, because tests use them. Example: `Scripts/Player/PlayerMovementSettings.cs`.
- **Layers:** use `LayerMask` fields, never layer numbers in runtime code. Collision rules live only in `Editor/PhysicsLayerSetup.cs`.
- **Facing:** mirror the `visual` child's `localScale.x`, never the root, so colliders stay unmirrored.
- **Docs in code:** a `///` summary on each public class saying what it does and what drives it.
- **Generated content:** editor builders (e.g. `SandboxBuilder`) can be rerun and keep existing assets. Prefer extending a builder to hand-editing scene YAML.
- **APIs:** Unity 6.6, so `linearVelocity`, `FindAnyObjectByType`, and `FindObjectsByType<T>()` without the sort-mode argument.

## Review checklist

- [ ] The module and every new dependency follow `systems.md`. Nothing outside UI and Audio depends on Player; Combat depends only on Core.
- [ ] No device reads outside `PlayerInputReader`.
- [ ] No mutable statics (except `GameSession.Current`) and no runtime state in ScriptableObjects. Any static is reset in `SubsystemRegistration`.
- [ ] Every event subscription has a matching unsubscription.
- [ ] Physics queries use explicit masks, and `useTriggers = false` unless triggers are intended.
- [ ] No tuning numbers hard-coded in logic.
- [ ] Objects in room scenes hold no references into the Core scene.
- [ ] Persistent world objects have a `PersistentId`, and new progress fields have defaults (once D8 is built).
- [ ] PlayMode tests cover the new behaviour, built in code with default settings (D11).
- [ ] `systems.md`, `decisions.md` and `CLAUDE.md` are up to date.
