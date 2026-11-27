using System;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// The ranged attack (docs/design/combat.md): a straight <see cref="Projectile"/> fired the way the player faces,
    /// paid from a meter that melee hits fill. Resting doesn't refill it. Intent: <see cref="PressShoot"/>
    /// (PlayerInputReader, tests).
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerRanged : MonoBehaviour
    {
        [SerializeField] PlayerRangedSettings settings;
        [Tooltip("The shot to fire (a prefab or an inactive template), on the PlayerHitbox layer.")]
        [SerializeField] Projectile shotPrefab;

        public event Action<Projectile> Fired;

        public PlayerRangedSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public Projectile ShotPrefab
        {
            get => shotPrefab;
            set => shotPrefab = value;
        }

        /// <summary>0 to 1.</summary>
        public float Meter { get; private set; }

        /// <summary>Whole shots the meter can pay for now.</summary>
        public int ShotsAvailable => settings != null ? Mathf.FloorToInt(Meter / settings.meterPerShot + 0.0001f) : 0;

        public int ShotsMax => settings != null ? Mathf.FloorToInt(1f / settings.meterPerShot + 0.0001f) : 0;

        PlayerController2D controller;
        PlayerCombat combat;
        Health health;
        bool pressed;
        float cooldownTimer;

        /// <summary>Request a shot. It fires on the next physics step if the meter can pay and the player is free.</summary>
        public void PressShoot() => pressed = true;

        /// <summary>Adds to the meter (melee hits do this; tests and debug may too).</summary>
        public void AddMeter(float amount) => Meter = Mathf.Clamp01(Meter + amount);

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out combat);
            TryGetComponent(out health);
            if (settings == null)
                Debug.LogError($"{name}: PlayerRanged has no PlayerRangedSettings assigned.", this);
        }

        void OnEnable()
        {
            if (combat != null) combat.HitLanded += OnMeleeHit;
        }

        void OnDisable()
        {
            if (combat != null) combat.HitLanded -= OnMeleeHit;
            pressed = false;
        }

        void OnMeleeHit(Health target)
        {
            if (settings == null) return;
            WeaponDefinition weapon = combat != null ? combat.Weapon : null;
            AddMeter(settings.meterPerHit * (weapon != null ? weapon.meterGainMultiplier : 1f)); // twin daggers: x2
        }

        void FixedUpdate()
        {
            if (settings == null) return;
            cooldownTimer -= Time.fixedDeltaTime;
            if (!pressed) return;
            pressed = false;
            if (CanShoot()) Shoot();
        }

        bool CanShoot() =>
            shotPrefab != null
            && cooldownTimer <= 0f
            && Meter + 0.0001f >= settings.meterPerShot
            && !controller.IsControlLocked
            && (health == null || !health.IsDead)
            && (combat == null || !combat.IsAttacking);

        void Shoot()
        {
            int facing = controller.FacingDirection;
            Vector2 muzzle = (Vector2)transform.position + new Vector2(settings.muzzleOffset.x * facing, settings.muzzleOffset.y);
            Projectile shot = Instantiate(shotPrefab, muzzle, Quaternion.identity);
            shot.gameObject.SetActive(true);
            shot.Launch(new Vector2(facing * settings.shotSpeed, 0f), gameObject, settings.targetLayers, settings.blockingLayers);
            Meter = Mathf.Max(0f, Meter - settings.meterPerShot);
            cooldownTimer = settings.cooldown;
            Fired?.Invoke(shot);
        }
    }
}
