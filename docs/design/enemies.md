# Enemies

The roster, in the format of the `metroidvania-design` skill. Health is counted in hits (the player's swing deals 1). Enemies give currency on death (`CurrencyReward`) and stay dead until a rest (`StayDefeatedUntilRest`). Every attack is telegraphed with a windup.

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
