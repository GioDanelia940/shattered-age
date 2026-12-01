using System;
using System.Collections.Generic;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// A target for trying and tuning moves in the testing ground (docs/design/world.md). It never dies: its health
    /// tops itself up, and it keeps a tally of each round of hits (a round ends after <c>resetAfterSeconds</c> without
    /// a hit). Each hit is recorded with its damage and tags, so weapons and moves can be compared.
    ///
    /// Modes, switched with <see cref="NextMode"/> (its <see cref="TrainingDummySwitch"/> does that on Interact):
    /// Idle (just takes hits), Strike (a telegraphed strike at the player in front, to practise blocking and parrying),
    /// Shoot (its <see cref="Shooter"/> fires, to practise reflecting shots) and Guard (hits from the front are blocked
    /// unless heavy or from above, like the Armoured enemy). With a <see cref="Posture"/>, perfect blocks and hits fill
    /// it; a break staggers the dummy (<see cref="IsStaggered"/>): its strike stops and its guard drops.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Rigidbody2D))]
    [DisallowMultipleComponent]
    public sealed class TrainingDummy : MonoBehaviour, IParryable, IHitboxSource
    {
        public enum Mode { Idle, Strike, Shoot, Guard }

        public enum StrikePhase { Waiting, Windup, Active, Recovery, Stunned }

        /// <summary>What happened to the dummy's last strike.</summary>
        public enum StrikeResult { None, Missed, Dodged, Landed, Blocked, Chipped, Parried }

        /// <summary>One hit the dummy took (or blocked).</summary>
        public readonly struct Hit
        {
            public readonly int Damage;
            public readonly HitTags Tags;
            /// <summary>Its guard stopped the hit (Guard mode). Damage is 0.</summary>
            public readonly bool Blocked;
            /// <summary>It was stunned by a parry, so the damage was multiplied.</summary>
            public readonly bool Stunned;
            /// <summary>A shot did it (its own shot, reflected back): the hit was tagged <see cref="HitTags.Shot"/>.</summary>
            public readonly bool FromShot;

            public Hit(int damage, HitTags tags, bool blocked, bool stunned, bool fromShot)
            {
                Damage = damage;
                Tags = tags;
                Blocked = blocked;
                Stunned = stunned;
                FromShot = fromShot;
            }
        }

        [SerializeField] Mode mode;
        [Tooltip("1 faces right, -1 left. It turns to the player only in Strike and Shoot modes.")]
        [SerializeField] int facing = 1;

        [Header("Taking hits")]
        [Tooltip("Seconds without a hit before its health refills and the next hit starts a new round.")]
        [SerializeField, Min(0.1f)] float resetAfterSeconds = 3f;

        [Header("Strike mode")]
        [Tooltip("Layers that count as the player (sensing and the strike).")]
        [SerializeField] LayerMask playerLayers;
        [Tooltip("It faces and strikes at a player within this distance, in units.")]
        [SerializeField, Min(0f)] float senseRadius = 5f;
        [SerializeField, Min(1)] int strikeDamage = 1;
        [Tooltip("The strike's box, in units.")]
        [SerializeField] Vector2 strikeSize = new Vector2(1.6f, 1.6f);
        [Tooltip("The strike box's centre from its feet, facing right (mirrored when facing left).")]
        [SerializeField] Vector2 strikeOffset = new Vector2(1.1f, 1f);
        [Tooltip("Seconds of visible windup before each strike: the time to get the parry ready.")]
        [SerializeField, Min(0f)] float windupSeconds = 0.7f;
        [Tooltip("Seconds the strike box is out.")]
        [SerializeField, Min(0.02f)] float activeSeconds = 0.1f;
        [SerializeField, Min(0f)] float recoverySeconds = 0.4f;
        [Tooltip("Seconds between strikes.")]
        [SerializeField, Min(0f)] float restSeconds = 0.8f;
        [Tooltip("Shown during the windup.")]
        [SerializeField] GameObject telegraph;
        [Tooltip("Shown while the strike is out.")]
        [SerializeField] GameObject strikeVisual;

        [Header("Shoot mode")]
        [Tooltip("Its Shooter (on this object), enabled only in Shoot mode.")]
        [SerializeField] Shooter shooter;

        [Tooltip("Child holding the visuals; mirrored to its facing.")]
        [SerializeField] Transform visual;

        public event Action<Hit> HitRecorded;
        public event Action<StrikeResult> StrikeResolved;
        public event Action<Mode> ModeChanged;

        public Mode CurrentMode => mode;
        public int Facing => facing;
        public StrikePhase CurrentStrikePhase { get; private set; }
        public StrikeResult LastStrike { get; private set; }

        /// <summary>Staggered: its posture broke (or a perfect block stunned it outright).</summary>
        public bool IsStaggered => Time.time < staggeredUntil;

        public bool HasHit { get; private set; }
        public Hit LastHit { get; private set; }
        /// <summary>The current round (or the last one, once it's over): total damage and hit count.</summary>
        public int RoundDamage { get; private set; }
        public int RoundHits { get; private set; }
        /// <summary>Seconds from the round's first hit to its last.</summary>
        public float RoundSeconds => HasHit ? lastHitTime - roundStartTime : 0f;
        /// <summary>The round is over: its health has refilled, and the next hit starts a new tally.</summary>
        public bool RoundOver { get; private set; } = true;

        Health health;
        Rigidbody2D body;
        float phaseTimer;
        float roundStartTime;
        float lastHitTime;
        float staggeredUntil = float.NegativeInfinity;

        /// <summary>Set up from code (builders, tests).</summary>
        public void Configure(LayerMask players, Shooter shot = null, GameObject telegraphObject = null,
            GameObject strikeObject = null, Transform visualRoot = null)
        {
            playerLayers = players;
            shooter = shot;
            telegraph = telegraphObject;
            strikeVisual = strikeObject;
            visual = visualRoot;
            ApplyMode();
            ApplyFacing();
        }

        /// <summary>Timings in seconds, for tests.</summary>
        public void ConfigureTimings(float resetAfter, float windup, float active, float recovery, float rest)
        {
            resetAfterSeconds = Mathf.Max(0.1f, resetAfter);
            windupSeconds = Mathf.Max(0f, windup);
            activeSeconds = Mathf.Max(0.02f, active);
            recoverySeconds = Mathf.Max(0f, recovery);
            restSeconds = Mathf.Max(0f, rest);
        }

        public float WindupSeconds => windupSeconds;

        void Awake()
        {
            health = GetComponent<Health>();
            body = GetComponent<Rigidbody2D>();
            body.freezeRotation = true;
            ApplyFacing();
        }

        void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Guard = OnGuard;
            ApplyMode();
        }

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            if (health.Guard == OnGuard) health.Guard = null;
            SetVisuals(false, false);
        }

        /// <summary>Switches to the next mode: Idle, Strike, Shoot, Guard, then Idle again.</summary>
        public void NextMode() => SetMode((Mode)(((int)mode + 1) % Enum.GetValues(typeof(Mode)).Length));

        public void SetMode(Mode next)
        {
            if (next == mode) return;
            mode = next;
            ApplyMode();
            ModeChanged?.Invoke(mode);
        }

        void ApplyMode()
        {
            CurrentStrikePhase = StrikePhase.Waiting;
            phaseTimer = restSeconds;
            SetVisuals(false, false);
            if (shooter != null) shooter.enabled = mode == Mode.Shoot;
        }

        void FixedUpdate()
        {
            if (!RoundOver && Time.time - lastHitTime >= resetAfterSeconds)
            {
                RoundOver = true;
                health.ResetToFull();
            }

            if (mode == Mode.Strike || mode == Mode.Shoot)
            {
                Collider2D player = SensePlayer();
                bool canTurn = mode == Mode.Shoot || CurrentStrikePhase == StrikePhase.Waiting;
                if (player != null && canTurn) Face(player.bounds.center.x > body.position.x ? 1 : -1);
                if (mode == Mode.Strike) StepStrike(player != null);
            }
        }

        void StepStrike(bool playerNear)
        {
            float dt = Time.fixedDeltaTime;
            phaseTimer -= dt;
            bool timeUp = phaseTimer <= dt * 0.5f;
            switch (CurrentStrikePhase)
            {
                case StrikePhase.Waiting:
                    if (timeUp && playerNear) Enter(StrikePhase.Windup, windupSeconds);
                    break;
                case StrikePhase.Windup:
                    if (timeUp) Strike();
                    break;
                case StrikePhase.Active:
                    if (timeUp) Enter(StrikePhase.Recovery, recoverySeconds);
                    break;
                case StrikePhase.Recovery:
                case StrikePhase.Stunned:
                    if (timeUp) Enter(StrikePhase.Waiting, restSeconds);
                    break;
            }
        }

        /// <summary>Its strike's box while the strike is out (the hitbox overlay).</summary>
        public void GetActiveHitboxes(List<Rect> boxes)
        {
            if (CurrentStrikePhase != StrikePhase.Active) return;
            boxes.Add(Hitboxes.Around(body.position + new Vector2(strikeOffset.x * facing, strikeOffset.y), strikeSize));
        }

        void Strike()
        {
            Enter(StrikePhase.Active, activeSeconds);
            Vector2 centre = body.position + new Vector2(strikeOffset.x * facing, strikeOffset.y);
            Collider2D hit = Physics2D.OverlapBox(centre, strikeSize, 0f, playerLayers);
            Health target = hit != null ? CombatQueries.FindHealth(hit) : null;
            if (target == null)
            {
                Resolve(StrikeResult.Missed);
                return;
            }

            HitOutcome outcome = target.TakeHit(new DamageInfo(strikeDamage, body.position, gameObject));
            switch (outcome)
            {
                case HitOutcome.Landed: Resolve(StrikeResult.Landed); break;
                case HitOutcome.Blocked: Resolve(StrikeResult.Blocked); break;
                case HitOutcome.Chipped: Resolve(StrikeResult.Chipped); break;
                case HitOutcome.Ignored: Resolve(StrikeResult.Dodged); break;
                case HitOutcome.Parried: Resolve(StrikeResult.Parried); break; // a break already staggered it
            }
        }

        /// <summary>Staggered (its posture broke, or a perfect block with no posture): the strike stops, the guard drops.</summary>
        public void OnParried(GameObject by, float stunSeconds)
        {
            staggeredUntil = Time.time + stunSeconds;
            if (mode == Mode.Strike) Enter(StrikePhase.Stunned, stunSeconds);
        }

        void Resolve(StrikeResult result)
        {
            LastStrike = result;
            StrikeResolved?.Invoke(result);
        }

        void Enter(StrikePhase phase, float seconds)
        {
            CurrentStrikePhase = phase;
            phaseTimer = seconds;
            SetVisuals(phase == StrikePhase.Windup, phase == StrikePhase.Active);
        }

        GuardResult OnGuard(DamageInfo hit)
        {
            if (mode != Mode.Guard || IsStaggered || hit.Has(HitTags.Heavy) || hit.Has(HitTags.FromAbove)) return GuardResult.None;
            float dx = hit.SourcePosition.x - transform.position.x;
            bool fromFront = Mathf.Abs(dx) < 0.05f || (dx > 0f ? 1 : -1) == facing;
            if (!fromFront) return GuardResult.None;
            Record(new Hit(0, hit.Tags, blocked: true, stunned: false, FromShot(hit)));
            return GuardResult.Block(0);
        }

        void OnDamaged(DamageInfo hit)
        {
            Record(new Hit(hit.Amount, hit.Tags, blocked: false, health.IsVulnerable, FromShot(hit)));
            if (health.Current <= health.Max / 2) health.ResetToFull(); // it never dies
        }

        void Record(Hit hit)
        {
            if (RoundOver)
            {
                RoundOver = false;
                RoundDamage = 0;
                RoundHits = 0;
                roundStartTime = Time.time;
            }
            RoundDamage += hit.Damage;
            RoundHits++;
            lastHitTime = Time.time;
            HasHit = true;
            LastHit = hit;
            HitRecorded?.Invoke(hit);
        }

        static bool FromShot(in DamageInfo hit) => hit.Has(HitTags.Shot);

        Collider2D SensePlayer() => Physics2D.OverlapCircle(body.position + Vector2.up, senseRadius, playerLayers);

        void Face(int direction)
        {
            if (direction == facing) return;
            facing = direction;
            ApplyFacing();
        }

        void ApplyFacing()
        {
            facing = facing >= 0 ? 1 : -1;
            if (visual == null) return;
            Vector3 s = visual.localScale;
            s.x = Mathf.Abs(s.x) * facing;
            visual.localScale = s;
        }

        void SetVisuals(bool windup, bool active)
        {
            if (telegraph != null && telegraph.activeSelf != windup) telegraph.SetActive(windup);
            if (strikeVisual != null && strikeVisual.activeSelf != active) strikeVisual.SetActive(active);
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.6f);
            Vector3 centre = transform.position + new Vector3(strikeOffset.x * facing, strikeOffset.y, 0f);
            Gizmos.DrawWireCube(centre, strikeSize);
        }
    }
}
