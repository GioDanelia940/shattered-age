using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Tuning for heal charges (docs/design/core-loop.md). Defaults are the agreed starting values.</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Healing Settings")]
    public sealed class PlayerHealingSettings : ScriptableObject
    {
        [Tooltip("Heal charges when full. Rest points refill them; upgrades will add more.")]
        [Min(0)] public int maxCharges = 2;
        [Tooltip("Health restored by one charge.")]
        [Min(1)] public int healAmount = 2;
        [Tooltip("Seconds the player stands still before the charge heals. A hit during this cancels it and keeps the charge.")]
        [Min(0f)] public float useSeconds = 0.8f;
    }
}
