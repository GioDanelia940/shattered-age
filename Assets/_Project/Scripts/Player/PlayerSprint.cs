using System;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Sprint (docs/design/abilities.md): an unlockable upgrade of the run. With the Sprint ability, running the same
    /// way on the ground for <see cref="PlayerSprintSettings.secondsToSprint"/>, or ending a dash with a direction
    /// held, raises her top speed by <see cref="PlayerSprintSettings.speedMultiplier"/>. It ends when she lets go,
    /// turns round, stops against something, walks, or does something else: attacks, charges, blocks, heals, dashes
    /// or gets hit. A jump keeps it. Without the ability she only runs. Reads PlayerController2D.MoveInput and sets
    /// PlayerController2D.SprintMultiplier; there's no button.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D), typeof(PlayerAbilities))]
    [DisallowMultipleComponent]
    public sealed class PlayerSprint : MonoBehaviour
    {
        [SerializeField] PlayerSprintSettings settings;

        public event Action SprintStarted;
        public event Action SprintEnded;

        public PlayerSprintSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public bool IsSprinting { get; private set; }

        /// <summary>Seconds of unbroken running on the ground so far; a stop, a turn or an interruption resets it.</summary>
        public float RunSeconds { get; private set; }

        PlayerController2D controller;
        Rigidbody2D body;
        PlayerAbilities abilities;
        PlayerDash dash;
        PlayerCombat combat;
        PlayerGuard guard;
        PlayerSlide slide;
        Health health;
        int runDirection;
        bool dashJustEnded;
        float lastX;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            body = GetComponent<Rigidbody2D>();
            abilities = GetComponent<PlayerAbilities>();
            TryGetComponent(out dash);
            TryGetComponent(out combat);
            TryGetComponent(out guard);
            TryGetComponent(out slide);
            TryGetComponent(out health);
            if (settings == null)
                Debug.LogError($"{name}: PlayerSprint has no PlayerSprintSettings assigned.", this);
        }

        void OnEnable()
        {
            if (dash != null)
            {
                dash.DashStarted += Interrupt;
                dash.DashEnded += OnDashEnded;
            }
            if (combat != null)
            {
                combat.AttackStarted += OnAttack;
                combat.HeavyStarted += Interrupt;
            }
            if (health != null) health.Damaged += OnDamaged;
            lastX = body.position.x;
        }

        void OnDisable()
        {
            if (dash != null)
            {
                dash.DashStarted -= Interrupt;
                dash.DashEnded -= OnDashEnded;
            }
            if (combat != null)
            {
                combat.AttackStarted -= OnAttack;
                combat.HeavyStarted -= Interrupt;
            }
            if (health != null) health.Damaged -= OnDamaged;
            Interrupt();
        }

        void OnDashEnded() => dashJustEnded = true;

        void OnAttack(AttackDirection direction) => Interrupt();

        void OnDamaged(DamageInfo hit) => Interrupt();

        void FixedUpdate()
        {
            if (settings == null) return;
            bool afterDash = dashJustEnded;
            dashJustEnded = false;
            // How fast she really moved over the last step, minus any moving ground. Against a wall the controller
            // still asks for speed, but she doesn't move.
            float speed = Mathf.Abs((body.position.x - lastX) / Time.fixedDeltaTime - controller.CarriedVelocity.x);
            lastX = body.position.x;

            int input = Mathf.Abs(controller.MoveInput.x) >= controller.Settings.moveDeadzone ? (int)Mathf.Sign(controller.MoveInput.x) : 0;
            bool busy = controller.IsControlLocked
                        || controller.IsWalking // walking isn't running
                        || (slide != null && (slide.IsSliding || slide.IsCrawling))
                        || (combat != null && (combat.IsAttacking || combat.IsCharging))
                        || (guard != null && guard.IsBlocking);
            if (!abilities.Has(AbilityId.Sprint) || input == 0 || busy)
            {
                Interrupt();
                return;
            }
            if (input != runDirection)
            {
                Interrupt(); // she turned round
                runDirection = input;
            }
            if (afterDash && dash != null && input == dash.Direction)
            {
                Begin(); // a dash ended with its direction still held: straight into the sprint
                return;
            }

            if (controller.IsGrounded && speed < settings.stoppedSpeed && (IsSprinting || RunSeconds > 0f))
            {
                Interrupt(); // stopped against something
                runDirection = input;
                return;
            }
            if (IsSprinting) return;
            if (controller.IsGrounded && speed >= settings.stoppedSpeed) RunSeconds += Time.fixedDeltaTime;
            if (RunSeconds >= settings.secondsToSprint - Time.fixedDeltaTime * 0.5f) Begin();
        }

        void Begin()
        {
            if (IsSprinting) return;
            IsSprinting = true;
            controller.SprintMultiplier = settings.speedMultiplier;
            SprintStarted?.Invoke();
        }

        /// <summary>Ends the sprint and the run count (stopping, turning, attacking, dashing, getting hit).</summary>
        public void Interrupt()
        {
            RunSeconds = 0f;
            runDirection = 0;
            if (!IsSprinting) return;
            IsSprinting = false;
            if (controller != null) controller.SprintMultiplier = 1f;
            SprintEnded?.Invoke();
        }
    }
}
