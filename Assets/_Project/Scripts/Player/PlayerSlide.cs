using System;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Slide (2026-11-30, available from the start): pressing Down while running drops her into a fast slide that
    /// slows to a stop. Her body is low meanwhile (PlayerController2D.SetLowBody), so she fits through low gaps and
    /// high attacks pass over her. If something is above her when it ends, she stays low and crawls (move input, slowly)
    /// until she can stand. Jumping out works wherever she can stand up. Sliding off a ledge, dashing, attacking or
    /// being hit ends the slide (staying low if she must). Reads PlayerController2D.MoveInput; there's no button of its
    /// own: Down while running, so Down standing still is still the crouch.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerSlide : MonoBehaviour
    {
        [SerializeField] PlayerSlideSettings settings;

        public event Action SlideStarted;
        public event Action SlideEnded;

        public PlayerSlideSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        /// <summary>True during the slide itself.</summary>
        public bool IsSliding { get; private set; }

        /// <summary>True while she stays low after a slide, under something too low to stand up in.</summary>
        public bool IsCrawling { get; private set; }

        /// <summary>-1 or +1: the way the slide goes.</summary>
        public int Direction { get; private set; } = 1;

        PlayerController2D controller;
        PlayerCombat combat;
        PlayerGuard guard;
        PlayerDash dash;
        Health health;
        bool downWasHeld;
        float timer;
        float speedFrom;
        float cooldownTimer;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out combat);
            TryGetComponent(out guard);
            TryGetComponent(out dash);
            TryGetComponent(out health);
            if (settings == null)
                Debug.LogError($"{name}: PlayerSlide has no PlayerSlideSettings assigned.", this);
        }

        void OnEnable()
        {
            if (dash != null) dash.DashStarted += StopSliding;
            if (combat != null)
            {
                combat.AttackStarted += OnAttack;
                combat.HeavyStarted += StopSliding;
            }
            if (health != null) health.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            if (dash != null) dash.DashStarted -= StopSliding;
            if (combat != null)
            {
                combat.AttackStarted -= OnAttack;
                combat.HeavyStarted -= StopSliding;
            }
            if (health != null) health.Damaged -= OnDamaged;
            IsSliding = IsCrawling = false;
            if (controller != null)
            {
                controller.SetLowBody(false);
                controller.JumpBlocked = false;
            }
        }

        void OnAttack(AttackDirection direction) => StopSliding();

        void OnDamaged(DamageInfo hit) => StopSliding();

        void FixedUpdate()
        {
            if (settings == null) return;
            float dt = Time.fixedDeltaTime;
            cooldownTimer -= dt;
            bool downHeld = controller.MoveInput.y <= -settings.downThreshold;
            bool downPressed = downHeld && !downWasHeld;
            downWasHeld = downHeld;

            if (IsSliding) Slide(dt);
            else if (IsCrawling) Crawl(dt);
            else if (downPressed && CanStart()) Begin();

            if (controller.LowBody) controller.JumpBlocked = !controller.CanStandUp();
        }

        bool CanStart()
        {
            if (!controller.IsGrounded || controller.IsControlLocked || controller.IsWalking || cooldownTimer > 0f) return false;
            if (combat != null && (combat.IsAttacking || combat.IsCharging)) return false;
            if (guard != null && guard.IsBlocking) return false;
            float inputX = controller.MoveInput.x;
            float speed = (controller.Velocity - controller.CarriedVelocity).x;
            return Mathf.Abs(inputX) >= controller.Settings.moveDeadzone
                   && Mathf.Sign(inputX) == Mathf.Sign(speed)
                   && Mathf.Abs(speed) >= settings.minRunShare * controller.Settings.maxRunSpeed;
        }

        void Begin()
        {
            float speed = (controller.Velocity - controller.CarriedVelocity).x;
            Direction = speed >= 0f ? 1 : -1;
            speedFrom = Mathf.Max(settings.startSpeed, Mathf.Abs(speed));
            timer = 0f;
            IsSliding = true;
            controller.Face(Direction);
            controller.SetLowBody(true, settings.lowHeight);
            SlideStarted?.Invoke();
            Slide(0f);
        }

        void Slide(float dt)
        {
            if (!controller.IsGrounded)
            {
                StopSliding(); // slid off a ledge, or jumped out
                return;
            }
            timer += dt;
            float t = Mathf.Clamp01(timer / settings.duration);
            float speed = Mathf.Lerp(speedFrom, settings.endSpeed, t);
            controller.ApplyRecoil(Direction * speed, Time.fixedDeltaTime * 1.5f);
            if (t >= 1f) StopSliding();
        }

        void Crawl(float dt)
        {
            if (controller.CanStandUp() || !controller.IsGrounded)
            {
                Stand();
                return;
            }
            float inputX = controller.MoveInput.x;
            int dir = Mathf.Abs(inputX) >= controller.Settings.moveDeadzone ? (int)Mathf.Sign(inputX) : 0;
            if (dir != 0) controller.Face(dir);
            if (!controller.IsControlLocked) controller.ApplyRecoil(dir * settings.crawlSpeed, Time.fixedDeltaTime * 1.5f);
        }

        /// <summary>Ends the slide: she stands up, or stays low and crawls if something is above her.</summary>
        public void StopSliding()
        {
            if (!IsSliding) return;
            IsSliding = false;
            cooldownTimer = settings != null ? settings.cooldown : 0f;
            if (controller.CanStandUp() || !controller.IsGrounded) Stand();
            else IsCrawling = true;
        }

        void Stand()
        {
            IsCrawling = false;
            controller.SetLowBody(false);
            controller.JumpBlocked = false;
            SlideEnded?.Invoke();
        }
    }
}
