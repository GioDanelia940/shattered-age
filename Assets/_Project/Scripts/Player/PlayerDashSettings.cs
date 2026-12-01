using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Tuning for the dash (docs/design/abilities.md). Defaults are the agreed starting values.</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Dash Settings")]
    public sealed class PlayerDashSettings : ScriptableObject
    {
        [Tooltip("Units covered by one dash.")]
        [Min(0.1f)] public float distance = 4f;
        [Tooltip("Seconds a dash lasts. Gravity is off meanwhile.")]
        [Min(0.02f)] public float duration = 0.225f;
        [Tooltip("Seconds after a dash ends before the next one can start.")]
        [Min(0f)] public float cooldown = 0.8f;
        [Tooltip("Seconds of invulnerability from the dash's start, so it works as a dodge. Hazards ignore it.")]
        [Min(0f)] public float invulnerableSeconds = 0.15f;
        [Tooltip("Dashes allowed per time in the air; refilled on landing, on a wall and by a down-attack bounce.")]
        [Min(0)] public int airDashes = 1;
        [Tooltip("Seconds a dash press is remembered while a dash can't start yet.")]
        [Min(0f)] public float bufferSeconds = 0.1f;

        /// <summary>Units per second during a dash.</summary>
        public float Speed => distance / duration;
    }
}
