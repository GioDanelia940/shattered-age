using System;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// The Shooter (docs/design/enemies.md): stands its ground, turns to face the player within range and in sight,
    /// winds up (the telegraph shows), fires a <see cref="Projectile"/> at them, then cools down. A hit during the
    /// windup interrupts the shot. Removed shortly after dying. It finds the player only through physics on the
    /// player layers.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class Shooter : MonoBehaviour, IParryable
    {
        public enum Phase { Idle, Windup, Cooldown }

        [Header("Sensing")]
        [Tooltip("How far it notices the player, in units.")]
        [SerializeField, Min(0f)] float detectRadius = 10f;
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;
        [Tooltip("Layers that block its view, and that its shots break on (normally Ground).")]
        [SerializeField] LayerMask sightBlockers;

        [Header("Attack")]
        [Tooltip("Seconds of visible windup before each shot.")]
        [SerializeField, Min(0f)] float windupSeconds = 0.6f;
        [Tooltip("Seconds after a shot before the next windup can start.")]
        [SerializeField, Min(0f)] float cooldownSeconds = 1.4f;
        [Tooltip("The shot to fire (a prefab or an inactive template).")]
        [SerializeField] Projectile projectilePrefab;
        [Tooltip("Shot speed, units/s.")]
        [SerializeField, Min(0f)] float projectileSpeed = 6f;
        [Tooltip("Where shots appear, from its feet, for facing right (mirrored when facing left).")]
        [SerializeField] Vector2 muzzleOffset = new Vector2(0.7f, 1.1f);
        [SerializeField, Min(0f)] float destroyDelay = 0.15f;

        [Tooltip("Shown during the windup (placeholder telegraph).")]
        [SerializeField] GameObject telegraph;
        [Tooltip("Child holding the visuals; mirrored to face the player.")]
        [SerializeField] Transform visual;

        public event Action<Projectile> Fired;

        public Phase CurrentPhase { get; private set; }
        public int Facing { get; private set; } = -1;

        Rigidbody2D body;
        Health health;
        float phaseTimer;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(LayerMask players, LayerMask blockers, Projectile shot, GameObject telegraphObject = null, Transform visualRoot = null)
        {
            playerLayers = players;
            sightBlockers = blockers;
            projectilePrefab = shot;
            telegraph = telegraphObject;
            visual = visualRoot;
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.freezeRotation = true;
            health = GetComponent<Health>();
            SetTelegraph(false);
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
            SetTelegraph(false);
        }

        void FixedUpdate()
        {
            if (health.IsDead) return;
            float dt = Time.fixedDeltaTime;
            phaseTimer -= dt;
            bool timeUp = phaseTimer <= dt * 0.5f;

            Collider2D player = FindVisiblePlayer();
            if (player != null) Face(player.bounds.center.x > body.position.x ? 1 : -1);

            switch (CurrentPhase)
            {
                case Phase.Idle:
                    if (player != null) Enter(Phase.Windup, windupSeconds);
                    break;
                case Phase.Windup:
                    if (!timeUp) break;
                    if (player != null) Fire(player.bounds.center);
                    Enter(Phase.Cooldown, cooldownSeconds);
                    break;
                case Phase.Cooldown:
                    if (timeUp) Enter(Phase.Idle, 0f);
                    break;
            }
        }

        void Enter(Phase phase, float seconds)
        {
            CurrentPhase = phase;
            phaseTimer = seconds;
            SetTelegraph(phase == Phase.Windup);
        }

        void Fire(Vector2 target)
        {
            if (projectilePrefab == null) return;
            Vector2 muzzle = body.position + new Vector2(muzzleOffset.x * Facing, muzzleOffset.y);
            Projectile shot = Instantiate(projectilePrefab, muzzle, Quaternion.identity);
            shot.gameObject.SetActive(true);
            Vector2 direction = (target - muzzle).normalized;
            if (direction == Vector2.zero) direction = new Vector2(Facing, 0f);
            shot.Launch(direction * projectileSpeed, gameObject, playerLayers, sightBlockers);
            Fired?.Invoke(shot);
        }

        Collider2D FindVisiblePlayer()
        {
            Vector2 eye = body.position + Vector2.up * muzzleOffset.y;
            Collider2D player = Physics2D.OverlapCircle(eye, detectRadius, playerLayers);
            if (player == null) return null;
            return Physics2D.Linecast(eye, player.bounds.center, sightBlockers) ? null : player;
        }

        void Face(int direction)
        {
            if (direction == Facing) return;
            Facing = direction;
            ApplyFacing();
        }

        void ApplyFacing()
        {
            if (visual == null) return;
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * Facing;
            visual.localScale = s;
        }

        void OnDamaged(DamageInfo hit)
        {
            if (health.IsDead || CurrentPhase != Phase.Windup) return;
            Enter(Phase.Cooldown, cooldownSeconds); // a hit interrupts the shot
        }

        /// <summary>Parried (its body touched a parrying player): the shot is cancelled and it waits at least <paramref name="stunSeconds"/>.</summary>
        public void OnParried(GameObject by, float stunSeconds) => Enter(Phase.Cooldown, Mathf.Max(cooldownSeconds, stunSeconds));

        void OnDied()
        {
            SetTelegraph(false);
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            Destroy(gameObject, destroyDelay);
        }

        void SetTelegraph(bool on)
        {
            if (telegraph != null && telegraph.activeSelf != on) telegraph.SetActive(on);
        }
    }
}
