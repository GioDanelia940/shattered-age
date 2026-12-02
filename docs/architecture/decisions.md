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
- Numbers tuned for feel and shared between instances go in a settings asset (`PlayerMovementSettings`, and since D13 one `WeaponDefinition` per weapon) under `Settings/<Module>/`.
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

## D13. A weapon is a data asset; one attack component plays the equipped one
**Status:** Accepted 2026-11-27 (chosen by the user). The four-weapon part is superseded by D21 (one weapon); the data asset and the attack component stay.

**Context:** Four weapons (`docs/design/weapons.md`), each with its own attacks, charged attack and trait, are swapped at rest points. The options were data assets driving one attack component, one script per weapon, or weapon objects on the player.

**Decision:**
- A weapon is a `WeaponDefinition` asset in `Settings/Player/Weapons/`. It holds what used to be `PlayerCombatSettings` (timings, hitboxes, damage, charged attack) plus the weapon's id, name, description, charged-attack kind and trait values.
- `PlayerCombat` plays whichever definition is equipped. `PlayerGuard` and `PlayerRanged` read the equipped weapon's trait values.
- `PlayerWeapons` holds the catalog and applies the equipped weapon. Which weapons the player owns and which is equipped are progress, kept in `GameSession` by `WeaponId` (D8).
- Starting numbers for each weapon are in `WeaponPresets` (code), so tests and builders share them (D11). The assets are then tuned in the Inspector.

**Consequences:** A new weapon is mostly a new asset. A new kind of charged attack or trait needs code in `PlayerCombat`. Per-weapon art and animation will hang off the definition when real art arrives.

## D14. Menus are UI Toolkit; menus read the UI action map; gameplay input pauses while a menu is open
**Status:** Accepted 2026-11-27 (the user chose a real menu over a placeholder)

**Context:** The rest menu (weapon choice) is the first real menu. Later menus (skills and passives, map, pause) will follow it.

**Decision:**
- Menus are UI Toolkit: a `UIDocument` in the Core scene, layout in UXML, style in USS (`Assets/_Project/UI/`), and C# that only adds and removes USS classes. One `PanelSettings` asset with our own theme.
- `MenuInputReader` is the only code that reads the UI action map (Navigate, Submit, Cancel), as `PlayerInputReader` is for Gameplay (D1). Menus take intent (`MoveSelection`, `Confirm`, `Close`), so tests drive them directly. Menu items aren't focusable; mouse clicks use `ClickEvent`.
- An open menu raises the `MenuOpen` channel. `PlayerInputReader` then turns the Gameplay map off and clears the player's intent, and `MenuPause` stops time.
- A menu changes gameplay only through channels: the rest menu raises `WeaponChosen`, and `GameSession` equips the weapon.

**Consequences:** A menu can't be seen while the editor is closed, so every menu change needs a live check. The UI scripts live in `Scripts/UI` (namespace `ShatteredAge.UI`). With time stopped, menus run in `Update` on unscaled time.

## D15. Pixel art at 640×360 native, 24 px per unit, through a pixel-perfect camera
**Status:** Superseded by D17 (never built)

**Context:** The game switched from hand-drawn to pixel art (`docs/design/art-direction.md`). The user chose a 640×360 native resolution with a 48 px hero.

**Decision:**
- 24 px per unit. The player stays 2 units (48 px) tall, so physics, movement settings and level sizes are unchanged. Tiles are 24 px, one unit.
- The camera shows 15 units of height (orthographic size 7.5) through URP's Pixel Perfect Camera, with Cinemachine's pixel-perfect extension on the virtual camera. Upscaling is to whole multiples: 2× at 720p, 3× at 1080p, 4× at 1440p, 6× at 4K.
- Sprite import: 24 PPU, point filtering, no compression, no mipmaps, pivots on whole pixels (the feet for characters).
- Positions and sizes in level data stay in units. Art snaps to the pixel grid at render time; gameplay doesn't.

**Consequences:** The 128 px-per-unit placeholders keep working until they're replaced. The camera's orthographic size changes from 7 to 7.5. Effects and UI must respect the pixel grid, or be rendered at full resolution on purpose. Revisit only if the hero size changes.

## D16. Sprites animate frame by frame; an Animator follows gameplay state, never the other way round
**Status:** Accepted 2026-11-28 (the user chose frame-by-frame animation)

**Context:** Pixel art (D15). Bones that rotate sprites at runtime break the pixel grid. The art comes from PixelLab as sequences of frames.

