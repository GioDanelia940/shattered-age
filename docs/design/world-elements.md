# World elements

Platforms, hazards and secrets: the pieces rooms are built from. The user decided the platform rules and the breakable-wall rule on 2026-11-27. Hazards and rest points are in `core-loop.md`.

## Slopes and stairs (the user, 2026-12-02; built the same day)

- The user: "we should be able to walk on slopes, what I meant is that every surface should be more or less 2d so her feet fits properly". Surfaces are side view (no depth to move into, not a beat 'em up), but they don't have to be level.
- **Walkable up to 50 degrees.** Her speed runs along the slope, she stands still on it without sliding, and she doesn't hop off a crest or the top of a slope. Steeper surfaces aren't ground: she slides off them.
- **Stairs** are drawn steps over one straight ramp collider, so she walks them like a slope.
- **Where stairs meet a floor, she keeps to the floor** (the user, 2026-12-02: "it should be basically rule to take flat surface if stairs meet, but if it's only stairs take stairs, in this case we will need to jump up for stairs"). So there are two kinds:
  - **Jump-through stairs,** where a floor carries on past their foot: walking along the floor she passes the foot and goes under them; she jumps onto them to take them, walks up and down them, and drops through them with Down + Jump. Their landings are jump-through floors. At their top, walking off a landing onto them takes her down them; where the landing carries on, she stays on it.
  - **Where the floor ends at their foot** (a landing that ends at the next flight), jump-through stairs are the way on: she walks up them instead of past them. The controller looks for ground at her feet's height just beyond her, toward the stairs (2026-12-02).
  - **Solid stairs** still work where they're the only way on, but jump-through ones are better wherever she should be able to drop off them (the user, 2026-12-02: "at any point you should be able to drop down"); a solid slope is filled underneath, which blocks jumps from below.
  - Builders: `RoomBuild.JumpThroughStairs` and `RoomBuild.Slope`; tests: `StairsTests`, `SlopeTests`.
- **Small steps down** (up to 0.35 units) keep her on the ground; bigger drops are ledges.
- **Her feet:** she stands upright with her standing pose; on a slope she stands on the surface at her centre, so on steep ones (45 degrees) the uphill boot dips in a little and the downhill one hangs a little. Slope poses could come later if it shows.
- **Not yet:** enemies on slopes and stairs (they keep their own movement).
- **Testing room:** `TestingGround_Slopes` (debug menu): a 20-degree hill, a 30-degree ramp to a ledge with 45-degree stairs down, a 60-degree slope too steep to stand on, and a peak.

## Jump-through floors (decided 2026-11-28 for the hub's buildings)

- One-way platforms: you jump up through them from below and land on top. Down + Jump drops you through.
- Used for building floors and basement hatches, and reusable anywhere in the world.
- **Climbs instead of ladders** (the user, 2026-12-02: "we won't have ladders we might have jumpable platforms, like left right left right so you go up"). The game has no ladders and no climbing. To go up a level, she jumps up a zig-zag of jump-through platforms, alternating left and right; to go down, she drops through them (Down + Jump) or falls past them. Numbers from today's jump (apex about 3.0):
  - **2.5 units between platform tops** (comfortable). Up to about 3 needs an almost full jump; avoid it on the main path.
  - **About 3 to 4 units wide each,** alternating sides of a shaft about 7 to 8 units wide. Being one-way, a platform can overhang the one below: she jumps up through it.
  - **A storey of about 9.5 units** (the hub sheet's layers) takes four platforms. A 10-unit-tall view shows about four at once, so a whole climb fits on screen.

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
