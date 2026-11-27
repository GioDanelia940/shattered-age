# Weapons

**Status:** decided 2026-11-27. The user chose:
- four weapons: sword and shield, two-handed sword, twin daggers, spear;
- swapping at rest points;
- each weapon with its own attacks and a trait;
- the identities below, as proposed.

The numbers are starting values, tuned in play. They live in one asset per weapon (`Settings/Player/Weapons/`, D13).

## Rules

- **One weapon at a time.** The player changes it while resting at a rest point, in the rest menu (D14). Dying doesn't open the menu.
- **What changes per weapon:**
  - the forward, up and down attacks (speed, reach, damage);
  - the charged attack (hold Attack);
  - one trait.
- **What stays shared:** parry, ranged shots and healing. Some traits modify them (the shield, the daggers).
- **Starting weapon:** the sword and shield, which is the attack built in phase 4.
- **Testing ground:** the other three are on a rack in the combat wing, next to a rest point. Walking past the rack picks them up. How weapons are found in the real game is decided with the areas.

## Sword and shield: the all-rounder

- Swing: 0.3 s, reach 1.85, 1 damage.
- Charged: a heavy swing (3 damage, 1.5 times the reach).
- **Trait, the shield:**
  - blocking stops all damage from the front (other weapons let heavy hits chip through);
  - the parry window is 0.2 s instead of 0.15.

## Two-handed sword: slow and heavy

- Swing: 0.5 s, reach 2.4, a taller arc, 2 damage. The player moves at half speed while swinging.
- Charged: a heavy swing, 5 damage, with a taller hitbox. It takes 0.9 s to charge.
- **Trait:** every hit is heavy, so normal swings break armour (the Armoured's front).

## Twin daggers: fast and mobile

- Swing: 0.18 s, reach 1.3, 1 damage. Full speed while attacking.
- Charged: a dash-strike. It carries the player 4 units forward and hits everything on the way for 2 damage. The damage is my default.
- **Trait:** hits fill the shot meter twice as fast.

## Spear: reach

- Thrust: 0.35 s, reach 3.0, narrow, 1 damage. The up and down thrusts are long too.
- Charged: a lunge thrust that carries the player 3 units forward, for 3 damage. The damage is my default.
- **Trait:** a down thrust that touches an enemy, a shot or spikes bounces the player up, about 2.5 units (my default height). It doesn't hurt the player, so the spear can cross spike floors.
