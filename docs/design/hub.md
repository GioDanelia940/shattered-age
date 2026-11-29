# The hub (testing ground)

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
