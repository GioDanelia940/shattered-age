# The hub (testing ground)

*2026-11-30: the user's new direction, the Last Hearth, is below. The pixel-art hub described next (stages 1 and 2) is legacy.*

**Status:** decided by the user on 2026-11-28 for the testing hub. The world's setting is still with the team, so this is a stand-in, like the hero.
- **Stage 1, built 2026-11-28:** the systems (jump-through floors, walk-in buildings, NPC greetings) and a graybox hub with the four animated NPCs.
- **Stage 2, built 2026-11-28:** the environment art (`art-direction.md`, Scenery):
  - the smithy, the alchemist's house, the merchant's house and the ruined tower, each with a front that fades and an interior behind it;
  - the two cellars;
  - the cobbled street and earth;
  - the wing doors, the shrine and crates;
  - a far view behind the town: a calm valley at golden hour (snowy peaks, a river, an old aqueduct far off), so the hub feels safe and warm. The first try, a desert of ruined towers, felt like a late-game area; the user wants it kept for one (`Background/Ruins_Far.png`);
  - a prompt over whatever you can use ("E  Enter: Movement wing", "E  Talk", "E  Rest"), because the doors gave no sign that Interact opens them.
- **Still placeholder:** the dark-wood hatch tiles, middle background layers, and lights (torches, the forge, the shrine's glow).

## Direction: the Last Hearth (2026-11-30, the user's notes; working name, nothing locked)

**What it is:** an old, partly ruined settlement built in the remains of a much greater civilization.
- People live in abandoned buildings, have repaired broken bridges, and have put up wooden shelters among monumental stone ruins.
- Outside, the world is slowly turning to porcelain. Inside, people are still trying to live.

**Not miserable:** the contrast between warmth and desolation matters.
- Candlelight, cooking fires and plants.
- People mending clothes, merchants, and eventually children playing.
- Small signs that ordinary life goes on.

**It changes over the game, and not only for the better:**
- It starts as a small refuge. Survivors Ren meets may settle there.
- Some people arrive, others leave, some become infected.
- Relationships develop without her; the city should feel like it exists even when she isn't there.

**Its emotional purpose (the most important part):**
- Ren spends the game witnessing suffering, destruction, and civilizations that failed to overcome mortality. The hub reminds her, and the player, why ordinary human life is worth protecting.
- Its people are ordinary: a blacksmith complaining about his tools, someone growing flowers, two people arguing over nothing, someone making dinner. Not everyone needs a tragic backstory or a monologue.
- As she becomes more porcelain, the city stays familiar but she slowly becomes a stranger in it.

**Visual direction:**
- Ancient stone architecture with enormous arches and aqueducts, and modest wooden structures built among the monumental ruins.
- Warm amber lanterns against cold, desaturated surroundings; deep red foliage with occasional green.
- Several parallax background layers that suggest a much larger city, and one recognizable landmark visible from different parts of the hub.
- The giant porcelain face from the Threshold City concept (below) is an interesting landmark, but experimental, not established lore.

**The areas:**

| Area | First purpose (testing) | Later purpose |
|---|---|---|
| Training courtyard | combat and movement testing | training NPC |
| Forge | weapon testing | blacksmith and upgrades |
| Sanctuary | healing and respawn testing | rest and character progression |
| Market | NPC interaction testing | merchants and survivors |
| Outskirts | platforming and enemy testing | connections to other regions |

**First build:** one beautiful, expandable street and courtyard, not a whole city.

### Proposed first slice (Claude, 2026-11-30, for the user to change)

One room about 100 units wide (about four screens), read left to right. Reach numbers are today's: run 7.2 units/s, a full jump about 4.8 across and 3 high, the slide fits under 1-unit gaps.

```
 x:   0 ......... 14 ............... 34 .......................... 62 ......... 74 ................... 100
      OUTSKIRTS   | SANCTUARY        | MARKET STREET               | FORGE      | TRAINING COURTYARD
      broken      | shrine in a      | stalls under a great        | open       | walled yard, dummies,
      bridge, gaps| ruined chapel    | aqueduct arch; NPCs         | workshop,  | enemy test spawns;
      (exit later)| arch (rest,      | (merchant, the arguing      | anvil glow | landmark seen behind
                  | respawn)         | pair, someone cooking)      |            |
      low rubble gap to slide under    raised aqueduct walkway (look up, jumps)   one-way ledges for drops
```

- **One continuous street at ground level,** so the whole loop is a run end to end. Height is added with:
  - a raised walkway along the aqueduct (reached with jumps; look up shows it);
  - one-way ledges;
  - a low rubble gap at the outskirts (the slide).
- **Each area tests its systems now:**
  - the sanctuary is the rest point and the respawn;
  - the forge is where weapons are swapped (the rest menu, for now);
  - the market holds the talking NPCs;
  - the courtyard holds the dummies and test enemies;
  - the outskirts have gaps and hazards.
- **Room to grow:** every area has space on both sides, and a back wall that can open later (new streets, doors and floors as survivors settle), so the city grows without rebuilding the street.
- **Art (ChatGPT stills, cut out by the pipeline):**
  - **Far layer:** sky, the distant city, and the landmark.
  - **Mid layer:** ruins and aqueduct arches.
  - **Building facades:** one image each, on a flat colour for keying (sanctuary, market stalls, forge, courtyard wall).
  - **Ground and props:** a tileable street strip, plus props (lanterns, plants, crates, banners).
  - **One rule for all of it:** a straight side view. The concept painting's three-quarter perspective won't line up as parallax layers.
- **People:** each NPC is designed in ChatGPT as one still, then animated with PixelLab from it, the way Ren is.
- **Open, blocking the art: the camera.** Nothing built yet; the user asked to write it down first (2026-11-30). Two separate choices:
  - **Sharpness:**
    - today's pixel-perfect camera (D17) renders at 1280×720, so Ren gets about 96 px of detail even on a 1080p screen, from a 222 px drawing, and painted backgrounds lose most of theirs;
    - a camera that renders at screen resolution keeps both sharp;
    - changing it supersedes part of D17.
  - **Size (zoom):** the view is 15 units tall and she is 2, so she fills about 13% of the screen height. The user asked whether she's too small.
    - A 12-unit view makes her about a sixth of the screen (about 180 px at 1080p), closer to what Blasphemous and Tevi seem to use; Hollow Knight frames its hero smaller (by eye, not measured).
    - The cost: less of the level on screen, so less warning of enemies and drops. Her reach (3 up, 4.8 across) still fits comfortably.

## Layout sheet: Hub City room layout v1 (2026-12-02, the user's ChatGPT sheet, pending the team)

`story/concept/hub-city-layout-v1.png`: a side-view cross-section of the whole hub, three layers deep (upper, main, lower), about 95 by 30 units at Ren's scale (5 to 6 screens across, 3 high).
- **Main floor:** Western Entrance, Residences (Lower), the Central Plaza (a red tree and a statue: the landmark), the Market, the Eastern Gate.
- **Upper:** Residences (Upper), the Wellspring (the safe room: rest point) above the plaza, the Archives.
- **Lower:** Storage / Logistics, the Training Courtyard (today's training yard), a Workshop (in the sheet's diagram only).
- **Spare space:** Upper East, Deep Lower and West Outer, for later.

What's decided about it so far (the user, 2026-12-02):
- **Stairs are walkable** (slopes, `world-elements.md`).
- **No ladders:** the climbs between layers are zig-zags of jump-through platforms (`world-elements.md`, numbers there).

Claude's notes, for the user and the team:
- **Contradictions:** the sheet's drawing and its diagram disagree (the Workshop isn't drawn; the Forge from the areas list is missing; Storage and the courtyard sit at opposite ends but are linked in the diagram), so it gets redrawn as a map in units rather than traced.
- **Mood:** it's darker and emptier than the Last Hearth notes ask (wooden shelters among the stone, lanterns, plants, people).
- **Growth:** the arc fits it. The first visits open only the main floor; the upper and lower layers open as survivors arrive, and later abilities open shortcuts through the spare space.
- **Suggested first slice:** the main floor from gate to gate, the Wellspring above the plaza, and the courtyard below, grayboxed with real jump numbers before any art.

