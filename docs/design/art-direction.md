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

## Moving to ChatGPT (the user, 2026-11-29, later the same day)

The user is moving the art from PixelLab to ChatGPT (GPT Image). Two reasons:
- **PixelLab's own drawings read cartoony and childish,** which doesn't fit the game's tone.
- **The hero didn't match herself.** Her movement clips are PixelLab's redraw of the concept sheet, while the combo is ChatGPT's drawing converted to pixels. Every switch from idle to an attack showed two different characters.

From now on one ChatGPT drawing of her stands behind every clip. The reference every prompt attaches is `story/concept/protagonist-master-reference.png`; her stages are in `story/concept/protagonist-porcelain-stages.png`. The user makes the sheets in ChatGPT. **Everything PixelLab made is legacy** (the user, 2026-11-29): the hero's other clips, the enemies, the dummy, the hub and the yard will all be replaced by ChatGPT art. So the hand-drawn clips aren't scaled or styled to match the pixel art, and the pixel art stays only until its replacement arrives. The plan below was written for PixelLab and no longer holds.

**ChatGPT draws, it doesn't animate** (the user, 2026-11-29, after the v3 package). ChatGPT redraws every frame from scratch, so its animations lose her between frames:
- **v3 package** (ten clips):
  - run and sprint frames cut off at the cell edge, with bits of the neighbouring frames inside;
  - walk frames 5–12 carry neighbour bits too;
  - her size differs from sheet to sheet (about 193 px tall on one, 1.7× that on another);
  - the airborne frames were pinned to the ground.
- **The earlier run** only had one step per cycle, so she slid on one leg.
- **The split from now on:**
  - **ChatGPT for stills:** a 4K character sheet (on its way) becomes the reference for everything; then portraits, key art and key poses.
  - **Animation from those stills,** with a tool made for motion: PixelLab's animator started from an approved ChatGPT frame (its own drawings are what read as childish; its animation held her identity from frame to frame), possibly with ChatGPT key poses pinned as first and last frames. Rigged cut-out animation is the fallback for hand-drawn.

**The hero's clips now: one ChatGPT drawing, animated by PixelLab** (2026-11-29, the user: "these aren't terrible, we can go with it"):
- **Source:** the user's ChatGPT drawing `story/concept/protagonist-primary-view.png`, made from the master reference (`protagonist-master-reference-v2.png`).
  - PixelLab's background remover cut her out. The first try lost her ponytail and ribbons; naming them in the description kept them.
  - She was scaled to 222 px tall on a 256 px canvas, the animator's limit.
- **Every clip** is a PixMiniMax job:
  - from that frame (idle, walk and run starts, jump, dash, hurt, death, heal, sword draw, up swing);
  - or from a key frame of an earlier job, pinned first and last for loops (run, walk and sprint start and end mid-stride; the attacks start and end in the sword stance).
  - So she stays the same person in every clip. The animator pushes the look toward detailed pixel art; the user accepted that.
- **Feet:** the run, walk and sprint are real two-step cycles with alternating feet. Each clip's fps is set so the planted foot matches her speed: run 21 fps at 7.2 units/s, sprint 26 at 10.8, walk 16 at 2. (The first numbers were 26 and 32 at 9 and 13.5; the user found her zooming along on fast legs, so the run slowed 20% and the clips with it.)
- **Cleanup:** the animator drew sparks and dust despite the prompt. Those frames are skipped, or cleaned by `drop_effects` (spark colours and light dust near the ground, and loose specks).
- **The finisher:** its frames that hold the sword straight up are skipped, so it reads as a forward uppercut.
- **Follow-ups:**
  - the air down-slash's sword is cut at the feet pivot;
  - the death clip leaves a red smear on the ground from frame 8, which may read as blood;
  - one small dust curl is left behind the dash.

**The first hand-drawn clip: idle** (2026-11-29):
- **Source:** ChatGPT's 12-frame strip, `archive/art/hero-chatgpt-sheets/human_idle_sheet.png`. The cells are 181 px wide and she's about 466 px tall.
- **The package's own frames weren't usable.** Its background removal also took out her darkest cloth, leaving holes through the torso, legs and cloak, and frames 5–7 lost their cloak tips at the cell edge.
- **So the pipeline cuts the strip itself** (`strip_frames`):
  - the background counts only where it's wide and joined to the outside;
  - edges are soft;
  - the sheet's own alignment is kept, and the feet line up within 2 px in all 12 frames;
  - nothing is resampled.
- **In the game:** an 8 fps loop and the hero's default state. It imported smooth at 233 px per unit.
- **Run and sprint** (ChatGPT, 2026-11-29; 12 frames each, 16 and 22 fps). The cleanup work went into the pipeline (`file_frames`):
  - **Scale:** they're drawn at the same scale as the idle v2 (362 px cells), so all three share 175 px per unit and she's 2 units tall.
  - **The run's light halo** came from its white sheet; edge pixels now take the colour of the art next to them, and stray haze is dropped.
  - **Drift:** generated frames wander inside their cells (the sprint by up to 35 px, which read as her surging forward and back), so every frame is lined up on her torso. The drawn bob up and down is kept.
  - **Shared pivot:** every clip's pivot is under her torso on the ground, so idle, run and sprint switch without a jump.
  - The PixelLab run start is retired, so she goes straight from idle into the run.
