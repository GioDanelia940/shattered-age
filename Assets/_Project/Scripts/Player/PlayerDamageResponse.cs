using System;
using System.Collections;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// What happens to the player when Health changes: knockback when hurt; on death, controls off, then
    /// respawn with full health. With a running GameSession and a room channel, the player is sent to the
    /// session's respawn room; otherwise (sandbox, tests) back to <see cref="RespawnPoint"/>.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class PlayerDamageResponse : MonoBehaviour
    {
        [Header("When hurt")]
        [Tooltip("Velocity applied away from the damage source (x) and upward (y).")]
        [SerializeField] Vector2 knockbackVelocity = new Vector2(7f, 7f);
        [Tooltip("Seconds the player can't steer or jump after being hit.")]
        [SerializeField, Min(0f)] float controlLockSeconds = 0.25f;

        [Header("Death")]
        [SerializeField, Min(0f)] float respawnDelay = 1f;
        [Tooltip("Used to respawn in the GameSession's respawn room. Leave empty in scenes without rooms.")]
        [SerializeField] RoomTransitionChannel roomTransitions;

        public event Action Respawned;

        /// <summary>Where the player comes back after dying when there's no room system. Defaults to the start position.</summary>
        public Vector2 RespawnPoint { get; set; }

        public RoomTransitionChannel RoomTransitions
        {
            get => roomTransitions;
            set => roomTransitions = value;
        }

        PlayerController2D controller;
        Health health;
        Rigidbody2D body;
        PlayerInputReader input;
        PlayerCombat combat;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            health = GetComponent<Health>();
            body = GetComponent<Rigidbody2D>();
            TryGetComponent(out input);
            TryGetComponent(out combat);
            RespawnPoint = transform.position;
        }

        void OnEnable()
        {
            health.Damaged += OnDamaged;
            health.Died += OnDied;
        }

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            health.Died -= OnDied;
        }

        void OnDamaged(DamageInfo hit)
        {
            if (health.IsDead) return; // death handles itself
            float away = hit.HorizontalDirectionFrom(body.position, -controller.FacingDirection);
            controller.ApplyKnockback(new Vector2(away * knockbackVelocity.x, knockbackVelocity.y), controlLockSeconds);
        }

        void OnDied() => StartCoroutine(RespawnRoutine());

        IEnumerator RespawnRoutine()
        {
            SetPlayable(false);
            yield return new WaitForSeconds(respawnDelay);

            GameSession session = GameSession.Current;
            if (roomTransitions != null && session != null && session.Respawn.IsValid)
            {
                roomTransitions.Raise(session.Respawn); // the RoomLoader freezes and places the player
            }
            else
            {
                body.position = RespawnPoint;
                transform.position = RespawnPoint;
            }
            health.ResetToFull();
            SetPlayable(true);
            Respawned?.Invoke();
        }

        void SetPlayable(bool playable)
        {
            body.linearVelocity = Vector2.zero;
            body.simulated = playable;
            controller.enabled = playable;
            if (input != null) input.enabled = playable;
            if (combat != null) combat.enabled = playable;
        }
    }
}
