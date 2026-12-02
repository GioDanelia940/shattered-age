using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// All tunable movement numbers in one asset. Edit it in the Inspector; changes apply
    /// immediately, even in Play mode, so you can tune feel while playing.
    /// </summary>
    [CreateAssetMenu(menuName = "Shattered Age/Player/Movement Settings", fileName = "PlayerMovementSettings")]
    public sealed class PlayerMovementSettings : ScriptableObject
    {
        [Header("Run")]
        [Tooltip("Top horizontal speed, in units per second.")]
        [Min(0f)] public float maxRunSpeed = 7.2f; // 9 until 2026-11-29: the user found her too fast with the new art
        [Tooltip("Speed gained per second on the ground.")]
        [Min(0f)] public float groundAcceleration = 90f;
        [Tooltip("Speed lost per second on the ground when releasing or turning around.")]
        [Min(0f)] public float groundDeceleration = 120f;
        [Min(0f)] public float airAcceleration = 60f;
        [Min(0f)] public float airDeceleration = 45f;
        [Tooltip("Stick values below this count as no input. Past it she walks (a light tilt) or runs at full speed.")]
        [Range(0f, 1f)] public float moveDeadzone = 0.25f;

        [Header("Walk")]
        [Tooltip("Top speed while walking (Walk held, Ctrl, or the stick tilted only a little), units per second.")]
        [Min(0f)] public float walkSpeed = 2f;
        [Tooltip("A stick tilted past the deadzone but less than this walks; further runs.")]
        [Range(0f, 1f)] public float walkTiltThreshold = 0.6f;

        [Header("Jump")]
        [Tooltip("Height of a full jump (button held), in units. The player is about 2 units tall.")]
        [Min(0.1f)] public float jumpHeight = 3.2f;
        [Tooltip("Seconds from take-off to the top of a full jump. Lower = snappier, heavier-feeling jump.")]
        [Min(0.05f)] public float timeToJumpApex = 0.38f;
        [Tooltip("Upward speed is multiplied by this when jump is released early. Lower = shorter short-hops.")]
        [Range(0f, 1f)] public float jumpCutMultiplier = 0.45f;
        [Tooltip("Gravity multiplier while falling. Higher = less floaty landings.")]
        [Min(1f)] public float fallGravityMultiplier = 1.8f;
        [Min(0f)] public float maxFallSpeed = 24f;

        [Header("Forgiveness")]
        [Tooltip("Seconds after running off a ledge during which jump still works (coyote time).")]
        [Min(0f)] public float coyoteTime = 0.1f;
        [Tooltip("Seconds a jump press is remembered before landing (jump buffer).")]
        [Min(0f)] public float jumpBufferTime = 0.12f;

        [Header("Ground Detection")]
        [Tooltip("Layers the player can stand on.")]
        public LayerMask groundLayers;
        [Min(0.001f)] public float groundCheckDistance = 0.06f;
        [Tooltip("Steepest surface (degrees) that still counts as ground: she walks and stands on slopes up to this; steeper ones she slides down.")]
        [Range(0f, 89f)] public float maxGroundAngle = 50f;
        [Tooltip("Units: while walking, she stays on ground that drops away by up to this (over a slope's crest, down a slope or a small step) instead of hopping off it. A bigger drop is a ledge: she falls.")]
        [Min(0f)] public float groundSnapDistance = 0.35f;

        [Header("Jump-through floors")]
        [Tooltip("Layers of one-way floors (also in Ground Layers): jumped up through from below, dropped through with Down + Jump.")]
        public LayerMask oneWayLayers;
        [Tooltip("How far Down must be held (0-1) for Jump to drop through a one-way floor instead of jumping.")]
        [Range(0f, 1f)] public float dropThroughInput = 0.5f;
        [Tooltip("Speed, units/s, the player starts falling at when dropping through.")]
        [Min(0f)] public float dropThroughSpeed = 2f;
        [Tooltip("Seconds the floor is ignored before it can be stood on again (longer if still inside it).")]
        [Min(0f)] public float dropThroughSeconds = 0.25f;

        [Header("Wall Jump (needs the WallJump ability)")]
        [Tooltip("Seconds the player hangs still after sticking to a wall, before sliding down.")]
        [Min(0f)] public float wallStickTime = 0.12f;
        [Tooltip("Fastest slide down a wall, in units/s. No need to hold toward the wall.")]
        [Min(0f)] public float wallSlideMaxSpeed = 3f;
        [Tooltip("Seconds of pressing away from the wall before letting go of it.")]
        [Min(0f)] public float wallDetachTime = 0.12f;
        [Tooltip("Seconds after letting go or kicking off before a wall can be grabbed again.")]
        [Min(0f)] public float wallRegrabCooldown = 0.15f;
        [Tooltip("Speed away from the wall when kicking off, units/s. The upward speed is a full jump's.")]
        [Min(0f)] public float wallJumpSpeed = 9f;
        [Tooltip("Seconds after a kick-off during which move input is ignored. Longer = a single wall is harder to climb (steering back takes longer).")]
        [Min(0f)] public float wallJumpSteeringLock = 0.1f;
        [Tooltip("Seconds after leaving a wall during which a wall jump still works.")]
        [Min(0f)] public float wallCoyoteTime = 0.1f;
        [Tooltip("How far beside the body a wall is detected, in units.")]
        [Min(0.01f)] public float wallCheckDistance = 0.08f;

        [Header("Double Jump (needs the DoubleJump ability)")]
        [Tooltip("Extra jumps per time in the air. Refilled on landing and on touching a wall the player can use.")]
        [Min(0)] public int airJumps = 1;
        [Tooltip("Air jump take-off speed as a fraction of the ground jump's. 1 = full height.")]
        [Range(0.3f, 1.5f)] public float airJumpVelocityMultiplier = 1f;

        /// <summary>Rising gravity (units/s²) derived from jump height and time to apex.</summary>
        public float Gravity => 2f * jumpHeight / (timeToJumpApex * timeToJumpApex);

        /// <summary>Take-off speed needed to reach <see cref="jumpHeight"/>.</summary>
        public float JumpVelocity => Gravity * timeToJumpApex;
    }
}
