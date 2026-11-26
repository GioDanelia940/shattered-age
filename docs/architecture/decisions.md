# Architecture decisions

Structural decisions for Shattered Age, newest last. Each one says what we chose and why, so later work follows it or changes it on purpose.

To change a decision, don't edit it in place. Add a new entry that supersedes it, and mark the old one `Superseded by D<n>`. Template at the bottom.

D1–D5, D10 and D11 record how the code already works (as of 2026-11-21). D6–D9 are the defaults chosen on 2026-11-21, before those systems exist.

---

## D1. Controllers take intent; only `PlayerInputReader` reads devices
**Status:** Accepted 2026-11-21

**Context:** The player (and later enemies and cutscenes) must be drivable by input, AI, tests and scripted sequences alike.

**Decision:** Controllers expose intent as properties and methods (`MoveInput`, `JumpHeld`, `PressJump()`, `PressAttack()`). A press sets a flag and a buffer timer; `FixedUpdate` consumes it. `PlayerInputReader` is the only code that reads devices. Disabling it takes control away from the player.

**Consequences:** Tests and AI need no input simulation. New actions (dash, interact) get a `PressX()` method plus a line in `PlayerInputReader`.

## D2. Tuning lives in ScriptableObjects; ScriptableObjects never hold runtime state
**Status:** Accepted 2026-11-21

**Context:** Feel has to be tuned while playing, and the same numbers are shared by every instance.

**Decision:**
- Numbers tuned for feel and shared between instances go in a settings asset (`PlayerMovementSettings`, `PlayerCombatSettings`) under `Settings/<Module>/`.
- Values that belong to one prefab or instance (an enemy's speed, max health) are `[SerializeField]` fields with tooltips.
- Runtime state never goes in a ScriptableObject. Assets keep play-mode changes, and with domain reload off (D5) in-memory values carry into the next play.

**Consequences:** Defaults written in code must be playable, because tests build settings with `ScriptableObject.CreateInstance` (D11).

## D3. Reactions go through events on the source
**Status:** Accepted 2026-11-21

**Context:** Being hurt triggers knockback, a flash, a HUD update, death, and later sound and particles.

**Decision:** The component that owns a fact raises C# events (`Health.Damaged`, `Died`, `Changed`; `PlayerController2D.Jumped`, `Landed`). Reacting components subscribe in `OnEnable` and unsubscribe in `OnDisable`. The source never knows its listeners.

**Consequences:** Adding a reaction never touches the source. This covers reactions on the same object or prefab. Game-wide events use channels (D7).

## D4. Hits are physics queries with explicit layer masks
**Status:** Accepted 2026-11-21

**Context:** Trigger callbacks are order-dependent and hard to control (one hit per swing, invulnerability windows).

**Decision:** Hits use `Physics2D.OverlapBox` or `Collider2D.Overlap` with a `ContactFilter2D` (explicit mask, `useTriggers = false`), resolved with `CombatQueries.FindHealth`. A swing hits each target once. Repeated contact damage is limited by the target's invulnerability. The collision matrix is defined only in `Editor/PhysicsLayerSetup.cs`.

**Consequences:** Layer masks are serialized fields or settings, never literal numbers in runtime code.

## D5. Domain reload is off; no mutable statics
**Status:** Accepted 2026-11-21

**Context:** Entering play mode fast matters for iteration. With domain reload off, static fields keep their values between plays.

**Decision:** No mutable static state. If one is unavoidable, reset it in `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`. The only planned exception is the session accessor in D9.

## D6. One scene per room, loaded additively over a persistent Core scene
**Status:** Accepted 2026-11-21 (default, before the room system exists)

**Context:** A metroidvania has many rooms, and loading the whole world at once doesn't scale.

**Decision:**
- A `Core` scene stays loaded for the whole session. It holds the player, camera rig, HUD, `GameSession` (D8, D9), room loader and audio.
- Each room is its own scene under `Scenes/Rooms/<Area>/` with geometry, enemies, doors, spawn points and its camera bounds (layer 14 RoomBounds).
- Rooms load additively. The previous room unloads after the transition.
- `MovementSandbox` stays a self-contained test scene.

**Consequences:** Room objects can't hold serialized references to Core objects (Unity doesn't support cross-scene references), so they use D7 and D9. Transition style, preloading neighbours and room size limits get decided when the room system is built.

## D7. Game-wide events use ScriptableObject event channels
**Status:** Accepted 2026-11-21 (default, before any channel exists)

