---
name: feedback-live-check-guard
description: Live-check script evals that change the player must check Application.isPlaying first; an interrupted run once left her input reader off in the editor scene
metadata:
  node_type: memory
  type: feedback
  originSessionId: d31fd6f8-6ec1-4baf-9211-2f743a9736dc
  modified: 2026-12-01T12:25:49.765Z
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
