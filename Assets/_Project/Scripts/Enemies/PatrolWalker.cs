using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// Basic ground enemy: walks back and forth, turning at walls and ledges.
    /// Knocked back and briefly stunned when hit; removed shortly after dying.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class PatrolWalker : MonoBehaviour, IParryable
    {
        [SerializeField, Min(0f)] float moveSpeed = 2.5f;
        [Tooltip("Layers it walks on and turns away from.")]
        [SerializeField] LayerMask groundLayers;
        [Tooltip("1 = start walking right, -1 = left.")]
        [SerializeField] int startDirection = 1;
        [SerializeField] bool turnAtLedges = true;

        [Header("When hit")]
        [SerializeField] Vector2 knockbackVelocity = new Vector2(6f, 3f);
        [SerializeField, Min(0f)] float stunSeconds = 0.3f;
        [SerializeField, Min(0f)] float destroyDelay = 0.15f;

        [Tooltip("Child holding the visuals; mirrored when turning around.")]
        [SerializeField] Transform visual;

        public int Direction { get; private set; } = 1;

        /// <summary>While true, it doesn't walk or turn (another behaviour, like a lunge, is moving the body).</summary>
        public bool Paused { get; set; }

        /// <summary>True for a moment after being hit.</summary>
        public bool IsStunned => stunTimer > 0f;

        /// <summary>True if a wall is right ahead, or (when turning at ledges) the floor ends ahead.</summary>
        public bool PathBlockedAhead => ShouldTurn();

        public float MoveSpeed
        {
            get => moveSpeed;
            set => moveSpeed = Mathf.Max(0f, value);
        }

        public LayerMask GroundLayers
        {
            get => groundLayers;
            set => groundLayers = value;
        }

        Rigidbody2D body;
        Collider2D bodyCollider;
        Health health;
        float stunTimer;

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<Collider2D>();
            health = GetComponent<Health>();
            body.freezeRotation = true;
            Direction = startDirection >= 0 ? 1 : -1;
            ApplyFacing();
        }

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

        void FixedUpdate()
        {
            if (health.IsDead) return;
            if (stunTimer > 0f)
            {
                stunTimer -= Time.fixedDeltaTime;
                return;
            }
            if (Paused) return;

            bool grounded = IsGrounded();
            if (grounded && ShouldTurn())
            {
                Direction = -Direction;
                ApplyFacing();
            }

            Vector2 v = body.linearVelocity;
            if (grounded) v.x = Direction * moveSpeed;
            body.linearVelocity = v;
        }

        bool IsGrounded()
        {
            Bounds b = bodyCollider.bounds;
            return Physics2D.Raycast(new Vector2(b.center.x, b.min.y + 0.05f), Vector2.down, 0.15f, groundLayers).collider != null;
        }

        bool ShouldTurn()
        {
            Bounds b = bodyCollider.bounds;
            float frontX = Direction > 0 ? b.max.x : b.min.x;

            RaycastHit2D wall = Physics2D.Raycast(new Vector2(frontX, b.center.y), new Vector2(Direction, 0f), 0.1f, groundLayers);
            if (wall.collider != null && Mathf.Abs(wall.normal.x) > 0.5f) return true;

            if (!turnAtLedges) return false;
            RaycastHit2D floor = Physics2D.Raycast(new Vector2(frontX + Direction * 0.1f, b.min.y + 0.1f), Vector2.down, 0.6f, groundLayers);
            return floor.collider == null;
        }

        void OnDamaged(DamageInfo hit)
        {
            if (health.IsDead) return;
            float away = hit.HorizontalDirectionFrom(body.position, -Direction);
            body.linearVelocity = new Vector2(away * knockbackVelocity.x, knockbackVelocity.y);
            stunTimer = stunSeconds;
        }

        /// <summary>Parried: stunned (it stops where it is).</summary>
        public void OnParried(GameObject by, float stunSeconds)
        {
            stunTimer = Mathf.Max(stunTimer, stunSeconds);
            body.linearVelocity = new Vector2(0f, body.linearVelocity.y);
        }

        void OnDied()
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            Destroy(gameObject, destroyDelay);
        }

        void ApplyFacing()
        {
            if (visual == null) return;
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * Direction;
            visual.localScale = s;
        }
    }
}
