using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// Basic ground enemy: walks back and forth, turning at walls and ledges (optionally standing a moment first).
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
        [Tooltip("Seconds it stands still at a wall or ledge before turning round (0: it turns and walks straight on).")]
        [SerializeField, Min(0f)] float turnPauseSeconds;

        [Header("When hit")]
        [SerializeField] Vector2 knockbackVelocity = new Vector2(6f, 3f);
        [SerializeField, Min(0f)] float stunSeconds = 0.3f;
        [Tooltip("While stunned on the ground, its knockback slows by this much, units/s² (0: it slides at the knockback speed until the stun ends).")]
        [SerializeField, Min(0f)] float stunDeceleration;
        [SerializeField, Min(0f)] float destroyDelay = 0.15f;

        [Tooltip("Child holding the visuals; mirrored when turning around.")]
        [SerializeField] Transform visual;

        public int Direction { get; private set; } = 1;

        /// <summary>While true, it doesn't walk or turn (another behaviour, like a lunge, is moving the body).</summary>
        public bool Paused { get; set; }

        /// <summary>True for a moment after being hit.</summary>
        public bool IsStunned => stunTimer > 0f;

        /// <summary>True while it walks under its own power (not standing at a turn, stunned, paused or dead).</summary>
        public bool IsWalking { get; private set; }

        /// <summary>True while it stands at a wall or ledge before turning round.</summary>
        public bool IsPausingToTurn => turnPauseTimer > 0f;

        /// <summary>True if a wall is right ahead, or (when turning at ledges) the floor ends ahead.</summary>
        public bool PathBlockedAhead => ShouldTurn();

        public float MoveSpeed
        {
            get => moveSpeed;
            set => moveSpeed = Mathf.Max(0f, value);
        }

        public float TurnPauseSeconds
        {
            get => turnPauseSeconds;
            set => turnPauseSeconds = Mathf.Max(0f, value);
        }

        /// <summary>How a hit moves it: knockback (away from the hit, units/s), stun seconds, and how fast the knockback slows on the ground.</summary>
        public void ConfigureHitReaction(Vector2 knockback, float stun, float deceleration)
        {
            knockbackVelocity = knockback;
            stunSeconds = Mathf.Max(0f, stun);
            stunDeceleration = Mathf.Max(0f, deceleration);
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
        float turnPauseTimer;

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
            IsWalking = false;
            if (health.IsDead) return;
            float dt = Time.fixedDeltaTime;
            if (stunTimer > 0f)
            {
                stunTimer -= dt;
                if (stunDeceleration > 0f && IsGrounded())
                {
                    Vector2 sv = body.linearVelocity;
                    sv.x = Mathf.MoveTowards(sv.x, 0f, stunDeceleration * dt);
                    body.linearVelocity = sv;
                }
                return;
            }
            if (Paused) return;

            bool grounded = IsGrounded();
            Vector2 v = body.linearVelocity;
            if (turnPauseTimer > 0f)
            {
                // Standing at the wall or ledge; under half a step left counts as done (float rounding).
                turnPauseTimer -= dt;
                if (turnPauseTimer > dt * 0.5f)
                {
                    if (grounded) body.linearVelocity = new Vector2(0f, v.y);
                    return;
                }
                turnPauseTimer = 0f;
                Turn();
            }
            else if (grounded && ShouldTurn())
            {
                if (turnPauseSeconds > 0f)
                {
                    turnPauseTimer = turnPauseSeconds;
                    body.linearVelocity = new Vector2(0f, v.y);
                    return;
                }
                Turn();
            }

            if (grounded)
            {
                v.x = Direction * moveSpeed;
                IsWalking = moveSpeed > 0f;
            }
            body.linearVelocity = v;
        }

        /// <summary>Faces it right (1) or left (-1) straight away, for a behaviour that's steering it (a chase).</summary>
        public void Face(int direction)
        {
            int d = direction >= 0 ? 1 : -1;
            turnPauseTimer = 0f;
            if (d == Direction) return;
            Direction = d;
            ApplyFacing();
        }

        void Turn()
        {
            Direction = -Direction;
            ApplyFacing();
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
