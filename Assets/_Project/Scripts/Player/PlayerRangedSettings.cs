using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Tuning for the ranged attack and its meter (docs/design/combat.md). Defaults are the agreed starting values.</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Ranged Settings")]
    public sealed class PlayerRangedSettings : ScriptableObject
    {
        [Header("Meter (0 to 1)")]
        [Tooltip("Meter gained per melee hit that lands.")]
        [Range(0f, 1f)] public float meterPerHit = 1f / 6f;
        [Tooltip("Meter spent per shot.")]
        [Range(0.01f, 1f)] public float meterPerShot = 1f / 3f;

        [Header("Shot")]
        [Tooltip("Shot speed, units/s. Its range is this times the shot prefab's lifetime.")]
        [Min(0f)] public float shotSpeed = 16f;
        [Tooltip("Seconds between shots.")]
        [Min(0f)] public float cooldown = 0.25f;
        [Tooltip("Where shots appear, from the feet, for facing right.")]
        public Vector2 muzzleOffset = new Vector2(0.6f, 1.1f);
        [Tooltip("Layers shots hurt (Enemy).")]
        public LayerMask targetLayers;
        [Tooltip("Layers shots break on (Ground).")]
        public LayerMask blockingLayers;
    }
}
