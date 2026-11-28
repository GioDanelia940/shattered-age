---
name: verify
description: Prove a Shattered Age change works before calling it done. Covers compile, console, PlayMode tests and, for behaviour, feel or visual changes, a live play-mode check with screenshots that you actually look at. Uses the open Unity editor through the Unity CLI when one is connected, and headless tools/unity.sh otherwise. Use at the end of any code, scene, prefab or settings change; when the user asks to check, test, verify or "see if it works"; and before offering a commit.
---

# Verify

A change is done when every step below that applies has passed and the report says what ran. Compiling alone proves nothing about behaviour.

Run `unity` from the **Bash tool**. PowerShell 5.1 mangles the quotes inside `--code`. Put a command's own flags after the `--` fence so the CLI doesn't swallow names like `--timeout`.

```bash
export UNITY_NO_CONSENT_PROMPT=1
C="--caller plugin --skill verify --no-banner --format json"
P=ShatteredAge.Player.PlayerController2D
```

## 0. Pick the mode

`unity status --no-banner --format json`
- **An instance in state `ready`:** use **live** mode.
- **No instance:** use **headless** mode (`tools/unity.sh`). Don't open the editor just to verify unless the user asked; headless covers compiling and tests.
- **Safe Mode reported:** the editor started with compile errors and the CLI can't connect. `unity status` lists the errors; fix them in the source first.
- **Live, before changing anything:** run `unity command editor status $C`. If `playMode` isn't `stopped`, the user is playing. Only read; don't start, stop or pause anything, and tell them.

## 1. Compile

- **Live:** `unity recompile --no-banner --format json`. Expect `data.failed: false` and `summary.errors: 0`. Takes about 4 s.
- **Headless:** `tools/unity.sh check`. Expect `check: OK`.

Fix any warnings our own code introduced.

The `compile-check.sh` Stop hook also compiles at the end of each turn when the editor is open, but it skips play mode and a closed editor. Run this step anyway.

## 2. Tests

Live (the full suite takes about 15 s):
```bash
unity command test run $C -- --mode playmode --async-tests true
unity command test status $C -- --detail summary    # repeat every few seconds until "status":"completed"
unity command test status $C -- --detail failures   # when anything failed
```
- **Headless:** `tools/unity.sh test`, which runs PlayMode by default.
- **Iterating:** narrow the run with `--filter <TestClass or TestName>`, but run the whole suite before finishing.
- **Before starting a run:** make sure play mode is stopped (`editor status`) and the editor isn't reloading after a compile (`unity status --until-ready`). Turn auto-tick on (`editor set_auto_tick --enabled true`): an unfocused editor otherwise crawls through play mode tests.
- **A run stuck on "running":** look in the console. "This cannot be used during play mode" from `SaveModifiedSceneTask` means the run started during play mode and crashed. Stop play mode and start a new run.
- **EditMode:** there are no EditMode tests yet. Use `--mode editor` when there are.

## 3. Console

- **Live:** `unity command console status $C` must report `groundTruth.consoleErrors: 0`. For details: `unity command console get $C -- --level warn --tail 50`.
  - Known harmless: one "Pipeline: Failed to refresh descriptor ... (error 5)" warning at editor startup.
- **Headless:** `tools/unity.sh` already prints errors from the log.

## 4. See it running

Do this step when behaviour, feel or visuals changed. Tests prove the numbers; this shows that the game looks and plays right. It needs live mode. Headless can only render a still image: `tools/unity.sh shot [scene] [out.png]`.

**Set up.** Use `MovementSandbox` for movement and combat in isolation. Use `Scenes/Core.unity` (or a room scene, which loads Core under it) for rooms, transitions, respawning and anything that needs `GameSession`. Read the state with `ShatteredAge.Core.GameSession.Current.CurrentRoom`. To move between rooms, raise the `RoomTransitionChannel` held by the `RoomLoader`, or use the debug menu.
```bash
unity command scene list_open $C            # if MovementSandbox isn't the open scene:
unity command scene open $C -- --path Assets/_Project/Scenes/Sandbox/MovementSandbox.unity
unity command editor set_auto_tick $C -- --enabled true    # without it, an unfocused editor freezes play mode
unity command console clear $C
unity command editor.playmode start $C
unity status --until-ready --no-banner --format json > /dev/null
unity command job wait $C -- --condition '{"member":"UnityEngine.Time.frameCount","op":"changed"}' --timeout 10
```
The last command must return `"met":true`. If it doesn't, the game is frozen, and anything you observe is meaningless.

