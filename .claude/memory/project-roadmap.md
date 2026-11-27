---
name: project-roadmap
description: "What is built, what the user still has to decide, and what was planned next (as of 2026-11-21)"
metadata:
  node_type: memory
  type: project
  originSessionId: d31fd6f8-6ec1-4baf-9211-2f743a9736dc
  modified: 2026-11-26T11:26:15.908Z
---

State on 2026-11-21:
- Built: movement (run, variable jump, coyote time, jump buffer) and basic combat (directional attack, health, knockback, i-frames, death and respawn, the Crawler patrol enemy). The test level is `MovementSandbox`.
- Waiting on the user: their list of mechanics and abilities, which drives the next features.
- Direction set by the user on 2026-11-26 (recorded in `docs/design/world.md`): the philosophy of Hollow Knight and Blasphemous, meaning large biomes separated by transitions and abilities that reopen earlier sections. Production order: first a testing-ground hub where every mechanic is built and tested, then areas.
- Testing ground chosen 2026-11-26 (`docs/design/testing-ground.md`, D12): a hub of room scenes on the real room system. Mechanics chosen: dash, wall jump, double jump, down slam; healing, parry, charged attack, ranged attack; rest points, hazards, secrets, platforms. Equippable skills and passives come later. The build order in that doc is my proposal; the first phase is the room system.
- Tooling done 2026-11-21: Unity's official Claude plugin (skills), the Unity CLI with the Pipeline package for live editor control, and the `unity-pipeline` skill. Researched community Unity MCP servers (CoplayDev, CoderGamester, IvanMurzak) and generic game-dev skills; we're keeping the MCP servers as a fallback and skipping the skills.
- Skills written 2026-11-21: `architecture` (plus `docs/architecture/decisions.md`, D1–D11) and `verify`. The user accepted my defaults for rooms (D6), event channels (D7), JSON saves (D8) and no DI framework (D9) with a quick "ok" rather than a discussion, so revisit them if the user brings them up.
- Also written 2026-11-21: `playmode-test`, `new-enemy` and `metroidvania-design`.
- Hooks added 2026-11-22 (`.claude/hooks/`): a compile check at the end of each turn, a block on hand edits to Unity-serialized files while the editor is open, and a forced prompt before publishing to GitHub. The user picked these from a list that also offered pre-approving read-only commands and testing skill triggering; those two weren't done.
- Still to write, each right after doing the task once by hand: `new-ability` (after the first ability, probably dash), `game-feel` (after the core abilities), `new-room` (after the room system), `art-import` (when real art arrives).
- Phase 1 of the testing ground (the foundation) was built and verified on 2026-11-26: the room system, Core scene, hub with four wings, debug menu and `TestWorld` test helpers. 25 tests pass. Next is phase 2, the core loop. The user decided its rules on 2026-11-26 (`docs/design/core-loop.md`):
  - one currency that is also exp;
  - on death, currency is dropped and can be recovered;
  - healing charges are refilled at rest points;
  - regular enemies come back only when resting.
  - the user also accepted my three proposals: death acts like a rest, getting hit cancels a heal without spending the charge, and Heal is on Q and the left shoulder button.
- Phase 2 (the core loop) was built and verified on 2026-11-26; 39 tests pass. Next is phase 3, movement abilities, starting with dash. The user decided the four ability specs on 2026-11-26: dash is a dodge with brief invulnerability; wall jump needs two facing walls; double jump is full height; down slam is Down + Dash in the air. They also moved Jump to K (Space still works) and Dash to Shift only. Dash was built and verified that day (48 tests pass), and the `new-ability` skill was written. Wall jump and double jump were built and verified the same day; 57 tests pass. The user then changed the wall jump design: touching a wall auto-sticks (a hang, then a slide), a single wall is climbable but slower, and zigzagging between two walls is easier and faster. Their earlier "two walls only" choice is superseded. Down slam was built and verified the same day (61 tests pass), so phase 3 is done. Phase 4 was decided on 2026-11-26 (`docs/design/enemies.md`, `docs/design/combat.md`):
  - All four enemies: Charger, Shooter, Armoured, Flyer.
  - Parry is block plus perfect parry. The proposed starting values (blocked hit deals damage − 1; a perfect parry within 0.15 s stuns the attacker for 1 s and reflects projectiles) haven't been confirmed by the user yet.
  - The charged attack is held Attack.
  - The ranged attack is paid from a meter filled by hits, on I / right shoulder (the user's choice).
  - Build order: Charger, Shooter, block/parry, charged attack, Armoured, ranged attack, Flyer.
  - The Charger and the Shooter were built and verified on 2026-11-26 (72 tests pass). `Projectile` lives in Combat; attacks destroy shots, and `Reflect()` is ready for the parry.
  - Block and perfect parry were built and verified on 2026-11-26, using the proposed numbers and L / left trigger (81 tests pass). The charged attack was built the same day: 86 tests pass headless. The editor had been closed by then, so there was no live check; offer one when the editor is open. The Armoured enemy followed the same day (89 tests pass headless). The ranged attack followed the same day, on I / right shoulder as the user chose (93 tests pass headless). The Flyer followed on 2026-11-27 (`Diver`; 101 tests pass headless), which completes phase 4. Phase 5 decisions (2026-11-27, `docs/design/world-elements.md`): moving platforms always loop; crumbling platforms shake only while stood on; breakable walls open to any attack. The user wants to decide the rest of secrets later (hints, rewards, timing), so don't build them unprompted. Moving and crumbling platforms were built the same day (109 tests pass headless); the 3 s crumble return time is my default, not yet confirmed. The user then asked for weapons (2026-11-27, `docs/design/weapons.md`): sword and shield (start), two-handed sword, twin daggers, spear, each with its own attacks, charged attack and trait, swapped at rest points. They accepted my proposed identities and chose weapon data assets (D13) and a real UI Toolkit rest menu (D14) over a placeholder. Built the same day (124 tests pass) and committed as af91f55. A live pass in the editor the same day checked the rest menu, all four weapons' traits, the charged attack, ranged attack, Armoured, Flyer and platforms; it led to two fixes (the IMGUI HUD hides while a menu is open; bigger menu text). Still unchecked: real key and gamepad presses in the menu (MenuInputReader), which the user can try by hand. Defaults I picked that the user hasn't confirmed: dash-strike 2 damage, lunge 3, bounce height 2.5, Space and E as extra Submit keys. Next: secrets once decided, or equippable skills and passives (which will likely live in the rest menu too). The editor is still closed, so the charged attack, Armoured, ranged attack and Flyer haven't had a live check; offer one when it's open.

**Why:** The user said there is "a lot of work to do, mechanics, levels etc." and wants to set the direction themselves.

**How to apply:** Don't invent the ability set. Ask for the user's list, or offer a default and let them choose. Update this file when the plan changes. See [[feedback-commit-checkpoints]].
