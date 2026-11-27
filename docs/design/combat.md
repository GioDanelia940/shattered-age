# Combat moves

Specs for the combat moves chosen for the testing ground: parry, charged attack and ranged attack. Healing is in `core-loop.md`. Numbers are *starting values* that go into settings assets. **Status:** decided 2026-11-26. The user chose: block plus perfect parry; charged attack on held Attack; the ranged attack paid from a meter filled by hits. The rest are starting values.

Already built: a directional melee attack (forward; up; down in the air) dealing 1 damage, 0.3 s in total. Since 2026-11-27 the attack and the charged attack depend on the equipped weapon (`weapons.md`); the numbers here are the sword and shield's.

## Parry: deflect an attack at the last moment

*Built 2026-11-26* (`PlayerGuard`, tuned in `Settings/Player/PlayerGuardSettings.asset`). Parry is on L, or the left trigger on a gamepad. Placeholder feedback: a light-blue shield bar while blocking, which flashes white on a parry. Notes:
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
- **Numbers:** 3 damage, about 1.5 times the reach of a normal swing; the player moves at half speed while charging.
- **Opens:** armour (the Armoured's front) and breakable barriers; weak walls later.
- **Feedback:** a glow that builds while charging, and a heavy impact.

## Ranged attack: a projectile

*Built 2026-11-26* (`PlayerRanged`, tuned in `Settings/Player/PlayerRangedSettings.asset`). Shoot is on I, or the right shoulder on a gamepad (user's choice). Shots are `Prefabs/Combat/PlayerShot.prefab`: cyan diamonds, 16 units/s for 0.75 s (about 12 units). The HUD shows "Shots n / 3", and the debug menu can fill the meter. Armour blocks shots from the front, because they aren't heavy.

- **Numbers:** a straight shot of about 12 units, dealing 1 damage. It hits switches and enemies out of reach.
- **A meter filled by hits** (user's choice): each melee hit that lands fills a sixth of the meter, and a shot costs a third, so 2 hits pay for a shot and the meter holds 3. Resting doesn't refill it.
- **Input:** I, or the right shoulder (user's choice).
- **Feedback:** a muzzle flash and a trail.
