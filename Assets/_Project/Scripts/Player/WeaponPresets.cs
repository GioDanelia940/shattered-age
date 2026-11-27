using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Each weapon's starting numbers (docs/design/weapons.md, D13), in one place so the editor builders and the
    /// tests share them. The weapon assets are created from these once and then tuned in the Inspector.
    /// </summary>
    public static class WeaponPresets
    {
        /// <summary>A new weapon definition with <paramref name="id"/>'s starting numbers (the caller owns it).</summary>
        public static WeaponDefinition Create(WeaponId id, LayerMask targets, LayerMask bounceOff)
        {
            var weapon = ScriptableObject.CreateInstance<WeaponDefinition>();
            weapon.name = id.ToString();
            Apply(weapon, id, targets, bounceOff);
            return weapon;
        }

        /// <summary>Sets every number on <paramref name="weapon"/> to <paramref name="id"/>'s starting values.</summary>
        public static void Apply(WeaponDefinition weapon, WeaponId id, LayerMask targets, LayerMask bounceOff)
        {
            weapon.targetLayers = targets;
            weapon.bounceLayers = bounceOff;
            ApplyIdentity(weapon, id);
            switch (id)
            {
                case WeaponId.Greatsword:
                    Attack(weapon, damage: 2, startup: 0.12f, active: 0.12f, recovery: 0.26f,
                        forward: (new Vector2(1.25f, 1.1f), new Vector2(2.3f, 1.8f)),
                        up: (new Vector2(0f, 2.6f), new Vector2(2f, 1.8f)),
                        down: (new Vector2(0f, -0.7f), new Vector2(2f, 1.6f)));
                    Charged(weapon, ChargedAttackKind.HeavySwing, seconds: 0.9f, damage: 5, reach: 1.25f, height: 1.4f,
                        startup: 0.15f, active: 0.15f, recovery: 0.4f, travel: 0f);
                    weapon.forwardHitRecoil = 3f;
                    break;

                case WeaponId.TwinDaggers:
                    Attack(weapon, damage: 1, startup: 0.02f, active: 0.06f, recovery: 0.1f,
                        forward: (new Vector2(0.75f, 1f), new Vector2(1.1f, 0.9f)),
                        up: (new Vector2(0f, 2.3f), new Vector2(1f, 1.1f)),
                        down: (new Vector2(0f, -0.45f), new Vector2(1f, 1f)));
                    Charged(weapon, ChargedAttackKind.DashStrike, seconds: 0.6f, damage: 2, reach: 1f, height: 1f,
                        startup: 0.04f, active: 0.2f, recovery: 0.2f, travel: 4f);
                    weapon.forwardHitRecoil = 2f;
                    break;

                case WeaponId.Spear:
                    Attack(weapon, damage: 1, startup: 0.07f, active: 0.1f, recovery: 0.18f,
                        forward: (new Vector2(1.65f, 1.1f), new Vector2(2.7f, 0.6f)),
                        up: (new Vector2(0f, 2.9f), new Vector2(0.6f, 2.6f)),
                        down: (new Vector2(0f, -0.9f), new Vector2(0.6f, 2f)));
                    Charged(weapon, ChargedAttackKind.LungeThrust, seconds: 0.6f, damage: 3, reach: 1f, height: 1f,
                        startup: 0.06f, active: 0.15f, recovery: 0.3f, travel: 3f);
                    weapon.forwardHitRecoil = 4f;
                    break;

                default: // sword and shield: the base attack
                    Attack(weapon, damage: 1, startup: 0.03f, active: 0.1f, recovery: 0.17f,
                        forward: (new Vector2(1.05f, 1f), new Vector2(1.6f, 1.1f)),
                        up: (new Vector2(0f, 2.45f), new Vector2(1.3f, 1.4f)),
                        down: (new Vector2(0f, -0.55f), new Vector2(1.3f, 1.3f)));
                    Charged(weapon, ChargedAttackKind.HeavySwing, seconds: 0.6f, damage: 3, reach: 1.5f, height: 1f,
                        startup: 0.08f, active: 0.12f, recovery: 0.3f, travel: 0f);
                    weapon.forwardHitRecoil = 4f;
                    break;
            }
        }

        /// <summary>
        /// Sets only who the weapon is: id, name, description and trait. Leaves the attack numbers alone, so a tuned
        /// asset keeps them (used when an older settings asset becomes a weapon).
        /// </summary>
        public static void ApplyIdentity(WeaponDefinition weapon, WeaponId id)
        {
            weapon.id = id;
            weapon.swingMoveMultiplier = 1f;
            weapon.allHitsHeavy = false;
            weapon.meterGainMultiplier = 1f;
            weapon.blockStopsAllDamage = false;
            weapon.parryWindowBonus = 0f;
            weapon.downHitBounces = false;
            weapon.bounceHeight = 2.5f;
            switch (id)
            {
                case WeaponId.Greatsword:
                    weapon.displayName = "Two-handed sword";
                    weapon.description = "Slow, wide swings. Every hit is heavy and breaks armour.";
                    weapon.swingMoveMultiplier = 0.5f;
                    weapon.allHitsHeavy = true;
                    break;
                case WeaponId.TwinDaggers:
                    weapon.displayName = "Twin daggers";
                    weapon.description = "Quick, close cuts at full speed. Hits fill the shot meter twice as fast.";
                    weapon.meterGainMultiplier = 2f;
                    break;
                case WeaponId.Spear:
                    weapon.displayName = "Spear";
                    weapon.description = "Long, narrow thrusts. A downward thrust bounces off enemies, shots and spikes.";
                    weapon.downHitBounces = true;
                    break;
                default:
                    weapon.displayName = "Sword and shield";
                    weapon.description = "A steady blade, and a shield that stops every blow from the front.";
                    weapon.blockStopsAllDamage = true;
                    weapon.parryWindowBonus = 0.05f;
                    break;
            }
        }

        static void Attack(WeaponDefinition w, int damage, float startup, float active, float recovery,
            (Vector2 offset, Vector2 size) forward, (Vector2 offset, Vector2 size) up, (Vector2 offset, Vector2 size) down)
        {
            w.damage = damage;
            w.startup = startup;
            w.active = active;
            w.recovery = recovery;
            w.forwardOffset = forward.offset;
            w.forwardSize = forward.size;
            w.upOffset = up.offset;
            w.upSize = up.size;
            w.downOffset = down.offset;
            w.downSize = down.size;
        }

        static void Charged(WeaponDefinition w, ChargedAttackKind kind, float seconds, int damage, float reach, float height,
            float startup, float active, float recovery, float travel)
        {
            w.chargedKind = kind;
            w.chargeSeconds = seconds;
            w.heavyDamage = damage;
            w.heavyReachMultiplier = reach;
            w.heavyHeightMultiplier = height;
            w.heavyStartup = startup;
            w.heavyActive = active;
            w.heavyRecovery = recovery;
            w.chargedTravel = travel;
        }
    }
}
