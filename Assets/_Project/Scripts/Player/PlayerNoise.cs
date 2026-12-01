using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// How far the player's noise carries, for enemies that hear (Core's <see cref="INoiseSource"/>; the user,
    /// 2026-12-02: "if you don't use slow walk, it should hear and turn around"). Running on the ground, dashing and
    /// landing are loud; walking (Ctrl, or a light stick tilt), standing still and moving through the air are silent.
    /// Reads the controller and the dash; changes nothing.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerNoise : MonoBehaviour, INoiseSource
    {
        [Tooltip("Running footsteps carry this far, units.")]
        [SerializeField, Min(0f)] float runRadius = 6f;
        [Tooltip("A dash carries this far, units.")]
        [SerializeField, Min(0f)] float dashRadius = 7f;
        [Tooltip("A landing carries this far, units, for landSeconds.")]
        [SerializeField, Min(0f)] float landRadius = 5f;
        [SerializeField, Min(0f)] float landSeconds = 0.3f;
        [Tooltip("Ground speed above which she counts as moving, units/s.")]
        [SerializeField, Min(0f)] float movingSpeed = 0.5f;

        PlayerController2D controller;
        PlayerDash dash;
        float landedUntil = float.NegativeInfinity;

        public float NoiseRadius
        {
            get
            {
                float radius = 0f;
                if (dash != null && dash.IsDashing) radius = dashRadius;
                if (Time.time < landedUntil) radius = Mathf.Max(radius, landRadius);
                bool running = controller.IsGrounded && Mathf.Abs(controller.Velocity.x) > movingSpeed && !controller.IsWalking;
                if (running) radius = Mathf.Max(radius, runRadius);
                return radius;
            }
        }

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out dash);
        }

        void OnEnable() => controller.Landed += OnLanded;

        void OnDisable() => controller.Landed -= OnLanded;

        void OnLanded() => landedUntil = Time.time + landSeconds;
    }
}
