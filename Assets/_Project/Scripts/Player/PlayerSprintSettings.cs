using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Tuning for the sprint (docs/design/abilities.md). Defaults are the agreed starting values. Only movement lives
    /// here; how fast the run and sprint clips play is their fps in the art manifest (tools/art/hero.json), so the two
    /// are tuned apart.
    /// </summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Sprint Settings")]
    public sealed class PlayerSprintSettings : ScriptableObject
    {
        [Tooltip("Seconds of unbroken running on the ground before she sprints.")]
        [Min(0f)] public float secondsToSprint = 2f;
        [Tooltip("Top speed while sprinting, as a multiple of the run speed.")]
        [Min(1f)] public float speedMultiplier = 1.5f;
        [Tooltip("On the ground, below this horizontal speed (units/s) she counts as stopped, e.g. held against a wall.")]
        [Min(0f)] public float stoppedSpeed = 0.5f;
    }
}
