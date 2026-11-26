using System;
using System.Collections.Generic;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    public enum AttackDirection { Forward, Up, Down }

    /// <summary>
    /// Melee attack: startup, active (hitbox out), recovery. Aims up when Up is held, down when Down is held
    /// in the air, otherwise forward. Each swing hits each target at most once. Charged attack: keep holding Attack
    /// (<see cref="AttackHeld"/>) after a swing and a charge builds; releasing a full charge swings a heavy forward
    /// hit (more damage and reach, tagged Heavy). The player moves slower while charging.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerCombat : MonoBehaviour
    {
        [SerializeField] PlayerCombatSettings settings;
        [Tooltip("Optional placeholder drawn over the hitbox while it is active (a 1x1-unit sprite).")]
        [SerializeField] SpriteRenderer slashVisual;
        [Tooltip("Optional placeholder shown while charging; it brightens when the charge is full.")]
        [SerializeField] SpriteRenderer chargeVisual;

        public event Action<AttackDirection> AttackStarted;
        public event Action<Health> HitLanded;
        /// <summary>A swing hit something that blocked it (armour): no damage, and the player bounces back.</summary>
        public event Action<Health> HitBlocked;
        public event Action HeavyStarted;

        /// <summary>Set each frame by whatever drives the player: is Attack held?</summary>
        public bool AttackHeld { get; set; }

        public bool IsCharging { get; private set; }
        public bool IsCharged => IsCharging && settings != null && chargeTimer >= settings.chargeSeconds;

        /// <summary>0 to 1 while charging.</summary>
        public float ChargeProgress => IsCharging && settings != null ? Mathf.Clamp01(chargeTimer / settings.chargeSeconds) : 0f;

        /// <summary>The current (or last) swing is a heavy one.</summary>
        public bool IsHeavy { get; private set; }

        public PlayerCombatSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public bool IsAttacking => phase != Phase.Idle;

        /// <summary>While true, new attacks can't start (the player is blocking).</summary>
        public bool Suppressed { get; set; }
        public bool IsHitboxActive => phase == Phase.Active;
        public AttackDirection CurrentDirection { get; private set; }

        enum Phase { Idle, Startup, Active, Recovery }

        PlayerController2D controller;
        Rigidbody2D body;
        Health ownHealth;
        readonly List<Collider2D> overlaps = new List<Collider2D>(8);
        readonly HashSet<Health> hitThisSwing = new HashSet<Health>();
        Phase phase;
        float phaseTimer;
        float bufferTimer;
        bool pressedSinceLastStep;
        int swingFacing = 1;
        float chargeTimer;

        /// <summary>Request an attack. Starts now if possible, or within the attack buffer window.</summary>
        public void PressAttack()
        {
            pressedSinceLastStep = true;
            if (settings != null) bufferTimer = settings.attackBufferTime;
        }

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            body = GetComponent<Rigidbody2D>();
            TryGetComponent(out ownHealth);
            if (slashVisual != null) slashVisual.enabled = false;
            if (settings == null)
                Debug.LogError($"{name}: PlayerCombat has no PlayerCombatSettings assigned.", this);
        }

        void OnDisable()
        {
            phase = Phase.Idle;
            bufferTimer = 0f;
            pressedSinceLastStep = false;
            AttackHeld = false;
            StopCharging();
            if (slashVisual != null) slashVisual.enabled = false;
        }

        void FixedUpdate()
        {
            if (settings == null) return;
            float dt = Time.fixedDeltaTime;

            bool wantsAttack = pressedSinceLastStep || bufferTimer > 0f;
            pressedSinceLastStep = false;
            bufferTimer -= dt;

            if (phase == Phase.Idle)
            {
                bool canAttack = !Suppressed && !controller.IsControlLocked && (ownHealth == null || !ownHealth.IsDead);
                if (wantsAttack && canAttack) Begin();
                else UpdateCharge(canAttack, dt);
            }
            else
            {
                phaseTimer -= dt;
                AdvancePhases();
            }

            if (phase == Phase.Active) DealHits();
            UpdateVisual();
        }

        /// <summary>Holding Attack while idle charges; letting go swings a heavy hit if the charge is full.</summary>
        void UpdateCharge(bool canAttack, float dt)
        {
            if (!canAttack)
            {
                StopCharging(); // blocked, knocked back, healing, dashing or dead
                return;
            }
            if (AttackHeld)
            {
                if (!IsCharging)
                {
                    IsCharging = true;
                    chargeTimer = 0f;
                    controller.AttackSpeedMultiplier = settings.chargeMoveMultiplier;
                }
                chargeTimer += dt;
                return;
            }
            if (!IsCharging) return;
            bool full = chargeTimer >= settings.chargeSeconds;
            StopCharging();
            if (full) BeginHeavy();
        }

        void StopCharging()
        {
            IsCharging = false;
            chargeTimer = 0f;
            if (controller != null) controller.AttackSpeedMultiplier = 1f;
            if (chargeVisual != null) chargeVisual.enabled = false;
        }

        void BeginHeavy()
        {
            bufferTimer = 0f;
            swingFacing = controller.FacingDirection;
            CurrentDirection = AttackDirection.Forward;
            IsHeavy = true;
            hitThisSwing.Clear();
            phase = Phase.Startup;
            phaseTimer = settings.heavyStartup;
            AdvancePhases();
            HeavyStarted?.Invoke();
            AttackStarted?.Invoke(CurrentDirection);
        }

        void Begin()
        {
            bufferTimer = 0f;
            StopCharging();
            IsHeavy = false;
            swingFacing = controller.FacingDirection;
            CurrentDirection = ChooseDirection();
            hitThisSwing.Clear();
            phase = Phase.Startup;
            phaseTimer = settings.startup;
            AdvancePhases(); // handles a startup of 0
            AttackStarted?.Invoke(CurrentDirection);
        }

        void AdvancePhases()
        {
            while (phase != Phase.Idle && phaseTimer <= 0f)
            {
                switch (phase)
                {
                    case Phase.Startup:
                        phase = Phase.Active;
                        phaseTimer += IsHeavy ? settings.heavyActive : settings.active;
                        break;
                    case Phase.Active:
                        phase = Phase.Recovery;
                        phaseTimer += IsHeavy ? settings.heavyRecovery : settings.recovery;
                        break;
                    default:
                        phase = Phase.Idle;
                        break;
                }
            }
        }

        AttackDirection ChooseDirection()
        {
            float y = controller.MoveInput.y;
            if (y >= settings.aimThreshold) return AttackDirection.Up;
            if (y <= -settings.aimThreshold && !controller.IsGrounded) return AttackDirection.Down;
            return AttackDirection.Forward;
        }

        void GetHitbox(out Vector2 offset, out Vector2 size)
        {
            switch (CurrentDirection)
            {
                case AttackDirection.Up:
                    offset = settings.upOffset;
                    size = settings.upSize;
                    break;
                case AttackDirection.Down:
                    offset = settings.downOffset;
                    size = settings.downSize;
                    break;
                default:
                    offset = settings.forwardOffset;
                    size = settings.forwardSize;
                    if (IsHeavy)
                    {
                        // Longer reach: the box grows forward from the same near edge.
                        float extra = size.x * (settings.heavyReachMultiplier - 1f);
                        size.x += extra;
                        offset.x += extra * 0.5f;
                    }
                    break;
            }
            offset.x *= swingFacing;
        }

        void DealHits()
        {
            GetHitbox(out Vector2 offset, out Vector2 size);
            var filter = new ContactFilter2D { useTriggers = true }; // projectiles are triggers on EnemyHitbox
            filter.SetLayerMask(settings.targetLayers);
            int count = Physics2D.OverlapBox(body.position + offset, size, 0f, filter, overlaps);

            for (int i = 0; i < count; i++)
            {
                Health target = CombatQueries.FindHealth(overlaps[i]);
                if (target == null || target == ownHealth || !hitThisSwing.Add(target)) continue;
                int damage = IsHeavy ? settings.heavyDamage : settings.damage;
                HitTags tags = IsHeavy ? HitTags.Heavy : CurrentDirection == AttackDirection.Down ? HitTags.FromAbove : HitTags.None;
                HitOutcome outcome = target.TakeHit(new DamageInfo(damage, body.position, gameObject, false, tags));
                if (outcome == HitOutcome.Blocked)
                {
                    HitBlocked?.Invoke(target);
                    if (CurrentDirection == AttackDirection.Forward && settings.blockedHitRecoil > 0f)
                        controller.ApplyRecoil(-swingFacing * settings.blockedHitRecoil, settings.recoilSeconds * 1.5f);
                    continue;
                }
                if (outcome != HitOutcome.Landed && outcome != HitOutcome.Chipped) continue;

                HitLanded?.Invoke(target);
                if (CurrentDirection == AttackDirection.Forward && settings.forwardHitRecoil > 0f)
                    controller.ApplyRecoil(-swingFacing * settings.forwardHitRecoil, settings.recoilSeconds);
            }
        }

        void UpdateVisual()
        {
            if (chargeVisual != null)
            {
                chargeVisual.enabled = IsCharging;
                if (IsCharging)
                {
                    float p = ChargeProgress;
                    chargeVisual.color = IsCharged ? new Color(1f, 1f, 0.75f, 0.9f) : new Color(1f, 0.85f, 0.35f, 0.25f + 0.4f * p);
                    chargeVisual.transform.localScale = Vector3.one * (0.8f + 0.6f * p);
                }
            }
            if (slashVisual == null) return;
            bool show = phase == Phase.Active;
            slashVisual.enabled = show;
            if (!show) return;

            GetHitbox(out Vector2 offset, out Vector2 size);
            Transform t = slashVisual.transform;
            t.localPosition = new Vector3(offset.x, offset.y, t.localPosition.z);
            t.localScale = new Vector3(size.x, size.y, 1f);
        }

        void OnDrawGizmosSelected()
        {
            if (settings == null) return;
            Vector3 feet = transform.position;
            int facing = Application.isPlaying && controller != null ? controller.FacingDirection : 1;
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(feet + new Vector3(settings.forwardOffset.x * facing, settings.forwardOffset.y), settings.forwardSize);
            Gizmos.DrawWireCube(feet + (Vector3)settings.upOffset, settings.upSize);
            Gizmos.DrawWireCube(feet + (Vector3)settings.downOffset, settings.downSize);
        }
    }
}
