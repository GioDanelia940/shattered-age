using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// The hero's animation view (D16). Each frame it picks a <see cref="State"/> from gameplay state (grounded,
    /// velocity, wall, dash, slam, sprint, attack, charge, heal, hurt, death) and plays the Animator state of the same
    /// name. It only reads gameplay; nothing waits on it. The Animator sits on the sprite under the mirrored visual, with
    /// one state per clip (idle, run_start, run, sprint, jump_rise, fall, land, dash, hurt, death, heal, wall_slide). A
    /// missing state falls back to a close one (wall_slide to fall, run_start and sprint to run, and so on).
    ///
    /// Attacks play the equipped weapon's clips: its <see cref="WeaponDefinition.animationPrefix"/> plus _combo1,
    /// _combo2, _combo3 (the ground combo's hits), _air_combo1, _air_combo2 (the air combo's), _forward (a single
    /// forward swing, in the air), _up, _down, _crouch
    /// (the crouch attack), _heavy (a charged release) or _charge_raise into _charge (holding a charge: the sword lifted
    /// once, then held), such as sword_combo1. A missing combo clip shows _forward; a
    /// weapon without its own clips shows the sword's. Each new swing restarts its clip. A clip drawn facing the camera
    /// (the up attack) has a _left variant (sword_up_left) played when she faces left, so the mirrored visual still shows
    /// the sword in her right hand.
    ///
    /// The guard (<see cref="PlayerGuard"/>) plays the weapon's _guard_raise into its _guard loop while she blocks,
    /// _guard_walk or _guard_walk_back while she moves in guard (toward where she faces, or away), _block when a hit
    /// lands on her guard, _parry on a perfect block (each restarting on the next one) and _guard_break while her
    /// guard is broken.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        public enum State
        {
            Idle, RunStart, Run, JumpRise, Fall, Land, Dash, Hurt, Death, Heal, WallSlide, Sprint, Walk, Crouch, LookUp, Slide, Crawl,
            AttackForward, AttackUp, AttackDown, AttackHeavy, Charge, Combo1, Combo2, Combo3, AttackCrouch, AirCombo1, AirCombo2,
            GuardRaise, Guard, Block, Parry, GuardBreak, GuardWalk, GuardWalkBack, ChargeRaise,
        }

        static readonly string[] StateNames =
        {
            "idle", "run_start", "run", "jump_rise", "fall", "land", "dash", "hurt", "death", "heal", "wall_slide", "sprint", "walk",
            "crouch", "look_up", "slide", "crawl",
            "forward", "up", "down", "heavy", "charge", "combo1", "combo2", "combo3", "crouch", "air_combo1", "air_combo2",
            "guard_raise", "guard", "block", "parry", "guard_break", "guard_walk", "guard_walk_back", "charge_raise",
        };

        /// <summary>The prefix of the clips every weapon falls back to.</summary>
        public const string DefaultWeaponPrefix = "sword";

        [Tooltip("Plays the clips: on the sprite object under the visual, with one state per clip.")]
        [SerializeField] Animator animator;
        [Tooltip("Horizontal speed, units/s, above which she runs (her own speed, not a moving platform's).")]
        [SerializeField, Min(0f)] float runSpeedThreshold = 0.5f;
        [Tooltip("Upward speed, units/s, above which she counts as rising; below it, falling.")]
        [SerializeField] float risingSpeedThreshold = 0.5f;
        [Tooltip("Seconds the hurt pose shows after taking damage.")]
        [SerializeField, Min(0f)] float hurtSeconds = 0.3f;
        [Tooltip("Seconds the landing pose shows when she lands without running.")]
        [SerializeField, Min(0f)] float landSeconds = 0.2f;
        [Tooltip("Seconds of run start before the run loop, used when the Animator can't report the clip's end.")]
        [SerializeField, Min(0f)] float runStartFallbackSeconds = 0.5f;
        [Tooltip("Her tint the moment a charge is full (through HitFlash; a flash shader will replace it).")]
        [SerializeField] Color chargeFullTint = new Color(1f, 0.8f, 0.35f);
        [SerializeField, Min(0f)] float chargeFullSeconds = 0.15f;
        [Tooltip("Seconds the block pose shows after a hit lands on her guard.")]
        [SerializeField, Min(0f)] float blockSeconds = 0.3f;
        [Tooltip("Seconds the perfect-block pose shows.")]
        [SerializeField, Min(0f)] float parrySeconds = 0.3f;
        [Tooltip("Seconds of guard raise before the held guard, used when the Animator can't report the clip's end.")]
        [SerializeField, Min(0f)] float guardRaiseFallbackSeconds = 0.25f;
        [Tooltip("Seconds of lifting the sword before the held charge, used when the Animator can't report the clip's end.")]
        [SerializeField, Min(0f)] float chargeRaiseFallbackSeconds = 0.33f;

        /// <summary>The state being shown.</summary>
        public State Current { get; private set; } = State.Idle;

        /// <summary>How many times a clip has started playing, restarts included (for tests).</summary>
        public int PlayCount { get; private set; }

        public Animator Animator
        {
            get => animator;
            set => animator = value;
        }

        PlayerController2D controller;
        Health health;
        PlayerHealing healing;
        PlayerDash dash;
        PlayerDownSlam slam;
        PlayerCombat combat;
        PlayerSprint sprint;
        PlayerLook look;
        PlayerSlide slide;
        PlayerGuard guard;
        HitFlash flash;
        bool swingStarted;
        bool guardHit;
        int guardHitFrame = -1;
        float hurtTimer;
        float landTimer;
        float blockTimer;
        float parryTimer;
        float stateTime;
        bool started;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out health);
            TryGetComponent(out healing);
            TryGetComponent(out dash);
            TryGetComponent(out slam);
            TryGetComponent(out combat);
            TryGetComponent(out sprint);
            TryGetComponent(out look);
            TryGetComponent(out slide);
            TryGetComponent(out guard);
            TryGetComponent(out flash);
        }

        void OnEnable()
        {
            controller.Landed += OnLanded;
            if (health != null) health.Damaged += OnDamaged;
            if (combat != null)
            {
                combat.AttackStarted += OnSwing;
                combat.HeavyStarted += OnHeavy;
                combat.ChargeFilled += OnChargeFilled;
            }
            if (guard != null)
            {
                guard.Blocked += OnBlocked;
                guard.Parried += OnParried;
            }
            started = false;
        }

        void OnDisable()
        {
            controller.Landed -= OnLanded;
            if (health != null) health.Damaged -= OnDamaged;
            if (combat != null)
            {
                combat.AttackStarted -= OnSwing;
                combat.HeavyStarted -= OnHeavy;
                combat.ChargeFilled -= OnChargeFilled;
            }
            if (guard != null)
            {
                guard.Blocked -= OnBlocked;
                guard.Parried -= OnParried;
            }
        }

        void OnLanded() => landTimer = landSeconds;

        void OnSwing(AttackDirection direction) => swingStarted = true;

        void OnHeavy() => swingStarted = true;

        void OnChargeFilled()
        {
            if (flash != null) flash.Flash(chargeFullTint, chargeFullSeconds);
        }

        void OnDamaged(DamageInfo hit)
        {
            // A hit her guard took (damage chipping through a block) shows the block, not the hurt pose.
            if (!hit.ReturnsToSafeGround && Time.frameCount != guardHitFrame) hurtTimer = hurtSeconds;
        }

        void OnBlocked(DamageInfo hit)
        {
            blockTimer = blockSeconds;
            parryTimer = 0f;
            GuardHit();
        }

        void OnParried(DamageInfo hit)
        {
            parryTimer = parrySeconds;
            blockTimer = 0f;
            GuardHit();
        }

        void GuardHit()
        {
            guardHit = true;
            guardHitFrame = Time.frameCount; // the guard answers before Health reports the damage, in the same frame
        }

        void Update()
        {
            float dt = Time.deltaTime;
            hurtTimer -= dt;
            landTimer -= dt;
            blockTimer -= dt;
            parryTimer -= dt;
            stateTime += dt;

            State next = Choose();
            bool restartSwing = swingStarted && IsAttack(next);
            bool restartGuardHit = guardHit && (next == State.Block || next == State.Parry);
            swingStarted = false;
            guardHit = false;
            if (next != Current || !started || restartSwing || restartGuardHit) Play(next);
        }

        static bool IsAttack(State state) =>
            state >= State.AttackForward && state <= State.AirCombo2 && state != State.Charge;

        State Choose()
        {
            if (health != null && health.IsDead) return State.Death;
            if (guard != null && guard.IsGuardBroken) return State.GuardBreak;
            if (parryTimer > 0f) return State.Parry;
            if (blockTimer > 0f) return State.Block;
            if (hurtTimer > 0f) return State.Hurt;
            if (healing != null && healing.IsHealing) return State.Heal;
            if (dash != null && dash.IsDashing) return State.Dash;
            if (slam != null && slam.IsSlamming) return State.Fall;
            if (slide != null && slide.IsSliding) return State.Slide;
            if (slide != null && slide.IsCrawling) return State.Crawl;
            if (combat != null && combat.IsAttacking)
            {
                if (combat.IsHeavy) return State.AttackHeavy;
                if (combat.ComboStep > 0)
                    return combat.IsAirCombo ? (State)((int)State.AirCombo1 + Mathf.Min(combat.ComboStep, 2) - 1)
                                             : (State)((int)State.Combo1 + Mathf.Min(combat.ComboStep, 3) - 1);
                return combat.CurrentDirection switch
                {
                    AttackDirection.Up => State.AttackUp,
                    AttackDirection.Down => State.AttackDown,
                    AttackDirection.Crouch => State.AttackCrouch,
                    _ => State.AttackForward,
                };
            }
            if (combat != null && combat.IsCharging)
            {
                // the sword lifted over her head once, then held while the charge builds
                if (Current == State.Charge) return State.Charge;
                if (Current == State.ChargeRaise)
                    return ClipFinished(State.ChargeRaise, chargeRaiseFallbackSeconds) ? State.Charge : State.ChargeRaise;
                return HasClip(State.ChargeRaise) ? State.ChargeRaise : State.Charge;
            }
            if (guard != null && guard.IsBlocking)
            {
                // Raised once (after a block, a perfect block or a step she's already in guard), then held or walked.
                bool raised = Current == State.Guard || Current == State.Block || Current == State.Parry
                              || Current == State.GuardWalk || Current == State.GuardWalkBack;
                if (!raised)
                {
                    if (Current == State.GuardRaise)
                    {
                        if (!ClipFinished(State.GuardRaise, guardRaiseFallbackSeconds)) return State.GuardRaise;
                    }
                    else if (HasClip(State.GuardRaise)) return State.GuardRaise;
                }
                Vector2 own = controller.Velocity - controller.CarriedVelocity;
                if (controller.IsGrounded && Mathf.Abs(own.x) > runSpeedThreshold)
                    return (own.x > 0f ? 1 : -1) == controller.FacingDirection ? State.GuardWalk : State.GuardWalkBack;
                return State.Guard;
            }

            Vector2 v = controller.Velocity - controller.CarriedVelocity; // her own motion, not the platform's
            if (!controller.IsGrounded)
            {
                if (controller.IsOnWall) return State.WallSlide;
                return v.y > risingSpeedThreshold ? State.JumpRise : State.Fall;
            }

            if (Mathf.Abs(v.x) > runSpeedThreshold)
            {
                if (sprint != null && sprint.IsSprinting) return State.Sprint;
                if (controller.IsWalking) return State.Walk;
                if (Current == State.Run || Current == State.Sprint || Current == State.Walk) return State.Run;
                if (Current == State.RunStart) return RunStartFinished() ? State.Run : State.RunStart;
                // From standing, ease into the run (if she has a run-start clip); from the air or a dash she's already moving.
                bool fromStanding = Current == State.Idle || Current == State.Land || Current == State.Heal;
                return fromStanding && HasRunStart() ? State.RunStart : State.Run;
            }
            if (look != null && look.IsCrouching) return State.Crouch;
            if (look != null && look.IsLookingUp) return State.LookUp;
            return landTimer > 0f ? State.Land : State.Idle;
        }

        /// <summary>
        /// False when her Animator has no run_start state (the hand-drawn set has none yet): then she goes straight
        /// into the run, instead of showing the run for a moment and restarting it. With no Animator it's true.
        /// </summary>
        bool HasRunStart() => HasClip(State.RunStart);

        bool RunStartFinished() => ClipFinished(State.RunStart, runStartFallbackSeconds);

        /// <summary>Whether her Animator has a clip for <paramref name="state"/> itself, not a fallback. With no Animator it's true.</summary>
        bool HasClip(State state)
        {
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return true;
            foreach (string name in Names(state))
                if (animator.HasState(0, Animator.StringToHash(name))) return true;
            return false;
        }

        /// <summary>Whether the clip of <paramref name="state"/> has played through; without an Animator, after <paramref name="fallbackSeconds"/>.</summary>
        bool ClipFinished(State state, float fallbackSeconds)
        {
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                foreach (string name in Names(state))
                    if (info.IsName(name)) return info.normalizedTime >= 1f;
            }
            return stateTime >= fallbackSeconds;
        }

        void Play(State state)
        {
            Current = state;
            stateTime = 0f;
            started = true;
            PlayCount++;
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return;
            animator.Play(ResolveHash(state), 0, 0f);
        }

        int ResolveHash(State state)
        {
            for (int guard = 0; guard < 4; guard++)
            {
                foreach (string name in Names(state))
                {
                    int hash = Animator.StringToHash(name);
                    if (animator.HasState(0, hash)) return hash;
                }
                state = Fallback(state);
            }
            return Animator.StringToHash(StateNames[(int)State.Idle]);
        }

        /// <summary>The Animator state names for <paramref name="state"/>: an attack tries the weapon's clips, then the sword's.</summary>
        System.Collections.Generic.IEnumerable<string> Names(State state)
        {
            string name = StateNames[(int)state];
            if (state < State.AttackForward)
            {
                yield return name;
                yield break;
            }
            string prefix = combat != null && combat.Weapon != null ? combat.Weapon.animationPrefix : null;
            bool left = controller.FacingDirection < 0;
            if (!string.IsNullOrEmpty(prefix) && prefix != DefaultWeaponPrefix)
            {
                if (left) yield return prefix + "_" + name + "_left";
                yield return prefix + "_" + name;
            }
            if (left) yield return DefaultWeaponPrefix + "_" + name + "_left";
            yield return DefaultWeaponPrefix + "_" + name;
        }

        static State Fallback(State state) => state switch
        {
            State.WallSlide => State.Fall,
            State.RunStart => State.Run,
            State.Sprint => State.Run,
            State.Walk => State.Run,
            State.Crouch => State.Idle,
            State.Slide => State.Crouch,
            State.Crawl => State.Slide,
            State.LookUp => State.Idle,
            State.Land => State.Idle,
            State.Heal => State.Idle,
            State.Dash => State.Run,
            State.Hurt => State.Idle,
            State.JumpRise => State.Fall,
            State.AttackUp => State.AttackForward,
            State.AttackDown => State.AttackForward,
            State.AttackHeavy => State.AttackForward,
            State.Charge => State.Idle,
            State.ChargeRaise => State.Charge,
            State.Combo1 => State.AttackForward,
            State.Combo2 => State.AttackForward,
            State.Combo3 => State.AttackForward,
            State.AttackCrouch => State.AttackForward,
            State.AirCombo1 => State.AttackForward,
            State.AirCombo2 => State.AttackForward,
            State.GuardRaise => State.Guard,
            State.Block => State.Guard,
            State.Parry => State.Guard,
            State.GuardBreak => State.Hurt,
            State.GuardWalk => State.Guard,
            State.GuardWalkBack => State.GuardWalk,
            _ => State.Idle,
        };
    }
}
