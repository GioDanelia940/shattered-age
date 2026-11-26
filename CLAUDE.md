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
- `docs/architecture/decisions.md`: architecture decision log (D1, D2, ...). Change a decision by adding one that supersedes it.
- `docs/design/`: game design decisions, which the user makes. `world.md` holds the world structure and production order; `testing-ground.md` holds the testing-ground plan (the current phase).
- `.claude/`: Claude Code setup for this project (below).

## Claude Code setup
- `CLAUDE.md` (this file): project instructions, committed. Keep it current when the layout or conventions change.
- `.claude/memory/`: Claude's auto memory for this project, committed with the repo. `MEMORY.md` is the index Claude loads each session; each other file holds one fact. Don't put secrets or personal details there: anyone with repo access can read it.
- `.claude/settings.local.json`: personal settings, gitignored. It sets `autoMemoryDirectory` to the absolute path of `.claude/memory`. Claude Code ignores that key in the committed `.claude/settings.json` for security, so after a fresh clone, or on another machine, create this file again with that machine's path:
  ```json
  { "autoMemoryDirectory": "C:/path/to/shattered-age/.claude/memory" }
  ```
- `.claude/settings.json`: shared settings. Enables Unity's official plugin `unity@claude-plugins-official` (skills only, no MCP server). Useful skills: `unity-cli`, `create-2d-physics`, `sprite-editor`, `manage-sprite-atlas`, `create-tile-palette-or-rule-tiles`, `urp-postprocessing`, `ui-uitk`, `audio-setup-mixers`. Ignore the monetization, multiplayer, 3D and pixel-art ones.
- `.claude/hooks/`: project hooks, wired in `.claude/settings.json`. They run in Git Bash; review or switch them off with `/hooks`.
  - `compile-check.sh` (Stop): at the end of Claude's turn, if C#, asmdefs or the package manifest changed since the last clean compile and the editor is open and not playing, runs `unity recompile` and sends any errors back to Claude. State lives in `Logs/claude-hooks/`. It doesn't replace the `verify` skill.
  - `block-asset-edits.sh` (before Edit/Write): while the editor is open, refuses hand edits to Unity-serialized files (`.unity`, `.prefab`, `.asset`, `.mat`, `.anim`, `.controller`, `.meta` and similar).
  - `ask-before-publish.sh` (before Bash/PowerShell): `git push`, `gh pr create/merge` and `gh release create` always ask the user first, even in auto mode.
- `.claude/skills/unity-pipeline/`: Unity's skill for the Pipeline package, copied in by `unity skill install claude-code --local --skill unity-pipeline`. After upgrading the package, run `unity skill refresh`.
- `.claude/skills/architecture/`: our architecture skill (workflow, wiring and data rules, patterns, review checklist) and `systems.md`, the module map. Use it before adding or restructuring systems. Keep `systems.md` current.
- `.claude/skills/verify/`: our "is it done" check: compile, tests, console, and a live play-mode check with screenshots. Use it at the end of every change.
- `.claude/skills/playmode-test/`: how we write PlayMode tests (built in code, intent-driven, physics-step waits).
- `.claude/skills/new-enemy/`: recipe for a new enemy, from brief to component, generated prefab, sandbox placement and tests.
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
tools/unity.sh shot [scene] [out.png]   # render level overview + main-camera view (default Logs/batch/scene.png)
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
