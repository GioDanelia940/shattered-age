using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// Pieces breaking off it when it's hurt (the porcelain Burnished Husk): each hit throws a few shards off its body,
    /// away from the attacker and a little up, and its death a bigger burst all round (it shatters). The shards fall,
    /// bounce off the ground and fade; how they look and move after that (sprites, gravity, bounce, fade) is the
    /// <see cref="ParticleSystem"/>'s, set up by the builder with its emission off. On death the system is let go of,
    /// so the shards outlive the body. A view: it never changes gameplay.
    /// </summary>
    [RequireComponent(typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class ShardBurst : MonoBehaviour
    {
        [Tooltip("Draws the shards. Its own emission is off: this emits them. Not under the mirrored visual.")]
        [SerializeField] ParticleSystem shards;
        [Tooltip("Shards per hit, at random from x to y.")]
        [SerializeField] Vector2Int perHit = new Vector2Int(6, 10);
        [Tooltip("Shards when it dies.")]
        [SerializeField, Min(0)] int onDeath = 28;
        [Tooltip("Where they break off: a box centred this far from its feet, units.")]
        [SerializeField] Vector2 bodyCentre = new Vector2(0f, 1.2f);
        [Tooltip("That box's size, units.")]
        [SerializeField] Vector2 bodySize = new Vector2(0.5f, 0.9f);
        [Tooltip("Their speed, units/s, at random from x to y.")]
        [SerializeField] Vector2 speed = new Vector2(2f, 5f);
        [Tooltip("Their direction: away from the hit, this many degrees up, give or take half the spread.")]
        [SerializeField, Range(0f, 90f)] float upDegrees = 35f;
        [SerializeField, Range(0f, 180f)] float spreadDegrees = 70f;
        [Tooltip("Spin, degrees/s, at most either way.")]
        [SerializeField, Min(0f)] float maxSpin = 720f;

        /// <summary>How many shards the last burst threw, for tests.</summary>
        public int LastBurst { get; private set; }

        public ParticleSystem Shards => shards;

        Health health;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(ParticleSystem system) => shards = system;

        void Awake() => health = GetComponent<Health>();

        void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        void OnDamaged(DamageInfo hit)
        {
            float away = hit.HorizontalDirectionFrom(transform.position, 1f);
            float angle = away > 0f ? upDegrees : 180f - upDegrees;
            Burst(Random.Range(perHit.x, perHit.y + 1), angle, spreadDegrees);
        }

        void OnDied()
        {
            Burst(onDeath, 90f, 160f); // all round, mostly up
            if (shards == null) return;
            // Let the shards outlive the body (destroyed a moment after dying), then clear them up.
            shards.transform.SetParent(null, true);
            Destroy(shards.gameObject, shards.main.startLifetime.constantMax + 0.5f);
        }

        void Burst(int count, float angleDegrees, float spread)
        {
            LastBurst = 0;
            if (shards == null || count <= 0) return;
            Vector2 centre = (Vector2)transform.position + bodyCentre;
            var emit = new ParticleSystem.EmitParams();
            for (int i = 0; i < count; i++)
            {
                float angle = (angleDegrees + Random.Range(-spread, spread) * 0.5f) * Mathf.Deg2Rad;
                emit.position = centre + new Vector2((Random.value - 0.5f) * bodySize.x, (Random.value - 0.5f) * bodySize.y);
                emit.velocity = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * Random.Range(speed.x, speed.y);
                emit.rotation = Random.Range(0f, 360f);
                emit.angularVelocity = Random.Range(-maxSpin, maxSpin);
                shards.Emit(emit, 1);
            }
            LastBurst = count;
        }
    }
}
