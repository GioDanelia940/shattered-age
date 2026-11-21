# Shattered Age

2D metroidvania. Unity 6 (`6000.6.10f1`), URP with the 2D Renderer, new Input System, Cinemachine.
Strictly 2D with hand-drawn (not pixel-art) sprites. Placeholder art for now; final art will be bought or AI-generated.

## Layout
- `Assets/_Project/`: everything we own.
  - `Scripts/`: runtime code, assembly `ShatteredAge`, namespaces `ShatteredAge.<Area>`:
    - `Player/`: `PlayerController2D` (movement), `PlayerInputReader` (the only code that reads devices), `PlayerCombat` (attack), `PlayerDamageResponse` (knockback, death, respawn), plus settings assets.
    - `Combat/`: `Health`, `DamageInfo`, `ContactDamage`, `HitFlash`, `CombatQueries`.
    - `Enemies/`: `PatrolWalker`.
    - `UI/`: `DebugHud` (placeholder IMGUI HUD).
  - `Editor/`: editor tools, assembly `ShatteredAge.Editor` (`SandboxBuilder`, `BatchTools`, `LightingTools`, `PhysicsLayerSetup`).
  - `Tests/PlayMode/`: play mode tests, assembly `ShatteredAge.Tests.PlayMode`.
  - `Input/GameControls.inputactions`: the project-wide actions. `Gameplay` map: Move, Jump, Attack, Dash, Interact, Map, Pause. `UI` map comes from the template.
  - `Settings/`: data assets (e.g. `Player/PlayerMovementSettings.asset`, `Physics/NoFriction`).
  - `Scenes/Sandbox/MovementSandbox.unity`: graybox test room. It is the only scene in the build list for now.
- `Assets/Settings/`: URP assets from the template (`UniversalRP`, `Renderer2D`, the 2D scene template). Leave them where they are.
- `tools/unity.sh`: headless Unity helper (below).
- `.claude/`: Claude Code setup for this project (below).

## Claude Code setup
- `CLAUDE.md` (this file): project instructions, committed. Keep it current when the layout or conventions change.
- `.claude/memory/`: Claude's auto memory for this project, committed with the repo. `MEMORY.md` is the index Claude loads each session; each other file holds one fact. Don't put secrets or personal details there: anyone with repo access can read it.
- `.claude/settings.local.json`: personal settings, gitignored. It sets `autoMemoryDirectory` to the absolute path of `.claude/memory`. Claude Code ignores that key in the committed `.claude/settings.json` for security, so after a fresh clone, or on another machine, create this file again with that machine's path:
  ```json
  { "autoMemoryDirectory": "C:/path/to/shattered-age/.claude/memory" }
  ```
- `.claude/settings.json`: shared settings (permissions, hooks, plugins). Not created yet.

## Running Unity headless
Unity allows one editor per project. These commands fail if the project is open in the editor.
```
tools/unity.sh check                    # import + compile, print errors
tools/unity.sh test [PlayMode|EditMode] # run tests, print pass/fail summary
tools/unity.sh exec ShatteredAge.EditorTools.SandboxBuilder.Build   # any static editor method
tools/unity.sh shot [scene] [out.png]   # render level overview + main-camera view (default Logs/batch/scene.png)
```
Each run takes about 25–40 s. The first run after a package change takes about 2 min. Logs go to `Logs/batch/`.
When the user has the editor open, edit files only; Unity recompiles when its window gets focus.

## Conventions
- Tunable gameplay numbers go in ScriptableObjects, not in code constants.
- Controllers take intent through properties and methods (`MoveInput`, `JumpHeld`, `PressJump()`). `PlayerInputReader` is the only place that reads devices. Tests, AI and cutscenes drive controllers directly.
- Domain reload on entering Play mode is OFF (Enter Play Mode Options). Static fields keep their values between plays. Avoid mutable statics, or reset them in `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Unity 6.6 API: `Rigidbody2D.linearVelocity`; `FindAnyObjectByType` / `FindObjectsByType<T>()` (the sort-mode overloads are obsolete).
- Cinemachine is the built-in 6.6.0 package (CM3 API, `Unity.Cinemachine` namespace). Unity overrides any registry version.
- Physics layers: 6 Ground, 7 OneWayPlatform, 8 Player, 9 Enemy, 10 PlayerHitbox, 11 EnemyHitbox, 12 Hazard, 13 Interactable, 14 RoomBounds.
- The collision matrix is defined in `Editor/PhysicsLayerSetup.cs`. Change it there and run *Tools > Shattered Age > Apply Physics Layer Rules* (the sandbox builder runs it too), not in the Project Settings UI. The player and enemies pass through each other.
- Combat: anything hurtable has a `Health`. Other components react to its `Damaged`/`Died` events (knockback, flash, death). Hits are physics queries (`Physics2D.OverlapBox`, `Collider2D.Overlap`) with explicit layer masks, not trigger callbacks. A swing hits each target once; repeated contact damage is limited by the target's invulnerability window.
- `HitFlash` tints sprites. That works for white placeholders but can't brighten real art; replace it with a flash shader when final art arrives.
- The player respawns at their start position on death. `PlayerDamageResponse.RespawnPoint` is the hook for checkpoints.
- Sorting layers, back to front: Background, Midground, Default, Characters, Effects, Foreground.
- 2D lights only light the sorting layers listed on them. After adding a sorting layer, run *Tools > Shattered Age > Make 2D Lights Affect All Sorting Layers*, or sprites render black.
- Scale: the player is about 2 units tall with its pivot at the feet. Placeholders are 128 px per unit. Decide the final PPU when real art arrives.
- `SandboxBuilder.Build` always rebuilds the sandbox scene. It keeps existing sprites, the prefab and the settings assets; delete one to regenerate it.

## Environment notes
- Unity Hub is the Microsoft Store (MSIX) build, so its license lives in the packaged AppData. Headless runs still license fine. A "LicensingClient has failed validation" line and "CreateDirectory ... Unity/Caches failed" in batch logs are harmless.
- Git LFS covers images, audio, video, fonts and art source files (`.gitattributes`). Unity SmartMerge is set as the merge driver in `.git/config`.

## Open decisions
- `companyName` in Player Settings is still `DefaultCompany`. It changes the save-file path, so set it before any public build.
- The remote is `origin` (GitHub). Push only when the user says so.
- How to author levels for hand-drawn art: painted art over invisible collision shapes, tilemaps, or SpriteShape.
- Slopes are not handled yet: the frictionless player collider slides down slopes.
