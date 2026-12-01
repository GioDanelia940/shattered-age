using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// What an enemy notices (the user, 2026-12-02: "it needs to have area of detection and hear"), added to a
    /// <see cref="PatrolWalker"/>. Three senses, all through physics on the player layers:
    /// sight, a box in front (and a little behind its back) with a clear line of sight;
    /// hearing, all round, of an <see cref="INoiseSource"/> whose noise carries to it (running, dashing, landing;
    /// walking is silent, so the player can sneak up);
    /// touch, anything right against it, and whoever hits it.
    /// Seen, it knows the player at once; heard, felt or hit by them, it first stands <c>reactSeconds</c> (<see cref="IsReacting"/>)
    /// before it turns. It keeps the player as its <see cref="Target"/> while it still senses them, forgets them after
    /// <c>forgetSeconds</c> without, and at once beyond <c>loseRange</c>. Other behaviours (<see cref="MeleeAttacker"/>)
    /// act on it; it moves nothing itself.
    /// </summary>
    [RequireComponent(typeof(PatrolWalker), typeof(Health))]
    [DisallowMultipleComponent]
    [DefaultExecutionOrder(-50)] // before the behaviours that read it
    public sealed class Senses : MonoBehaviour
    {
        public enum Sense { None, Sight, Hearing, Touch }

        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;
        [Tooltip("Layers that block its view (normally Ground).")]
        [SerializeField] LayerMask sightBlockers;

        [Header("Sight")]
        [Tooltip("How far ahead it sees, units.")]
        [SerializeField, Min(0f)] float sightRange = 6f;
        [Tooltip("How far behind its back it still sees (the corner of its eye), units.")]
        [SerializeField, Min(0f)] float sightBehind = 0.4f;
        [Tooltip("Height of the sight box from its feet up, units.")]
        [SerializeField, Min(0.1f)] float sightHeight = 2.5f;

        [Header("Hearing and touch")]
        [Tooltip("The farthest it hears, units, all round. A noise reaches it only if it carries this far too.")]
        [SerializeField, Min(0f)] float hearingRange = 6f;
        [Tooltip("It feels the player this close to its middle, units, from any side (0.6: about against its body, so a player who sneaks up can still strike from a step away).")]
        [SerializeField, Min(0f)] float touchRadius = 0.6f;
        [Tooltip("Its middle (where it hears and feels from), from its feet, units.")]
        [SerializeField] Vector2 middle = new Vector2(0f, 1f);

        [Header("Reacting and forgetting")]
        [Tooltip("Seconds it stands before turning to something it heard or felt.")]
        [SerializeField, Min(0f)] float reactSeconds = 0.35f;
        [Tooltip("Seconds without sensing the player before it forgets them.")]
        [SerializeField, Min(0f)] float forgetSeconds = 4f;
        [Tooltip("It forgets the player at once beyond this distance, units.")]
        [SerializeField, Min(0f)] float loseRange = 9f;

        /// <summary>The player it knows about, or null.</summary>
        public Collider2D Target { get; private set; }
        /// <summary>How it first noticed the <see cref="Target"/>.</summary>
        public Sense NoticedBy { get; private set; }
        /// <summary>It heard or felt the player and hasn't turned yet.</summary>
        public bool IsReacting => Target != null && reactTimer > 0f;
        public LayerMask PlayerLayers => playerLayers;

        PatrolWalker walker;
        Health health;
        Rigidbody2D body;
        float reactTimer;
        float lastSensed;
        readonly Collider2D[] found = new Collider2D[4];

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(LayerMask players, LayerMask blockers)
        {
            playerLayers = players;
            sightBlockers = blockers;
        }

        /// <summary>Its ranges in units, for tests.</summary>
        public void ConfigureRanges(float sight, float hearing, float touch, float react, float forget)
        {
            sightRange = Mathf.Max(0f, sight);
            hearingRange = Mathf.Max(0f, hearing);
            touchRadius = Mathf.Max(0f, touch);
            reactSeconds = Mathf.Max(0f, react);
            forgetSeconds = Mathf.Max(0f, forget);
        }

        void Awake()
        {
            walker = GetComponent<PatrolWalker>();
            health = GetComponent<Health>();
            body = GetComponent<Rigidbody2D>();
        }

        void OnEnable() => health.Damaged += OnDamaged;

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            Forget();
        }

        /// <summary>Hit by the player it didn't know about (from behind, say): it knows them now, and turns after a beat.</summary>
        void OnDamaged(DamageInfo hit)
        {
            if (Target != null || hit.Source == null) return;
            foreach (Collider2D c in hit.Source.GetComponentsInChildren<Collider2D>())
            {
                if ((playerLayers.value & (1 << c.gameObject.layer)) == 0 || c.isTrigger) continue;
                Notice(c, Sense.Touch);
                return;
            }
        }

        void FixedUpdate()
        {
            if (health.IsDead)
            {
                Forget();
                return;
            }
            reactTimer -= Time.fixedDeltaTime;

            if (Target != null)
            {
                Vector2 to = (Vector2)Target.bounds.center - Middle;
                bool gone = !Target.enabled || !Target.gameObject.activeInHierarchy;
                if (gone || Mathf.Abs(to.x) > loseRange || Mathf.Abs(to.y) > loseRange) Forget();
                else if (Sees(Target) || Hears(Target) || Feels(Target)) lastSensed = Time.time;
                else if (Time.time - lastSensed > forgetSeconds) Forget();
                return;
            }

            Collider2D seen = LookAhead();
            if (seen != null)
            {
                Notice(seen, Sense.Sight);
                return;
            }
            int count = Physics2D.OverlapCircle(Middle, Mathf.Max(hearingRange, touchRadius), Filter(), found);
            for (int i = 0; i < count; i++)
            {
                if (Feels(found[i])) Notice(found[i], Sense.Touch);
                else if (Hears(found[i])) Notice(found[i], Sense.Hearing);
                if (Target != null) return;
            }
        }

        /// <summary>Where it hears and feels from, world space.</summary>
        public Vector2 Middle => body.position + middle;
        public float HearingRange => hearingRange;
        public float TouchRadius => touchRadius;

        /// <summary>Its sight box now, world space (it turns with it).</summary>
        public Rect SightBox
        {
            get
            {
                Vector2 feet = body.position;
                float left = walker.Direction > 0 ? feet.x - sightBehind : feet.x - sightRange;
                return new Rect(left, feet.y, sightRange + sightBehind, sightHeight);
            }
        }

        ContactFilter2D Filter()
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(playerLayers);
            return filter;
        }

        void Notice(Collider2D player, Sense sense)
        {
            Target = player;
            NoticedBy = sense;
            lastSensed = Time.time;
            reactTimer = sense == Sense.Sight ? 0f : reactSeconds;
        }

        void Forget()
        {
            Target = null;
            NoticedBy = Sense.None;
            reactTimer = 0f;
        }

        Collider2D LookAhead()
        {
            Vector2 feet = body.position;
            int facing = walker.Direction;
            float width = sightRange + sightBehind;
            Vector2 centre = feet + new Vector2(facing * (sightRange - sightBehind) * 0.5f, sightHeight * 0.5f);
            Collider2D player = Physics2D.OverlapBox(centre, new Vector2(width, sightHeight), 0f, playerLayers);
            return player != null && InView(player) ? player : null;
        }

        bool Sees(Collider2D player)
        {
            Vector2 feet = body.position;
            Bounds b = player.bounds;
            float ahead = walker.Direction > 0 ? b.min.x - feet.x : feet.x - b.max.x;
            float behind = walker.Direction > 0 ? feet.x - b.max.x : b.min.x - feet.x;
            bool inBox = ahead <= sightRange && behind <= sightBehind && b.max.y >= feet.y && b.min.y <= feet.y + sightHeight;
            return inBox && InView(player);
        }

        bool InView(Collider2D player) =>
            !Physics2D.Linecast(body.position + Vector2.up * 0.5f, player.bounds.center, sightBlockers);

        bool Hears(Collider2D player)
        {
            var noise = player.GetComponentInParent<INoiseSource>();
            if (noise == null) return false;
            float carries = Mathf.Min(noise.NoiseRadius, hearingRange);
            return carries > 0f && Vector2.Distance(player.ClosestPoint(Middle), Middle) <= carries;
        }

        bool Feels(Collider2D player) => Vector2.Distance(player.ClosestPoint(Middle), Middle) <= touchRadius;

        void OnDrawGizmosSelected()
        {
            Vector3 feet = transform.position;
            int facing = Application.isPlaying && walker != null ? walker.Direction : 1;
            Gizmos.color = new Color(1f, 0.9f, 0.2f);
            Gizmos.DrawWireCube(feet + new Vector3(facing * (sightRange - sightBehind) * 0.5f, sightHeight * 0.5f),
                new Vector3(sightRange + sightBehind, sightHeight));
            Vector3 mid = feet + (Vector3)middle;
            Gizmos.color = new Color(0.3f, 0.8f, 1f);
            DrawCircle(mid, hearingRange);
            Gizmos.color = new Color(1f, 0.4f, 0.4f);
            DrawCircle(mid, touchRadius);
        }

        static void DrawCircle(Vector3 centre, float radius)
        {
            const int steps = 40;
            for (int i = 0; i < steps; i++)
            {
                float a = i * Mathf.PI * 2f / steps, b = (i + 1) * Mathf.PI * 2f / steps;
                Gizmos.DrawLine(centre + new Vector3(Mathf.Cos(a), Mathf.Sin(a)) * radius,
                    centre + new Vector3(Mathf.Cos(b), Mathf.Sin(b)) * radius);
            }
        }
    }
}
