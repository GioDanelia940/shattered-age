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

## Open

- How many biomes, their themes, and the order the player reaches them.
- What a transition between biomes is: a passage room that blends the two, a gate, a lift, or something else.
- Whether rooms snap to a grid of map cells (it decides how the map gets built).
- Rest points and the death penalty are decided in `core-loop.md`; where rest points go in the world is still open.
- The gating table, once the abilities are chosen.
