using System;
using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// An enemy's posture (docs/design/combat.md): perfect blocks and hits fill it (<see cref="Add"/>), and it drains
    /// back after <c>recoverDelay</c> without pressure. Full, it breaks: for <c>breakSeconds</c> the owner is staggered
    /// (every <see cref="IParryable"/> on it is stunned) and takes extra damage (<see cref="Health.MakeVulnerable"/>).
    /// It empties as it breaks and can't fill while broken.
    /// </summary>
    [RequireComponent(typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class Posture : MonoBehaviour
    {
        [Tooltip("Posture it can take before breaking. A perfect block deals 3 by default.")]
        [SerializeField, Min(0.1f)] float max = 3f;
        [Tooltip("Seconds without posture damage before it starts draining.")]
        [SerializeField, Min(0f)] float recoverDelay = 1.5f;
        [Tooltip("Posture drained per second once it recovers.")]
        [SerializeField, Min(0f)] float recoverPerSecond = 2f;
        [Tooltip("Seconds it's staggered when its posture breaks.")]
        [SerializeField, Min(0f)] float breakSeconds = 1.5f;
        [Tooltip("Damage multiplier while broken.")]
        [SerializeField, Min(1)] int brokenDamageMultiplier = 2;

        /// <summary>(current, max) whenever the posture changes.</summary>
        public event Action<float, float> Changed;
        public event Action Broken;

        public float Max => max;
        public float Current { get; private set; }
        public bool IsBroken => Time.time < brokenUntil;
        public float BreakSeconds => breakSeconds;

        Health health;
        float lastHitTime = float.NegativeInfinity;
        float brokenUntil = float.NegativeInfinity;

        /// <summary>Set up from code (builders, tests). Empties it.</summary>
        public void Configure(float maxPosture, float breakFor = 1.5f, float recoverAfter = 1.5f, float drainPerSecond = 2f)
        {
            max = Mathf.Max(0.1f, maxPosture);
            breakSeconds = Mathf.Max(0f, breakFor);
            recoverDelay = Mathf.Max(0f, recoverAfter);
            recoverPerSecond = Mathf.Max(0f, drainPerSecond);
            Current = 0f;
        }

        void Awake() => health = GetComponent<Health>();

        /// <summary>Adds posture damage from <paramref name="by"/>. Reaching the max breaks it.</summary>
        public void Add(float amount, GameObject by = null)
        {
            if (amount <= 0f || IsBroken || health.IsDead) return;
            Current = Mathf.Min(max, Current + amount);
            lastHitTime = Time.time;
            Changed?.Invoke(Current, max);
            if (Current >= max) Break(by);
        }

        void Break(GameObject by)
        {
            brokenUntil = Time.time + breakSeconds;
            Current = 0f;
            Changed?.Invoke(Current, max);
            health.MakeVulnerable(breakSeconds, brokenDamageMultiplier);
            foreach (IParryable staggered in GetComponents<IParryable>())
                staggered.OnParried(by, breakSeconds);
            Broken?.Invoke();
        }

        void FixedUpdate()
        {
            if (Current <= 0f || IsBroken || Time.time - lastHitTime < recoverDelay) return;
            Current = Mathf.Max(0f, Current - recoverPerSecond * Time.fixedDeltaTime);
            Changed?.Invoke(Current, max);
        }
    }
}
