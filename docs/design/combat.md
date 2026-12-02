# Combat moves

Specs for the combat moves chosen for the testing ground: parry, charged attack and ranged attack. Healing is in `core-loop.md`. Numbers are *starting values* that go into settings assets. **Status:** decided 2026-11-26. The user chose: block plus perfect parry; charged attack on held Attack; the ranged attack paid from a meter filled by hits. The rest are starting values.

Already built: a directional melee attack (forward; up; down in the air) dealing 1 damage, 0.3 s in total. Since 2026-11-27 the attack and the charged attack depend on the equipped weapon (`weapons.md`); the numbers here are the sword and shield's.

## Where things are hit, and where attacks hit (the user, 2026-12-02)

The rule: no hit where nothing is drawn. "Getting hit [by] something not touching you or hitting something despite not touching is bad."

- **Ren's hurtbox** is her body from her chest to her back and her feet to her head (0.38 by 1.85 units), not her cape or the air in front of her. Her movement capsule, which meets walls and floors, is unchanged (D22).
- **The Husk's hurtbox** is his torso, legs and head (0.46 by 1.95), not the rags trailing behind him. Touching that box is what his contact damage needs.
- **Attacks hit only where their frame draws them** (D23): the boxes cut from the frame on screen, a blade and its slash for Ren, an arm thrown forward for the Husk. A frame that draws none of the attack hits nothing. The combo's first hit and the single air swing start their hits on their slash frames, so the sword drawn behind her before the slash doesn't hit.
- **Her hurtbox takes a shape per animation** (D24; the user, 2026-12-02: crouching still had her full height, and her
  capsule trailed behind her run): one capsule per clip where her body is in it, the same for every frame of the clip so
  it never flickers: lower when she crouches or slides (so a high swing passes over her), forward as she leans into a
  run or a dash, up off the ground while her legs are tucked in a jump. The Husk's too: forward as he walks hunched and
  lunges, back as he flinches. Per-frame hurtboxes were tried and dropped (the user: she'd be hit during attacks by a
  body that changes every frame); fixed player hurtboxes, changing only with the state, are what action games use.
- See them in the game: the debug menu's "Show hitboxes".

## The 2026-11-29 changes (the user's)

- **Rooted while swinging.** On the ground she can't walk or turn during a hit's wind-up, hit and recovery; the only movement is each hit's own step. In the air she keeps her momentum. The twin daggers keep their trait, attacking at full speed.
- **No push back when a hit lands.** Only a swing that armour blocks still bounces her back, so a blocked hit reads as blocked.
- **Dash cancel.** A dash can cut a hit's recovery short (not its wind-up or the hit itself).
- **Weight.** Hits get a visible wind-up, hit-stop on contact (both freeze a few frames; longer on the finisher, charged hits and perfect blocks), a short shake on the big hits, slash effects drawn as their own sprites sized to each hit, and porcelain chips flying off porcelain enemies.

## Posture and the guard meter (2026-11-29, the user's)

