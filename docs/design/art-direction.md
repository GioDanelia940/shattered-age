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
- **Setting** (the user's choice): the ruins of a fallen age. A great civilisation broke apart long ago, leaving shattered stone, strange old machinery or magic, and nature taking over. Its details (who they were, what shattered them) are still open. The story premise (2026-11-29, `story/premise.md`) makes the world post-apocalyptic, with a disease spreading through it like a miasma; whether the miasma is what shattered the old age is open.
- **The disease is porcelain** (the user's pick, 2026-11-29): the sick slowly turn to glazed porcelain, both beautiful and unsettling. The motif is glossy, ivory, glassy porcelain; the reference is the concept sheet `story/concept/porcelain-transformation.png`. It's the game's visual signature, and the main splash art is a porcelain creature. The stages, palette and splash-art brief are in `story/premise.md`.

## The plan: pixel art first, hand-drawn at the end (the user's, 2026-11-29)

1. **Pixel art first.** The whole game is made with PixelLab: every character, enemy, animation and environment.
2. **Hand-drawn at the end.** Once everything is finished and every asset exists, all of it is redrawn as hand-drawn 2D sprites with GPT Image.
3. **Why this order:** GPT Image costs more per try. So the trial and error happens in pixel art, and the redraw happens once, against a finished and known list of assets.
4. **Both styles ship** (the user, 2026-11-29). Players can switch to pixel art in the settings. The game is the same in both: only the art changes. How the switch works is D18 (proposed).

So the pixel art isn't temporary: it's one of the two looks the game ships with, and it needs the same final polish. Settle each asset in pixel art before it's redrawn. A change after the redraw has to be made twice.

**The target look** is `story/concept/protagonist-hand-drawn.png`. It shows:
- her in-game sprite, turning around;
- idle, run, jump, a sword combo, an arc skill and a dodge;
- portrait expressions.

**What it means while we build** (Claude's notes, so the redraw stays cheap):
- **Gameplay is in units, not pixels.** She stays 2 units tall in either style, whatever the art's resolution. Each style has its own import settings; the game doesn't change.
- **The pixel clips are the blueprint.** Each redrawn clip keeps the pixel clip's name, frame count, timing and pivot (feet at the bottom centre). Then `CharacterAnimationBuilder` swaps the frames without code changes. GPT Image redraws each frame with the pixel frame as the pose and the hand-drawn sheet as the style.
- **Colliders come from measuring the art** (`BuildingArt`). Redrawn buildings keep the same footprint, or get measured again.
- **The pixel-only setup stays, for pixel mode.** The Pixel Perfect Camera runs only while pixel art is on. Each style imports its own way: the pixel set at 48 px per unit with point filtering (D17), the hand-drawn set at its own resolution with smooth filtering.
- **The flash shader** that replaces `HitFlash` has to work for both styles.
- **The biggest risk is frame-to-frame consistency** in GPT Image, the reason the user chose pixel art for production in the first place.
  - Test it early on one clip (her idle and run, say) instead of finding out at the end.
  - The test is cheap. It shows whether a frame-by-frame redraw is realistic, or whether the hand-drawn version needs bones (cut-out animation) or a cleanup pass by an artist.

**Notes on the sheet:**
- **The sword.** Her combo is with a one-handed sword and no shield, while the starting weapon is the sword and shield (`weapons.md`).
- **The arc skill** isn't in the design yet. Treat it as mood.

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
3. Run `python tools/art/build_character_frames.py tools/art/hero.json`. It downloads, cleans and anchors the frames into `Assets/_Project/Art/Characters/Hero/`, and writes preview GIFs to `Logs/art-preview/Hero/`. A clip with `"keep_main_body": true` also loses blobs that float free of the figure (sparks the animator adds despite the prompt); use it only where no part of the character comes loose.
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

**Revised 2026-11-29:** the user wants her remade to match the concept sheets (`story/concept/porcelain-transformation.png` and the full-body `story/concept/protagonist-sheet.png`, stage I), which look much better to them. That replaces the short hair below:
- medium-length brown hair, tied back with a red ribbon (the ribbon matters to the story, `story/premise.md`);
- a dark hooded cloak over leather straps and buckles;
- the semi-realistic anime face of the sheet, which carries into the portraits.

The practical gear and no fan service still stand.

**Size: 96 px stays** (D17, 1280×720). A test on 2026-11-29 put the new design into a hub frame at 96 px and at 144 px (which would need the game at 1920×1080). The finer version only showed when zoomed in, and it would mean redrawing the whole world. The user picked candidate 4 of the 96 px set.

**In the game since 2026-11-29:**
- **The base sprite:** PixelLab's pro image tool, with three references: the sheet's stage I full body (outfit, colours, proportions), its bust (face, hair, ribbon), and the old sprite (camera angle and scale). She's about 100 px tall, centred on a 128×128 canvas. It's the same image as the idle clip's first frame.
- **The clips:** all ten were redone with PixMiniMax from it, with the same motion prompts as before (job ids in `tools/art/hero.json`).
- **Run start:** it's pinned to the run loop's first frame, so the two join without a jump.
- **Hurt:** the animator drew a spark despite the prompt. The clip's `keep_main_body` option strips detached blobs like that.

The first brief:
- A woman with short brown hair.
- Light, practical rogue gear: leather, maybe some chain mail, no heavy armour.
- Normal, practical clothes and armour, not fan service.
- About 92 px tall in side view (D17). This first version is for the testing hub; the team may refine her later. Her name is open.
- First base sprite (2026-11-28, replaced): the 96-canvas redraw of test A4-2, in `Logs/art-tests/hero-candidates/hero-A5-96.png` (not in the repo yet). It's from PixelLab's single-image tool: their character tool shrank adult-proportioned figures when turning them to face both ways.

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
- roots and moss reclaiming everything, and dust and drifting motes in the light;
- the porcelain disease (`story/premise.md`): glossy ivory, translucent at the edges, on near-black; serene faces, fine cracks with light inside, and husks that shatter and mend. One warm accent: the heroine's red ribbon, or firelight. What to steer clear of is listed in `story/premise.md`.

**UI:** dark panels with gold accents (the rest menu already does this), and a pixel font at native resolution once the real UI pass happens.

## Then

Production order (the user's, 2026-11-28), starting with art for the testing hub: the main character, then the main hub, weapons, abilities (effects) and enemies.

1. The team settles the art direction and the story, then approves or changes the style guide above.
2. Test pieces: the player, one enemy and one testing-ground room, generated and put in the game.
3. Unity setup: a pixel-perfect camera, pixel-art import settings, tilemaps for levels, and a flash shader to replace `HitFlash` tinting.
