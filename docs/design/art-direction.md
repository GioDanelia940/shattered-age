# Art direction

**Status:** a working proposal, started 2026-11-28. **The user is taking art and story direction to their team**, so nothing below is final until the team agrees. The user's own picks so far: **pixel art** over hand-drawn (AI-generated hand-drawn art would likely end up inconsistent, "janky"), plus the scale, mood and setting below.

## The user's picks (pending the team)

- **Pixel art.** Every character, enemy, tile, prop and effect is pixel art. UI may use cleaner shapes, but it must sit well next to the pixels.
- **Quality bar:** Tevi and Blasphemous, meaning detailed modern pixel art with smooth animation. They show the level of craft we're aiming for, nothing more. Our characters, world, palette and compositions stay original: nothing lifted from those games.
- **Where the art comes from:**
  - generated with PixelLab, through its API or MCP server, with the key kept in an environment variable and never in the repo;
  - cleaned up and assembled by Claude in code;
  - touched up by hand where needed (Aseprite is optional);
  - bought packs only if they fit the style guide.
- **Scale** (the user's choice, revised 2026-11-28 after seeing hero tests at 40, 61 and 92 px): a native resolution of 1280×720 and a 96 px hero, for detail at the level of the references.
  - That makes 48 px per unit. The player stays 2 units tall, and the view stays 15 units tall, so rooms and jumps don't change.
  - It scales exactly to 1440p (2×) and 4K (3×). At 1080p it's 1.5×, which needs a pixel-art-aware upscale.
  - Technical setup: D17, which replaces the earlier 640×360 plan (D15).
- **Mood** (the user's choice, revised 2026-11-28): mid-tone. Not as dark as Blasphemous, not colourful either: moderately muted colours at medium brightness, with warm light from fire, embers and relics. The earlier "dark, with warm light" read too dark. Strong silhouettes stay.
- **Setting** (the user's choice): the ruins of a fallen age. A great civilisation broke apart long ago, leaving shattered stone, strange old machinery or magic, and nature taking over. Its details (who they were, what shattered them) are still open.

## Animation (the user's choice, 2026-11-28)

- **Frame by frame in the game.** Each move is a short sequence of pixel frames played by Unity's Animator (D16), as in Hollow Knight and Blasphemous. No bones at runtime: rotating pixel art breaks the pixel grid.
- **Frames come from PixelLab's PixMiniMax animator** (the user preferred its look to skeleton posing on the hero's run test, 2026-11-28).
  - It animates the base sprite from a description of the motion and keeps her identity.
  - Loops pin the last frame to the first, so the cycle closes seamlessly. One-off moves animate freely.
  - Skeleton posing is the fallback when a motion needs exact poses.
  - Every clip gets cleaned up for stray pixels before it goes into the game.
- **Facing right only;** left is the same frames mirrored.
- **Swings** get their weight in layers:
  - the character's frames: windup, a stretched "smear" frame, follow-through;
  - a separate slash-effect sprite on top, in a colour per weapon chosen from the palette;
  - hit-stop, a white flash on the target, a small screen shake and sparks.
- **Gameplay timing stays in the code** (each weapon's startup, active and recovery). The frames are timed to it, so the art never changes how combat plays.
- **Weapons** (the user's choice): stowed on the back or belt while moving, drawn to attack. There's one set of movement animations; each weapon has its own attacks (forward, up, down, charged).

## Pipeline (built 2026-11-28)

1. Generate the base sprite and its animations in PixelLab: PixMiniMax for motion, pinned to the first frame for loops.
2. List each clip's job id, frames, fps and loop flag in the character's manifest (`tools/art/hero.json`).
3. Run `python tools/art/build_character_frames.py tools/art/hero.json`. It downloads, cleans and anchors the frames into `Assets/_Project/Art/Characters/Hero/`, and writes preview GIFs to `Logs/art-preview/Hero/`.
4. Rebuild the testing ground. `CharacterAnimationBuilder` makes the clips and the Animator, and the builder wires them into the Player prefab.

The hero's clips, which play in the game:
- idle, run start, run, jump rise, fall, land, dash, hurt, death and heal;
- still to make: wall slide (shows the fall for now), the down slam, and all attacks (with the weapons).

**Scenery** (the hub, 2026-11-28):
1. Generate in PixelLab:
   - building fronts as whole images on a flat background (Pixen, up to 512 per side, about 10 by 10 units);
   - each interior by editing its front into a cutaway (the pro edit tool keeps the outline and the floor beams in place);
   - cellars, props, the far background (Pixen);
   - street tiles (the side-scroller tileset tool, 32 px tiles).
2. List each image in `tools/art/hub_scenery.json`: its job, crop, background keying, smoke to erase, and the mask (an interior keeps only the pixels inside its front).
   - The builder treats the top edge of a surface tile (the street, the hatch) as the ground. Edge tiles from the tileset tool have empty rows above their surface, so crop those off, or everything hovers above the drawn ground. Crop down to the first fully opaque row: a row with gaps still shows the background under whatever stands there.
   - Key out a flat background with a tight tolerance. A loose one follows dark outlines into the art and cuts holes in it. The script warns when the key takes pixels that don't look like background.
3. Run `python tools/art/build_scenery.py tools/art/hub_scenery.json`. It writes the sprites into `Assets/_Project/Art/Environment/Hub/` and a preview sheet into `Logs/art-preview/hub_scenery/`.
4. Measure each building's walls, floors and ceilings in pixels of its art. Enter them in its `BuildingArt` in `TestingGroundBuilder`, then rebuild the testing ground. The colliders come from those numbers, so they match the drawing.

Where this differs from the proposed style guide below:
- The generated buildings have dark outlines. The guide proposes no outlines for environments.
- The far background is shown at twice its size (2 screen pixels per art pixel), because one image can't cover the screen at native size. It sits far back, so the chunkier pixels read as distance.

The team should look at both when they review the style.

## The hero (the user's brief, 2026-11-28)

- A woman with short brown hair.
- Light, practical rogue gear: leather, maybe some chain mail, no heavy armour.
- Normal, practical clothes and armour, not fan service.
- About 92 px tall in side view (D17). This first version is for the testing hub; the team may refine her later. Her name is open.
- Base sprite (2026-11-28): the 96-canvas redraw of test A4-2, in `Logs/art-tests/hero-candidates/hero-A5-96.png` (not in the repo yet). It's from PixelLab's single-image tool: their character tool shrank adult-proportioned figures when turning them to face both ways.

## Style guide (proposed by Claude 2026-11-28, for the team to review)

**Sizes** (1 unit = 48 px; the sizes follow today's colliders, and sprites may overhang them for silhouette):

| Thing | Size in px |
|---|---|
| Player | about 92 to 96 tall, about 38 wide at rest (base canvas 96×96; larger canvases for attacks) |
| Crawler | about 58 × 38 |
| Charger | about 67 × 48 |
| Shooter | about 48 × 77 |
| Armoured | about 67 × 67 |
| Flyer | about 53 × 38, wings wider |
| Tiles | 48 × 48 (one unit) |

**Palette:** one master palette of about 40 colours, built in four groups:
- **Shadow and stone** (most of the screen): deep cool blue-greys and violets. Nothing pure black: the darkest colour is a very dark blue.
- **Overgrowth and age:** desaturated moss greens, lichen yellows and rust browns, used sparingly.
- **Warm light:** ember orange, amber and pale gold. Only light sources and what they touch, the player's highlights, and things you can use (rest points, pickups, doors, currency).
- **The old power:** one cold accent, a pale teal glow, for whatever shattered the age: cracks in the stone, relic machinery, the Flyer's eyes. Rare, so it always draws the eye.

**Readability rules:**
- Characters have the strongest value contrast on screen. Backgrounds get flatter and cooler with distance (three parallax depths).
- Enemies wear a warm rim of light where it hits them, but never the gold of interactables.
- Hazards (spikes, pits) read hot red-orange. Telegraphs (windups) flash a consistent bright yellow-white, as the placeholders already do.

**Line and shading:**
- Characters have selective outlines, coloured a darker shade of the fill rather than black, and broken where light hits.
- Environments have no outlines.
- Three or four shades per material, lit from above and from warm sources. No soft gradients, very little dithering, and no pillow shading (lighting every shape from its own centre).

**Light in Unity:** a dim, cool global light, with warm point lights at torches, braziers and rest points that sway slightly. Teal lights at the old power. Fog layers between parallax depths. Normal maps only if a test shows they suit pixel art.

**Animation** (at about 12 frames per second; attacks hold their key frames):
- idle 6 frames, run 8, jump 3, fall 3, land 2;
- each weapon's attacks 4 to 6, its charged release 6 to 8;
- hurt 2, death 8;
- enemies a similar set, plus a readable windup.

**Environment motifs** for the ruins of a fallen age (proposed):
- colossal broken architecture, with toppled statues and fractured monoliths;
- the old age's machinery, half-buried with dead or dim cores;
- glowing teal cracks where its power still leaks;
- roots and moss reclaiming everything, and dust and drifting motes in the light.

**UI:** dark panels with gold accents (the rest menu already does this), and a pixel font at native resolution once the real UI pass happens.

## Then

Production order (the user's, 2026-11-28), starting with art for the testing hub: the main character, then the main hub, weapons, abilities (effects) and enemies.

1. The team settles the art direction and the story, then approves or changes the style guide above.
2. Test pieces: the player, one enemy and one testing-ground room, generated and put in the game.
3. Unity setup: a pixel-perfect camera, pixel-art import settings, tilemaps for levels, and a flash shader to replace `HitFlash` tinting.