## Western Entrance (HUB_W01): blueprint and graybox (2026-12-02)

`story/concept/hub-city-western-entrance-v1.png`: the user's in-game blueprint for the hub city's first room (ChatGPT), "more of a blueprint": its sizes are matched to the game's. Its tile is half a unit (Ren is 4 tiles), so the room is 64 x 18 units; its jump numbers (5 tiles up, 6 across) are within hers (2.5 is comfortable, 4.8 across). Six parallax layers: sky, far architecture, mid ruins, city walls, the play plane, foreground foliage.

Built as `HubCity_WesternEntrance` (debug menu): grayboxed from the blueprint's layout diagram, then drawn by PixelLab (the user: "start pixellab", "go on"; `art-direction.md`, `tools/art/w01_scenery.json`). The heights now follow the art: the stairs rise at 40 degrees to a landing at 3.54, and the upper floor is the deck of a viaduct at 7.19. After the user's first play (2026-12-02: "transition issues, also ground isn't flat"): the walkway was redrawn with one straight coping (the first one's stepped by up to 7 px), the raised terrace and its steps were dropped (two heights of the walkway made its arches jump), and the upper floor became a viaduct standing on the floor (a strip of bridge cut off square hung in the air). After the second (the stairs' base covering the coping "seems off"; the bush "could maybe extend as vine"; "add pass-through arch instead of it being background"): the stairs, landing and viaduct stand behind the walkway's coping, the gate is split down the middle of its opening so she walks behind its first pillar and past its second (the user: "second pillar should be behind while you pass through first pillar"; side-view gatehouses with a passage were drawn too and kept as options), the tree sways in the wind (PixelLab's `animate_image`, take A of three, 8 frames looping at 3 a second; the user: "A looks ok", "it should be 2x slower") and leaves fall from it in an endless stream (a particle system: they start in the canopy, flutter down and pass behind the walkway's coping; prewarmed, so they're falling when the room loads; the falling leaves were removed from the tree's frames, where the loop cut them off half way). The leaves are two maple leaves PixelLab drew at 32 px, each with an 8-frame tumble (turning edge-on and back) instead of a spinning quad, shown at about a third of a unit; the first ones, scraps cut from the tree, were "chonky and bad detail", and its top is solid ("add collision at the middle top, to not get clipped inside"), now one board across the lintel ("make collision only on top 1 flat, no need for middle arc part"), following the lintel's drawn top as it falls from the left capital (5.1) to the spire (4.8) at 4.8 degrees, so she stands on the stone ("here we stand on air"); the pillars and the opening open. The stairs' two posts part way up, which broke the treads into flat blocks, are painted out ("2 incorrect rectangles"). Both flights' art is 8 px lower than first placed: the collision had been lined up with the steps' inner corners, so she stood sunk into the treads ("collision is off"); now it runs along the tread tops. The drawing's steps were uneven: a kink the upper post hid (the flight's upper part 4.4 px below its lower part) and a wide flat step under that post ("they are misaligned", "low stairs (walking part) is still misaligned"). The flight below the old post is rebuilt from copies of four clean steps of its upper part (the pipeline's `repeat`, vines left out of the copies), so each flight is one straight line of identical steps (3.75 up, 40.6 degrees), and the landing is at 3.44. The upper flight and the viaduct's deck are jump-through ("at any point you should be able to drop down"; the solid flight was filled underneath), and she takes the upper flight from the landing because the landing ends at its foot, and the bushes became crimson overgrowth draped over the walkway's edge, its vines hanging down the bridge. The graybox's layout, as first built:
- **The terrace and the city gate** (x 1 to 25, a unit up): the way in from Outside on the left; an NPC; steps down (solid) to the market floor.
- **The market** (x 26 to 41): a merchant under the canopies. The canopy isn't a floor any more: the art draws it as sagging cloth.
- **Up to the Residences (Lower):** jump-through stairs from the market floor at x 41 up to a jump-through landing at 6.3, then a solid flight to the upper floor at 8.6, exit at the top right.
- **On to the Central Plaza:** the floor carries on under the stairs to the exit at the bottom right. Per the stairs rule (`world-elements.md`), she keeps to the floor and jumps onto the stairs to take them.
- **Changed from the blueprint:** the stairs start on the market floor and the column under the landing is scenery, so the plaza path stays open; the canopy ends before the stairs; the gate's small dip is flat; no ladders (none were used).
- **Not yet:** the exits aren't wired (the walls are closed), no NPCs (the markers were removed, the user, 2026-12-02; the blueprint puts one on the terrace by the gate, around x 23, and the merchant at the stall, around x 38), no lights (the lanterns don't glow onto anything), no foreground parallax (the bushes in front are fixed).
- **Next:** the user plays it and says what to change.