**Context:** Things like "player died", "ability unlocked", "room entered" or "game saved" need many listeners, often in other scenes.

**Decision:**
- Event channel assets (`EventChannel`, and `EventChannel<T>` for a payload) live in `Settings/Events/`.
- Anything holding the asset can raise it or listen. Listeners subscribe in `OnEnable` and unsubscribe in `OnDisable`.
- Channels drop all listeners at the start of each play session (`SubsystemRegistration`), so a missed unsubscribe can't leak into the next play (D5).

**Consequences:** Use channels only for game-wide moments. Reactions on the same object stay plain C# events (D3).

## D8. Progress is saved as JSON; persistent objects have stable IDs
**Status:** Accepted 2026-11-21 (default, before saving exists)

**Context:** Abilities, items, opened doors, broken walls, beaten bosses and the explored map must survive quitting.

**Decision:**
- Progress is plain serializable C# classes owned by `GameSession`: no MonoBehaviour or ScriptableObject references inside, plus a version number for migrations.
- It's written as JSON, one file per save slot, in `Application.persistentDataPath`.
- Objects in rooms whose state persists carry a `PersistentId` component holding a GUID assigned in the editor.
- The serializer (`JsonUtility`, or Newtonsoft if we need dictionaries) is chosen when saving is built.

**Consequences:** `companyName` must be set before any public build, because it changes the save path. New progress fields need a default value, so that old saves still load.

## D9. No dependency-injection framework; one session accessor for cross-scene reads
**Status:** Accepted 2026-11-21 (default)

**Context:** The project is small, and a DI framework adds setup and concepts. Room scenes still need to read progress, such as whether a door is already open.

**Decision:**
- Inside a scene or prefab: serialized references, plus `GetComponent` / `TryGetComponent` in `Awake`.
- Across scenes:
  - actions and notifications go through event channels (D7);
  - reading progress goes through a single static accessor, `GameSession.Current`. The Core scene sets it, and it's cleared in `SubsystemRegistration`.
- This is the only global mutable state.

**Consequences:** Revisit if more than a handful of global services appear, or if testing gets painful. VContainer would be the candidate.

## D10. One runtime assembly for now
**Status:** Accepted 2026-11-21

**Decision:** Runtime code is a single assembly, `ShatteredAge`, with one namespace per module (`ShatteredAge.<Module>`). Editor code is `ShatteredAge.Editor` and tests are `ShatteredAge.Tests.PlayMode`. Module dependency rules (`.claude/skills/architecture/systems.md`) are enforced by review.

**Consequences:** Split into per-module assemblies once a dependency rule gets broken in practice or compile times hurt. The compiler then enforces the rules.

## D11. Every gameplay system has PlayMode tests built in code
**Status:** Accepted 2026-11-21

**Decision:**
- Tests build their world in code: ground, player, targets, and settings from `ScriptableObject.CreateInstance` with default values.
- They drive behaviour through the intent API (D1), find layers by name, and destroy what they spawn in `TearDown`.
- Feel and visuals are checked separately, in the live editor (the `verify` skill).

**Consequences:** Tuning the real assets never breaks tests. Physics tests wait for real physics steps (`WaitForFixedUpdate`, `WaitForSeconds`).

## D12. The testing ground is a hub of room scenes on the real room system
**Status:** Accepted 2026-11-26 (chosen by the user)

**Context:** Every mechanic is built and tested before any biome (`docs/design/world.md`). The options were a hub of room scenes or one large scene with stations side by side.

**Decision:**
- The testing ground is built like any area: room scenes in `Scenes/Rooms/TestingGround/`, loaded over the Core scene (D6).
- A hub room connects to wings for movement, combat, enemies and world mechanics.
- A debug menu (grant abilities, jump to a room, refill health, invulnerability) exists only in the editor and development builds.
- `MovementSandbox` stays a standalone single-scene test.

**Consequences:** The room system (D6) is built first, before new mechanics, so transitions, per-room cameras and respawning are proven before any biome. Testing-ground rooms are graybox and generated by an editor builder until level authoring for final art is decided.

---

## Template
```
## D<n>. <Decision in one line>
**Status:** Proposed | Accepted YYYY-MM-DD | Superseded by D<m>

**Context:** <the problem and the forces at play, 1–3 sentences>

**Decision:** <what we do>

**Consequences:** <what follows, what it rules out, when to revisit>
```