**Decision:**
- Each move is an AnimationClip of sprite frames on the character's `visual` child (facing mirrors it, as now).
- A view component per character reads gameplay state and sets the Animator's parameters. For the player that's grounded, velocity, wall, dash, slam, guard, heal, attack phase and direction, and the weapon. Gameplay code never waits for an animation, and animation events never drive gameplay.
- Attack clips are timed to the weapon's startup, active and recovery (D13). Each `WeaponDefinition` will reference its own attack clips. Movement clips are shared, because weapons are stowed while moving.
- Slash effects are separate sprites on the Effects sorting layer, shown during the active phase.

**Consequences:** All frames of a clip share one canvas size and a pivot at the feet, so frames don't jitter. Timings live in the settings assets, and clips are retimed to match them. Combat feel can be tuned without new art.

## D17. Pixel art at 1280×720 native, 48 px per unit, a 96 px hero (supersedes D15)
**Status:** Camera and resolution superseded by D20 (2026-11-30); the 2-unit hero stands. Built 2026-11-28 for the testing hub, at the user's go-ahead (the user picked it after seeing hero tests at 40, 61 and 92 px). Still open to the team's art-direction discussion.

**Context:** At 48 px the hero lacked the detail the references set as the bar. The 92 px test read well. The hero has to stay 2 units tall, because physics, movement settings and level sizes all assume it.

**Decision:**
- 48 px per unit. The player is 2 units (96 px) tall; tiles are 48 px, one unit. Physics, movement settings and level sizes are unchanged.
- The camera shows 15 units of height (orthographic size 7.5) at a native 1280×720.
  - At whole-number scales (720p 1×, 1440p 2×, 4K 3×), URP's Pixel Perfect Camera handles it, with Cinemachine's pixel-perfect extension on the virtual camera.
  - 1080p (1.5×) and other in-between sizes render at native resolution into a texture, then upscale with a pixel-art-aware filter (sharp bilinear), so pixels stay even. The method is tested when this is built.
- Sprite import: 48 PPU, point filtering, no compression, no mipmaps, pivots on whole pixels (the feet for characters).
- Positions and sizes in level data stay in units. Art snaps to the pixel grid at render time; gameplay doesn't.

**Consequences:**
- Every asset has twice the pixels per unit of D15. That's more work per asset, but generation cost barely changes.
- 1080p is the most common screen and needs the filtered upscale, so check it on a 1080p display before release.
- The 128 px-per-unit placeholders keep working until they're replaced. The camera's orthographic size changes from 7 to 7.5.

## D18. Two art styles that players switch between in the settings
**Status:** Superseded by D19 (2026-11-30). Was proposed 2026-11-29. The user decided that both styles ship and players can switch. How it works is Claude's proposal. Build it when the first hand-drawn asset arrives, not before.

**Context:** The whole game is built in PixelLab pixel art. Then every asset is redrawn as hand-drawn sprites with GPT Image (`docs/design/art-direction.md`). Both sets ship, and players switch between them in the settings. Gameplay must be identical in both.

**Decision:**
- **Every visual has a twin** with the same footprint, pivot, clip names, frame counts and timing. Sizes stay in units, so physics and levels don't know which style is on.
- **One mechanism for all sprites:** the 2D Animation package's Sprite Library, which is already installed.
  - Each visual gets a `SpriteResolver` that names a category and a label, such as "run" and "3".
  - There's one Sprite Library Asset per style.
  - Switching style swaps the library, and every sprite follows.
  - Character clips key the resolver's label instead of the sprite itself. So there's one set of clips and one Animator, and the timing matches by construction.
  - `CharacterAnimationBuilder` and the scene builders write those keys.
  - Check the API with `unity docs` when building.
- **Each style imports its own way:**
  - the pixel set at 48 px per unit with point filtering (D17);
  - the hand-drawn set at its own pixels per unit, so the same size in units, with smooth filtering.
- **The camera follows the style.** The Pixel Perfect Camera and Cinemachine's pixel-perfect extension run only in pixel mode.
- **The setting is a player option, not game state.** It's saved with the other options, not in a save slot (D8). The options menu raises it on a channel (D14), and visuals listen.
- **Portraits, illustrations and voices** are the same in both styles (the user, 2026-11-29; `docs/design/dialogue.md`).