## Concept: the Threshold City (2026-11-30, the user's ChatGPT concept, pending the team)

`story/concept/hub-city-threshold-concept.png` ("Hub City — Concept I"). The user was stunned by it.

What it proposes:
- **The place:** a refuge in the ruins of a former pilgrim city, where the faithful once sought purification from the miasma. Now it shelters the few who still travel, forge, study and resist.
- **Landmarks:** aqueducts, a cathedral, and a giant cracked porcelain face above the city. Red autumn trees and red banners pick up her ribbon colour.
- **Five functions:** Sanctum (rest, level up, traits, healing), Forge (upgrades), Archivum (lore, records), Market (trade), and the Training Yard (testing enemies and weapons, the sandbox).
- **Moods:** dawn (quiet, restful), day (lively) and night (somber, intimate).
- **Growth:** it grows from a small refuge into a city as the game goes on.

If the team takes it on:
- **It replaces the hub below.** That's the small settlement drawn in PixelLab, which is legacy now anyway.
- **The functions match today's NPCs:** smith to Forge, merchant to Market, shrine to Sanctum, combat wing to Training Yard. The Archivum is new and fits memory sight and the lore.
- **The growth arc** keeps the first visits small, as in the brief below, while still ending as a city.
- **It's a painting, not a level.** The playable side view, the background layers and the routes between the five areas still have to be designed. Its "Layout (Planning)" sketch is a 3D overview, not a 2D map.

