using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Tuning for block and perfect parry (docs/design/combat.md). Defaults are the agreed starting values.</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Guard Settings")]
    public sealed class PlayerGuardSettings : ScriptableObject
    {
        [Header("Perfect block (press Parry just before a hit)")]
        [Tooltip("Perfect blocks (parries) at all. Off since 2026-12-02: the user is rethinking parry, maybe as an unlockable " +
                 "perfect guard and attack (docs/todo.md). Off, a well-timed press is an ordinary block.")]
        public bool perfectBlock;
        [Tooltip("A Parry press this many seconds or less before a hit blocks it perfectly.")]
        [Min(0f)] public float parryWindow = 0.15f;
        [Tooltip("Posture a perfect block deals to the attacker (Posture). Small enemies break in one.")]
        [Min(0f)] public float perfectBlockPosture = 3f;
        [Tooltip("Seconds an attacker without posture is stunned by a perfect block.")]
        [Min(0f)] public float parryStunSeconds = 1f;
        [Tooltip("Damage multiplier on a stunned attacker.")]
        [Min(1)] public int stunnedDamageMultiplier = 2;

        [Header("Block (hold Parry)")]
        [Tooltip("Damage removed from each blocked hit (1 blocks 1-damage hits completely).")]
        [Min(0)] public int blockDamageReduction = 1;
        [Tooltip("Run speed multiplier while blocking.")]
        [Range(0f, 1f)] public float blockMoveMultiplier = 0.5f;
        [Tooltip("While blocking she keeps facing the way she raised her guard: moving away steps her back instead of turning her around.")]
        public bool keepFacingWhileBlocking = true;
        [Tooltip("Speed the player is pushed back by a blocked hit, units/s.")]
        [Min(0f)] public float blockPushback = 5f;

        [Header("Guard meter (her posture)")]
        [Tooltip("Blocked damage her guard takes before it breaks. Each blocked hit adds its damage (at least 1).")]
        [Min(1f)] public float guardMax = 5f;
        [Tooltip("Seconds without blocking a hit before the meter drains.")]
        [Min(0f)] public float guardRecoverDelay = 1f;
        [Tooltip("Guard drained per second once it recovers.")]
        [Min(0f)] public float guardRecoverPerSecond = 2f;
        [Tooltip("Seconds she's staggered, unable to block or act, when her guard breaks.")]
        [Min(0f)] public float guardBreakSeconds = 0.8f;

        [Header("Both")]
        [Tooltip("Seconds of invulnerability after a block or parry, so one attack isn't guarded over and over.")]
        [Min(0f)] public float guardInvulnerableSeconds = 0.25f;
    }
}
