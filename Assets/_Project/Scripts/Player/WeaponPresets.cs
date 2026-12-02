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
        /// <summary>
        /// Bumped when the starting numbers change in a way existing assets must pick up. Version 2 (2026-11-29): the
        /// sword's 3-hit combo and new identity (no shield), rooting while swinging, no push back on hits, posture.
        /// Version 3 (2026-11-29): the combo's timings matched to the user's frame sheet (concept/sword-combo-frames.png).
        /// Version 6 (2026-11-30): the new combo (chop, rising slash, spin). Version 7 (2026-11-30): the ground moves
        /// (up and crouch attacks with their own numbers). Version 8 (2026-11-30): combo hits 1 and 2 20% faster.
        /// Version 9 (2026-11-30): the finisher steps further in and reaches further. Version 10 (2026-11-30): the crouch
        /// attack 20% faster. Version 20 (2026-12-02): hits cut from the frames (D23), so the combo's first hit and the
        /// single air swing start their hits on their slash frames, not while the sword is still drawn behind her.
        /// Version 21 (2026-12-02): the crouch attack slower (0.37 s to 0.63 s); the sword's charged attack is the overhead
        /// slash, its hit out from the release through the crescent's three frames.
        /// </summary>
        public const int CurrentVersion = 21;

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
            weapon.presetVersion = CurrentVersion;
            ApplyIdentity(weapon, id);
            weapon.forwardHitRecoil = 0f;
            weapon.posture = 1f;
            weapon.heavyPosture = 3f;
            weapon.combo = new ComboHit[0];
            weapon.airCombo = new ComboHit[0];
            weapon.airComboMomentum = AirComboMomentum;
            weapon.airComboExitMomentum = AirComboExitMomentum;
            weapon.airComboFallShare = AirComboFallShare;
            switch (id)
            {
                case WeaponId.Greatsword:
                    Attack(weapon, damage: 2, startup: 0.12f, active: 0.12f, recovery: 0.26f,
                        forward: (new Vector2(1.25f, 1.1f), new Vector2(2.3f, 1.8f)),
                        up: (new Vector2(0f, 2.6f), new Vector2(2f, 1.8f)),
                        down: (new Vector2(0f, -0.7f), new Vector2(2f, 1.6f)));
                    Charged(weapon, ChargedAttackKind.HeavySwing, seconds: 0.9f, damage: 5, reach: 1.25f, height: 1.4f,
                        startup: 0.15f, active: 0.15f, recovery: 0.4f, travel: 0f);
                    weapon.posture = 2f;
                    weapon.heavyPosture = 4f;
                    break;

                case WeaponId.TwinDaggers:
                    Attack(weapon, damage: 1, startup: 0.02f, active: 0.06f, recovery: 0.1f,
                        forward: (new Vector2(0.75f, 1f), new Vector2(1.1f, 0.9f)),
                        up: (new Vector2(0f, 2.3f), new Vector2(1f, 1.1f)),
                        down: (new Vector2(0f, -0.45f), new Vector2(1f, 1f)));
                    Charged(weapon, ChargedAttackKind.DashStrike, seconds: 0.6f, damage: 2, reach: 1f, height: 1f,
                        startup: 0.04f, active: 0.2f, recovery: 0.2f, travel: 4f);
                    weapon.posture = 0.5f;
                    break;

                case WeaponId.Spear:
                    Attack(weapon, damage: 1, startup: 0.07f, active: 0.1f, recovery: 0.18f,
                        forward: (new Vector2(1.65f, 1.1f), new Vector2(2.7f, 0.6f)),
                        up: (new Vector2(0f, 2.9f), new Vector2(0.6f, 2.6f)),
                        down: (new Vector2(0f, -0.9f), new Vector2(0.6f, 2f)));
                    Charged(weapon, ChargedAttackKind.LungeThrust, seconds: 0.6f, damage: 3, reach: 1f, height: 1f,
                        startup: 0.06f, active: 0.15f, recovery: 0.3f, travel: 3f);
                    break;

                default: // the sword: the base attack. Forward here is the single swing in the air; on the ground it's the combo.
                    // the single air swing's hit starts with its slash (sword_forward's third frame, 0.1 s): before
                    // that, its sword is drawn pointing back
                    Attack(weapon, damage: 1, startup: 0.1f, active: 0.1f, recovery: 0.12f,
                        forward: SwordAirForward,
                        up: (new Vector2(0.4f, 2.2f), new Vector2(2.4f, 2f)),
                        down: (new Vector2(0f, -0.55f), new Vector2(1.6f, 1.4f)));
                    Charged(weapon, ChargedAttackKind.HeavySwing, seconds: 0.6f, damage: 3, reach: SwordHeavyReach, height: SwordHeavyHeight,
                        startup: SwordHeavyStartup, active: SwordHeavyActive, recovery: SwordHeavyRecovery, travel: 0f);
                    weapon.combo = SwordCombo();
                    weapon.airCombo = SwordAirCombo();
                    break;
            }
            GroundMoves(weapon);
        }

        /// <summary>The ground moves (up, crouch): the sword's own; the other weapons' come from their single swing.</summary>
        static void GroundMoves(WeaponDefinition w)
        {
            if (w.id == WeaponId.Sword)
            {
                w.groundUp = SwordGroundUp();
                w.crouch = SwordCrouch();
                w.airDown = SwordAirDown();
                return;
            }
            w.airDown = new ComboHit { name = "down", damage = w.damage, posture = w.posture, startup = w.startup,
                active = w.active, recovery = w.recovery, offset = w.downOffset, size = w.downSize };
            w.groundUp = new ComboHit { name = "up", damage = w.damage, posture = w.posture, startup = w.startup,
                active = w.active, recovery = w.recovery, offset = w.upOffset, size = w.upSize };
            w.crouch = new ComboHit { name = "crouch", damage = w.damage, posture = w.posture, startup = w.startup,
                active = w.active, recovery = w.recovery, offset = new Vector2(w.forwardOffset.x, 0.5f),
                size = new Vector2(w.forwardSize.x, 0.9f) };
        }

        // The sword's hit areas match what its clips draw during the hit (the user, 2026-12-01: "hitboxes should match
        // what it hits"), measured on the frames of each active window (units from her feet, x toward where she faces).
        // The single swing in the air: its slash reaches about 1.1 in front.
        static readonly (Vector2 offset, Vector2 size) SwordAirForward = (new Vector2(0.6f, 1.05f), new Vector2(1.3f, 1.5f));
        // The charged release: the air swing's box, no longer (its slash reaches the same), a little taller. Only for a
        // weapon without its own cut-out areas: the sword's overhead slash hits where its crescent is drawn (D23).
        const float SwordHeavyReach = 1f, SwordHeavyHeight = 1.2f;

        // The sword's charged attack (the user, 2026-12-02: the old one paid too little for its wait): an overhead
        // vertical slash. While she charges, she lifts the sword over her head and holds it (sword_charge_raise,
        // sword_charge); on release it comes down at once in one huge crescent from over her head to the floor in front
        // (sword_heavy, 30 fps: three frames of crescent, 9 ticks, then 12 of follow-through in a deep lunge). So the
        // hit starts on the release and lasts while the crescent is drawn.
        const float SwordHeavyStartup = 0f, SwordHeavyActive = 0.3f, SwordHeavyRecovery = 0.4f;

        /// <summary>
        /// The sword's up attack on the ground (docs/design/weapons.md): she faces the camera, legs wide, and the sword
        /// sweeps a fan over her head from her right to her left; the hit area covers above her on both sides. The clip
        /// (sword_up) follows these times (tools/art/hero.json).
        /// </summary>
        public static ComboHit SwordGroundUp() => new ComboHit { name = "fan over her head", damage = 1, posture = 1f,
            startup = 0.16f, active = 0.18f, recovery = 0.28f, offset = new Vector2(0.2f, 1.8f), size = new Vector2(2.6f, 1.8f),
            drawnFacingCamera = true }; // the sword stays in her right hand facing left too (the user, 2026-12-02)

        /// <summary>
        /// The sword's down slash in the air (the user, 2026-12-02): she turns her chest to the camera and slashes once,
        /// right-handed, in a crescent under her boots, from her left (the screen's right) to her right. The hit is out only
        /// while the crescent is drawn (sword_down's held frame, 0.08 to 0.16 s), so landing it on an enemy below, and
        /// bouncing off it, takes timing. The box covers the crescent below her knees, measured on that frame.
        /// </summary>
        public static ComboHit SwordAirDown() => new ComboHit { name = "slash under her feet", damage = 1, posture = 1f,
            startup = 0.08f, active = 0.08f, recovery = 0.16f, offset = new Vector2(0.33f, -0.33f), size = new Vector2(2.35f, 1.25f),
            drawnFacingCamera = true };

        /// <summary>
        /// The sword's crouch attack (the user, 2026-12-02): from her crouch she flips the sword into a reverse grip in her
        /// right hand, blade pointing back and down from her fist, and sweeps it flat along the ground from behind her to in
        /// front. The hit is out while the sweep is drawn (sword_crouch, 0.2 to 0.3 s); the box is the drawn sweep: a trail on
        /// the floor from 1 behind her, a crescent in front up to her shin, the blade's tip at 1.6.
        /// It was 0.37 s from start to finish, with its hit 0.067 s in; the user found it "very fast and basically op"
        /// (2026-12-02), so it takes as long as a combo hit now: 0.2 s of windup (the blade swinging back, four frames),
        /// 0.1 s of hit, 0.33 s of recovery.
        /// </summary>
        public static ComboHit SwordCrouch() => new ComboHit { name = "reverse-grip sweep", damage = 1, posture = 1f,
            startup = 0.2f, active = 0.1f, recovery = 0.3333f,
            offset = new Vector2(0.3f, 0.3f), size = new Vector2(2.6f, 0.6f) };

        /// <summary>
        /// The sword's 3-hit combo (docs/design/weapons.md, the move set sketched in tools/art/attack_sketch.py, the
        /// user's, 2026-11-30): a lunging two-handed chop from high to low, a two-handed rising slash from that low
        /// position, then a one-handed spin whose sweep cuts in front and behind her (its hit area covers both sides).
        /// The clips (sword_combo1-3) follow these times: tools/art/hero.json holds each frame so the strike frames show
        /// during the active window. Change both together.
        /// </summary>
        public static ComboHit[] SwordCombo() => new[]
        {
            // hits 1 and 2 were 0.80 s each; the user made them 20% faster (2026-11-30), so 0.64 s. Hit areas: what each
            // clip draws during the hit (2026-12-01). Hit 1's hit starts with its slash (tick 10 at 37.5 fps, 0.267 s),
            // not while the sword is still raised behind her (tick 9); the slash reaches 1.6 in front.
            new ComboHit { name = "lunging chop", damage = 1, posture = 1f, startup = 0.2667f, active = 0.1033f, recovery = 0.27f,
                offset = new Vector2(0.95f, 1.25f), size = new Vector2(1.3f, 2.5f), step = 0.9f },
            new ComboHit { name = "rising slash", damage = 1, posture = 1f, startup = 0.128f, active = 0.16f, recovery = 0.352f,
                offset = new Vector2(0.8f, 1.3f), size = new Vector2(1.6f, 2.6f), step = 0.7f },
            // The spin's blade sweeps at chest height, 1.7 in front to 1.2 behind; the reach comes from a bigger lunge
            // instead of a bigger box (the user, 2026-12-01: she spun almost in place).
            new ComboHit { name = "spinning sweep", damage = 2, posture = 2f, startup = 0.34f, active = 0.24f, recovery = 0.5f,
                offset = new Vector2(0.25f, 1.2f), size = new Vector2(2.9f, 0.8f), step = 1.8f },
        };

        /// <summary>
        /// The sword's two-hit air combo (the user, 2026-12-02: two slashes, take E of the examples, tools/art/hero.json).
        /// It cuts her jump short; while it swings she drifts at 2% of her starting sideways speed and falls at 1% of her
        /// top fall speed, and when it ends she carries on at 90% of her starting sideways speed, so a jump with the combo
        /// at its top still clears what a plain jump clears (the user, 2026-12-02);
        /// speed (the user, 2026-12-02: a full stop was overkill); once per jump (PlayerCombat). Hit 1: she draws from her left hip into a crescent from over her shoulder
        /// to the front; the box is the crescent's bulk, over her head and in front (0.5 behind to 1.7 in front, 1.15 to 2
        /// up). Hit 2: the blade loops back over her head and down in a wide sweep in front; its crescent goes all round
        /// her (1 behind to 1.7 in front, 0.3 to 2 up). Each hit is out while its crescent is drawn (sword_air_combo1 and 2).
        /// </summary>
        /// <summary>
        /// The air combo nearly hangs (the user, 2026-12-02): she drifts at 2% of the sideways speed she had when it started
        /// and falls at 1% of her top fall speed (about 0.24 units/s; 15% and then 2% fell too fast), and when it ends she
        /// carries on at 90% of the sideways speed she started with (50% wasn't enough), so a jump over spikes with the
        /// combo at its top still finishes.
        /// </summary>
        public const float AirComboMomentum = 0.02f, AirComboExitMomentum = 0.9f, AirComboFallShare = 0.01f;

        public static ComboHit[] SwordAirCombo() => new[]
        {
            new ComboHit { name = "crescent from over her shoulder", damage = 1, posture = 1f,
                startup = 0.08f, active = 0.12f, recovery = 0.2f, offset = new Vector2(0.6f, 1.575f), size = new Vector2(2.2f, 0.85f) },
            new ComboHit { name = "looping sweep", damage = 1, posture = 1f,
                startup = 0.08f, active = 0.16f, recovery = 0.24f, offset = new Vector2(0.3f, 1.15f), size = new Vector2(2.7f, 1.7f) },
        };

        /// <summary>
        /// Brings an asset made from an older version up to <see cref="CurrentVersion"/>, once, and leaves later tuning
        /// alone. Returns true if it changed anything.
        /// </summary>
        public static bool Upgrade(WeaponDefinition weapon)
        {
            if (weapon.presetVersion >= CurrentVersion) return false;
            if (weapon.presetVersion < 2)
            {
                weapon.forwardHitRecoil = 0f;
                weapon.rootWhileSwinging = weapon.id != WeaponId.TwinDaggers;
                weapon.posture = weapon.id == WeaponId.Greatsword ? 2f : weapon.id == WeaponId.TwinDaggers ? 0.5f : 1f;
                weapon.heavyPosture = weapon.id == WeaponId.Greatsword ? 4f : 3f;
                if (weapon.id == WeaponId.Sword)
                {
                    LayerMask targets = weapon.targetLayers, bounce = weapon.bounceLayers;
                    Apply(weapon, WeaponId.Sword, targets, bounce); // a new move set: the old swing numbers go too
                }
            }
            if (weapon.presetVersion < 9 && weapon.id == WeaponId.Sword)
                weapon.combo = SwordCombo(); // v3: the combo; v4: half speed, longer lunges; v5: a forward finisher; v6: the new combo; v8: hits 1-2 faster; v9: the finisher's reach
            // v7: the ground moves; v10: the crouch attack faster; v12: the up attack drawn facing the camera; v13: the air
            // down move, the sword's own slash; v14: the crouch attack a reverse-grip sweep
            if (weapon.presetVersion < 14) GroundMoves(weapon);
            if (weapon.presetVersion < 15)
            {
                // v15: the sword's air combo (the other weapons keep their single air swing)
                weapon.airCombo = weapon.id == WeaponId.Sword ? SwordAirCombo() : new ComboHit[0];
            }
            if (weapon.presetVersion < 19)
            {
                // v16: the air combo's hold (half her speed, 15% fall); v17: a 2% fall; v18: 2% of her speed during it,
                // half when it ends; v19: 90% when it ends, a 1% fall
                weapon.airComboMomentum = AirComboMomentum;
                weapon.airComboExitMomentum = AirComboExitMomentum;
                weapon.airComboFallShare = AirComboFallShare;
            }
            if (weapon.presetVersion < 13 && weapon.id == WeaponId.Sword)
            {
                weapon.downHitBounces = true;
                ApplyDescription(weapon);
            }
            if (weapon.presetVersion < 11 && weapon.id == WeaponId.Sword)
            {
                // v11: every hit area matches its drawing; the finisher lunges further
                weapon.combo = SwordCombo();
                GroundMoves(weapon);
                weapon.forwardOffset = SwordAirForward.offset;
                weapon.forwardSize = SwordAirForward.size;
                weapon.heavyReachMultiplier = SwordHeavyReach;
                weapon.heavyHeightMultiplier = SwordHeavyHeight;
            }
            if (weapon.presetVersion < 20 && weapon.id == WeaponId.Sword)
            {
                // v20: the combo's first hit and the single air swing start their hits on their slash frames (D23)
                weapon.combo = SwordCombo();
                weapon.startup = 0.1f;
                weapon.active = 0.1f;
                weapon.recovery = 0.12f;
            }
            if (weapon.presetVersion < 21 && weapon.id == WeaponId.Sword)
            {
                // v21: the crouch attack slower; the charged attack's overhead slash
                weapon.crouch = SwordCrouch();
                weapon.heavyStartup = SwordHeavyStartup;
                weapon.heavyActive = SwordHeavyActive;
                weapon.heavyRecovery = SwordHeavyRecovery;
            }
            weapon.presetVersion = CurrentVersion;
            return true;
        }

        /// <summary>
        /// Sets only who the weapon is: id, name, description and trait. Leaves the attack numbers alone, so a tuned
        /// asset keeps them (used when an older settings asset becomes a weapon).
        /// </summary>
        public static void ApplyIdentity(WeaponDefinition weapon, WeaponId id)
        {
            weapon.id = id;
            weapon.swingMoveMultiplier = 1f;
            weapon.rootWhileSwinging = id != WeaponId.TwinDaggers; // the daggers attack at full speed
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
                    weapon.displayName = "Sword";
                    weapon.description = "A three-hit combo with weight, a blade made for parrying (a wider perfect-block window), " +
                                         "and a slash under her feet that bounces off what it hits.";
                    weapon.parryWindowBonus = 0.05f;
                    weapon.downHitBounces = true; // the down slash bounces off enemies (the user, 2026-12-02: crucial)
                    break;
            }
        }

        /// <summary>Refreshes only the display name and description, leaving every number and trait alone.</summary>
        static void ApplyDescription(WeaponDefinition weapon)
        {
            var fresh = ScriptableObject.CreateInstance<WeaponDefinition>();
            ApplyIdentity(fresh, weapon.id);
            weapon.displayName = fresh.displayName;
            weapon.description = fresh.description;
            Object.DestroyImmediate(fresh);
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
