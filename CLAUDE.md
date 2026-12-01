# Shattered Age

2D metroidvania. Unity 6 (`6000.6.10f1`), URP with the 2D Renderer, new Input System, Cinemachine.
Strictly 2D. One art style (the user's, 2026-11-30, D19, `docs/design/art-direction.md`): everything is designed as stills in ChatGPT (concepts, characters, scenery), and characters are animated with PixelLab's animator from one approved drawing each. The result reads a little pixelated, which the user is happy with. Scenery: ChatGPT art is concept only and never goes in the game; PixelLab draws the pieces in the style of its own conversion of the concept (the user, 2026-11-30; the training yard was first). Everything PixelLab drew on its own, with no concept behind it (the old hero frames, the pixel hub, enemy art), is legacy, to be replaced. Keep gameplay in units and clips data-driven.

## Layout
- `Assets/_Project/`: everything we own.
  - `Scripts/`: runtime code, assembly `ShatteredAge`, namespaces `ShatteredAge.<Area>`:
    - `Core/`: `GameSession` (the one global accessor), event channels (`EventChannel<T>`, `RoomTransitionChannel`), the room system (`Room`, `RoomSpawnPoint`, `RoomLoader`, `ScreenFader`, `CoreSceneBootstrap`), `CameraPan` (pans the player camera for an `ICameraPan`, inside the room), `IInteractable`, `IUnstableGround`, `PersistentId`, `AbilityId`, `WeaponId`, `WeaponChannel`, `BoolEventChannel`, `MenuPause`, `DialogueChannel`.
    - `Player/`: `PlayerController2D` (movement), `PlayerInputReader` (the only code that reads devices), `PlayerCombat` (attack: the ground combo, the up and crouch moves, the air combo that nearly holds her still in the air, once per jump, the down slash and other air swings, the charged attack), `PlayerDamageResponse` (knockback, hazards, death, respawn), `PlayerInteractor` (Interact), `PlayerHealing` (heal charges), `PlayerSafeGround`, `PlayerAbilities` (which abilities the player has), `PlayerDash`, `PlayerSprint` (running turns into a sprint once unlocked; off since 2026-12-02: not on the player), `PlayerLook` (crouch and look up; it asks the camera to pan through Core's `ICameraPan`), `PlayerSlide` (Down while running; lowers her body through the controller's `SetLowBody`), `PlayerDownSlam`, `PlayerGuard` (block and perfect parry; her drawn guard plays through `PlayerAnimator`), `PlayerRanged` (shots paid from a meter), `PlayerWeapons` (the catalog and the equipped weapon), `WeaponDefinition` (one weapon: attacks, charged attack, trait) and `WeaponPresets`, `PlayerAnimator` (picks the hero's animation from gameplay state, D16), plus settings assets. Wall jump, double jump and walking (`WalkHeld`, `IsWalking`) live in `PlayerController2D`.
    - `Combat/`: `Health` (with the guard hook and `HitOutcome`), `DamageInfo`, `ContactDamage`, `HitFlash`, `CombatQueries`, `Projectile`, `IParryable`.
    - `Enemies/`: `PatrolWalker` (the Crawler; with a turn pause and `WalkerAnimator`, the Burnished Husk), `Lunger` (the Charger), `Shooter`, `ArmouredFront` (the Armoured), `Diver` (the Flyer), `TrainingDummy` (a target that never dies and tallies hits; modes idle, strike, shoot and guard, switched with Interact through `TrainingDummySwitch`; animated by `TrainingDummyAnimator`).
    - `World/`: `RoomExit` (open room edge), `Door`, `RestPoint`, `CurrencyReward`, `StayDefeatedUntilRest`, `CurrencyMarker`, `AbilityPickup`, `WeaponPickup`, `WeakFloor`, `MovingPlatform`, `CrumblingPlatform`, `BuildingCutaway` (walk-in building whose front fades), `Npc` (greets through the dialogue channel), `ParallaxLayer` (background that follows the camera by a share of its movement).
    - `UI/`: `RestMenu` (UI Toolkit, weapon choice), `DialogueBox` (NPC lines), `InteractPrompt` ("E  Rest" over whatever the player can use), `MenuInputReader` (the only reader of the UI map), `DebugHud` (placeholder IMGUI HUD).
    - `DebugTools/`: `DebugMenu` and `TrainingDummyReadout` (development builds only).
  - `Editor/`: editor tools, assembly `ShatteredAge.Editor` (`SandboxBuilder`, `TestingGroundBuilder`, `BuildList`, `BatchTools`, `LightingTools`, `PhysicsLayerSetup`, `PixelArtImporter`, `HandDrawnArtImporter`, `CharacterAnimationBuilder`).
  - `Art/`: game art. `Art/Placeholder/` holds the generated graybox sprites (128 PPU). `Art/Characters/<Name>/` holds a character's processed frames (`Frames/<clip>/`), its `<Name>.clips.json` and its generated `Animations/` (clips and controller). `Art/Environment/Hub/` holds the hub's scenery: one folder per building (front, interior, cellar), plus `Street/`, `Props/` and `Background/`. `Art/Environment/TrainingYard/` holds the combat wing's (`tools/art/yard_scenery.json`), `Art/Characters/TrainingDummy/` the dummy's frames (`tools/art/dummy.json`), and `Art/Characters/Husk/HandDrawn/Cream/` the Burnished Husk's (`tools/art/husk.json`, at 105.2 px per unit, recoloured to cream and softened to 92% of its detail by the pipeline's `recolour` and `soften` options). Hand-drawn clips (ChatGPT art, since 2026-11-29) go in `Art/Characters/<Name>/HandDrawn/<Variant>/<clip>/`: `Human` now, porcelain stages later. They import through `HandDrawnArtImporter` (smooth, uncompressed, mipmapped, 111 px per unit; a clip drawn at another size can set its own in an `import.json` beside its frames). Since 2026-11-29 every hero clip is PixelLab's animator run from one approved ChatGPT drawing of her (`tools/art/hero.json` explains). Everything else outside `Placeholder` imports through `PixelArtImporter`.
  - `Tests/PlayMode/`: play mode tests, assembly `ShatteredAge.Tests.PlayMode`. `TestWorld` holds the shared builders and waits.
  - `Input/GameControls.inputactions`: the project-wide actions. `Gameplay` map: Move (Up/Down standing still look up and crouch; Down while running slides), Walk (Left Ctrl; a light stick tilt also walks), Jump (K / Space), Attack (J; with Up: the up attack; with Down on the ground: the crouch attack), Dash (Left Shift; Down + Dash in the air slams), Parry (L; hold to block), Ranged (I), Interact (E), Heal (Q), Map, Pause. `UI` map comes from the template, with Space and E added to Submit; menus use Navigate, Submit and Cancel.
  - `Settings/`: data assets (e.g. `Player/PlayerMovementSettings.asset`, `Player/Weapons/<Weapon>.asset` (one per weapon, D13), `Physics/NoFriction`, `Events/RoomTransitions.asset`, `Events/Rested.asset`, `Events/MenuOpen.asset`).
  - `UI/`: UI Toolkit assets (D14): `PanelSettings.asset`, `Theme/ShatteredAgeTheme.tss` (imports Unity's default runtime theme), and one folder per screen or widget (`RestMenu/`, `DialogueBox/`, `InteractPrompt/`, each a `.uxml` and `.uss`).
  - `Scenes/Core.unity`: the persistent scene (player, camera, session, room loader, HUD, debug menu). Index 0 in the build list.
  - `Scenes/Rooms/TestingGround/`: the testing-ground rooms (`TestingGround_Stage`, `TestingGround_Hub`, four wings, the Husk yard left of the training yard (`TestingGround_Husk`: the yard's scenery and one Burnished Husk), and one room per movement ability), generated by `TestingGroundBuilder`. The demo starts in the training yard (`TestingGround_Combat`, at its shrine; the user, 2026-11-30), which is also where she comes back before resting anywhere (`TestingGroundBuilder.StartRoom`); the Stage (plain ground and only her) and the other rooms are reached through the debug menu. They come next in the build list. The hub is a small settlement (`docs/design/hub.md`): walk-in houses with jump-through floors and basements, a ruined tower, four NPCs and the shrine (rest point).
  - `Scenes/Sandbox/MovementSandbox.unity`: standalone graybox test scene, last in the build list.
- `Assets/Settings/`: URP assets from the template (`UniversalRP`, `Renderer2D`, the 2D scene template). Leave them where they are.
- `tools/unity.sh`: headless Unity helper (below).
- `tools/art/`: the art pipeline. `build_character_frames.py <manifest>` downloads a character's PixelLab animation jobs, cleans and anchors the frames (feet at the bottom centre), and writes them into `Art/Characters/<Name>/`. Each character has a manifest (`hero.json`) listing its clips: PixelLab job, frames, fps, loop. A clip can also come from a frame sheet converted with `image_to_pixelart` (`pairs`, `cells`, `holds`; see `sheet_frames`), or from a hand-drawn strip on a dark sheet (`strip`; see `strip_frames`), or from separate PNG frames (`files`; see `file_frames`: edge cleanup, lining frames up on her torso). The key frames new art is generated from (Ren's attack base, the guard and crouch keys, the yard's style anchors) are in `tools/art/keys/`; takes the user liked but didn't use, as frame strips, in `tools/art/candidates/`. Work in progress goes to `Logs/art-tests/`; move rejected takes to `archive/drafts/` when done. More in `docs/design/art-direction.md`. It needs Pillow (`pip install pillow`). Rebuild the testing ground afterwards to regenerate the clips. `build_scenery.py hub_scenery.json` does the same for scenery: it downloads, crops, keys out the background and masks each image, and writes the sprites into `Art/Environment/Hub/`. A building's colliders come from pixel measurements of its art (`BuildingArt` in `TestingGroundBuilder`), so re-measure after replacing a building's art.
- `docs/todo.md`: the user's queue of what to build next, with open questions. Read it at the start of a session; move items into their design docs once built.
- `docs/architecture/decisions.md`: architecture decision log (D1, D2, ...). Change a decision by adding one that supersedes it.
- `docs/design/`: game design decisions, which the user makes. `world.md` holds the world structure and production order; `testing-ground.md` holds the testing-ground plan (the current phase); `core-loop.md` holds currency, death, healing, rest points and enemy respawning; `abilities.md` holds one spec per ability; `enemies.md` and `combat.md` hold the enemy roster and combat moves; `world-elements.md` holds platforms and secrets; `weapons.md` holds the four weapons; `art-direction.md` holds the art direction; `hub.md` holds the hub (buildings, NPCs); `dialogue.md` holds how dialogue is shown (bubbles while developing; visual-novel portraits with voice acting in the finished game); `story/` holds the story: `premise.md` (the world and its disease, Sinter at home and other names by belief: Burnish, Grace, Stilling, Vitrification; the primes and what defeating them costs the heroine, the wanderer, the endings), `areas.md` (the areas, each a society's answer to the miasma, with its prime), and `concept/` (concept art).
- `archive/`: art and tools we stopped using (`archive/README.md`): the old pixel-art Ren, the ChatGPT frame sheets, the skeleton posing script. `archive/drafts/` holds every local PixelLab take, preview and check screenshot; it's gitignored, so it exists only on the machine that made them.
- `docs/archive/`: designs we dropped but may reuse elsewhere. `orphans-story/` is the first story (archived 2026-11-29); it isn't this game's story.
- `.claude/`: Claude Code setup for this project (below).

## Claude Code setup
- `CLAUDE.md` (this file): project instructions, committed. Keep it current when the layout or conventions change.
- `.claude/memory/`: Claude's auto memory for this project, committed with the repo. `MEMORY.md` is the index Claude loads each session; each other file holds one fact. Don't put secrets or personal details there: anyone with repo access can read it.
- `.claude/settings.local.json`: personal settings, gitignored. It sets `autoMemoryDirectory` to the absolute path of `.claude/memory`. Claude Code ignores that key in the committed `.claude/settings.json` for security, so after a fresh clone, or on another machine, create this file again with that machine's path:
  ```json
  { "autoMemoryDirectory": "C:/path/to/shattered-age/.claude/memory" }
  ```
- `.claude/settings.json`: shared settings. Enables Unity's official plugin `unity@claude-plugins-official` (skills only, no MCP server). Useful skills: `unity-cli`, `create-2d-physics`, `sprite-editor`, `manage-sprite-atlas`, `create-tile-palette-or-rule-tiles`, `urp-postprocessing`, `ui-uitk`, `audio-setup-mixers`. Ignore the monetization, multiplayer and 3D ones. `2d-pixel-perfect` no longer applies: the game left the pixel-perfect camera (D20).
- `.claude/hooks/`: project hooks, wired in `.claude/settings.json`. They run in Git Bash; review or switch them off with `/hooks`.
  - `compile-check.sh` (Stop): at the end of Claude's turn, if C#, asmdefs or the package manifest changed since the last clean compile and the editor is open and not playing, runs `unity recompile` and sends any errors back to Claude. State lives in `Logs/claude-hooks/`. It doesn't replace the `verify` skill.
  - `block-asset-edits.sh` (before Edit/Write): while the editor is open, refuses hand edits to Unity-serialized files (`.unity`, `.prefab`, `.asset`, `.mat`, `.anim`, `.controller`, `.meta` and similar).
  - `ask-before-publish.sh` (before Bash/PowerShell): `git push`, `gh pr create/merge` and `gh release create` always ask the user first, even in auto mode.
- `.claude/skills/unity-pipeline/`: Unity's skill for the Pipeline package, copied in by `unity skill install claude-code --local --skill unity-pipeline`. After upgrading the package, run `unity skill refresh`.
- `.claude/skills/architecture/`: our architecture skill (workflow, wiring and data rules, patterns, review checklist) and `systems.md`, the module map. Use it before adding or restructuring systems. Keep `systems.md` current.
- `.claude/skills/verify/`: our "is it done" check: compile, tests, console, and a live play-mode check with screenshots. Use it at the end of every change.
- `.claude/skills/playmode-test/`: how we write PlayMode tests (built in code, intent-driven, physics-step waits).
- `.claude/skills/new-enemy/`: recipe for a new enemy, from brief to component, generated prefab, sandbox placement and tests.
- `.claude/skills/new-ability/`: recipe for a player ability, from the agreed spec to unlocking, behaviour, input, settings, its testing-ground room, tests and a live check.
- `.claude/skills/metroidvania-design/`: design knowledge (gating, abilities, world, enemies, pacing) and level-design numbers from the movement settings. Design decisions go in `docs/design/`, and the user makes them.

## Unity CLI and the live editor
The Unity CLI (`unity`, installed with `winget install Unity.CLI`, signed in through the Hub's account) controls the open editor through the `com.unity.pipeline` package. Start with `unity status` and look for state `ready`. If the editor is closed and you need it, `unity open .` then `unity status --until-ready`.
```
unity recompile                                     # compile, report errors (~4 s)
unity command console get --level warn              # read the console
unity command test run --mode playmode --async-tests true   # then poll: unity command test status --detail summary
unity command editor.playmode start | stop
unity command capture game_view --output-path Logs/batch/live-game.png
unity command scene open --path Assets/_Project/Scenes/Sandbox/MovementSandbox.unity
unity command script eval --code '<C#>'             # run C# in the editor, e.g. call SandboxBuilder.Build()
unity command                                       # list every command group
unity docs Rigidbody2D.Slide --content              # scripting API page as Markdown, for this editor version (offline)
unity docs --package com.unity.cinemachine --content    # a package's manual, at the version we use
unity docs toc --manual                             # manual pages and their URLs (manual pages can't be printed; read the URL)
```
- For captures, first set the game view to 1920x1080 so Ren shows at her real size: `script eval --code 'UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1920, 1080, "FHD"); return "ok";'`.
- Unity APIs change between versions, so check anything you're unsure of before relying on memory: `unity docs` for the API reference, the package source in `Library/PackageCache/` for packages (Cinemachine, Input System, URP, 2D), and `unity recompile` as the final word.
- Run `unity` from the Bash tool. PowerShell 5.1 breaks quotes inside `--code`.
- Add `--caller plugin --skill <skill name>` to `unity command` calls (the `unity-cli` skill asks for it) and `--format json` when parsing.
- While the editor is open, don't hand-edit `.unity`, `.prefab` or `.asset` files: the editor won't see the change. Use `unity command` or an editor script. A hook enforces this.
- The editor may open on an untitled scene. Open the sandbox before capturing.
- If the editor has compile errors at startup it boots into Safe Mode and Pipeline can't connect. `unity status` lists the errors; fix them in the source.
- A one-time "Pipeline: Failed to refresh descriptor ... (error 5)" warning at editor startup is harmless.

## Running Unity headless
Unity allows one editor per project. These commands fail if the project is open in the editor; use the live commands above instead.
```
tools/unity.sh check                    # import + compile, print errors
tools/unity.sh test [PlayMode|EditMode] # run tests, print pass/fail summary
tools/unity.sh exec ShatteredAge.EditorTools.SandboxBuilder.Build   # any static editor method
tools/unity.sh shot [scene] [out.png] [-views "x,y;..."] [-hide "Front"]   # level overview + main-camera view; -views adds 1280x720 close-ups at game scale (parallax placed), -hide hides renderers by name
unity test --mode PlayMode -o Logs/batch/test-results.xml   # CLI alternative; exit 8 means failures, details in the XML
```
Each run takes about 25–40 s. The first run after a package change takes about 2 min. Logs go to `Logs/batch/`.

## Conventions
- Tuning numbers shared between instances go in settings ScriptableObjects. Per-prefab values are serialized fields with tooltips. Never hard-code them, and never keep runtime state in a ScriptableObject (D2).
- Controllers take intent through properties and methods (`MoveInput`, `JumpHeld`, `PressJump()`). `PlayerInputReader` is the only place that reads devices. Tests, AI and cutscenes drive controllers directly.
- Domain reload on entering Play mode is OFF (Enter Play Mode Options). Static fields keep their values between plays. Avoid mutable statics, or reset them in `[RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]`.
- Unity 6.6 API: `Rigidbody2D.linearVelocity`; `FindAnyObjectByType` / `FindObjectsByType<T>()` (the sort-mode overloads are obsolete).
- Cinemachine is the built-in 6.6.0 package (CM3 API, `Unity.Cinemachine` namespace). Unity overrides any registry version.
- Physics layers: 6 Ground, 7 OneWayPlatform, 8 Player, 9 Enemy, 10 PlayerHitbox, 11 EnemyHitbox, 12 Hazard, 13 Interactable, 14 RoomBounds.
- The collision matrix is defined in `Editor/PhysicsLayerSetup.cs`. Change it there and run *Tools > Shattered Age > Apply Physics Layer Rules* (the sandbox builder runs it too), not in the Project Settings UI. The player and enemies pass through each other.
- Combat: anything hurtable has a `Health`. Other components react to its `Damaged`/`Died` events (knockback, flash, death). Hits are physics queries (`Physics2D.OverlapBox`, `Collider2D.Overlap`) with explicit layer masks, not trigger callbacks. A swing hits each target once; repeated contact damage is limited by the target's invulnerability window.
- `HitFlash` tints sprites. That works for white placeholders but can't brighten real art; replace it with a flash shader when final art arrives.
- Menus (D14): UI Toolkit, with layout in UXML, style in USS, and C# that only toggles USS classes. `MenuInputReader` reads the UI map; while a menu is open, `PlayerInputReader` turns Gameplay off and `MenuPause` stops time. Menus change gameplay only through channels. A menu can't be checked headless; check it live.
- Weapons (D13, D21, `docs/design/weapons.md`): one weapon, Ren's longsword (the user, 2026-11-30); depth comes from its attacks and combos. `PlayerCombat` plays its `WeaponDefinition`. The four-weapon catalog and the rest menu's weapon choice are still in the code until the combat redesign removes or shrinks them.
- Core loop (`docs/design/core-loop.md`):
  - Death drops all carried currency at the last safe ground (the `CurrencyMarker` shows it) and counts as a rest; the player respawns at the last rest point (`GameSession.Respawn`) with the room reloaded.
  - Resting refills health and heal charges, and brings regular enemies back.
  - Enemies stay dead until a rest only if they have `StayDefeatedUntilRest` and a unique `PersistentId`.
  - In the sandbox (no session), death returns to `PlayerDamageResponse.RespawnPoint`.
  - While testing, every ability is unlocked from the start (`GameSession.StartWithAllAbilities`, set by the builder; the user, 2026-11-30). Turn it off for the final game, where abilities are found in the world.
- Rooms (D6, D12): play from `Core`, or press Play in any room scene and Core loads under it. Each room scene has a `Room` at its root (bounds and spawn points), its own Global Light 2D and no camera. Scene names must be unique, because rooms load by name. Exits, doors and the debug menu send `RoomTransitionRequest`s (room plus spawn id) over the `RoomTransitionChannel`.
- `TestingGroundBuilder.Build` (*Tools > Shattered Age > Rebuild Testing Ground*) rebuilds Core and the testing-ground rooms. In builders, reload assets with `AssetDatabase.LoadAssetAtPath` after `EditorSceneManager.OpenScene`. Opening a scene unloads unreferenced assets, and `SerializedObject` saves a stale reference as null.
- Floors are flat side view (the user, 2026-11-30): every walkable surface is a straight, level top edge with the ground's cross-section below, never a perspective floor (this isn't a beat 'em up).
- Sorting layers, back to front: Background, Midground, Default, Characters, Effects, Foreground. On Midground, scenery behind her sits below order 3, a room's haze at 3, and the play plane (the ground she walks on, hazards) from 5 up, so the haze lies between them (`HazeOrder`, `PlayPlaneOrder` in the builder; the user chose haze over outlines for readability, 2026-12-01). Her sprite sits 0.03 units into the floor (`HeroFeetSink`), so she doesn't hover over its top line.
- 2D lights only light the sorting layers listed on them. After adding a sorting layer, run *Tools > Shattered Age > Make 2D Lights Affect All Sorting Layers*, or sprites render black.
- Scale (D17): the player is 2 units tall with the pivot at the feet. Ren's clips import at 111 px per unit (`HandDrawnArtImporter`), except the sword combo (`sword_combo1-3`) at 91: its art is drawn at 82% so the raised sword fits PixelLab's 256 canvas (`pixels_per_unit` in `tools/art/hero.json`); the legacy pixel art at 48; placeholders at 128. The Core camera (D20) renders at the screen's resolution and shows 10 units of height (orthographic size 5, `TestingGroundBuilder.ViewHeight`), so Ren shows about 216 px tall at 1080p. There's no pixel-perfect camera any more.
- Animation (D16): characters animate frame by frame. `PlayerAnimator` picks the state; clips come from `tools/art/` and `CharacterAnimationBuilder`. To add or replace a clip, change the manifest, run the pipeline, then rebuild the testing ground. A clip drawn facing the camera needs a `_left` variant (frames with `"flip": true` in the manifest), or facing left mirrors the sword into her left hand.
- `SandboxBuilder.Build` always rebuilds the sandbox scene. It keeps existing sprites, the prefab and the settings assets; delete one to regenerate it.

## Environment notes
- Unity Hub is the Microsoft Store (MSIX) build, so its license lives in the packaged AppData. Headless runs normally license fine. If they fail with "No valid Unity Editor license found" (and `unity license` lists nothing), open the editor once with `unity open .`: that refreshed the license on 2026-11-26. A "LicensingClient has failed validation" line and "CreateDirectory ... Unity/Caches failed" in batch logs are harmless.
- Git LFS covers images, audio, video, fonts and art source files (`.gitattributes`). Unity SmartMerge is set as the merge driver in `.git/config`.

## Open decisions
- `companyName` in Player Settings is still `DefaultCompany`. It changes the save-file path, so set it before any public build.
- The remote is `origin` (GitHub). Push only when the user says so.
- How to author levels: with pixel art, tilemaps (rule tiles) are the natural fit. Decide with the style guide.
- Slopes are not handled yet: the frictionless player collider slides down slopes.
