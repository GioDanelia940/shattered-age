---
name: project-roadmap
description: "What is built, what the user still has to decide, and what was planned next (as of 2026-11-21)"
metadata:
  node_type: memory
  type: project
  originSessionId: d31fd6f8-6ec1-4baf-9211-2f743a9736dc
  modified: 2026-11-22T14:43:01.074Z
---

State on 2026-11-21:
- Built: movement (run, variable jump, coyote time, jump buffer) and basic combat (directional attack, health, knockback, i-frames, death and respawn, the Crawler patrol enemy). The test level is `MovementSandbox`.
- Waiting on the user: their list of mechanics and abilities, which drives the next features.
- Tooling done 2026-11-21: Unity's official Claude plugin (skills), the Unity CLI with the Pipeline package for live editor control, and the `unity-pipeline` skill. Researched community Unity MCP servers (CoplayDev, CoderGamester, IvanMurzak) and generic game-dev skills; we're keeping the MCP servers as a fallback and skipping the skills.
- Skills written 2026-11-21: `architecture` (plus `docs/architecture/decisions.md`, D1–D11) and `verify`. The user accepted my defaults for rooms (D6), event channels (D7), JSON saves (D8) and no DI framework (D9) with a quick "ok" rather than a discussion, so revisit them if the user brings them up.
- Also written 2026-11-21: `playmode-test`, `new-enemy` and `metroidvania-design`.
- Hooks added 2026-11-22 (`.claude/hooks/`): a compile check at the end of each turn, a block on hand edits to Unity-serialized files while the editor is open, and a forced prompt before publishing to GitHub. The user picked these from a list that also offered pre-approving read-only commands and testing skill triggering; those two weren't done.
- Still to write, each right after doing the task once by hand: `new-ability` (after the first ability, probably dash), `game-feel` (after the core abilities), `new-room` (after the room system), `art-import` (when real art arrives).
- Known follow-up: test helpers are duplicated in `PlayerMovementTests` and `CombatTests`. The `playmode-test` skill says to extract a shared `TestWorld` before the next test class.

**Why:** The user said there is "a lot of work to do, mechanics, levels etc." and wants to set the direction themselves.

**How to apply:** Don't invent the ability set. Ask for the user's list, or offer a default and let them choose. Update this file when the plan changes. See [[feedback-commit-checkpoints]].
