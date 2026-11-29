# World

Decisions are the user's. Open questions stay open until the user picks.

## Structure (decided 2026-11-26)

- **Genre references:** Hollow Knight and Blasphemous, for their philosophy only: one large, interconnected world explored on foot. We don't take their places, abilities, characters or story.
- **Biomes:** the world is a set of large biomes. Each is a big section of connected rooms with its own look, music, enemies and hazards.
- **Transitions:** biomes are separated by transitions.
- **Backtracking:** new abilities reopen earlier sections, with new routes, shortcuts and secrets (lock and key, see the `metroidvania-design` skill).

## Production order (decided 2026-11-26)

1. **Testing ground first:** a hub where every gameplay element is built and tested: movement, combat, abilities, enemies, hazards, interactables and room transitions.
2. **Areas next:** biomes are built only once the mechanics are done and tested.

## Production plan (agreed 2026-11-29)

The user's rule: finish the mechanics and abilities, with a training dummy to try every move on, before developing areas or writing the script. The order within each phase is Claude's proposal.

1. **Mechanics, in the testing ground:**
   1. a training dummy for trying and tuning every move;
   2. the hero's animations for the moves that already exist: wall slide, down slam, block and parry, the ranged shot, and each weapon's attacks;
   3. combat feel: hit-stop, screen shake, slash effects, and the flash shader that replaces the sprite tint;
   4. the rest of the abilities: movement abilities plus combat abilities (an air launcher, air moves, a downward slash from the air and so on; `abilities.md`), and memory sight;
   5. skills and passives, and the rules for secrets, once the user decides them;
   6. porcelain husks that shatter and mend, and a boss framework with a test boss whose core grants an ability;
   7. saving (D8), so progress survives quitting.
2. **Story systems:** dialogue (speech bubbles first, `dialogue.md`) and flashbacks.
3. **A vertical slice:** the village and the first area, graybox and then pixel art. It proves the pipeline and shows how long an area takes.
4. **Production:** the other areas, the village's services, music and sound, menus and options.
5. **The ending:** the Cradle, the wanderer's last meeting, the Formless and the endings.
6. **Final art and voice:** final portraits, the hand-drawn redraw with the style switch (D18), Japanese and English voices, localization and polish.

In parallel, for the team: what she lost, the number and order of the primes, which ability each core gives, the names, and two cheap tests (portrait consistency in ChatGPT, and a GPT Image redraw of one clip).

## Open

- How many biomes, their themes, and the order the player reaches them.
- What a transition between biomes is: a passage room that blends the two, a gate, a lift, or something else.
- Whether rooms snap to a grid of map cells (it decides how the map gets built).
- Rest points and the death penalty are decided in `core-loop.md`; where rest points go in the world is still open.
- The gating table, once the abilities are chosen.
