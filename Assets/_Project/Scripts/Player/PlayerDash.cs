using System;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Dash (docs/design/abilities.md): a fast horizontal burst in the held direction (or facing), with gravity off,
    /// a short invulnerability window at the start (a dodge), a cooldown, and a limited number of dashes per time
    /// in the air. Needs the Dash ability. Drives PlayerController2D through its movement override.
    /// Intent: <see cref="PressDash"/> (PlayerInputReader, tests).
    /// </summary>
    [RequireComponent(typeof(PlayerController2D), typeof(PlayerAbilities))]
    [DisallowMultipleComponent]
    public sealed class PlayerDash : MonoBehaviour
    {
        [SerializeField] PlayerDashSettings settings;

        public event Action DashStarted;
        public event Action DashEnded;

        public PlayerDashSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public bool IsDashing { get; private set; }
        public int AirDashesLeft { get; private set; }

        /// <summary>-1 or +1 while dashing.</summary>
        public int Direction { get; private set; } = 1;

        PlayerController2D controller;
        PlayerAbilities abilities;
        Health health;
        PlayerCombat combat;
        bool pressed;
        float bufferTimer;
        float dashTimer;
        float cooldownTimer;

        /// <summary>Request a dash. It starts on the next physics step if possible, or within the buffer window.</summary>
        public void PressDash()
        {
            pressed = true;
            if (settings != null) bufferTimer = settings.bufferSeconds;
        }

        /// <summary>Gives back the air dashes (landing, touching a wall and a down-attack bounce do this).</summary>
        public void RefillAirDashes()
        {
            if (settings != null) AirDashesLeft = settings.airDashes;
        }

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            abilities = GetComponent<PlayerAbilities>();
            TryGetComponent(out health);
            TryGetComponent(out combat);
            if (settings == null)
                Debug.LogError($"{name}: PlayerDash has no PlayerDashSettings assigned.", this);
            RefillAirDashes();
        }

        void OnEnable()
        {
            if (health != null) health.Damaged += OnDamaged;
            controller.Bounced += RefillAirDashes; // a bounce counts as a fresh jump
        }

        void OnDisable()
        {
            if (health != null) health.Damaged -= OnDamaged;
            controller.Bounced -= RefillAirDashes;
            pressed = false;
            bufferTimer = 0f;
            if (IsDashing) Stop(controller.Velocity);
        }

        void FixedUpdate()
        {
            if (settings == null) return;
            float dt = Time.fixedDeltaTime;

            if (IsDashing)
            {
                pressed = false;
                dashTimer -= dt;
                // Under half a step left counts as done; float rounding would otherwise add a whole extra step.
                if (dashTimer <= dt * 0.5f) Stop(new Vector2(Direction * Mathf.Min(settings.Speed, controller.Settings.maxRunSpeed), 0f));
                return;
            }

            if (controller.IsGrounded || controller.WallSide != 0) RefillAirDashes(); // landing, or a usable wall
            cooldownTimer -= dt;

            bool wantsDash = pressed || bufferTimer > 0f;
            pressed = false;
            bufferTimer -= dt;
            if (wantsDash && CanStart()) Begin();
        }

        bool CanStart() =>
            abilities.Has(AbilityId.Dash)
            && cooldownTimer <= 0f
            && !controller.IsControlLocked
            && (health == null || !health.IsDead)
            && (combat == null || !combat.IsAttacking || combat.InRecovery) // a dash can cut a swing's recovery short
            && (controller.IsGrounded || AirDashesLeft > 0);

        void Begin()
        {
            bufferTimer = 0f;
            if (combat != null && combat.IsAttacking) combat.Cancel(); // cutting a swing's recovery short
            float input = controller.MoveInput.x;
            Direction = Mathf.Abs(input) >= controller.Settings.moveDeadzone ? (input > 0f ? 1 : -1) : controller.FacingDirection;
            controller.Face(Direction);
            if (!controller.IsGrounded) AirDashesLeft--;

            IsDashing = true;
            dashTimer = settings.duration;
            controller.BeginOverride(new Vector2(Direction * settings.Speed, 0f));
            if (health != null) health.MakeInvulnerable(settings.invulnerableSeconds);
            DashStarted?.Invoke();
        }

        void Stop(Vector2 exitVelocity)
        {
            IsDashing = false;
            cooldownTimer = settings.cooldown;
            controller.EndOverride(exitVelocity);
            DashEnded?.Invoke();
        }

        void OnDamaged(DamageInfo hit)
        {
            if (IsDashing) Stop(controller.Velocity); // knockback (or the hazard return) takes over
        }
    }
}
