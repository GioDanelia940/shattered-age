using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// The Charger's attack (docs/design/enemies.md), added to a <see cref="PatrolWalker"/>. When the player is in
    /// range in front of it with a clear line of sight, it stops and winds up (the telegraph shows), then lunges
    /// forward fast, then recovers (the opening to punish it). Its damage is the body's ContactDamage. The lunge
    /// stops early at walls and ledges. It finds the player only through physics on the player layers.
    /// </summary>
    [RequireComponent(typeof(PatrolWalker), typeof(Rigidbody2D), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class Lunger : MonoBehaviour, IParryable
    {
        public enum Phase { Patrol, Windup, Lunge, Recovery }

        [Header("Sensing")]
        [Tooltip("How far ahead it notices the player, in units.")]
        [SerializeField, Min(0f)] float detectRange = 7f;
        [Tooltip("Height of the sensing box, from its feet up, in units.")]
        [SerializeField, Min(0.1f)] float detectHeight = 2.5f;
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;
        [Tooltip("Layers that block its view of the player (normally Ground).")]
        [SerializeField] LayerMask sightBlockers;

        [Header("Attack")]
        [Tooltip("Seconds of visible windup before the lunge.")]
        [SerializeField, Min(0f)] float windupSeconds = 0.5f;
        [Tooltip("Lunge speed, units/s.")]
        [SerializeField, Min(0f)] float lungeSpeed = 18f;
        [Tooltip("Lunge length, units (shorter if a wall or ledge is reached).")]
        [SerializeField, Min(0f)] float lungeDistance = 6f;
        [Tooltip("Seconds standing still after the lunge: the opening to punish it.")]
        [SerializeField, Min(0f)] float recoverySeconds = 0.8f;
        [Tooltip("Seconds of patrolling before it can attack again.")]
        [SerializeField, Min(0f)] float cooldownSeconds = 1f;

        [Tooltip("Shown during the windup (placeholder telegraph).")]
        [SerializeField] GameObject telegraph;

        public Phase CurrentPhase { get; private set; }

        PatrolWalker walker;
        Rigidbody2D body;
        Health health;
        float phaseTimer;
        float cooldownTimer;
        int direction = 1;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(LayerMask players, LayerMask blockers, GameObject telegraphObject = null)
        {
            playerLayers = players;
            sightBlockers = blockers;
            telegraph = telegraphObject;
        }

        void Awake()
        {
            walker = GetComponent<PatrolWalker>();
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
            SetTelegraph(false);
        }

        void OnDisable()
        {
            Enter(Phase.Patrol);
            SetTelegraph(false);
        }

        void FixedUpdate()
        {
            if (health.IsDead)
            {
                SetTelegraph(false);
                return;
            }

            float dt = Time.fixedDeltaTime;
            phaseTimer -= dt;
            bool timeUp = phaseTimer <= dt * 0.5f;

            switch (CurrentPhase)
            {
                case Phase.Patrol:
                    cooldownTimer -= dt;
                    if (cooldownTimer <= 0f && !walker.IsStunned && PlayerInFront()) Enter(Phase.Windup);
                    break;

                case Phase.Windup:
                    Hold();
                    if (timeUp) Enter(Phase.Lunge);
                    break;

                case Phase.Lunge:
                    if (timeUp || walker.PathBlockedAhead)
                    {
                        Enter(Phase.Recovery);
                        Hold();
                    }
                    else
                    {
                        Vector2 v = body.linearVelocity;
                        v.x = direction * lungeSpeed;
                        body.linearVelocity = v;
                    }
                    break;

                case Phase.Recovery:
                    Hold();
                    if (timeUp) Enter(Phase.Patrol);
                    break;
            }
        }

        void Enter(Phase phase)
        {
            CurrentPhase = phase;
            switch (phase)
            {
                case Phase.Patrol:
                    if (walker != null) walker.Paused = false;
                    cooldownTimer = cooldownSeconds;
                    break;
                case Phase.Windup:
                    walker.Paused = true;
                    direction = walker.Direction;
                    phaseTimer = windupSeconds;
                    break;
                case Phase.Lunge:
                    phaseTimer = lungeSpeed > 0f ? lungeDistance / lungeSpeed : 0f;
                    break;
                case Phase.Recovery:
                    phaseTimer = recoverySeconds;
                    break;
            }
            SetTelegraph(phase == Phase.Windup);
        }

        /// <summary>Parried: the attack is cancelled and it stands stunned (recovering) for at least <paramref name="stunSeconds"/>.</summary>
        public void OnParried(GameObject by, float stunSeconds)
        {
            if (CurrentPhase == Phase.Patrol) return; // the walker's own stun covers it
            Enter(Phase.Recovery);
            phaseTimer = Mathf.Max(recoverySeconds, stunSeconds);
            Hold();
        }

        void Hold()
        {
            Vector2 v = body.linearVelocity;
            v.x = 0f;
            body.linearVelocity = v;
        }

        bool PlayerInFront()
        {
            Vector2 feet = body.position;
            int facing = walker.Direction;
            Vector2 centre = feet + new Vector2(facing * detectRange * 0.5f, detectHeight * 0.5f);
            Collider2D player = Physics2D.OverlapBox(centre, new Vector2(detectRange, detectHeight), 0f, playerLayers);
            if (player == null) return false;

            Vector2 eye = feet + Vector2.up * 0.5f;
            Vector2 target = player.bounds.center;
            return !Physics2D.Linecast(eye, target, sightBlockers);
        }

        void SetTelegraph(bool on)
        {
            if (telegraph != null && telegraph.activeSelf != on) telegraph.SetActive(on);
        }
    }
}
