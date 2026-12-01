using System;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Block and perfect block (docs/design/combat.md; the perfect block is off unless the settings'
    /// <see cref="PlayerGuardSettings.perfectBlock"/> is on, since 2026-12-02). Holding Parry (<see cref="ParryHeld"/>) blocks hits from the
    /// front: damage is reduced, the player is pushed back, moves at reduced speed (keeping her facing, so moving away
    /// steps back), and can't attack. Pressing Parry
    /// (<see cref="PressParry"/>) just before a front hit blocks it perfectly: no damage, the attacker's
    /// <see cref="Posture"/> takes a big hit (an attacker without one is stunned and takes extra damage), and shots fly
    /// back. Normal blocks fill her guard meter (<see cref="GuardMeter"/>); full, her guard breaks: she's staggered and
    /// can't block for a moment. Hits from behind and hazards aren't guarded. Hooks into <see cref="Health.Guard"/>.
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
        public event Action GuardBroken;

        public PlayerGuardSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        /// <summary>Set each frame by whatever drives the player: is Parry held?</summary>
        public bool ParryHeld { get; set; }

        public bool IsBlocking { get; private set; }

        /// <summary>Her guard meter, 0 to <see cref="GuardMax"/>: blocked damage that hasn't drained yet.</summary>
        public float GuardMeter { get; private set; }
        public float GuardMax => settings != null ? settings.guardMax : 1f;
        public bool IsGuardBroken => Time.time < guardBrokenUntil;

        PlayerController2D controller;
        PlayerCombat combat;
        Health health;
        Rigidbody2D body;
        float lastPressTime = float.NegativeInfinity;
        float parryFlashUntil = float.NegativeInfinity;
        float lastBlockTime = float.NegativeInfinity;
        float guardBrokenUntil = float.NegativeInfinity;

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
                            && !IsGuardBroken && (combat == null || !combat.IsAttacking);
            SetBlocking(canBlock);

            // The guard meter drains once she hasn't blocked a hit for a while.
            if (settings != null && GuardMeter > 0f && !IsGuardBroken && Time.time - lastBlockTime >= settings.guardRecoverDelay)
                GuardMeter = Mathf.Max(0f, GuardMeter - settings.guardRecoverPerSecond * Time.fixedDeltaTime);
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
            controller.FacingHeld = blocking && settings != null && settings.keepFacingWhileBlocking;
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
            if (settings.perfectBlock && Time.time - lastPressTime <= window)
            {
                lastPressTime = float.NegativeInfinity; // one press, one perfect block
                BreakAttackersPosture(hit.Source);
                health.MakeInvulnerable(settings.guardInvulnerableSeconds);
                parryFlashUntil = Time.time + 0.15f;
                Parried?.Invoke(hit);
                return GuardResult.Parry;
            }

            if (!IsBlocking) return GuardResult.None;
            controller.ApplyRecoil(-controller.FacingDirection * settings.blockPushback, 0.1f);
            health.MakeInvulnerable(settings.guardInvulnerableSeconds);
            Blocked?.Invoke(hit);
            bool fullBlock = weapon != null && weapon.blockStopsAllDamage; // no weapon has this trait since the shield went
            GuardResult result = GuardResult.Block(fullBlock ? 0 : hit.Amount - settings.blockDamageReduction);
            FillGuard(hit.Amount);
            return result;
        }

        /// <summary>A normal block fills her guard meter by the hit's damage; full, her guard breaks.</summary>
        void FillGuard(int damage)
        {
            lastBlockTime = Time.time;
            GuardMeter = Mathf.Min(settings.guardMax, GuardMeter + Mathf.Max(1, damage));
            if (GuardMeter < settings.guardMax) return;
            GuardMeter = 0f;
            guardBrokenUntil = Time.time + settings.guardBreakSeconds;
            SetBlocking(false);
            controller.ApplyKnockback(new Vector2(-controller.FacingDirection * settings.blockPushback, 0f), settings.guardBreakSeconds);
            GuardBroken?.Invoke();
        }

        /// <summary>A perfect block hits the attacker's posture; one without posture is stunned outright.</summary>
        void BreakAttackersPosture(GameObject attacker)
        {
            if (attacker == null) return;
            if (attacker.TryGetComponent(out Posture posture))
            {
                posture.Add(settings.perfectBlockPosture, gameObject);
                return;
            }
            foreach (IParryable parryable in attacker.GetComponents<IParryable>())
                parryable.OnParried(gameObject, settings.parryStunSeconds);
            if (attacker.TryGetComponent(out Health attackerHealth))
                attackerHealth.MakeVulnerable(settings.parryStunSeconds, settings.stunnedDamageMultiplier);
        }
    }
}
