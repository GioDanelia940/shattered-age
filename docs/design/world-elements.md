# World elements

Platforms, hazards and secrets: the pieces rooms are built from. The user decided the platform rules and the breakable-wall rule on 2026-11-27. Hazards and rest points are in `core-loop.md`.

## Jump-through floors (decided 2026-11-28 for the hub's buildings)

- One-way platforms: you jump up through them from below and land on top. Down + Jump drops you through.
- Used for building floors and basement hatches, and reusable anywhere in the world.

## Moving platforms (built 2026-11-27)

`MovingPlatform`, in the testing ground's world wing: a ferry across an 8-unit spiked pit, and a lift out of a spiked shaft.

- **Always loop:** each platform shuttles forever between two points, horizontally, vertically (a lift) or diagonally. They don't wait for the player. This was the user's choice over ride-activated platforms.
- Starting numbers (per platform): 3 units/s, with a 0.5 s pause at each end.
- Solid. The player rides along. Jumping or stepping off keeps the platform's sideways speed until landing or touching a wall, so a jump in place lands back on it.
- Placeholder look: a pale blue block, with a faint line showing its path.
- Level-design rules:
  - Don't leave room for the player under a lift's lowest point, or beside a lift's path under a ledge. A platform can squash the player into still ground, and there's no crush rule yet. In the testing ground the lift rises out of a spiked shaft.
  - At the ends, a platform sits flush with the floor or ledge it serves, with no more than a small gap.

## Crumbling platforms (built 2026-11-27)

`CrumblingPlatform`, in the testing ground's world wing: two stepping stones over the floor spikes.

- **Shakes only while you stand on it** (the user's choice): after 0.5 s of standing it falls away. Stepping off before then lets it settle, and the count starts over, so quick hops never break it. The shake grows as time runs out.
- It comes back 3 s after falling, but never while the player is in its space. The return time is my default; the user hasn't chosen it.
- Placeholder look: a tan block with dark cracks. It drops and fades when it falls.

## Safe ground

Hazards send the player back to the last safe ground (`core-loop.md`). Moving and crumbling platforms never count as safe ground, so a hazard always returns the player to still, solid ground.

## Secrets (to decide later)

- **Breakable walls:** any attack breaks them (decided 2026-11-27). There's no special key such as heavy hits. They stay open for good.
- The user wants to think about secrets later: how they're hinted (cracks, fake walls or nothing), what sits behind them, and when to build them.
