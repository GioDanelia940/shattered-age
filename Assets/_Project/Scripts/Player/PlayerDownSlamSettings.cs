using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Tuning for the down slam (docs/design/abilities.md). Defaults are the agreed starting values.</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Down Slam Settings")]
    public sealed class PlayerDownSlamSettings : ScriptableObject
    {
        [Tooltip("Falling speed during the plunge, units/s. It can't be steered.")]
        [Min(1f)] public float plungeSpeed = 30f;
        [Tooltip("Damage dealt on landing to everything in the impact area (enemies, weak floors).")]
        [Min(0)] public int damage = 2;
        [Tooltip("Posture the slam deals to what it lands on (Posture).")]
        [Min(0f)] public float posture = 2f;
        [Tooltip("Impact area in units: width, and height from half a unit below the feet.")]
        public Vector2 impactSize = new Vector2(3f, 1.5f);
        [Tooltip("Layers the impact hits: Enemy, and Ground for weak floors.")]
        public LayerMask targetLayers;
        [Tooltip("Seconds the player can't act after landing.")]
        [Min(0f)] public float recoverySeconds = 0.2f;
        [Tooltip("Seconds a slam press is remembered while a slam can't start yet.")]
        [Min(0f)] public float bufferSeconds = 0.1f;
        [Tooltip("Safety: a plunge that hasn't landed after this many seconds just ends.")]
        [Min(0.1f)] public float maxPlungeSeconds = 3f;
    }
}
