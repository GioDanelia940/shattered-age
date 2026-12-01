using System;
using System.Collections.Generic;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Down slam (docs/design/abilities.md): in the air, plunge straight down at high speed. On landing, everything
    /// in the impact area on the target layers takes damage once (enemies; weak floors, which break), then the player
    /// recovers briefly. Needs the DownSlam ability. Drives PlayerController2D through its movement override.
    /// Intent: <see cref="PressSlam"/> (PlayerInputReader sends Down + Dash in the air here).
    /// </summary>
    [RequireComponent(typeof(PlayerController2D), typeof(PlayerAbilities))]
    [DisallowMultipleComponent]
    public sealed class PlayerDownSlam : MonoBehaviour, IHitboxSource
    {
        [SerializeField] PlayerDownSlamSettings settings;

        public event Action SlamStarted;
        /// <summary>Raised on landing with the number of things the impact hit.</summary>
        public event Action<int> SlamLanded;

        public PlayerDownSlamSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public bool IsSlamming { get; private set; }
        public bool IsRecovering => recoveryTimer > 0f;

        PlayerController2D controller;
        PlayerAbilities abilities;
        Health health;
        PlayerCombat combat;
        readonly List<Collider2D> overlaps = new List<Collider2D>(8);
        Rect lastImpact;
        float lastImpactTime = float.NegativeInfinity;
        const float ImpactShownSeconds = 0.2f; // the impact is one physics step: the overlay shows it a moment longer
        readonly HashSet<Health> hit = new HashSet<Health>();
        bool pressed;
        float bufferTimer;
        float plungeTimer;
        float recoveryTimer;
        bool lockedInput; // only release the controller's input lock if the slam set it

        /// <summary>Request a slam. It starts on the next physics step if possible (in the air), or within the buffer window.</summary>
        public void PressSlam()
        {
            pressed = true;
            if (settings != null) bufferTimer = settings.bufferSeconds;
        }

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            abilities = GetComponent<PlayerAbilities>();
            TryGetComponent(out health);
            TryGetComponent(out combat);
            if (settings == null)
                Debug.LogError($"{name}: PlayerDownSlam has no PlayerDownSlamSettings assigned.", this);
        }

        void OnEnable()
        {
            if (health != null) health.Damaged += OnDamaged;
        }

        void OnDisable()
        {
            if (health != null) health.Damaged -= OnDamaged;
            pressed = false;
            bufferTimer = 0f;
            if (IsSlamming) Cancel();
            EndRecovery();
        }

        void FixedUpdate()
        {
            if (settings == null) return;
            float dt = Time.fixedDeltaTime;

            if (IsSlamming)
            {
                pressed = false;
                plungeTimer += dt;
                if (controller.IsGrounded) Land();
                else if (plungeTimer >= settings.maxPlungeSeconds) Cancel();
                return;
            }

            if (recoveryTimer > 0f)
            {
                recoveryTimer -= dt;
                if (recoveryTimer <= dt * 0.5f) EndRecovery();
            }

            bool wantsSlam = pressed || bufferTimer > 0f;
            pressed = false;
            bufferTimer -= dt;
            if (wantsSlam && CanStart()) Begin();
        }

        bool CanStart() =>
            abilities.Has(AbilityId.DownSlam)
            && !controller.IsGrounded
            && !controller.IsControlLocked
            && (health == null || !health.IsDead)
            && (combat == null || !combat.IsAttacking);

        void Begin()
        {
            bufferTimer = 0f;
            IsSlamming = true;
            plungeTimer = 0f;
            controller.BeginOverride(new Vector2(0f, -settings.plungeSpeed));
            SlamStarted?.Invoke();
        }

        void Land()
        {
            IsSlamming = false;
            controller.EndOverride(Vector2.zero);
            int count = DealImpact();
            recoveryTimer = settings.recoverySeconds;
            if (recoveryTimer > 0f)
            {
                controller.InputLocked = true;
                lockedInput = true;
            }
            SlamLanded?.Invoke(count);
        }

        int DealImpact()
        {
            Vector2 feet = controller.transform.position;
            Vector2 size = settings.impactSize;
            Vector2 centre = feet + new Vector2(0f, size.y * 0.5f - 0.5f);
            var filter = new ContactFilter2D { useTriggers = true }; // an enemy's hurtbox may be a trigger (the Husk's, D24)
            filter.SetLayerMask(settings.targetLayers);
            int count = Physics2D.OverlapBox(centre, size, 0f, filter, overlaps);
            lastImpact = Hitboxes.Around(centre, size);
            lastImpactTime = Time.time;

            hit.Clear();
            for (int i = 0; i < count; i++)
            {
                Health target = CombatQueries.FindHealth(overlaps[i]);
                if (target == null || target == health || !hit.Add(target)) continue;
                if (target.TryTakeDamage(new DamageInfo(settings.damage, feet, gameObject, false, HitTags.Heavy | HitTags.FromAbove))
                    && target.TryGetComponent(out Posture posture))
                    posture.Add(settings.posture, gameObject);
            }
            return hit.Count;
        }

        /// <summary>Its impact's box, for a moment after it lands (the hitbox overlay).</summary>
        public void GetActiveHitboxes(List<Rect> boxes)
        {
            if (Time.time - lastImpactTime <= ImpactShownSeconds) boxes.Add(lastImpact);
        }

        void Cancel()
        {
            IsSlamming = false;
            controller.EndOverride(controller.Velocity);
        }

        void EndRecovery()
        {
            recoveryTimer = 0f;
            if (!lockedInput) return;
            lockedInput = false;
            controller.InputLocked = false;
        }

        void OnDamaged(DamageInfo damage)
        {
            if (IsSlamming) Cancel(); // knockback (or the hazard return) takes over
            if (recoveryTimer > 0f) EndRecovery();
        }
    }
}
