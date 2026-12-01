# Testing ground

A hub of graybox rooms where every mechanic is built and tested before any biome (see `world.md`). The user decided the layout and the mechanics on 2026-11-26. The user accepted the build order and the room-system defaults the same day.

## Layout (decided)

- Built on the real room system (D6, D12): a Core scene plus one scene per room, in `Scenes/Rooms/TestingGround/`.
- A hub with a rest point and doors to one wing per topic:
  - **Movement:** one room per ability, each with its pickup and the locks it opens.
  - **Combat:** training targets, switches and barriers for parry, charged and ranged attacks.
  - **Enemies:** an arena per enemy role.
  - **World:** hazards, platforms and secrets.
- **Debug menu:** grant or remove abilities, jump to any room, refill health, toggle invulnerability.
- `MovementSandbox` stays as a quick single-scene test.

## Mechanics (chosen)

| Group | Mechanics |
|---|---|
| Movement | Dash, wall jump, double jump, down slam |
| Combat | Healing, parry, charged attack, ranged attack |
| World | Rest points, hazards, secrets, platforms |
| Later | Equippable skills and passives |

Before each ability is built, it gets an entry in `abilities.md` with its numbers, the locks it opens and its feedback, and the user confirms it.

## Build order (accepted 2026-11-26)

1. **Foundation (done 2026-11-26):** the room system (Core scene, room loading with a fade, edge exits and doors, spawn points, a camera kept inside each room), progress held in memory by `GameSession`, the hub with four mostly empty wings, and the debug menu. Shared test helpers (`TestWorld`) were extracted first. The combat wing has three training dummies and the enemies wing three Crawlers. Since 2026-11-29 the dummies are real training dummies (`TrainingDummy`): they never die, show each hit and the round's damage per second above them, and Interact switches their mode: idle, strike (practise block and parry), shoot (practise reflecting) and guard (front hits blocked unless heavy or from above). The combat wing is drawn as a training yard among ruins (from the user's concept, 2026-11-30; `art-direction.md`): paved ground (flat, in side view), a ruined arch and pillar, low walls, the red-leaved tree with its banner, sharpened stakes, a weapon rack, a hanging sack target, the shrine, and misty mountains with a castle under the moon beyond. The dummies are cross-shaped practice posts with a wooden sword on one arm, which they swing in strike mode.
2. **Core loop (done 2026-11-26)** (rules in `core-loop.md`):
   - currency dropped by enemies, with a HUD counter;
   - rest points (heal, refill charges, set the respawn, bring enemies back);
   - enemies that stay dead until a rest;
   - dropping currency on death and recovering it;
   - healing charges with a Heal input;
   - hazards with safe-ground respawn.

   The hub has a rest point at its start; the world wing has a rest point, floor spikes and a spike pit. Saving to disk comes with D8.
3. **Movement abilities (done 2026-11-26)** (specs in `abilities.md`): dash, wall jump, double jump, down slam, each with its room off the movement wing.
   - Dash: done 2026-11-26, in `TestingGround_Dash` (pickup, pits of 7 and 8 units, a Crawler to dash through).
   - Wall jump: done 2026-11-26, in `TestingGround_WallJump` (a 3-wide shaft to zigzag up to a ledge with a rest point; a single-wall climb to a ledge at 18). The user changed it to auto-stick, with single walls climbable but slower.
   - Double jump: done 2026-11-26, in `TestingGround_DoubleJump` (a 5-unit step, a platform at 9).
   - Down slam: done 2026-11-26, in `TestingGround_DownSlam` (a weak floor in a deck over a chamber).
   - The `new-ability` skill was written right after dash.
4. **Enemies, then combat** (specs in `enemies.md` and `combat.md`, decided 2026-11-26), in this order:
   1. Charger (done 2026-11-26, in the enemies wing);
   2. Shooter, with projectiles (done 2026-11-26, at the far end of the enemies wing);
   3. block and perfect parry (done 2026-11-26);
   4. charged attack (done 2026-11-26);
   5. Armoured (done 2026-11-26, in the combat wing; in the enemies wing since 2026-11-30, when the demo started in the yard and the user wanted no moving enemy there);
   6. ranged attack (meter; done 2026-11-26);
   7. Flyer (done 2026-11-27, over the platform in the enemies wing). Phase 4 is complete.

   New enemies go in the enemies wing; the combat moves get rooms off the combat wing. The Burnished Husk, the first
   enemy with final art, has his own room: the Husk yard, left of the training yard, with the yard's scenery and nothing
   else (the user, 2026-12-02; `TestingGround_Husk`).
5. **World** (rules in `world-elements.md`):
   - moving and crumbling platforms (done 2026-11-27, in the world wing);
   - secrets: breakable walls open to any attack (decided 2026-11-27). The user wants to decide the rest later: hints, rewards and when to build them.
6. **Weapons** (`weapons.md`, decided 2026-11-27, ahead of skills at the user's request): sword and shield, two-handed sword, twin daggers, spear, chosen in the rest menu. Built 2026-11-27: the rack (three pickups), a rest point and spikes for the spear's bounce are in the combat wing.
7. **Art for the testing hub** (2026-11-28, `art-direction.md`, `hub.md`): the hero first (done), then the hub as a small settlement with walk-in buildings and four NPCs, then weapons, abilities and enemies.
8. **Equippable skills and passives.**

## Room-system defaults (accepted 2026-11-26)

- **Transition:** a short fade to black and back.
- **Exits:** walking off a room's edge, and doors entered with Interact.
- **Map grid:** decided later, together with the map.
- **Rooms:** graybox, generated by an editor builder like the sandbox. How to author levels for final art is still open (`CLAUDE.md`).