**Consequences:**
- Every art asset is made twice. A change after the redraw costs double, so assets get settled in pixel art first.
- Until the hand-drawn set exists, the pixel set is the only library. Nothing changes for players.
- Memory doubles if both sets stay loaded. Load only the active set (Addressables) once that matters, and apply a switch on the next room load if swapping live is too costly.

## D19. One art style: designed in ChatGPT, animated by PixelLab (supersedes D18)
**Status:** Accepted 2026-11-30 (the user's decision)

**Context:** The plan in D18 was a pixel-art game from PixelLab, redrawn hand-drawn at the end, with both styles shipping. In practice PixelLab's own drawings read childish, and ChatGPT's animation redraws every frame so characters drift. What worked: ChatGPT draws one approved still per character, and PixelLab's animator makes every clip from it. The hero's whole movement set was made that way and holds her identity.

**Decision:**
- **One style ships.** There's no second set and no style switch, so no Sprite Library swap and no twin assets.
- **ChatGPT is for stills:** concepts, character designs, scenery, portraits. It is never asked for frame sequences.
- **PixelLab is for motion:** its animator runs from an approved ChatGPT drawing (cut out and scaled to its 256 px canvas), or from key frames of earlier jobs.
- **The pixelated look that comes out is accepted:** the user likes it.
- **Legacy:** what PixelLab drew on its own (the old hero frames, the pixel hub and yard, the dummy, enemy art) gets replaced.

**Consequences:**
- Each character's base drawing is the single source of its clips. Changing a design means regenerating its clips, so lock designs before making many.
- Import rules stay per art type: `HandDrawnArtImporter` for the new art, `PixelArtImporter` for the legacy sets until they're gone.
- The camera (D17) was built for 48 px-per-unit pixel art. Whether it stays pixel-perfect, and how far it zooms, is open: the user finds Ren too small and losing detail.

## D20. The camera renders at the screen's resolution and shows 10 units of height (supersedes D17's camera)
**Status:** Accepted 2026-11-30 (the user picked it from a side-by-side test at 1080p)

**Context:** Under D17's pixel-perfect camera (1280×720, 48 px per unit, 15 units of view), Ren showed about 96 px tall and lost most of her detail. Her clips are drawn about 222 px tall (D19). The user found her too small. A test compared four setups at 1080p:
- the old camera;
- the pixel-perfect camera zoomed to 12 units: bigger, but the same 96 px of detail blown up;
- screen resolution at 12 units;
- screen resolution at 10 units.

**Decision:**
- **No Pixel Perfect Camera** and no Cinemachine pixel-perfect extension. The game renders at the screen's own resolution.
- **The view is 10 units tall** (orthographic size 5; `TestingGroundBuilder.ViewHeight`). On a 1080p screen that's 108 px per unit, so Ren (2 units) shows about 216 px tall, close to her drawn size.
- **Framing is unchanged:** the composer, confiner and `CameraPan` are as before.

**Consequences:**
- About 18 × 10 units of the world on screen at 16:9: roughly 9 units ahead of her, about two full jumps. Levels should give warning of enemies and drops within that.
- Rooms need to be at least 10 units tall, and should be wider than 18, or the camera can't move.
- On 1440p and 4K screens she's drawn larger than her art, so slightly soft. Revisit with higher-resolution clips if that matters.
- The legacy pixel art (48 px per unit, point-filtered) now shows at a non-whole scale and looks uneven. It's being replaced (D19).
- **Later: a dynamic camera** (the user, 2026-11-30; not built yet).
  - Room scenes carry camera zones, trigger areas that blend to their own Cinemachine cameras by priority: wider for big halls and shafts, closer for tight spaces, fixed framings for vistas.
  - Boss arenas frame Ren and the boss together (a target group), within the arena's bounds.
  - The player camera gets look-ahead in the direction she moves, and short pushes or shakes for moments.
  - The 10-unit player camera stays the default.

## D21. One weapon, Ren's longsword (supersedes D13's four weapons)
**Status:** Accepted 2026-11-30 (the user's decision)

**Context:** D13 built four weapons swapped at rest points. The user wants one weapon with deep combat (many attacks and combos) instead. The sword is also drawn into her character art now: sheathed at her hip in every movement clip, which only works for one weapon.

**Decision:**
- **The longsword is her only weapon.** The two-handed sword, twin daggers and spear are dropped, and so is choosing a weapon in the rest menu.
- **The data model stays:** one `WeaponDefinition` asset holds the sword's moves, and `PlayerCombat` plays it. Its combo, charged attack and later moves grow in that asset.
- **The catalog and rest-menu weapon choice** (`PlayerWeapons`, `WeaponChannel`, the rest menu's list) stay in the code until the combat redesign. Then they can shrink to the one sword, or be removed.

**Consequences:**
- All combat work goes into one move set: forward combo, up, down, air moves, charged attack, and any ability-driven moves.
- The weapon tests for the other three weapons become dead weight; remove them with the cleanup.
- Upgrades, if any, change the one sword (sharpening, a stance, or her transformation) rather than swapping it.

---

## D22. Hurtboxes apart from movement bodies
**Status:** Accepted 2026-12-02 (the user: Ren's "hitbox is too wide, her cape and most of her front shouldn't have hitbox, it should be from her chest to her back only")

**Context:** Ren had one capsule, 0.8 wide, for both walls and floors and for being hit, so her cape and the air in front of her could be hit. Narrowing it would have changed how she meets walls (her wall slide is drawn against the capsule's edge) and ledges.

**Decision:**
- **Two colliders.** Her movement capsule stays as it was, on a new layer, **PlayerBody**, which collides with the world. A narrow capsule on a child, on **Player**, from her chest to her back and her feet to her head, is her hurtbox; `PlayerHurtbox` drops it with her body while she slides.
- **Every query on the Player layer finds only the hurtbox:** damage (enemies' attacks, contact, shots, spikes), enemies' senses, exits, pickups, doors. "Player" collides with nothing solid.
- **The same for the Husk:** his body on a new layer, **EnemyBody**; his hurtbox, a box round his torso on a child of his visual (it turns with him), on **Enemy**, which Ren's attacks find; his contact damage is that box. The placeholder enemies keep one collider on Enemy.
- **One-way floors' effectors use the layer matrix** (`useColliderMask = false`): their own mask, everything, also held up her hurtbox after her body dropped through.
- `PhysicsLayerSetup` adds the two layers (15, 16) and holds the rules.

**Consequences:** her movement and level-design numbers don't change. Anything new that looks for the player through physics finds her hurtbox; anything about where her body is (standing on something) should use PlayerBody. A new enemy with real art gets the same split.

---

## D23. Attacks hit with areas cut from their frames
**Status:** Accepted 2026-12-02 (the user: "most attacks shouldn't have hitbox outside its last pixel, getting hit even something not touching you or hitting something despite not touching is bad")

**Context:** each attack had one box for its whole hit window, the size of everything its clip drew in that window. The slash moves from frame to frame, so on most frames the box covered air (the chop's first hit frame still has the sword behind her, but its box hit in front).

**Decision:**
- **The art pipeline cuts the hit areas** (`tools/art/hit_shapes.py <manifest>`, settings in the manifest's `hit_shapes`): for each attack clip, for each 1/fps tick, small boxes covering what that frame draws of the attack, written to `<Name>.hitshapes.json` beside the clips. Ren's attack is the light pixels (blade and slash) away from her middle; the Husk's, what reaches in front of him above his knees.
- **During a swing's hit window, the boxes of the tick on screen are what it hits** (`PlayerCombat`, `MeleeAttacker`; `HitShapeSet` in Combat reads the file). A tick that draws none of the attack hits nothing. The clip is the one the animator plays (Ren's: the weapon's prefix and the state, such as `sword_combo1`; the Husk's: the attack's name). Without the file, or for a clip it lacks, the move's box, as before.
- **Hit windows still come from the moves' timings,** placed on the frames that strike (the chop and the single air swing moved to their slash frames, sword preset v20).
- The hitbox overlay draws the same boxes.

**Consequences:** re-cut after changing a character's frames (rerun the script after `build_character_frames.py`). A new attack clip needs adding to its manifest's `hit_shapes`. The boxes are as fine as the cells (0.08 units). A move's box (`offset`, `size`) remains its fallback and what the placeholder weapons use.

---

## D24. A hurtbox shape per animation
**Status:** Accepted 2026-12-02 (the user: "give me different animation capsules, for example, we crouch yet we still have full hitbox, we run and capsule is way behind")

**Context:** D22 gave Ren one narrow capsule. It stayed upright and centred whatever she did: full height while she crouched, behind her as she leaned into a run. Hurtboxes cut from every frame were tried and dropped: a body that changes shape every frame (hair, arms, a lunge) makes being hit feel random, worst during her own attacks.

**Decision:**
- **One shape per clip.** `tools/art/hurtboxes.py <manifest>` measures where the body is in each clip's frames (feet, head, the torso between: the silhouette with the smear and thin parts taken out, her face marking her head) and writes the typical capsule per clip (`<Name>.hurtboxes.json`: centre x, bottom, width, height, units from the feet, as drawn). The manifest's `hurtboxes` holds the settings and `overrides` for clips the measuring gets wrong (her guard poses, where her hands on the hilt look like a face).
- **`ClipHurtbox` (Combat)** reads the clip of the sprite on screen (frames are `<clip>_<n>`) and sets the hurtbox to its shape, mirrored to the way the sprite faces; the same shape for all of a clip's frames. A clip without one leaves the hurtbox as built (Ren's then drops with her body while sliding, `PlayerHurtbox`).
- **The Husk's hurtbox is a trigger:** its shape moves with his animation and his layer meets the ground. Ren's queries that look for enemies' bodies (her lunge's stop, the slam) include triggers.

**Consequences:** re-measure after a character's frames change (rerun the script). A new clip needs no work beyond that; one the measuring gets wrong needs an override. Supersedes D22's single shape, not its split between body and hurtbox.

---

## D25. Three save slots, each a whole campaign, saved continuously; the game opens on a title menu
**Status:** Accepted 2026-12-02 (the user: "menu with start -> load and 3 character saves, we won't have saves at any moment ... 1 save slot will be entire progression ... what you do is pretty much always latest on 1 save, another save could be used for new campaign"; the rest is Claude's, to change)

**Context:** D8 said how progress is stored but nothing saved it yet, and the game started straight in a room. The user wants a title menu, three slots, each slot one campaign that always holds its latest state, and no quicksave or loading earlier moments.

**Decision:**
- **Slots:** `SaveStore` (Core) keeps three slots as `slot1.json` to `slot3.json` in `Application.persistentDataPath/saves`, written to a temporary file first and then swapped in, so a crash mid-write keeps the last good save. A file that can't be read shows as empty, with a warning. `JsonUtility`; `SaveData` holds plain fields, enums by name, and a version.
- **Saved continuously by `GameSession`:** once `Begin(slot)` plays a slot, the session writes it by itself: at once on a rest (and so on a death), an unlock, a weapon change and a boss beaten; within 2 s for small changes (currency); and on quitting (and when the app is paused). No save or load in any menu.
- **What's saved:** the last rest point, currency, dropped currency, abilities, weapons, bosses beaten, play time. Not saved: the room she's in, health, regular kills. **A load puts her at her last rest point**, refilled, with regular enemies back, as after a rest (Claude's default, as in Hollow Knight; the user can change it).
- **The flow:** `GameFlow` (Core) shows the title when the game starts from Core. A slot request (the title menu, on the `SaveSlotRequests` channel) plays a slot (a new campaign at the session's start, or a saved one at its rest point) or erases it. Quit to title (the pause menu, the `QuitToTitle` channel) saves, unloads the room (`RoomLoader.LeaveRoom`) and shows the title. `RoomLoader` no longer starts the game by itself.
- **Development:** pressing Play in a room scene skips the title; that session has no slot and never saves. Tests never save either, unless they give the session a store of their own.
- **Menus:** the title menu (Start, then the three slots with Play and Erase, and a confirmation before erasing) and the pause menu (Resume, Quit to title, Quit game; Pause is Esc or Start) are UI Toolkit menus (D14). `MenuInputReader` drives whichever `IMenu` is open, and a menu takes no input in the frame it opens. A HUD (`GameHud`: portrait, health and guard bars, heal charges, currency) replaces the IMGUI one, which keeps only development notes.

**Consequences:** `companyName` (still `DefaultCompany`) is part of the save path: set it before a public build, or saves move. New progress (doors, walls, the map) goes in `SaveData` with a default that suits older saves; a change that can't work that way bumps `SaveData.CurrentVersion` and migrates in `GameSession.Apply`. World objects whose state persists need a `PersistentId`. Options, the map and settings menus are still to come.

---

## Template
```
## D<n>. <Decision in one line>
**Status:** Proposed | Accepted YYYY-MM-DD | Superseded by D<m>

**Context:** <the problem and the forces at play, 1–3 sentences>

**Decision:** <what we do>

**Consequences:** <what follows, what it rules out, when to revisit>
```
