using System;
using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// Hit points for anything that can be hurt. Other components react through the events
    /// (knockback, flashing, death) instead of Health knowing about them.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Health : MonoBehaviour
    {
        [SerializeField, Min(1)] int maxHealth = 5;
        [Tooltip("Seconds of invulnerability after a hit. About 1 for the player, 0 for most enemies.")]
        [SerializeField, Min(0f)] float invulnerabilityAfterHit;

        public event Action<DamageInfo> Damaged;
        public event Action Died;
        /// <summary>(current, max), raised whenever either changes.</summary>
        public event Action<int, int> Changed;

        public int Max => maxHealth;
        public int Current { get; private set; }
        public bool IsDead => Current <= 0;
        public bool IsInvulnerable => Time.time < invulnerableUntil;

        /// <summary>While true, no damage lands at all (debug menu, cutscenes).</summary>
        public bool Invincible { get; set; }

        float invulnerableUntil = float.NegativeInfinity;

        void Awake() => Current = maxHealth;

        /// <summary>Set up from code (tests, spawners, editor tools). Refills health.</summary>
        public void Configure(int max, float invulnerabilitySeconds)
        {
            maxHealth = Mathf.Max(1, max);
            invulnerabilityAfterHit = Mathf.Max(0f, invulnerabilitySeconds);
            ResetToFull();
        }

        /// <summary>Starts or extends invulnerability for <paramref name="seconds"/> (a dodge). Hazards ignore it.</summary>
        public void MakeInvulnerable(float seconds) =>
            invulnerableUntil = Mathf.Max(invulnerableUntil, Time.time + Mathf.Max(0f, seconds));

        /// <returns>
        /// True if the hit landed: target alive, not invincible, damage above zero, and not invulnerable.
        /// Hazard hits (<see cref="DamageInfo.ReturnsToSafeGround"/>) ignore invulnerability windows, so the player
        /// is always sent back to safe ground instead of getting stuck in spikes.
        /// </returns>
        public bool TryTakeDamage(in DamageInfo hit)
        {
            if (IsDead || Invincible || hit.Amount <= 0) return false;
            if (IsInvulnerable && !hit.ReturnsToSafeGround) return false;

            Current = Mathf.Max(0, Current - hit.Amount);
            invulnerableUntil = Time.time + invulnerabilityAfterHit;
            Changed?.Invoke(Current, maxHealth);
            Damaged?.Invoke(hit);
            if (Current == 0) Died?.Invoke();
            return true;
        }

        public void Heal(int amount)
        {
            if (IsDead || amount <= 0) return;
            int before = Current;
            Current = Mathf.Min(maxHealth, Current + amount);
            if (Current != before) Changed?.Invoke(Current, maxHealth);
        }

        public void ResetToFull()
        {
            Current = maxHealth;
            invulnerableUntil = float.NegativeInfinity;
            Changed?.Invoke(Current, maxHealth);
        }
    }
}
