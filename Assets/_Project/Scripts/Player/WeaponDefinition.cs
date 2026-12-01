using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>What the charged attack (hold Attack) does with a weapon (docs/design/weapons.md).</summary>
    public enum ChargedAttackKind
    {
        /// <summary>A slow forward swing with more damage and reach.</summary>
        HeavySwing,
        /// <summary>The player dashes forward with the hitbox out, hitting everything on the way (twin daggers).</summary>
        DashStrike,
        /// <summary>The player lunges forward behind a long thrust (spear).</summary>
        LungeThrust,
    }

    /// <summary>One hit of a weapon's ground or air combo, or one of its own moves (up, crouch, down) (docs/design/weapons.md).</summary>
    [System.Serializable]
    public sealed class ComboHit
    {
        [Tooltip("What the hit is, for the inspector (\"heavy horizontal\").")]
        public string name = "";
        [Min(1)] public int damage = 1;
        [Tooltip("Posture it deals to what it hits (Posture).")]
        [Min(0f)] public float posture = 1f;
        [Tooltip("Wind-up, seconds.")]
        [Min(0f)] public float startup = 0.06f;
        [Tooltip("Hitbox out, seconds.")]
        [Min(0.01f)] public float active = 0.08f;
        [Tooltip("Recovery, seconds. Pressing Attack at any point of the hit chains to the next one when it ends.")]
        [Min(0f)] public float recovery = 0.15f;
        [Tooltip("Hitbox centre from the feet, facing right, units.")]
        public Vector2 offset = new Vector2(1.2f, 1f);
        public Vector2 size = new Vector2(2.4f, 1.4f);
        [Tooltip("How far she lunges forward, units (on the ground). The lunge runs from partway into the wind-up " +
                 "(Lunge From) to the end of the hit, fast at first and easing out.")]
        [Min(0f)] public float step;
        [Tooltip("Share of the wind-up that passes before the lunge starts, 0 to 1.")]
        [Range(0f, 1f)] public float lungeFrom = 0.4f;
        [Tooltip("Drawn facing the camera: its clip has a _left variant that keeps the sword in her right hand when she " +
                 "faces left, so the drawing doesn't mirror, and neither does the hit area (its offset is in screen terms).")]
        public bool drawnFacingCamera;

        public float Duration => startup + active + recovery;
    }

    /// <summary>
    /// One weapon (D13): its attack timings, hitboxes and damage, its charged attack, and its trait. The equipped
    /// one drives <see cref="PlayerCombat"/>; <see cref="PlayerGuard"/> and <see cref="PlayerRanged"/> read its
    /// trait values. Field defaults are a plain sword with no trait (the base attack the combat tests use);
    /// <see cref="WeaponPresets"/> holds each weapon's starting numbers. Changes apply live in Play mode.
    /// </summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Weapon", fileName = "Weapon")]
    public sealed class WeaponDefinition : ScriptableObject
    {
        [Header("Weapon")]
        public WeaponId id = WeaponId.Sword;
        public string displayName = "Sword";
        [Tooltip("One or two lines for the rest menu.")]
        [TextArea(2, 4)] public string description = "";
        [Tooltip("The hero's attack clips for this weapon (D16): prefix_forward, _up, _down, _heavy and _charge. " +
                 "Without its own clips a weapon shows the sword's.")]
        public string animationPrefix = "sword";
        [Tooltip("Which WeaponPresets version this asset was last upgraded to (the builder upgrades older ones once).")]
        [HideInInspector] public int presetVersion;

        [Header("Ground combo (forward attack on the ground)")]
        [Tooltip("The hits of the forward attack on the ground, in order; empty = a single swing (the fields below).")]
        public ComboHit[] combo = new ComboHit[0];
        [Tooltip("After a hit ends, seconds a press still continues the combo; later presses start it over.")]
        [Min(0f)] public float comboGraceSeconds = 0.25f;
        [Tooltip("On the ground she can't walk or turn while swinging; only the hit's own step moves her. " +
                 "In the air she keeps her momentum.")]
        public bool rootWhileSwinging = true;
        [Tooltip("A combo hit's lunge stops when an enemy's body is this close in front of her, units, so she " +
                 "doesn't run into or through it.")]
        [Min(0f)] public float lungeStopGap = 0.3f;

        [Header("Air combo (forward attack in the air)")]
        [Tooltip("The hits of the forward attack in the air, in order, chained like the ground combo; empty = the single " +
                 "swing (the fields below). Its first hit cuts her jump; it's once per time in the air: landing or a " +
                 "wall gives it back.")]
        public ComboHit[] airCombo = new ComboHit[0];
        [Tooltip("While the air combo swings she drifts sideways at this share of the speed she had when it started, " +
                 "0 to 1 (0.02: nearly still).")]
        [Range(0f, 1f)] public float airComboMomentum = 0.02f;
        [Tooltip("When the air combo ends she carries on sideways at this share of the speed she had when it started, " +
                 "0 to 1 (0.9), so she doesn't drop straight down and a jump with it at the top still finishes.")]
        [Range(0f, 1f)] public float airComboExitMomentum = 0.9f;
        [Tooltip("While the air combo swings she falls no faster than this share of her top fall speed, 0 to 1 (0.01).")]
        [Range(0f, 1f)] public float airComboFallShare = 0.01f;

        [Header("Ground moves (their own timing, hit area and damage)")]
        [Tooltip("Up + Attack on the ground (the sword: a fan over her head). In the air, Up + Attack is the single " +
                 "swing with the up hit area below.")]
        public ComboHit groundUp = new ComboHit { name = "up", offset = new Vector2(0f, 2.45f), size = new Vector2(1.3f, 1.4f) };
        [Tooltip("Attack while crouching (Down held on the ground): a low sweep in front of her.")]
        public ComboHit crouch = new ComboHit { name = "crouch", offset = new Vector2(1.05f, 0.5f), size = new Vector2(1.6f, 0.9f) };

        [Header("Air move: Down + Attack in the air (its own timing, hit area and damage)")]
        public ComboHit airDown = new ComboHit { name = "down", offset = new Vector2(0f, -0.55f), size = new Vector2(1.6f, 1.4f) };

        [Header("Damage")]
        [Min(1)] public int damage = 1;
        [Tooltip("Posture a single swing deals (Posture).")]
        [Min(0f)] public float posture = 1f;
        [Tooltip("Layers the attack can hit (usually Enemy).")]
        public LayerMask targetLayers;

        [Header("Timing (seconds)")]
        [Tooltip("Wind-up before the hitbox appears.")]
        [Min(0f)] public float startup = 0.03f;
        [Tooltip("How long the hitbox stays out.")]
        [Min(0.01f)] public float active = 0.1f;
        [Tooltip("Cool-down after the hitbox disappears, before the next attack can start.")]
        [Min(0f)] public float recovery = 0.17f;
        [Tooltip("An attack pressed this long before the current one ends still comes out.")]
        [Min(0f)] public float attackBufferTime = 0.12f;

        [Header("Hitboxes (units, from the player's feet, facing right)")]
        public Vector2 forwardOffset = new Vector2(1.05f, 1.0f);
        public Vector2 forwardSize = new Vector2(1.6f, 1.1f);
        public Vector2 upOffset = new Vector2(0f, 2.45f);
        public Vector2 upSize = new Vector2(1.3f, 1.4f);
        [Tooltip("Down attacks only happen in the air (on the ground, Down + Attack is the crouch attack).")]
        public Vector2 downOffset = new Vector2(0f, -0.55f);
        public Vector2 downSize = new Vector2(1.3f, 1.3f);

        [Header("Charged attack (keep holding Attack after a swing)")]
        public ChargedAttackKind chargedKind = ChargedAttackKind.HeavySwing;
        [Tooltip("Seconds of holding (after the normal swing) to charge fully.")]
        [Min(0.05f)] public float chargeSeconds = 0.6f;
        [Min(1)] public int heavyDamage = 3;
        [Tooltip("Posture the charged attack deals.")]
        [Min(0f)] public float heavyPosture = 3f;
        [Tooltip("Forward reach of the heavy swing, as a multiple of the normal one.")]
        [Min(1f)] public float heavyReachMultiplier = 1.5f;
        [Tooltip("Height of the heavy swing's hitbox, as a multiple of the normal one.")]
        [Min(1f)] public float heavyHeightMultiplier = 1f;
        [Min(0f)] public float heavyStartup = 0.08f;
        [Tooltip("Dash-strike and lunge thrust: also how long the player travels.")]
        [Min(0.01f)] public float heavyActive = 0.12f;
        [Min(0f)] public float heavyRecovery = 0.3f;
        [Tooltip("Dash-strike and lunge thrust: how far the charged attack carries the player, in units.")]
        [Min(0f)] public float chargedTravel;
        [Tooltip("Run speed multiplier while charging.")]
        [Range(0f, 1f)] public float chargeMoveMultiplier = 0.5f;

        [Header("Trait")]
        [Tooltip("Run speed multiplier while a normal swing is out, when it doesn't root her (twin daggers: 1).")]
        [Range(0f, 1f)] public float swingMoveMultiplier = 1f;
        [Tooltip("Every hit counts as heavy, so normal swings break armour (two-handed sword).")]
        public bool allHitsHeavy;
        [Tooltip("Multiplies the shot meter gained per hit (twin daggers: 2).")]
        [Min(0f)] public float meterGainMultiplier = 1f;
        [Tooltip("Blocking stops all damage from the front (no weapon has it since the shield went, 2026-11-29).")]
        public bool blockStopsAllDamage;
        [Tooltip("Seconds added to the perfect-block window (the sword: 0.05).")]
        [Min(0f)] public float parryWindowBonus;
        [Tooltip("A down attack that touches something on the bounce layers bounces the player up (spear).")]
        public bool downHitBounces;
        [Tooltip("What a bouncing down attack bounces off (enemies, shots, spikes).")]
        public LayerMask bounceLayers;
        [Tooltip("Height of the bounce, in units.")]
        [Min(0f)] public float bounceHeight = 2.5f;

        [Header("Feel")]
        [Tooltip("Speed the player bounces back when a forward swing hits armour (a blocked hit).")]
        [Min(0f)] public float blockedHitRecoil = 8f;
        [Tooltip("Speed the player is pushed back when a forward attack connects. 0 = off (the default since 2026-11-29).")]
        [Min(0f)] public float forwardHitRecoil;
        [Min(0f)] public float recoilSeconds = 0.08f;
        [Tooltip("How far up/down the stick or keys must be held to aim the attack.")]
        [Range(0f, 1f)] public float aimThreshold = 0.5f;

        public float TotalDuration => startup + active + recovery;
        public float HeavyDuration => heavyStartup + heavyActive + heavyRecovery;
        public bool ChargedAttackTravels => chargedKind != ChargedAttackKind.HeavySwing && chargedTravel > 0f;
    }
}
