using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Crouch and look up (2026-11-30): standing still on the ground, holding Down crouches and holding Up looks up
    /// (PlayerController2D.MoveInput.y, so Down + Jump and the aimed attacks keep working). After a short hold it asks
    /// the camera to pan the same way (<see cref="ICameraPan"/>, applied by Core's CameraPan from where the camera
    /// really is), and the pan eases back when she stops. Moving, jumping, attacking, charging, blocking, healing or
    /// being knocked about ends it. Crouching is a pose only: her collider doesn't change.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerLook : MonoBehaviour, ICameraPan
    {
        [Tooltip("Stick or key value on the vertical axis past which Up or Down counts as held.")]
        [SerializeField, Range(0.1f, 1f)] float threshold = 0.5f;
        [Tooltip("Seconds Up or Down must be held before the camera starts to pan.")]
        [SerializeField, Min(0f)] float panDelay = 0.35f;
        [Tooltip("How far the camera pans down while crouching, units.")]
        [SerializeField, Min(0f)] float downDistance = 4f;
        [Tooltip("How far the camera pans up while looking up, units.")]
        [SerializeField, Min(0f)] float upDistance = 4f;
        [Tooltip("How fast the pan moves, units per second (out and back).")]
        [SerializeField, Min(0.1f)] float panSpeed = 10f;

        public bool IsCrouching { get; private set; }
        public bool IsLookingUp { get; private set; }

        /// <summary>The pan asked of the camera, units (negative while crouching).</summary>
        public float PanOffset { get; private set; }

        public Vector2 CameraPan => new Vector2(0f, PanOffset);

        public float PanDelay => panDelay;
        public float DownDistance => downDistance;
        public float UpDistance => upDistance;

        PlayerController2D controller;
        PlayerCombat combat;
        PlayerGuard guard;
        float heldSeconds;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out combat);
            TryGetComponent(out guard);
        }

        void OnDisable()
        {
            IsCrouching = IsLookingUp = false;
            heldSeconds = 0f;
            PanOffset = 0f;
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            Vector2 input = controller.MoveInput;
            bool still = Mathf.Abs(input.x) < controller.Settings.moveDeadzone
                         && Mathf.Abs((controller.Velocity - controller.CarriedVelocity).x) < 0.5f;
            bool busy = controller.IsControlLocked
                        || (combat != null && (combat.IsAttacking || combat.IsCharging))
                        || (guard != null && guard.IsBlocking);
            bool can = controller.IsGrounded && still && !busy;
            bool down = can && input.y <= -threshold;
            bool up = can && input.y >= threshold;

            if (down != IsCrouching || up != IsLookingUp) heldSeconds = 0f;
            IsCrouching = down;
            IsLookingUp = up;
            heldSeconds = down || up ? heldSeconds + dt : 0f;

            float goal = 0f;
            if (heldSeconds >= panDelay) goal = down ? -downDistance : up ? upDistance : 0f;
            PanOffset = Mathf.MoveTowards(PanOffset, goal, panSpeed * dt);
        }
    }
}
