using System;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Heal charges (docs/design/core-loop.md). <see cref="PressHeal"/> spends a charge: the player stands still for
    /// a moment, then heals. A hit during that cancels it and keeps the charge. Charges and health refill when the
    /// rested channel fires (resting, or dying). Driven by PlayerInputReader, tests or cutscenes.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class PlayerHealing : MonoBehaviour
    {
        [SerializeField] PlayerHealingSettings settings;
        [Tooltip("Raised when the player rests (or dies); refills health and charges.")]
        [SerializeField] EventChannel rested;

        public event Action HealStarted;
        public event Action Healed;
        public event Action HealCancelled;

        public PlayerHealingSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        /// <summary>Set before the component is enabled (tests, builders).</summary>
        public EventChannel Rested
        {
            get => rested;
            set => rested = value;
        }

        public int Charges { get; private set; }
        public int MaxCharges => settings != null ? settings.maxCharges : 0;
        public bool IsHealing { get; private set; }

        PlayerController2D controller;
        PlayerCombat combat;
        Health health;
        bool pressed;
        float timer;

        /// <summary>Request a heal. It starts on the next physics step if possible.</summary>
        public void PressHeal() => pressed = true;

        /// <summary>Refills the charges, and health unless dead (death refills it on respawn).</summary>
        public void RefillAll()
        {
            Charges = MaxCharges;
            if (!health.IsDead) health.ResetToFull();
        }

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            health = GetComponent<Health>();
            TryGetComponent(out combat);
            if (settings == null)
                Debug.LogError($"{name}: PlayerHealing has no PlayerHealingSettings assigned.", this);
            Charges = MaxCharges;
        }

        void OnEnable()
        {
            health.Damaged += OnDamaged;
            if (rested != null) rested.Raised += RefillAll;
        }

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            if (rested != null) rested.Raised -= RefillAll;
            pressed = false;
            if (IsHealing) Stop();
        }

        void FixedUpdate()
        {
            if (settings == null) return;

            if (IsHealing)
            {
                pressed = false;
                timer -= Time.fixedDeltaTime;
                if (timer <= 0f) Finish();
                return;
            }

            if (!pressed) return;
            pressed = false;
            if (CanStart()) Begin();
        }

        bool CanStart() =>
            Charges > 0
            && !health.IsDead
            && health.Current < health.Max
            && controller.IsGrounded
            && !controller.IsControlLocked
            && (combat == null || !combat.IsAttacking);

        void Begin()
        {
            IsHealing = true;
            timer = settings.useSeconds;
            controller.InputLocked = true;
            HealStarted?.Invoke();
        }

        void Finish()
        {
            Stop();
            Charges--;
            health.Heal(settings.healAmount);
            Healed?.Invoke();
        }

        void OnDamaged(DamageInfo hit)
        {
            if (!IsHealing) return;
            Stop();
            HealCancelled?.Invoke();
        }

        void Stop()
        {
            IsHealing = false;
            controller.InputLocked = false;
        }
    }
}
