using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Tuning for block and perfect parry (docs/design/combat.md). Defaults are the agreed starting values.</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Guard Settings")]
    public sealed class PlayerGuardSettings : ScriptableObject
    {
        [Header("Perfect parry")]
        [Tooltip("A Parry press this many seconds or less before a hit parries it.")]
        [Min(0f)] public float parryWindow = 0.15f;
        [Tooltip("Seconds a parried attacker is stunned.")]
        [Min(0f)] public float parryStunSeconds = 1f;
        [Tooltip("Damage multiplier on a stunned attacker.")]
        [Min(1)] public int stunnedDamageMultiplier = 2;

        [Header("Block (hold Parry)")]
        [Tooltip("Damage removed from each blocked hit (1 blocks 1-damage hits completely).")]
        [Min(0)] public int blockDamageReduction = 1;
        [Tooltip("Run speed multiplier while blocking.")]
        [Range(0f, 1f)] public float blockMoveMultiplier = 0.5f;
        [Tooltip("Speed the player is pushed back by a blocked hit, units/s.")]
        [Min(0f)] public float blockPushback = 5f;

        [Header("Both")]
        [Tooltip("Seconds of invulnerability after a block or parry, so one attack isn't guarded over and over.")]
        [Min(0f)] public float guardInvulnerableSeconds = 0.25f;
    }
}
