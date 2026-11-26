using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Side-view movement: run, jump, variable jump height, coyote time and jump buffering.
    /// It does not read devices itself. Whatever drives it (PlayerInputReader, tests, cutscenes)
    /// sets <see cref="MoveInput"/> and <see cref="JumpHeld"/> and calls <see cref="PressJump"/>.
    /// </summary>
    [RequireComponent(typeof(Rigidbody2D), typeof(CapsuleCollider2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerController2D : MonoBehaviour
    {
        [SerializeField] PlayerMovementSettings settings;
        [Tooltip("Child holding the visuals. It is mirrored when the player turns around.")]
        [SerializeField] Transform visual;

        public event Action Jumped;
        public event Action Landed;

        public PlayerMovementSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public Vector2 MoveInput { get; set; }
        public bool JumpHeld { get; set; }
        public bool IsGrounded { get; private set; }
        public int FacingDirection { get; private set; } = 1;
        public Vector2 Velocity => body.linearVelocity;

        Rigidbody2D body;
        CapsuleCollider2D bodyCollider;
        readonly List<RaycastHit2D> groundHits = new List<RaycastHit2D>(4);
        float coyoteTimer;
        float jumpBufferTimer;
        bool jumpPressedSinceLastStep;
        bool jumpRising; // going up from a jump and still allowed to cut it short
        float controlLockTimer;    // knockback: move and jump input ignored
        float horizontalLockTimer; // recoil: only move input ignored

        /// <summary>
        /// While true, move and jump intent are ignored (the player slows to a stop) and attacks can't start.
        /// Set by actions that root the player, such as healing.
        /// </summary>
        public bool InputLocked { get; set; }

        /// <summary>True while knockback, <see cref="InputLocked"/> or a movement override is overriding player control.</summary>
        public bool IsControlLocked => controlLockTimer > 0f || InputLocked || IsOverridden;

        /// <summary>True while a movement ability (dash, slam) drives the body.</summary>
        public bool IsOverridden { get; private set; }

        Vector2 overrideVelocity;

        /// <summary>
        /// Lets a movement ability (dash, slam) drive the body: it moves at <paramref name="velocity"/> every physics
        /// step with no gravity, move input is ignored, and attacks can't start. A jump pressed meanwhile stays
        /// buffered until the override ends. Grounding and <see cref="Landed"/> keep updating.
        /// </summary>
        public void BeginOverride(Vector2 velocity)
        {
            IsOverridden = true;
            overrideVelocity = velocity;
            jumpRising = false;
            body.linearVelocity = velocity;
        }

        /// <summary>Hands control back, leaving the body moving at <paramref name="exitVelocity"/>.</summary>
        public void EndOverride(Vector2 exitVelocity)
        {
            if (!IsOverridden) return;
            IsOverridden = false;
            body.linearVelocity = exitVelocity;
        }

        /// <summary>Turns to face left (-1) or right (+1).</summary>
        public void Face(int direction) => SetFacing(direction >= 0 ? 1 : -1);

        /// <summary>Request a jump. It happens now if possible, or within the jump buffer window.</summary>
        public void PressJump()
        {
            jumpPressedSinceLastStep = true;
            if (settings != null) jumpBufferTimer = settings.jumpBufferTime;
        }

        /// <summary>Sets velocity (e.g. when hurt) and ignores move and jump input for a moment.</summary>
        public void ApplyKnockback(Vector2 velocity, float controlLockSeconds)
        {
            body.linearVelocity = velocity;
            controlLockTimer = Mathf.Max(controlLockTimer, controlLockSeconds);
            jumpRising = false;
            jumpBufferTimer = 0f;
        }

        /// <summary>Sets horizontal speed only (e.g. pushed back by your own attack) and briefly ignores move input.</summary>
        public void ApplyRecoil(float horizontalSpeed, float seconds)
        {
            Vector2 v = body.linearVelocity;
            v.x = horizontalSpeed;
            body.linearVelocity = v;
            horizontalLockTimer = Mathf.Max(horizontalLockTimer, seconds);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CapsuleCollider2D>();

            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            // Without zero friction the player sticks to walls while pushing into them mid-air.
            if (bodyCollider.sharedMaterial == null)
                bodyCollider.sharedMaterial = new PhysicsMaterial2D("PlayerRuntimeNoFriction") { friction = 0f, bounciness = 0f };

            if (settings == null)
                Debug.LogError($"{name}: PlayerController2D has no PlayerMovementSettings assigned.", this);
        }

        void FixedUpdate()
        {
            if (settings == null) return;

            float dt = Time.fixedDeltaTime;
            Vector2 v = body.linearVelocity;
            controlLockTimer -= dt;
            horizontalLockTimer -= dt;

            if (IsOverridden)
            {
                UpdateGrounded(overrideVelocity, dt);
                jumpPressedSinceLastStep = false; // PressJump already started the buffer; it waits for the override to end
                body.gravityScale = 0f;
                body.linearVelocity = overrideVelocity;
                return;
            }

            UpdateGrounded(v, dt);
            v.x = ComputeHorizontalVelocity(v.x, dt);
            v.y = ComputeVerticalVelocity(v.y, dt);

            float gravity = settings.Gravity * (v.y < 0f ? settings.fallGravityMultiplier : 1f);
            body.gravityScale = gravity / Mathf.Max(0.0001f, Mathf.Abs(Physics2D.gravity.y));
            body.linearVelocity = v;
        }

        void UpdateGrounded(Vector2 v, float dt)
        {
            bool wasGrounded = IsGrounded;
            // Moving upward never counts as grounded; this stops a jump from "landing" on its first frame.
            IsGrounded = v.y <= 0.01f && CheckGround();

            if (IsGrounded)
            {
                coyoteTimer = settings.coyoteTime;
                jumpRising = false;
                if (!wasGrounded) Landed?.Invoke();
            }
            else
            {
                coyoteTimer -= dt;
            }
        }

        float ComputeHorizontalVelocity(float vx, float dt)
        {
            if (controlLockTimer > 0f || horizontalLockTimer > 0f) return vx;

            float inputX = !InputLocked && Mathf.Abs(MoveInput.x) >= settings.moveDeadzone ? Mathf.Sign(MoveInput.x) : 0f;
            if (inputX != 0f) SetFacing(inputX > 0f ? 1 : -1);

            float accel = IsGrounded ? settings.groundAcceleration : settings.airAcceleration;
            float decel = IsGrounded ? settings.groundDeceleration : settings.airDeceleration;
            bool turningAround = inputX != 0f && Mathf.Abs(vx) > 0.01f && Mathf.Sign(vx) != inputX;
            float rate = inputX == 0f || turningAround ? decel : accel;

            return Mathf.MoveTowards(vx, inputX * settings.maxRunSpeed, rate * dt);
        }

        float ComputeVerticalVelocity(float vy, float dt)
        {
            bool wantsJump = jumpPressedSinceLastStep || jumpBufferTimer > 0f;
            jumpPressedSinceLastStep = false;

            if (wantsJump && !IsControlLocked && (IsGrounded || coyoteTimer > 0f))
            {
                vy = settings.JumpVelocity;
                IsGrounded = false;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
                jumpRising = true;
                Jumped?.Invoke();
            }
            else
            {
                jumpBufferTimer -= dt;
            }

            if (jumpRising)
            {
                if (vy <= 0f)
                {
                    jumpRising = false;
                }
                else if (!JumpHeld)
                {
                    vy *= settings.jumpCutMultiplier;
                    jumpRising = false;
                }
            }

            return Mathf.Max(vy, -settings.maxFallSpeed);
        }

        bool CheckGround()
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(settings.groundLayers);
            filter.SetNormalAngle(90f - settings.maxGroundAngle, 90f + settings.maxGroundAngle);
            return bodyCollider.Cast(Vector2.down, filter, groundHits, settings.groundCheckDistance) > 0;
        }

        void SetFacing(int direction)
        {
            if (direction == FacingDirection) return;
            FacingDirection = direction;
            if (visual == null) return;

            Vector3 scale = visual.localScale;
            scale.x = Mathf.Abs(scale.x) * direction;
            visual.localScale = scale;
        }
    }
}