- **Perfect block** is what the parry below is now called: blocking at the exact moment (pressing Parry just before a hit). Shots still fly back.
- **Enemy posture.** Every enemy has a posture meter.
  - Perfect blocks fill it a lot; charged hits, the finisher and the slam a fair amount; other hits a little. It drains back after a while without pressure.
  - Full, it breaks (the user's choice): the enemy is staggered for about 1.5 s and takes double damage meanwhile. Small enemies break in one perfect block; bosses take several.
  - It replaces the old flat 1 s stun of a perfect parry.
- **Her guard meter** (the user's choice). Normal blocks fill it by the blocked hit's damage; perfect blocks don't. Full, her guard breaks: she can't block and is staggered for a moment, open to hits. It drains while she isn't blocking.

Starting values: enemy posture 2 (Crawler, Shooter, Flyer), 3 (Charger), 6 (Armoured); a perfect block deals 3 posture, a normal hit 1, the finisher, charged hits and the slam 2 to 3. Her guard meter holds 5.

## Parry: deflect an attack at the last moment

**Off since 2026-12-02** (the user: "we need to think about parry and if we even need it"; docs/todo.md): the perfect
block is switched off (`PlayerGuardSettings.perfectBlock`); holding Parry still blocks, and a well-timed press is an
ordinary block. The idea on the table: an unlockable perfect guard followed by an attack. The parry clip draws another
character and needs redrawing if it comes back. What follows is the parry as it was built.

*Built 2026-11-26* (`PlayerGuard`, tuned in `Settings/Player/PlayerGuardSettings.asset`). Parry is on L, or the left trigger on a gamepad. Notes:
- **Her guard is drawn** (the user's pick, 2026-11-30): a high cross-armed guard, her forearms crossed above her forehead (right hand by the crossguard, left on the pommel) and the sword across above her head, nearly level, pointing at the enemy. Not a guard with the blade held out and down toward the enemy, which reads as a plunge attack. Holding Parry draws the sword and raises it (about 0.23 s; the block itself starts at once), then holds it, breathing. A hit on her guard plays the block (she gives under it and braces), a perfect block a sharp deflecting cut forward with a slash, and a broken guard throws her arms open, staggering back with the sword flung up. Clips `sword_guard_raise`, `sword_guard`, `sword_block`, `sword_parry`, `sword_guard_break` in `tools/art/hero.json`. Moving while blocking walks her in guard (2026-12-01): careful steps with the guard held. She keeps facing the way she raised it, so moving away steps her back instead of turning her (`keepFacingWhileBlocking` in the guard settings, on by default; Claude's call, for the user to confirm). The steps play at 34 fps so her feet stay planted at the blocking speed, half her run (3.6 units/s); a slower guard speed would make them calmer.
- After a block or parry, the player is invulnerable for 0.25 s, so one attack isn't guarded over and over.
- Parrying a shot also stuns its shooter.
- A reflected shot usually arrives after the shooter's 1 s stun has ended, so it deals normal damage.

- **Input:** a new Parry action. Proposed: L on the keyboard (next to J and K), and the left trigger on a gamepad.
- **Block plus perfect parry** (user's choice):
  - **Hold to block** attacks from the front (the side the player faces). While blocking, the player moves at half speed and can't attack.
  - A **blocked** hit deals its damage minus 1 (so 1-damage hits are fully blocked; heavier ones chip through) and pushes the player back. Blocked projectiles break.
  - A **perfect parry** is pressing Parry within 0.15 s before a hit lands. It deals no damage, stuns the attacker for 1 s (stunned enemies take double damage), and sends projectiles back at whoever fired them.
  - Hits from behind land normally.
- **Feedback:** a bright flash and a short freeze-frame on success; a duller sound on a miss.

## Charged attack: a slow, heavy hit

*Built 2026-11-26* (in `PlayerCombat`, tuned in the Charged Attack section of each weapon asset in `Settings/Player/Weapons/`).
- The charge builds only after the normal swing ends, so a full charge takes about 0.3 + 0.6 s from the press.
- A hit, a block or anything else that locks control cancels it.
- Placeholder feedback: a glow behind the player that grows and turns bright when full.
- Heavy hits are tagged `Heavy`, and down attacks `FromAbove` (the slam is both), for the Armoured enemy.

- **Hold Attack** (user's choice):
  - Pressing Attack swings normally at once, so attacks stay responsive.
  - Keep holding and a charge builds (0.6 s); releasing a full charge swings a heavy hit.
  - Releasing early does nothing extra.
- **Numbers:** 3 damage; the player moves at half speed while charging. The sword's is an overhead slash whose crescent reaches from over her head to the floor in front (2026-12-02, `weapons.md`).
- **Opens:** armour (the Armoured's front) and breakable barriers; weak walls later.
- **Feedback:** a glow that builds while charging, and a heavy impact.

## Ranged attack: a projectile (dropped 2026-12-02)

**Dropped** (the user, 2026-12-02: "we are dropping ranged attack"): the code, its input (I) and its HUD line are gone; git history has them (`PlayerRanged`; fa9bf01 is the last commit with it). Enemy shots stay. What it was:

*Built 2026-11-26* (`PlayerRanged`, tuned in `Settings/Player/PlayerRangedSettings.asset`). Shoot is on I, or the right shoulder on a gamepad (user's choice). Shots are `Prefabs/Combat/PlayerShot.prefab`: cyan diamonds, 16 units/s for 0.75 s (about 12 units). The HUD shows "Shots n / 3", and the debug menu can fill the meter. Armour blocks shots from the front, because they aren't heavy.

- **Numbers:** a straight shot of about 12 units, dealing 1 damage. It hits switches and enemies out of reach.
- **A meter filled by hits** (user's choice): each melee hit that lands fills a sixth of the meter, and a shot costs a third, so 2 hits pay for a shot and the meter holds 3. Resting doesn't refill it.
- **Input:** I, or the right shoulder (user's choice).
- **Feedback:** a muzzle flash and a trail.
