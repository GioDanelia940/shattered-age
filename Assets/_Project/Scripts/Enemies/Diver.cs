using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// The Flyer (docs/design/enemies.md). It hovers where it was placed until it sees the player, then drifts to a
    /// spot above their head and a little to one side. From there it winds up (it shudders and the telegraph shows),
    /// dives in a straight line at where the player is when the dive starts, holds still a moment where the dive ends
    /// (the opening to punish it), and climbs back up. Its damage is the body's ContactDamage. A hit knocks it away
    /// and cancels a windup or dive. It has no gravity and moves only by setting its velocity. It finds the player
    /// only through physics on the player layers.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(Collider2D), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class Diver : MonoBehaviour, IParryable
    {
        public enum Phase { Hover, Windup, Dive, Recovery, Climb }

        [Header("Sensing")]
        [Tooltip("How far it notices the player, in units (with a clear line of sight).")]
        [SerializeField, Min(0f)] float noticeRadius = 9f;
        [Tooltip("How far it keeps following a player it has noticed, in units (with a clear line of sight).")]
        [SerializeField, Min(0f)] float loseRadius = 13f;
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;
        [Tooltip("Layers that block its view of the player (normally Ground).")]
        [SerializeField] LayerMask sightBlockers;

        [Header("Hovering")]
        [Tooltip("Height of its centre above the player's feet while hovering, in units. The player is about 2 tall and a standing up attack reaches about 3, so it takes a jump to hit it.")]
        [SerializeField, Min(0f)] float hoverHeight = 4.5f;
        [Tooltip("How far to the side of the player it hovers, in units, so its dive comes in at an angle.")]
        [SerializeField, Min(0f)] float hoverSideOffset = 2f;
        [Tooltip("Drift speed, units/s.")]
        [SerializeField, Min(0f)] float driftSpeed = 3f;
        [Tooltip("How quickly its drift velocity changes, units/s².")]
        [SerializeField, Min(0f)] float driftAcceleration = 12f;
        [Tooltip("Up-and-down bob while hovering, in units.")]
        [SerializeField, Min(0f)] float bobAmplitude = 0.2f;
        [Tooltip("Bobs per second.")]
        [SerializeField, Min(0f)] float bobFrequency = 0.7f;

        [Header("Attack")]
        [Tooltip("It only starts a dive from at least this high above the player's feet, in units (its centre)...")]
        [SerializeField, Min(0f)] float minDiveHeight = 3.8f;
        [Tooltip("...and at most this far to the side of them, in units.")]
        [SerializeField, Min(0f)] float diveTriggerWidth = 3.5f;
        [Tooltip("Seconds of visible windup (the shudder) before the dive.")]
        [SerializeField, Min(0f)] float windupSeconds = 0.5f;
        [Tooltip("Dive speed, units/s.")]
        [SerializeField, Min(0f)] float diveSpeed = 13f;
        [Tooltip("How far past the aimed point the dive carries on, in units. It stops early when it hits something solid.")]
        [SerializeField, Min(0f)] float diveOvershoot = 2f;
        [Tooltip("Longest possible dive, in units.")]
        [SerializeField, Min(0f)] float maxDiveDistance = 9f;
        [Tooltip("Seconds it holds still where the dive ended: the opening to punish it.")]
        [SerializeField, Min(0f)] float recoverySeconds = 0.5f;
        [Tooltip("Climb speed back up to hovering height, units/s.")]
        [SerializeField, Min(0f)] float climbSpeed = 5f;
        [Tooltip("Longest climb, in seconds, before it goes back to hovering wherever it is.")]
        [SerializeField, Min(0f)] float maxClimbSeconds = 2.5f;
        [Tooltip("Seconds of hovering after a climb before it can dive again.")]
        [SerializeField, Min(0f)] float cooldownSeconds = 1f;
        [Tooltip("Side-to-side shake of the visuals during the windup, in units.")]
        [SerializeField, Min(0f)] float shudderAmplitude = 0.08f;
        [Tooltip("Shakes per second during the windup.")]
        [SerializeField, Min(0f)] float shudderFrequency = 15f;

        [Header("When hit")]
        [Tooltip("Speed it's knocked away from the hit at, units/s. It slows to a stop over the stun.")]
        [SerializeField, Min(0f)] float knockbackSpeed = 7f;
        [SerializeField, Min(0f)] float stunSeconds = 0.3f;
        [SerializeField, Min(0f)] float destroyDelay = 0.15f;

        [Tooltip("Shown during the windup (placeholder telegraph).")]
        [SerializeField] GameObject telegraph;
        [Tooltip("Child holding the visuals; mirrored to face the player and shaken during the windup.")]
        [SerializeField] Transform visual;

        public Phase CurrentPhase { get; private set; }

        /// <summary>True while it has noticed the player and is following them.</summary>
        public bool IsTracking { get; private set; }

        /// <summary>True for a moment after being hit.</summary>
        public bool IsStunned => stunTimer > 0f;

        /// <summary>Where the current (or last) dive was aimed: the player's centre when the dive started.</summary>
        public Vector2 DiveTarget { get; private set; }

        public float HoverHeight => hoverHeight;
        public float MinDiveHeight => minDiveHeight;
        public int Facing { get; private set; } = 1;

        Rigidbody2D body;
        Health health;
        Vector2 home;
        Vector2 lastSeenTarget;
        Vector2 diveDirection;
        Vector2 lastPosition;
        Vector3 visualRestPosition;
        float phaseTimer;
        float phaseElapsed;
        float cooldownTimer;
        float stunTimer;
        float bobTime;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(LayerMask players, LayerMask blockers, GameObject telegraphObject = null, Transform visualRoot = null)
        {
            playerLayers = players;
            sightBlockers = blockers;
            telegraph = telegraphObject;
            visual = visualRoot;
            if (visual != null) visualRestPosition = visual.localPosition;
            SetTelegraph(false);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            health = GetComponent<Health>();
            home = body.position;
            lastPosition = home;
            if (visual != null) visualRestPosition = visual.localPosition;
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
            ResetShudder();
        }

        void FixedUpdate()
        {
            if (health.IsDead) return;
            float dt = Time.fixedDeltaTime;
            bobTime += dt;

            if (stunTimer > 0f)
            {
                stunTimer -= dt;
                float slowdown = knockbackSpeed / Mathf.Max(stunSeconds, dt) * dt;
                body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, Vector2.zero, slowdown);
                lastPosition = body.position;
                return;
            }

            Collider2D player = FindPlayer();
            IsTracking = player != null;
            if (player != null)
            {
                lastSeenTarget = player.bounds.center;
                if (CurrentPhase != Phase.Dive && CurrentPhase != Phase.Recovery)
                    Face(player.bounds.center.x >= body.position.x ? 1 : -1);
            }

            phaseTimer -= dt;
            phaseElapsed += dt;
            bool timeUp = phaseTimer <= dt * 0.5f;

            switch (CurrentPhase)
            {
                case Phase.Hover:
                    cooldownTimer -= dt;
                    Drift(HoverPoint(player), dt);
                    if (player != null && cooldownTimer <= 0f && InDivePosition(player)) Enter(Phase.Windup);
                    break;

                case Phase.Windup:
                    body.linearVelocity = Vector2.zero;
                    Shudder();
                    if (timeUp) StartDive(lastSeenTarget);
                    break;

                case Phase.Dive:
                    float moved = (body.position - lastPosition).magnitude;
                    bool blocked = phaseElapsed > dt * 1.5f && moved < diveSpeed * dt * 0.3f; // hit something solid
                    if (timeUp || blocked) Enter(Phase.Recovery);
                    else body.linearVelocity = diveDirection * diveSpeed;
                    break;

                case Phase.Recovery:
                    body.linearVelocity = Vector2.zero;
                    if (timeUp) Enter(Phase.Climb);
                    break;

                case Phase.Climb:
                    Vector2 toHover = HoverPoint(player) - body.position;
                    float distance = toHover.magnitude;
                    body.linearVelocity = distance > 0.01f ? toHover / distance * Mathf.Min(climbSpeed, distance / dt) : Vector2.zero;
                    if (distance <= 0.5f || timeUp) Enter(Phase.Hover);
                    break;
            }

            lastPosition = body.position;
        }

        void Enter(Phase phase)
        {
            CurrentPhase = phase;
            phaseElapsed = 0f;
            switch (phase)
            {
                case Phase.Hover:
                    phaseTimer = 0f;
                    cooldownTimer = cooldownSeconds;
                    break;
                case Phase.Windup:
                    phaseTimer = windupSeconds;
                    body.linearVelocity = Vector2.zero;
                    break;
                case Phase.Recovery:
                    phaseTimer = recoverySeconds;
                    body.linearVelocity = Vector2.zero;
                    break;
                case Phase.Climb:
                    phaseTimer = maxClimbSeconds;
                    break;
            }
            SetTelegraph(phase == Phase.Windup);
            if (phase != Phase.Windup) ResetShudder();
        }

        void StartDive(Vector2 target)
        {
            DiveTarget = target;
            Vector2 toTarget = target - body.position;
            float distance = toTarget.magnitude;
            diveDirection = distance > 0.01f ? toTarget / distance : Vector2.down;
            Enter(Phase.Dive);
            phaseTimer = diveSpeed > 0f ? Mathf.Min(distance + diveOvershoot, maxDiveDistance) / diveSpeed : 0f;
            body.linearVelocity = diveDirection * diveSpeed;
            if (Mathf.Abs(diveDirection.x) > 0.01f) Face(diveDirection.x > 0f ? 1 : -1);
        }

        /// <summary>Above the player's head (or at home when it hasn't seen them), bobbing gently.</summary>
        Vector2 HoverPoint(Collider2D player)
        {
            Vector2 point = home;
            if (player != null)
            {
                Bounds b = player.bounds;
                float side = body.position.x >= b.center.x ? 1f : -1f;
                point = new Vector2(b.center.x + side * hoverSideOffset, b.min.y + hoverHeight);
            }
            point.y += Mathf.Sin(bobTime * 2f * Mathf.PI * bobFrequency) * bobAmplitude;
            return point;
        }

        void Drift(Vector2 point, float dt)
        {
            Vector2 toPoint = point - body.position;
            float distance = toPoint.magnitude;
            // Full speed far away, easing in over the last stretch so it settles instead of overshooting.
            Vector2 desired = distance > 0.01f ? toPoint / distance * Mathf.Min(driftSpeed, distance * 2.5f) : Vector2.zero;
            body.linearVelocity = Vector2.MoveTowards(body.linearVelocity, desired, driftAcceleration * dt);
        }

        bool InDivePosition(Collider2D player)
        {
            Bounds b = player.bounds;
            float height = body.position.y - b.min.y;
            return height >= minDiveHeight && Mathf.Abs(body.position.x - b.center.x) <= diveTriggerWidth;
        }

        Collider2D FindPlayer()
        {
            Vector2 eye = body.position;
            Collider2D player = Physics2D.OverlapCircle(eye, IsTracking ? loseRadius : noticeRadius, playerLayers);
            if (player == null) return null;
            return Physics2D.Linecast(eye, player.bounds.center, sightBlockers) ? null : player;
        }

        void OnDamaged(DamageInfo hit)
        {
            if (health.IsDead) return;
            Vector2 away = body.position - hit.SourcePosition;
            if (away.sqrMagnitude < 0.0001f) away = Vector2.up;
            body.linearVelocity = away.normalized * knockbackSpeed;
            stunTimer = stunSeconds;
            if (CurrentPhase == Phase.Windup || CurrentPhase == Phase.Dive) Enter(Phase.Climb); // the attack is cancelled
        }

        /// <summary>Parried (its body touched a parrying player): it stops dead and hangs there, open, for at least <paramref name="stunSeconds"/>.</summary>
        public void OnParried(GameObject by, float stunSeconds)
        {
            if (health.IsDead) return;
            Enter(Phase.Recovery);
            phaseTimer = Mathf.Max(recoverySeconds, stunSeconds);
        }

        void OnDied()
        {
            SetTelegraph(false);
            ResetShudder();
            body.linearVelocity = Vector2.zero;
            body.simulated = false;
            Destroy(gameObject, destroyDelay);
        }

        void Shudder()
        {
            if (visual == null) return;
            float x = Mathf.Sin(phaseElapsed * 2f * Mathf.PI * shudderFrequency) * shudderAmplitude;
            visual.localPosition = visualRestPosition + new Vector3(x, 0f, 0f);
        }

        void ResetShudder()
        {
            if (visual != null) visual.localPosition = visualRestPosition;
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

        void SetTelegraph(bool on)
        {
            if (telegraph != null && telegraph.activeSelf != on) telegraph.SetActive(on);
        }
    }
}
