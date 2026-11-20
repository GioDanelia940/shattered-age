# Shattered Age

2D metroidvania. Unity 6 (`6000.6.10f1`), URP with the 2D Renderer, new Input System, Cinemachine.
Strictly 2D with hand-drawn (not pixel-art) sprites. Placeholder art for now; final art will be bought or AI-generated.

## Layout
- `Assets/_Project/`: everything we own.
  - `Scripts/`: runtime code, assembly `ShatteredAge`, namespaces `ShatteredAge.<Area>` (e.g. `ShatteredAge.Player`).
  - `Editor/`: editor tools, assembly `ShatteredAge.Editor` (`SandboxBuilder`, `BatchTools`, `LightingTools`).
  - `Tests/PlayMode/`: play mode tests, assembly `ShatteredAge.Tests.PlayMode`.
  - `Input/GameControls.inputactions`: the project-wide actions. `Gameplay` map: Move, Jump, Attack, Dash, Interact, Map, Pause. `UI` map comes from the template.
  - `Settings/`: data assets (e.g. `Player/PlayerMovementSettings.asset`, `Physics/NoFriction`).
  - `Scenes/Sandbox/MovementSandbox.unity`: graybox test room. It is the only scene in the build list for now.
- `Assets/Settings/`: URP assets from the template (`UniversalRP`, `Renderer2D`, the 2D scene template). Leave them where they are.
- `tools/unity.sh`: headless Unity helper (below).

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
- Physics layers: 6 Ground, 7 OneWayPlatform, 8 Player, 9 Enemy, 10 PlayerHitbox, 11 EnemyHitbox, 12 Hazard, 13 Interactable, 14 RoomBounds. The collision matrix is still default.
- Sorting layers, back to front: Background, Midground, Default, Characters, Effects, Foreground.
- 2D lights only light the sorting layers listed on them. After adding a sorting layer, run *Tools > Shattered Age > Make 2D Lights Affect All Sorting Layers*, or sprites render black.
- Scale: the player is about 2 units tall with its pivot at the feet. Placeholders are 128 px per unit. Decide the final PPU when real art arrives.
- `SandboxBuilder.Build` always rebuilds the sandbox scene. It keeps existing sprites, the prefab and the settings assets; delete one to regenerate it.

## Environment notes
- Unity Hub is the Microsoft Store (MSIX) build, so its license lives in the packaged AppData. Headless runs still license fine. A "LicensingClient has failed validation" line and "CreateDirectory ... Unity/Caches failed" in batch logs are harmless.
- Git LFS covers images, audio, video, fonts and art source files (`.gitattributes`). Unity SmartMerge is set as the merge driver in `.git/config`.

## Open decisions
- `companyName` in Player Settings is still `DefaultCompany`. It changes the save-file path, so set it before any public build.
- No git remote yet.
- How to author levels for hand-drawn art: painted art over invisible collision shapes, tilemaps, or SpriteShape.
- Slopes are not handled yet: the frictionless player collider slides down slopes.
