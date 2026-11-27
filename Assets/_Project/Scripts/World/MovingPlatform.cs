using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// A solid platform that shuttles forever between where it starts and <c>travel</c> away from there, at a steady
    /// speed with a pause at each end (docs/design/world-elements.md). Horizontal, vertical (a lift) or diagonal.
    /// It's a kinematic body moved by its velocity, so a rider that adds the velocity of the ground under it (the
    /// player controller) rides along. It runs before other scripts so riders read this step's velocity.
    /// </summary>
    [DefaultExecutionOrder(-100)]
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class MovingPlatform : MonoBehaviour, IUnstableGround
    {
        [Tooltip("From the start position to the far end, in units. (0, 5) is a lift that rises 5.")]
        [SerializeField] Vector2 travel = new Vector2(5f, 0f);
        [Tooltip("Speed, units/s.")]
        [SerializeField, Min(0.01f)] float speed = 3f;
        [Tooltip("Seconds it waits at each end.")]
        [SerializeField, Min(0f)] float pauseSeconds = 0.5f;

        public Vector2 StartPoint { get; private set; }
        public Vector2 EndPoint => StartPoint + travel;
        public Vector2 Velocity => body != null ? body.linearVelocity : Vector2.zero;
        public bool HeadingToEnd { get; private set; } = true;
        public bool IsPaused => pauseTimer > 0f;
        public float Speed => speed;
        public float PauseSeconds => pauseSeconds;

        Rigidbody2D body;
        float pauseTimer;

        /// <summary>Set up from code (tests, builders). Call before it's enabled.</summary>
        public void Configure(Vector2 travelOffset, float unitsPerSecond, float pause)
        {
            travel = travelOffset;
            speed = Mathf.Max(0.01f, unitsPerSecond);
            pauseSeconds = Mathf.Max(0f, pause);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Kinematic;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            StartPoint = body.position;
        }

        void OnDisable()
        {
            if (body != null) body.linearVelocity = Vector2.zero;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (pauseTimer > 0f)
            {
                pauseTimer -= dt;
                if (pauseTimer > dt * 0.5f)
                {
                    body.linearVelocity = Vector2.zero;
                    return;
                }
                pauseTimer = 0f;
            }
            if (travel.sqrMagnitude < 0.0001f)
            {
                body.linearVelocity = Vector2.zero;
                return;
            }

            Vector2 target = HeadingToEnd ? EndPoint : StartPoint;
            Vector2 toTarget = target - body.position;
            float distance = toTarget.magnitude;
            if (distance <= speed * dt + 0.0001f)
            {
                body.linearVelocity = toTarget / dt; // arrives exactly at the end this step
                HeadingToEnd = !HeadingToEnd;
                pauseTimer = pauseSeconds;
            }
            else
            {
                body.linearVelocity = toTarget / distance * speed;
            }
        }
    }
}
