# Enemies

The roster, in the format of the `metroidvania-design` skill. Health is counted in hits (the player's swing deals 1). Enemies give currency on death (`CurrencyReward`) and stay dead until a rest (`StayDefeatedUntilRest`). Every attack is telegraphed with a windup.

## The Burnished Husk: the first basic enemy (in the game, 2026-12-02; behaviour to agree)

The first enemy with final art (the user): "Once human, now a hollow vessel. A fragmented form that moves with the rigid grace of a doll." Many visual variants, not one model.

- **Design references** (`story/concept/`): `burnished-husk-turnaround.png` (the turnaround, head variants, the key poses Idle, Notice, Hunch, Advance, Lunge/Attack, and his size against Ren), `burnished-husk-sheet.png`, `burnished-variations-1.png` and `-2.png` (the variants).
- **The drawing he's animated from:** `burnished-husk-base-ren-style.png`, redrawn by ChatGPT in Ren's style (the first, realistic one, `burnished-husk-base.png`, was far more detailed than her and looked like another game). Cut out along its background vignette, 222 px tall on the 256 canvas: `tools/art/keys/husk/base-256.png`. Animated by PixelLab's animator, as Ren is.
- **Colour** (the user): warm cream porcelain, not white and without the red tint PixelLab's frames came out with; brown-grey rags; the dark red sash kept. Applied by recolouring his frames (the light tones to a cream hue, the rags and darks to brown). Areas and their lights tint him a little, as they do Ren.
- **Softened** (the user, 2026-12-02: he looked "too crispy and sharp"): every frame is redrawn at 92% of its detail and scaled back up smoothly, so his fine cracks and outline lose their hard edge (the pipeline's `soften`). A mock-up at 60% was too much, and 85% still a little too much. Other ideas, not built: toning him into the room's light (less contrast, a little of its colour), a soft shadow at his feet, moving him in steps as each foot plants, a faint glow in his cracks.
- **Height** (the user: "it was human, not giant"): 5% taller than Ren, 2.1 units to her 2, so he imports at about 105 px per unit (not the sheet's 2.15 m against her 1.74).
- **Idle:** three takes (a head tilt, a stiff sway, a broken-doll twitch); the twitch is the working pick. 8 frames at 8 fps.
- **Walk:** the hunched shamble (the user's pick B). Loops pinned to one stride pose swapped his legs every cycle (the user: "always first is right leg and it switches to left leg"), so the loop is 16 frames of a free walk that came back to its first frame by itself: two steps, left and right. His planted foot slides back 8.5 px a frame, so the speed he moves at follows from the frame rate: 12 fps and 0.97 units/s, half Ren's walk (the user, 2026-12-02: the first try, 15 fps and 1.2 units/s, was "way too smooth and fast" for an enemy, "like older flash games"; the second, 8 fps and 0.65 units/s, "too skippy between frames").
- **In the game** (`Prefabs/Enemies/Husk.prefab`, generated; frames from `tools/art/husk.json`): in the Husk yard, a room left of the training yard with its scenery and nothing else (the user, 2026-12-02). Until his behaviour is agreed he's a Crawler at a shamble (Claude's placeholder):
  - walks back and forth at 0.97 units/s, standing 1.5 s in his idle at each wall or ledge before he turns;
  - contact damage 1; knocked back and stunned briefly when hit;
  - 3 HP, worth 10; posture 2.
- **Next:** his behaviour (the concept's key poses: Notice, Hunch, Advance, Lunge/Attack), to agree with the user; then the hunch into the lunge, and his visual variants.

## Crawler: a walker (built)

- Patrols and turns at walls and ledges. Contact damage 1. Knocked back and stunned briefly when hit.
- 3 HP, worth 10.
- Appears in the testing ground's enemies wing, dash room and down-slam room.

## Proposed for phase 4: enemies with telegraphed attacks

Parry needs attacks to deflect, so these come before the combat moves. The user chose all four on 2026-11-26: Charger, Shooter, Armoured, Flyer.

### Charger: a telegraphed lunge

*Built 2026-11-26* (`PatrolWalker` with `Lunger`; `Prefabs/Enemies/Charger.prefab`, generated). It's in the testing ground's enemies wing. Placeholder look: a purple body, with a yellow marker over its head during the windup.

- Patrols like the Crawler.
- When the player is within about 7 units in front of it, with a clear line of sight, it stops and winds up for 0.5 s (a visible crouch and flash).
- Then it lunges about 6 units at 18 units/s, dealing 1 damage on contact.
- After the lunge it recovers for 0.8 s, which is the opening to punish it.
- 4 HP, worth 20.

### Shooter: ranged pressure

*Built 2026-11-26* (`Shooter`, firing `Prefabs/Combat/EnemyShot.prefab`; `Prefabs/Enemies/Shooter.prefab`, generated). It stands at the far end of the testing ground's enemies wing. Placeholder look: a tall green body, a yellow windup marker, and orange diamond shots. A hit during its windup interrupts the shot.

- Stands its ground and turns to face the player within about 10 units.
- Winds up for 0.6 s, then fires a slow projectile (6 units/s) about every 2 s, dealing 1 damage.
- Projectiles fly straight and break on walls. An attack destroys them; a parry sends them back.
- 3 HP, worth 15.

### Armoured: only hurt from behind or above

*Built 2026-11-26* (`PatrolWalker` with `ArmouredFront`; `Prefabs/Enemies/Armoured.prefab`, generated). It's in the testing ground's combat wing. Placeholder look: a slate body with a darker front plate. Front swings bounce the player back.

- Walks slowly. Normal hits from the front bounce off: no damage, and a recoil for the player.
- Hits from behind, from above (the down attack, the slam) and the charged attack land.
- Contact damage 1. 5 HP, worth 25.
- Built after the charged attack.

### Flyer: a vertical threat

*Built 2026-11-27* (`Diver`; `Prefabs/Enemies/Flyer.prefab`, generated). It hovers over the platform in the testing ground's enemies wing. Placeholder look: a pink body with darker wings, a yellow marker during the windup, and a shudder.

- Hovers above the player's head height, drifting toward them.
- Winds up for 0.5 s (a visible shudder), then dives in a straight line at where the player was, and climbs back up.
- 2 HP, worth 15.
- Rewards the up attack and double jump.
- Starting numbers (per prefab, on `Diver`):
  - It notices the player within 9 units, with a line of sight, and follows them out to 13.
  - It hovers with its centre 4.5 units above the player's feet and 2 to the side, drifting at 3 units/s. A standing up attack reaches about 3, so it takes a jump to hit it.
  - It dives at 13 units/s at the player's centre as the dive starts, carrying on up to 2 units past it, or until it hits the floor.
  - It holds still for 0.5 s where the dive ends, then climbs back at 5 units/s; 1 s later it can dive again.
- A hit knocks it away and cancels a windup or dive. A perfect parry stops the dive and leaves it hanging there, open, for the parry stun.