## Decided

- **A small settlement** in the ruins: three houses and a ruined tower around a shrine square. The rest point is the shrine. The exits and doors to the testing wings stay.
- **Walk-in buildings:**
  - you walk in through a doorway at street level, and the building's front fades away to show the inside;
  - every house has 2 floors; two also have a basement;
  - moving between floors uses jump-through floors: jump up through a floor from below and land on it, or press Down + Jump to drop through it (`world-elements.md`).
- **Who lives where:**
  - **Smithy:** 2 floors and a basement (coal and storage). The blacksmith stands at the forge on the ground floor.
  - **Alchemist's house:** 2 floors and a basement lab.
  - **Merchant's house:** 2 floors. The merchant's stall is on the ground floor.
  - **Ruined tower:** half-collapsed. The old veteran sits slumped against its wall.
- **NPCs, first version:** animated sprites, and Interact shows a greeting saying what they'll offer. Their services get designed and built one by one later:
  - **Blacksmith:** weapon upgrades.
  - **Alchemist:** healing.
  - **Merchant:** items, keys and maps.
  - **Veteran:** skills.
- **NPC looks** (the user approved these):
  - **Blacksmith:** stocky and soot-streaked, with a heavy leather apron and a short grey beard, at an amber-glowing forge.
  - **Alchemist:** a thin woman in a stained teal-grey robe, with a belt of faintly glowing teal vials.
  - **Merchant:** a cheerful traveller with a huge pack of wares, a wide hat and a patched coat, at a lantern-lit stall.
  - **Veteran:** a grizzled old warrior in battered, mismatched plate, slumped against a wall with a notched greatsword, long white hair and tired eyes. He's hopeless but skilled, and teaches skills. He gets his own name and lines: the archetype is common, but we don't borrow any game's character.
- **Colours** (the user's revision of the mood): mid-tone. Not as dark as Blasphemous, not colourful either. See `art-direction.md`.

## Layout (1 unit = 48 px)

The floors and walls follow the art, measured in pixels (`BuildingArt` in `TestingGroundBuilder`). Stage 2 changed the graybox numbers to match the drawings:
- **Size and street:** the hub is 100 units wide. The street is at y = 0.
- **Houses:**
  - about 7 to 7.5 units wide inside, from wall to wall;
  - the ground floor is open at both sides at street level, so you walk straight in;
  - the upper floor is at about 3.1 units (3.5 in the merchant's house), with a crate on the ground floor as the step up (a jump is 3.2 units). The crate's top is jump-through: you walk past it and can stand on it;
  - the front starts fading a unit before the walls, so it's gone by the time you're inside;
  - the attics are drawn but too low to stand in, so they aren't floors;
  - in the alchemist's house only the room under the gable is open upstairs; the rooms to its left show their outside wall.
- **Cellars** (the smithy and the alchemist):
  - the floor is 3.7 units below the street;
  - you reach them through a wooden jump-through hatch in the ground floor;
  - a crate inside is the way back up.
- **Ruined tower:**
  - its ground floor is open on both sides (its walls start at the first floor);
  - three broken floors inside (at about 4.3, 7 and 8.3 units); a pile of fallen blocks is the step up to the first: you stand on its top block, and like the crates you can walk past it;
  - the veteran sits outside it, on its left.
- **Room bounds:** the room reaches down far enough to show the cellars.
