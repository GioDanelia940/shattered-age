---
name: feedback-live-check-guard
description: Live-check script evals that change the player must check Application.isPlaying first; an interrupted run once left her input reader off in the editor scene
metadata:
  node_type: memory
  type: feedback
  originSessionId: d31fd6f8-6ec1-4baf-9211-2f743a9736dc
  modified: 2026-12-01T15:58:38.910Z
---

When a live check is interrupted (the user stops play mode, or rejects the tool call mid-run), the rest of the Bash
command keeps going, and `unity command script eval` then runs in **edit mode**. On 2026-12-02 that switched off
`PlayerInputReader` on the Core scene's player in the editor; setting a property directly doesn't mark the scene dirty,
so it looked clean but she ignored all input on the next Play. Fixed by reopening Core from disk (the files were fine).

**Why:** the user lost a play session to it ("character doesn't do anything with any input when I start").

**How to apply:** every live-check eval that changes the player or the scene starts with
`if (!UnityEngine.Application.isPlaying) return "not playing";`, and multi-step live commands stop (`|| exit`) when a
step reports it. If input ever seems dead after a live check, compare the open scene's objects with the files on disk
and reopen the scene. Related: [[feedback-commit-checkpoints]].

The other way round too: before `unity recompile`, a rebuild or writing into `Assets/`, the play-mode check must
**gate** the rest of the command (stop unless `playMode` is `stopped`), not just print it. On 2026-12-02 a printed
"playing" was ignored and the recompile ran under the user's play session: 285 Input System errors ("Map index out of
range in ProcessControlStateChange", a NullReferenceException from `InputActionState`) in 3 seconds.

**`isPlaying` doesn't mean it's my session.** Later on 2026-12-02 it happened again, worse: the chain printed
"playing", went on, `scene open` and `playmode start` failed, and the drive script (which passes its `isPlaying` guard
in anyone's play session) took over the user's Ren mid-play: input off, invincible, walked to x 10. Restored by
re-enabling `PlayerInputReader`, `Invincible = false`, `StopAllCoroutines()`.

**How to apply:** a live check starts with its own gate as the first command, on its own:
`[ "$(unity command editor status ... | python -c '...playMode')" = stopped ] || { echo "user is playing"; exit 1; }`.
Only drive the player in a play session started in that same command chain, after that gate. If the gate fails, wait
for play mode to stop with a background watcher; never fall through.
