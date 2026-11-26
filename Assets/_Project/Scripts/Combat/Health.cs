using System;
using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>What became of a hit offered to <see cref="Health.TakeHit"/>.</summary>
    public enum HitOutcome
    {
        /// <summary>Nothing happened: dead, invincible, invulnerable, or no damage.</summary>
        Ignored,
        /// <summary>The full damage landed.</summary>
        Landed,
        /// <summary>Blocked completely: no damage.</summary>
        Blocked,
        /// <summary>Blocked, but some damage got through.</summary>
        Chipped,
        /// <summary>Parried: no damage, and the guard reacted (stunned the attacker; shots fly back).</summary>
        Parried,
    }

    /// <summary>A guard's answer to a hit (see <see cref="Health.Guard"/>).</summary>
    public readonly struct GuardResult
    {
        public readonly HitOutcome Outcome;
        public readonly int Damage;

        GuardResult(HitOutcome outcome, int damage)
        {
            Outcome = outcome;
            Damage = damage;
        }

        /// <summary>Not guarded: the hit lands as it is.</summary>
        public static GuardResult None => new GuardResult(HitOutcome.Landed, -1);
        public static GuardResult Parry => new GuardResult(HitOutcome.Parried, 0);
        public static GuardResult Block(int damageThatGetsThrough) =>
            new GuardResult(HitOutcome.Blocked, Mathf.Max(0, damageThatGetsThrough));
    }

    /// <summary>
    /// Hit points for anything that can be hurt. Other components react through the events
    /// (knockback, flashing, death) instead of Health knowing about them. An optional <see cref="Guard"/>
    /// (the player's block and parry) sees each hit first and can reduce or cancel it.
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

        /// <summary>Taking extra damage for a while (stunned by a parry).</summary>
        public bool IsVulnerable => Time.time < vulnerableUntil;

        /// <summary>While true, no damage lands at all (debug menu, cutscenes).</summary>
        public bool Invincible { get; set; }

        /// <summary>
        /// Optional: sees every hit that would land (after invulnerability, never hazards) and answers whether it's
        /// blocked (with how much gets through), parried, or not guarded.
        /// </summary>
        public Func<DamageInfo, GuardResult> Guard { get; set; }

        float invulnerableUntil = float.NegativeInfinity;
        float vulnerableUntil = float.NegativeInfinity;
        int vulnerableMultiplier = 1;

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

        /// <summary>For <paramref name="seconds"/>, damage taken is multiplied by <paramref name="multiplier"/> (stunned by a parry).</summary>
        public void MakeVulnerable(float seconds, int multiplier)
        {
            vulnerableUntil = Time.time + Mathf.Max(0f, seconds);
            vulnerableMultiplier = Mathf.Max(1, multiplier);
        }

        /// <summary>
        /// Offers a hit. Dead, invincible or invulnerable targets ignore it (hazard hits ignore invulnerability, so the
        /// player is always sent back to safe ground). Then the <see cref="Guard"/>, if any, may block or parry it.
        /// Whatever damage remains is multiplied while vulnerable, applied, and reported through the events.
        /// </summary>
        public HitOutcome TakeHit(in DamageInfo hit)
        {
            if (IsDead || Invincible || hit.Amount <= 0) return HitOutcome.Ignored;
            if (IsInvulnerable && !hit.ReturnsToSafeGround) return HitOutcome.Ignored;

            int amount = hit.Amount;
            HitOutcome outcome = HitOutcome.Landed;
            if (Guard != null && !hit.ReturnsToSafeGround)
            {
                GuardResult guard = Guard(hit);
                if (guard.Outcome == HitOutcome.Parried) return HitOutcome.Parried;
                if (guard.Outcome == HitOutcome.Blocked)
                {
                    if (guard.Damage <= 0) return HitOutcome.Blocked;
                    amount = guard.Damage;
                    outcome = HitOutcome.Chipped;
                }
            }

            if (IsVulnerable) amount *= vulnerableMultiplier;
            Current = Mathf.Max(0, Current - amount);
            invulnerableUntil = Time.time + invulnerabilityAfterHit;
            Changed?.Invoke(Current, maxHealth);
            Damaged?.Invoke(amount == hit.Amount ? hit : new DamageInfo(amount, hit.SourcePosition, hit.Source, hit.ReturnsToSafeGround));
            if (Current == 0) Died?.Invoke();
            return outcome;
        }

        /// <returns>True if damage was applied (the hit landed, or chipped through a block).</returns>
        public bool TryTakeDamage(in DamageInfo hit)
        {
            HitOutcome outcome = TakeHit(hit);
            return outcome == HitOutcome.Landed || outcome == HitOutcome.Chipped;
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
            vulnerableUntil = float.NegativeInfinity;
            Changed?.Invoke(Current, maxHealth);
        }
    }
}
