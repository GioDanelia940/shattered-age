using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// The hero's animation view (D16). Each frame it picks a <see cref="State"/> from gameplay state (grounded,
    /// velocity, wall, dash, slam, heal, hurt, death) and plays the Animator state of the same name. It only reads
    /// gameplay; nothing waits on it. The Animator sits on the sprite under the mirrored visual, with one state per
    /// clip (idle, run_start, run, jump_rise, fall, land, dash, hurt, death, heal, wall_slide). A missing state falls
    /// back to a close one (wall_slide to fall, run_start to run, and so on). Attacks will come with the weapons.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerAnimator : MonoBehaviour
    {
        public enum State { Idle, RunStart, Run, JumpRise, Fall, Land, Dash, Hurt, Death, Heal, WallSlide }

        static readonly string[] StateNames =
            { "idle", "run_start", "run", "jump_rise", "fall", "land", "dash", "hurt", "death", "heal", "wall_slide" };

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

        /// <summary>The state being shown.</summary>
        public State Current { get; private set; } = State.Idle;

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
        float hurtTimer;
        float landTimer;
        float stateTime;
        bool started;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out health);
            TryGetComponent(out healing);
            TryGetComponent(out dash);
            TryGetComponent(out slam);
        }

        void OnEnable()
        {
            controller.Landed += OnLanded;
            if (health != null) health.Damaged += OnDamaged;
            started = false;
        }

        void OnDisable()
        {
            controller.Landed -= OnLanded;
            if (health != null) health.Damaged -= OnDamaged;
        }

        void OnLanded() => landTimer = landSeconds;

        void OnDamaged(DamageInfo hit)
        {
            if (!hit.ReturnsToSafeGround) hurtTimer = hurtSeconds;
        }

        void Update()
        {
            float dt = Time.deltaTime;
            hurtTimer -= dt;
            landTimer -= dt;
            stateTime += dt;

            State next = Choose();
            if (next != Current || !started) Play(next);
        }

        State Choose()
        {
            if (health != null && health.IsDead) return State.Death;
            if (hurtTimer > 0f) return State.Hurt;
            if (healing != null && healing.IsHealing) return State.Heal;
            if (dash != null && dash.IsDashing) return State.Dash;
            if (slam != null && slam.IsSlamming) return State.Fall;

            Vector2 v = controller.Velocity - controller.CarriedVelocity; // her own motion, not the platform's
            if (!controller.IsGrounded)
            {
                if (controller.IsOnWall) return State.WallSlide;
                return v.y > risingSpeedThreshold ? State.JumpRise : State.Fall;
            }

            if (Mathf.Abs(v.x) > runSpeedThreshold)
            {
                if (Current == State.Run) return State.Run;
                if (Current == State.RunStart) return RunStartFinished() ? State.Run : State.RunStart;
                // From standing, ease into the run; from the air or a dash she's already moving.
                return Current == State.Idle || Current == State.Land || Current == State.Heal ? State.RunStart : State.Run;
            }
            return landTimer > 0f ? State.Land : State.Idle;
        }

        bool RunStartFinished()
        {
            if (animator != null && animator.isActiveAndEnabled && animator.runtimeAnimatorController != null)
            {
                AnimatorStateInfo info = animator.GetCurrentAnimatorStateInfo(0);
                if (info.IsName(StateNames[(int)State.RunStart])) return info.normalizedTime >= 1f;
            }
            return stateTime >= runStartFallbackSeconds;
        }

        void Play(State state)
        {
            Current = state;
            stateTime = 0f;
            started = true;
            if (animator == null || !animator.isActiveAndEnabled || animator.runtimeAnimatorController == null) return;
            animator.Play(ResolveHash(state), 0, 0f);
        }

        int ResolveHash(State state)
        {
            for (int guard = 0; guard < 4; guard++)
            {
                int hash = Animator.StringToHash(StateNames[(int)state]);
                if (animator.HasState(0, hash)) return hash;
                state = Fallback(state);
            }
            return Animator.StringToHash(StateNames[(int)State.Idle]);
        }

        static State Fallback(State state) => state switch
        {
            State.WallSlide => State.Fall,
            State.RunStart => State.Run,
            State.Land => State.Idle,
            State.Heal => State.Idle,
            State.Dash => State.Run,
            State.Hurt => State.Idle,
            State.JumpRise => State.Fall,
            _ => State.Idle,
        };
    }
}
