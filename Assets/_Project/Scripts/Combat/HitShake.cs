using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// A jolt when it's hurt: shakes a transform (its sprite) side to side for a moment, dying away, then puts it back
    /// where it was. For real art, which a tint (<see cref="HitFlash"/>) can't light up. A view: it never changes
    /// gameplay.
    /// </summary>
    [RequireComponent(typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class HitShake : MonoBehaviour
    {
        [Tooltip("What shakes: its sprite, not the body (that would move the colliders).")]
        [SerializeField] Transform target;
        [Tooltip("How long it shakes, seconds.")]
        [SerializeField, Min(0f)] float seconds = 0.18f;
        [Tooltip("How far it shakes at first, units (a third of that up and down).")]
        [SerializeField, Min(0f)] float amplitude = 0.05f;

        /// <summary>True while it shakes, for tests.</summary>
        public bool IsShaking => shaking;

        Health health;
        Vector3 rest;
        float until;
        bool shaking;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(Transform shaken)
        {
            target = shaken;
            if (target != null) rest = target.localPosition;
        }

        void Awake()
        {
            health = GetComponent<Health>();
            if (target != null) rest = target.localPosition;
        }

        void OnEnable() => health.Damaged += OnDamaged;

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            Settle();
        }

        void OnDamaged(DamageInfo _)
        {
            if (target == null || seconds <= 0f) return;
            until = Time.time + seconds;
            shaking = true;
        }

        void LateUpdate()
        {
            if (!shaking) return;
            float left = until - Time.time;
            if (left <= 0f)
            {
                Settle();
                return;
            }
            float k = amplitude * left / seconds;
            target.localPosition = rest + new Vector3(Random.Range(-1f, 1f) * k, Random.Range(-1f, 1f) * k / 3f, 0f);
        }

        void Settle()
        {
            if (shaking && target != null) target.localPosition = rest;
            shaking = false;
        }
    }
}