**Pixel art:** set the game view to the native 1280x720 before capturing (`UnityEditor.PlayModeWindow.SetCustomRenderingResolution(1280, 720, "Native")` in `script eval`). Otherwise the Pixel Perfect Camera warns and adds bars.

**Take control and isolate.** `PlayerInputReader` overwrites `MoveInput` with the idle device every frame, so disable it first. The sandbox Crawler patrols into the player, and its knockback skews movement checks, so turn enemies off unless they're what you're testing.
```bash
unity command script eval $C -- --code "var p = UnityEngine.Object.FindAnyObjectByType<$P>(); p.GetComponent<ShatteredAge.Player.PlayerInputReader>().enabled = false; return p.transform.position.ToString();"
unity command script eval $C -- --code 'foreach (var e in UnityEngine.Object.FindObjectsByType<ShatteredAge.Enemies.PatrolWalker>()) e.gameObject.SetActive(false); return "ok";'
```

**Drive it** through the intent API: `MoveInput`, `JumpHeld`, `PressJump()`, `PlayerCombat.PressAttack()`, `PlayerInteractor.PressInteract()`, `PlayerHealing.PressHeal()`. Read state back the same way.
- Respawning and hazard returns re-enable `PlayerInputReader`, so disable it again in each command that sets `MoveInput`.
- Crawlers kill a player left standing in their room between commands. Set `Health.Invincible = true` unless damage is what you're testing.

**Timed sequences** (jump, then dash at the top) are too fast for separate CLI calls. Run them as a coroutine in the game. `script eval` accepts a local iterator function:
```bash
unity command script eval $C -- --code 'var p = UnityEngine.Object.FindAnyObjectByType<ShatteredAge.Player.PlayerController2D>(); System.Collections.IEnumerator Run() { p.MoveInput = UnityEngine.Vector2.right; while (p.transform.position.x < 15f) yield return new UnityEngine.WaitForFixedUpdate(); p.JumpHeld = true; p.PressJump(); } p.StartCoroutine(Run()); return "started";'
```

**Catch a moment.** Each CLI call takes 1–2 s, and an unfocused editor runs at about 10 fps, so never time anything across separate calls. Instead, arm an async wait that captures and pauses in the frame its condition becomes true, then trigger the action. For example, the first falling frame after a jump:
```bash
unity command job wait $C -- --condition "{\"member\":\"Velocity.y\",\"find-type\":\"$P\",\"op\":\"lessThan\",\"value\":-0.5}" --timeout 20 --poll-interval-ms 16 --async true --on-met '{"capture":{"view":"game","source":"screen","output-path":"Logs/batch/verify-apex.png"},"pause":true}'
unity command script eval $C -- --code "var p = UnityEngine.Object.FindAnyObjectByType<$P>(); p.JumpHeld = true; p.PressJump(); return \"ok\";"
unity command job wait_status $C -- --wait-id <waitId from the first call>
```

**Plain capture:** `unity command capture game_view $C -- --output-path Logs/batch/verify-<what>.png`. `Logs/` is gitignored.

**Look at every screenshot** (Read the PNG) and say what it shows. Treat these as failures, not passes:
- a single flat colour: wrong scene, a frozen game, or a locked desktop (retry with `--source camera`);
- unexpected HP loss, or the player somewhere unexpected.

**Clean up.**
```bash
unity command console get $C -- --level warn --tail 50
unity command editor.playmode stop $C                            # only a session you started
unity command editor set_auto_tick $C -- --enabled false         # skip if you'll keep driving the editor
unity command scene list_open $C                                 # "isDirty": false
```
Play-mode changes are discarded on stop. Edits made by `script eval` outside play mode are not.

## 5. Generated content and stray changes

- **If you changed `SandboxBuilder`, or something it builds, rebuild the sandbox:**
  - headless: `tools/unity.sh exec ShatteredAge.EditorTools.SandboxBuilder.Build`
  - live: `unity command editor invoke_menu $C -- --path "Tools/Shattered Age/Rebuild Movement Sandbox"`. This hasn't been tried yet. Make sure the open scene isn't dirty first, because a "save changes?" dialog blocks the editor (`editor status` then shows `blocked_by_dialog`, and only the user can click it).
- **Run `git status` and explain every changed file.** Investigate unexpected changes to scenes, prefabs or `ProjectSettings/` before reporting done.

## 6. Report

Keep it short:
- the mode (live or headless);
- the compile result;
- tests as passed/total, naming any failures;
- console error and warning counts;
- each screenshot's path, with one line on what it shows;
- anything skipped, and why;
- the state left behind: play mode stopped, auto-tick off, scene clean.