- **Replaced the same day** by the user's idle v2 (three-quarter view, `archive/art/hero-chatgpt-sheets/human_idle/`), which is much better. Its frames came with clean transparency and fixed feet, so they go in as drawn. The pose ChatGPT worked from is `story/concept/protagonist-approved-pose.png`.
- **The catch:** the camera is still the pixel-art one (D17). It renders at 1280×720 and scales up, so she shows at 96 px and most of her detail is lost.
- **Clips per porcelain stage** (a proposal, not built):
  - each stage is a folder of the same clip names (`HandDrawn/Human`, then `HandDrawn/StageII`, and so on);
  - when a second stage has art, the builder makes one Animator Override Controller per stage over the same states;
  - the player swaps it when her stage changes, so no new animation code is needed.

## Environments: ChatGPT concepts, PixelLab pieces (the user, 2026-11-30)

ChatGPT art is concept art only; none of it goes in the game. The user: "give it to pixellab and let it do it, like we did to main character concept art". For a room:
1. **Concept:** the user's ChatGPT picture of the room, kept in `story/concept/`.
2. **Style anchor:** PixelLab converts the concept to pixel art (`image_to_pixelart_pro_flash`). Crops of that conversion are the style image for everything after.
3. **Pieces:** PixelLab draws each piece in that style, the concept's content in words:
   - the far view and a mountains layer with Pro (`create_image_pro`, up to 792×336);
   - props with Pro Flash (up to 256 px);
   - the ground, cut where two of its columns match, so it repeats without a visible seam. Inpainting the seam left a patchwork.
4. **Characters in the room** (the dummy) are animated with PixMiniMax from PixelLab's drawing, like Ren.
5. **The pipeline** (`build_scenery.py`) downloads, crops and trims each piece; the builder places them.

**Floors are side view** (the user, 2026-11-30; clarified 2026-12-02): every floor, ground, platform, slope and stair is pure side view, an edge her feet sit on with the ground's cross-section below. Never a perspective floor showing its top receding into depth: "we don't have beat em up". Slopes and stairs are fine and should be walkable: "every surface should be more or less 2d so her feet fits properly". Concepts often draw perspective floors (the yard's did); the PixelLab prompt asks for side view at eye level instead.

**Readability: haze, not outlines** (the user, 2026-12-01). Ren's darks sank into the yard's ruins. Compared offline: a 1-pixel dark outline on her ("absolutely horrible"), haze behind her, and both. The user picked haze only: a sheet of pale violet at 10% (25% washed the background out; the user, trying 10% for a while) between the scenery behind the play plane (far view, parallax layers, props behind her) and the play plane itself (the ground she walks on, hazards, characters), so the background recedes and what she fights keeps full contrast. Each room can set its own colour and strength (`Haze` in the builder). No outlines on characters.

**Scale:**
- Things on the walking line (the floor, dummies, the rack, the hanging target) are at 48 px per unit, like the hub.
- Ruins behind it are 1.2–1.3× (the arch, pillar and walls) and 2× (the tree, which towers over the yard as it does in the concept).
- The far view is 1.25× and drifts with the camera (0.95). The mountains are 2× and drift at 0.82, for depth.
- The game isn't pixel-perfect any more (D20), so mixed pixel sizes are acceptable.

**First room: the training yard** (`tools/art/yard_scenery.json`, concept `story/concept/training-yard-concept.png`): a paved yard among ruins (an arch, a broken pillar, low walls), the red-leaved tree with its banner, red shrubs, and beyond them misty mountains and the castle on its cliff under the moon. The dummy is the concept's practice post, with a wooden sword added to its arm for strike mode (`tools/art/dummy.json`).

