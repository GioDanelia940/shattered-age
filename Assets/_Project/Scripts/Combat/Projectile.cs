using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// A straight-flying shot. Each physics step it moves, then checks with physics queries (D4): a wall on its
    /// blocking layers breaks it, and the first Health on its target layers takes its damage and ends it. It also
    /// ends after its lifetime. It has its own 1-HP <see cref="Health"/>, so an attack that hits it destroys it.
    /// <see cref="Reflect"/> sends it back at new targets (the perfect parry). Its collider is a trigger, normally
    /// on the EnemyHitbox layer.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class Projectile : MonoBehaviour
    {
        [Tooltip("Radius of the hit check, in units.")]
        [SerializeField, Min(0.01f)] float radius = 0.25f;
        [SerializeField, Min(0)] int damage = 1;
        [Tooltip("Seconds before it disappears on its own.")]
        [SerializeField, Min(0.1f)] float lifetime = 4f;

        public Vector2 Velocity { get; private set; }

        /// <summary>Who fired it (or reflected it last): the DamageInfo source.</summary>
        public GameObject Source { get; private set; }

        public bool IsReflected { get; private set; }
        public int Damage => damage;

        Rigidbody2D body;
        Health health;
        LayerMask targetLayers;
        LayerMask blockingLayers;
        LayerMask launcherLayers; // a parried shot flies back at these (the layer of whoever fired it)
        float age;
        bool spent;

        /// <summary>Set up from code (tests, builders): damage, and seconds before it disappears (its range is speed times this).</summary>
        public void Configure(int shotDamage, float seconds)
        {
            damage = Mathf.Max(0, shotDamage);
            lifetime = Mathf.Max(0.1f, seconds);
        }

        /// <summary>Sends it flying. Called by whoever spawns it.</summary>
        public void Launch(Vector2 velocity, GameObject source, LayerMask targets, LayerMask blockers)
        {
            Velocity = velocity;
            Source = source;
            targetLayers = targets;
            blockingLayers = blockers;
            launcherLayers = source != null ? 1 << source.layer : 0;
            age = 0f;
        }

        /// <summary>Turns it around toward new targets (a perfect parry). The reflector becomes its source.</summary>
        public void Reflect(LayerMask newTargets, GameObject reflector)
        {
            Velocity = -Velocity;
            targetLayers = newTargets;
            Source = reflector;
            IsReflected = true;
            age = 0f;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            health = GetComponent<Health>();
        }

        void OnEnable() => health.Died += End;

        void OnDisable() => health.Died -= End;

        void FixedUpdate()
        {
            if (spent) return;
            float dt = Time.fixedDeltaTime;
            age += dt;
            if (age >= lifetime)
            {
                End();
                return;
            }

            Vector2 position = body.position + Velocity * dt;
            body.MovePosition(position);

            if (Physics2D.OverlapCircle(position, radius, blockingLayers) != null)
            {
                End();
                return;
            }

            Collider2D hit = Physics2D.OverlapCircle(position, radius, targetLayers);
            if (hit == null) return;
            Health target = CombatQueries.FindHealth(hit);
            if (target == null || target == health) return;
            if (Source != null && Source.TryGetComponent(out Health sourceHealth) && target == sourceHealth) return;
            HitOutcome outcome = target.TakeHit(new DamageInfo(damage, position, Source, tags: HitTags.Shot));
            if (outcome == HitOutcome.Parried && !IsReflected)
            {
                Reflect(launcherLayers, target.gameObject); // a perfect parry sends it back at its shooter
                return;
            }
            End(); // used up even if the hit was blocked or the target invulnerable
        }

        void End()
        {
            if (spent) return;
            spent = true;
            Destroy(gameObject);
        }
    }
}
