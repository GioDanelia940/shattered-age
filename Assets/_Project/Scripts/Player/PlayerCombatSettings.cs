using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Tunable numbers for the player's attack. Changes apply live in Play mode.</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Combat Settings", fileName = "PlayerCombatSettings")]
    public sealed class PlayerCombatSettings : ScriptableObject
    {
        [Header("Damage")]
        [Min(1)] public int damage = 1;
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
        [Tooltip("Down attacks only happen in the air.")]
        public Vector2 downOffset = new Vector2(0f, -0.55f);
        public Vector2 downSize = new Vector2(1.3f, 1.3f);

        [Header("Charged attack (keep holding Attack after a swing)")]
        [Tooltip("Seconds of holding (after the normal swing) to charge fully.")]
        [Min(0.05f)] public float chargeSeconds = 0.6f;
        [Min(1)] public int heavyDamage = 3;
        [Tooltip("Forward reach of the heavy swing, as a multiple of the normal one.")]
        [Min(1f)] public float heavyReachMultiplier = 1.5f;
        [Min(0f)] public float heavyStartup = 0.08f;
        [Min(0.01f)] public float heavyActive = 0.12f;
        [Min(0f)] public float heavyRecovery = 0.3f;
        [Tooltip("Run speed multiplier while charging.")]
        [Range(0f, 1f)] public float chargeMoveMultiplier = 0.5f;

        [Header("Feel")]
        [Tooltip("Speed the player bounces back when a forward swing hits armour (a blocked hit).")]
        [Min(0f)] public float blockedHitRecoil = 8f;
        [Tooltip("Speed the player is pushed back when a forward attack connects. 0 = off.")]
        [Min(0f)] public float forwardHitRecoil = 4f;
        [Min(0f)] public float recoilSeconds = 0.08f;
        [Tooltip("How far up/down the stick or keys must be held to aim the attack.")]
        [Range(0f, 1f)] public float aimThreshold = 0.5f;

        public float TotalDuration => startup + active + recovery;
    }
}