**Second room: the Western Entrance** (2026-12-02, `tools/art/w01_scenery.json`, the user's blueprint `story/concept/hub-city-western-entrance-v1.png`), the same recipe:
- **The style anchor** is two conversions of the blueprint's painting (left and right halves, `tools/art/keys/w01/`). The blueprint lays a faint tile grid over its painting, and the converter took the grid for the pixel size (the first try came out 119 px wide). Converting a softened copy fixed it and dropped the blueprint's guide lines and the white figure too.
- **Pieces:** Pro, with a crop of the anchor as the style image and the matching crop of the blueprint as a reference for content. The play plane (walkway, gate, stairs, landing, steps, market) is at 48 px per unit; the tree and the two far layers at 2x; the arcade behind at 1.4x.
- **The colliders follow the art,** measured in its pixels: the drawn stairs rise 3.67 units at 40 degrees, so the landing is at 3.54 and the upper floor, a viaduct's deck, at 7.19 (the blueprint had 6.3 and 8.6). The upper flight reuses the stairs drawing, cut down to a stringer (`erase_polygons`), so it flies from the landing instead of standing on a pier in mid-air.
- **The middle-distance layer is faded** a third of the way toward the sky (`fade`): at full strength its dark cliffs sat level with the play plane and read as part of it.
- **Check a ground strip's lit edge, not just its outline** (the user's first play: "ground isn't flat"). The first walkway's top row was flat, but its coping stepped up and down by up to 7 px, so the line that reads as the floor wandered and jumped at every repeat. The redraw asked for one coping course of identical stones; its lit edge sits on one row (off by one in a few columns), and it's cut where both ends' lit edges match.
- **What stands on the walkway goes behind its coping** (the stairs, the landing, the viaduct), so the floor line runs on unbroken in front of their feet; **a gate she walks through is split down its opening** (the user's idea): the near half in front of her (the Foreground layer), the far half behind her, so she passes behind the first pillar, through the opening and in front of the second; **plants on the edge drape over it**, their vines hanging down the bridge, instead of sitting on it like a clump.
- **One level per strip of arches:** the same walkway drawn at two heights (a raised terrace) made its arches jump where they met; the entrance is level now. Anything above the floor (the upper floor) gets a piece that stands on it (the viaduct), never a strip of bridge cut off square.

## Superseded: pixel art first, hand-drawn at the end (the user's, 2026-11-29)

*Superseded on 2026-11-30 by D19: one style, designed in ChatGPT and animated by PixelLab, a little pixelated, which the user likes. No redraw, no second style. Kept for the record.*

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
- **The sword.** Her combo is with a one-handed sword and no shield. Since 2026-11-29 the starting weapon matches: the sword, no shield (`weapons.md`).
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
- the one-handed sword (2026-11-29; no shield drawn, the user's choice for now): sword_combo1–3 (the 3-hit combo on the ground, below), sword_forward (the air swing), sword_up, sword_down (in the air), sword_charge (held while charging) and sword_heavy (the charged release). Each weapon names its clips by its `animationPrefix`; until the other weapons have theirs, they show the sword's;
- still to make: wall slide (shows the fall for now), the down slam, block and parry, the ranged shot, and the other weapons' attacks.

Notes from making the sword clips:
- PixelLab's image editor and pro generator refused every request that put a weapon in her hands ("against policy"). The animator didn't: describing the motion ("pulls a one-handed sword from her hip and slashes forward") drew the sword itself.
- The animator draws its own smear arcs, which work as the D16 smear frame.
- A clip can take frames from another job (`{"job": ..., "index": ...}` in the manifest): the charged release borrows the forward slash's follow-through. A clip can also anchor every frame like one of them (`"anchor_from"`), for the down slash in the air, where the sword below her would fool the per-frame airborne check.
- **Follow-up:** her frames end at her feet (the pivot), so anything below the feet is cut off: the tip of the sword in the down slash. Fix it by giving her frames room below the feet, with the pivot raised to match in the importer.

**The 3-hit combo** (sword_combo1–3, 2026-11-29; the ground forward attack plays them in turn):
- **Now from her own sprite.** The first version was converted from the user's ChatGPT sheet (below), and she looked like a different character the moment she went from idle to an attack. The user asked for one more PixelLab try based on her. So each hit is now a PixMiniMax job animated from her own frames on a 232×168 canvas, with room for the sword. Hit 1 starts from her idle sprite and draws the sword; every hit ends in the same sword stance (the forward swing's last frame), so they chain. The clips set their own canvas (`canvas`, `source_ground_row`, `source_feet_x` in `hero.json`).
- **The hits:** a horizontal slash after a high backswing; a spinning backhand sweep; and a heavy rising finisher from low behind her, more horizontal than the sheet's straight-up cleave, as the user asked. Frames the animator spoiled are left out with a hold of 0: hit 1's spark-only frames, and the finisher's frames that hold the sword straight up.
- **Timing:** each frame is held for a set number of ticks (`holds`; a tick is 1/fps). The slash frames then show during each hit's active window (startup, active and recovery in `weapons.md`). The user found the first version (0.40 to 0.47 s a hit) far too fast, so the clips run at 30 fps (0.80, 0.80 and 0.93 s) and the hit timings doubled with them. Change the holds or fps whenever those timings change.
- **The ChatGPT-sheet version** is kept, unused, under `retired_clips` in `hero.json`, with the code that cut it (`sheet_frames`). The sheet didn't put every figure over its number (rows 1 and 2 have 12 numbers but 11 figures), so that code stitches the converted windows back into rows, finds each figure, gives every slash to the figure swinging it and keeps her rear heel planted. Its live check: the poses and arcs read as weighty, but the conversion softened them and her dark cloak sank into the yard's forest backdrop.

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
- About 92 px tall in side view (D17). This first version is for the testing hub; the team may refine her later. Her name was open; since 2026-11-30 the user's notes call her Ren (a working name).
- First base sprite (2026-11-28, replaced): the 96-canvas redraw of test A4-2, in `archive/drafts/art-tests/hero-candidates/hero-A5-96.png` (local drafts, not in the repo). It's from PixelLab's single-image tool: their character tool shrank adult-proportioned figures when turning them to face both ways.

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
