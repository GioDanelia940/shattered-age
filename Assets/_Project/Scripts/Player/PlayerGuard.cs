using System;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Block and perfect parry (docs/design/combat.md). Holding Parry (<see cref="ParryHeld"/>) blocks hits from the
    /// front: damage is reduced, the player is pushed back, moves at reduced speed and can't attack. Pressing Parry
    /// (<see cref="PressParry"/>) just before a front hit parries it: no damage, the attacker is stunned and takes
    /// extra damage, and shots fly back. Hits from behind and hazards aren't guarded. Hooks into
    /// <see cref="Health.Guard"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class PlayerGuard : MonoBehaviour
    {
        [SerializeField] PlayerGuardSettings settings;
        [Tooltip("Optional: shown while blocking, flashing on a parry (placeholder).")]
        [SerializeField] SpriteRenderer guardVisual;

        public event Action<DamageInfo> Blocked;
        public event Action<DamageInfo> Parried;

        public PlayerGuardSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        /// <summary>Set each frame by whatever drives the player: is Parry held?</summary>
        public bool ParryHeld { get; set; }

        public bool IsBlocking { get; private set; }

        PlayerController2D controller;
        PlayerCombat combat;
        Health health;
        Rigidbody2D body;
        float lastPressTime = float.NegativeInfinity;
        float parryFlashUntil = float.NegativeInfinity;

        /// <summary>Parry was pressed now: a front hit within the parry window is parried.</summary>
        public void PressParry() => lastPressTime = Time.time;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            health = GetComponent<Health>();
            body = GetComponent<Rigidbody2D>();
            TryGetComponent(out combat);
            if (settings == null)
                Debug.LogError($"{name}: PlayerGuard has no PlayerGuardSettings assigned.", this);
        }

        void OnEnable() => health.Guard = OnHit;

        void OnDisable()
        {
            if (health.Guard == OnHit) health.Guard = null;
            SetBlocking(false);
            ParryHeld = false;
            if (guardVisual != null) guardVisual.enabled = false;
        }

        void FixedUpdate()
        {
            bool canBlock = settings != null && ParryHeld && !health.IsDead && !controller.IsControlLocked
                            && (combat == null || !combat.IsAttacking);
            SetBlocking(canBlock);
        }

        void LateUpdate()
        {
            if (guardVisual == null) return;
            bool flashing = Time.time < parryFlashUntil;
            guardVisual.enabled = IsBlocking || flashing;
            guardVisual.color = flashing ? Color.white : new Color(0.55f, 0.8f, 1f, 0.8f);
        }

        void SetBlocking(bool blocking)
        {
            if (IsBlocking == blocking) return;
            IsBlocking = blocking;
            controller.SpeedMultiplier = blocking && settings != null ? settings.blockMoveMultiplier : 1f;
            if (combat != null) combat.Suppressed = blocking;
        }

        GuardResult OnHit(DamageInfo hit)
        {
            if (settings == null || health.IsDead || controller.IsOverridden) return GuardResult.None;

            float dx = hit.SourcePosition.x - body.position.x;
            bool fromFront = Mathf.Abs(dx) < 0.05f || (dx > 0f ? 1 : -1) == controller.FacingDirection;
            if (!fromFront) return GuardResult.None;

            WeaponDefinition weapon = combat != null ? combat.Weapon : null;
            float window = settings.parryWindow + (weapon != null ? weapon.parryWindowBonus : 0f);
            if (Time.time - lastPressTime <= window)
            {
                lastPressTime = float.NegativeInfinity; // one press, one parry
                StunAttacker(hit.Source);
                health.MakeInvulnerable(settings.guardInvulnerableSeconds);
                parryFlashUntil = Time.time + 0.15f;
                Parried?.Invoke(hit);
                return GuardResult.Parry;
            }

            if (!IsBlocking) return GuardResult.None;
            controller.ApplyRecoil(-controller.FacingDirection * settings.blockPushback, 0.1f);
            health.MakeInvulnerable(settings.guardInvulnerableSeconds);
            Blocked?.Invoke(hit);
            bool shield = weapon != null && weapon.blockStopsAllDamage; // the sword and shield's trait
            return GuardResult.Block(shield ? 0 : hit.Amount - settings.blockDamageReduction);
        }

        void StunAttacker(GameObject attacker)
        {
            if (attacker == null) return;
            foreach (IParryable parryable in attacker.GetComponents<IParryable>())
                parryable.OnParried(gameObject, settings.parryStunSeconds);
            if (attacker.TryGetComponent(out Health attackerHealth))
                attackerHealth.MakeVulnerable(settings.parryStunSeconds, settings.stunnedDamageMultiplier);
        }
    }
}
