using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Tuning for the slide (docs/design/abilities.md). Defaults are the agreed starting values.</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Slide Settings")]
    public sealed class PlayerSlideSettings : ScriptableObject
    {
        [Tooltip("Speed the slide starts at, units/s (or her own speed, if she's already faster).")]
        [Min(0f)] public float startSpeed = 12f;
        [Tooltip("Speed it has slowed to when it ends, units/s.")]
        [Min(0f)] public float endSpeed = 4f;
        [Tooltip("Seconds the slide lasts on open ground.")]
        [Min(0.05f)] public float duration = 0.45f;
        [Tooltip("She must be running at least this share of her run speed for Down to slide (slower, Down crouches).")]
        [Range(0f, 1f)] public float minRunShare = 0.6f;
        [Tooltip("How far down the stick or keys must be pressed to slide.")]
        [Range(0.1f, 1f)] public float downThreshold = 0.5f;
        [Tooltip("Height of her body while sliding, units (she stands about 1.9).")]
        [Min(0.5f)] public float lowHeight = 0.9f;
        [Tooltip("Speed she crawls at, units/s, when the slide ends under something too low to stand up in.")]
        [Min(0f)] public float crawlSpeed = 2f;
        [Tooltip("Seconds after a slide before the next can start.")]
        [Min(0f)] public float cooldown = 0.2f;

        /// <summary>Units covered on open ground at the start speed: speed falls evenly from start to end.</summary>
        public float Distance => (startSpeed + endSpeed) * 0.5f * duration;
    }
}
