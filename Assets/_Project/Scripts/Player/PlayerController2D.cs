using System;
using System.Collections.Generic;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Side-view movement: run, jump, variable jump height, coyote time and jump buffering, plus the jump-family
    /// abilities when <see cref="PlayerAbilities"/> has them. Wall jump: touching a wall in the air sticks to it
    /// (a short hang, then a slide down, no need to hold toward it; pressing away lets go), and Jump kicks off it.
    /// Zigzagging between two walls climbs fast; a single wall can be climbed by steering straight back after each
    /// kick, which is slower. Double jump: one more jump in the air. A jump press picks, in order: ground jump (or
    /// coyote), wall jump, air jump. Slopes up to the settings' steepest ground angle are walked on: her speed runs
    /// along the surface, she stands still on them without sliding, and she sticks to the ground over a slope's crest
    /// or down a small step instead of hopping off it. Jump-through stairs (a one-way slope) are walked past while she's
    /// on other ground: where stairs meet a floor she keeps to the floor, and jumps onto them to take them (the user,
    /// 2026-12-02). It does not read devices itself. Whatever drives it
    /// (PlayerInputReader, tests, cutscenes) sets <see cref="MoveInput"/> and <see cref="JumpHeld"/> and calls
    /// <see cref="PressJump"/>.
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
        public event Action WallJumped;
        public event Action AirJumped;
        /// <summary>
        /// A bounce sent her up (<see cref="Bounce"/>). It counts as a fresh jump from the ground: her air jumps are back,
        /// and other air moves listen to this to come back too (the air dash; the attack gives back its own air combo).
        /// </summary>
        public event Action Bounced;

        public PlayerMovementSettings Settings
        {
            get => settings;
            set => settings = value;
        }

        public Vector2 MoveInput { get; set; }

        /// <summary>Intent: walk instead of run (Ctrl). A light stick tilt walks too, see <see cref="IsWalking"/>.</summary>
        public bool WalkHeld { get; set; }

        /// <summary>
        /// Moving at walking pace: there's move input, and either <see cref="WalkHeld"/> or the stick is tilted less
        /// than the settings' walk threshold. Running is the default.
        /// </summary>
        public bool IsWalking
        {
            get
            {
                float x = Mathf.Abs(MoveInput.x);
                if (settings == null || InputLocked || x < settings.moveDeadzone) return false;
                return WalkHeld || x < settings.walkTiltThreshold;
            }
        }
        public bool JumpHeld { get; set; }
        public bool IsGrounded { get; private set; }

        /// <summary>The surface normal of the ground underfoot (straight up on flat ground and in the air).</summary>
        public Vector2 GroundNormal { get; private set; } = Vector2.up;

        /// <summary>Standing or moving on a slope (ground tilted more than about a degree).</summary>
        public bool IsOnSlope => IsGrounded && GroundNormal.y < FlatGroundNormalY;
        public int FacingDirection { get; private set; } = 1;
        public Vector2 Velocity => body.linearVelocity;

        /// <summary>-1 or +1: the side of the wall the player is stuck to (wall jump ability). 0 if none.</summary>
        public int WallSide { get; private set; }

        /// <summary>Stuck to a wall in the air: hanging briefly, then sliding down at the wall-slide speed.</summary>
        public bool IsOnWall { get; private set; }

        /// <summary>Air jumps left before landing or touching a usable wall.</summary>
        public int AirJumpsLeft { get; private set; }

        /// <summary>
        /// Velocity added on top of the player's own movement: that of the moving ground they stand on (a kinematic
        /// body, like a moving platform), or its sideways part, kept after jumping or stepping off until they land or
        /// touch a wall. Zero otherwise.
        /// </summary>
        public Vector2 CarriedVelocity => carriedVelocity;

        Rigidbody2D body;
        CapsuleCollider2D bodyCollider;
        PlayerAbilities abilities;
        readonly List<RaycastHit2D> groundHits = new List<RaycastHit2D>(4);
        int groundHitCount;
        Vector2 foundNormal = Vector2.up; // the closest ground's normal, from the last ground check
        float foundDistance;              // and how far below the body it is
        // She left the ground on purpose (a jump, bounce, knockback upward or drop-through): don't stick her back to it.
        bool launched;
        const float FlatGroundNormalY = 0.9998f; // about 1 degree: flatter than this is flat ground
        Vector2 carriedVelocity; // added to the body's velocity last step (see CarriedVelocity)
        readonly List<Collider2D> droppingThrough = new List<Collider2D>(2); // one-way floors being dropped through
        readonly List<Collider2D> passingBy = new List<Collider2D>(2);       // jump-through stairs she's walking past
        readonly List<Collider2D> nearOneWay = new List<Collider2D>(8);
        readonly List<RaycastHit2D> surfaceHits = new List<RaycastHit2D>(4);
        const float PassMargin = 0.3f;        // units: how near jump-through stairs must be to be walked past or kept so
        const float SurfaceTolerance = 0.05f; // units: her feet count as on a surface this far below it
        float dropTimer;
        readonly List<RaycastHit2D> wallHits = new List<RaycastHit2D>(4);
        float wallCoyoteTimer; // a wall jump still works this long after leaving a wall
        int wallCoyoteSide;
        float wallStickTimer;  // hang time left after sticking
        float wallDetachTimer; // how long the player has been pressing away from the wall
        float wallRegrabTimer; // no grabbing walls until this runs out (after a kick-off or letting go)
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

        /// <summary>Scales the top run speed (blocking moves at half speed). 1 = normal.</summary>
        public float SpeedMultiplier { get; set; } = 1f;

        /// <summary>Scales the top run speed while charging an attack. Multiplies with <see cref="SpeedMultiplier"/>.</summary>
        public float AttackSpeedMultiplier { get; set; } = 1f;

        /// <summary>
        /// The air combo's hold (<see cref="BeginAirHold"/>): in the air she drifts sideways at a set speed and sinks
        /// slowly, her jump's rise cut. Knockback still moves her. Off on the ground.
        /// </summary>
        public bool IsAirHeld { get; private set; }

        float airHeldSpeedX;
        float airHeldFallSpeed;

        /// <summary>
        /// Starts the air hold: from now she moves sideways at <paramref name="sidewaysSpeed"/> (move input ignored), her
        /// jump stops rising, and she falls no faster than <paramref name="fallShare"/> of her top fall speed. A jump
        /// pressed meanwhile is dropped (air jumps need a fresh press). Ends with <see cref="EndAirHold(float)"/>.
        /// </summary>
        public void BeginAirHold(float sidewaysSpeed, float fallShare)
        {
            IsAirHeld = true;
            airHeldSpeedX = sidewaysSpeed;
            airHeldFallSpeed = settings != null ? settings.maxFallSpeed * fallShare : 0f;
            jumpRising = false;
        }

        /// <summary>
        /// Ends the air hold and, if she's still in the air under her own control (not landed, knocked back or in a dash),
        /// sends her on sideways at <paramref name="exitSidewaysSpeed"/>; from there she moves and falls normally.
        /// </summary>
        public void EndAirHold(float exitSidewaysSpeed)
        {
            if (!IsAirHeld) return;
            IsAirHeld = false;
            if (IsGrounded || controlLockTimer > 0f || IsOverridden) return;
            Vector2 v = body.linearVelocity;
            v.x = exitSidewaysSpeed;
            body.linearVelocity = v;
        }

        /// <summary>Ends the air hold and leaves her speed as it is (the attack was cut off).</summary>
        public void EndAirHold() => IsAirHeld = false;

        /// <summary>Scales the top run speed while sprinting (set by PlayerSprint). Multiplies with the others.</summary>
        public float SprintMultiplier { get; set; } = 1f;

        /// <summary>While true, move input doesn't turn her (set by the attack while swinging).</summary>
        public bool FacingLocked { get; set; }

        /// <summary>While true, move input doesn't turn her either (set by the guard, so she steps back while blocking).</summary>
        public bool FacingHeld { get; set; }

        /// <summary>While true, Jump does nothing (sliding under a low ceiling, where standing up isn't possible).</summary>
        public bool JumpBlocked { get; set; }

        /// <summary>True while her body is low (sliding): the collider is <see cref="SetLowBody"/>'s height.</summary>
        public bool LowBody { get; private set; }

        Vector2 standingSize;
        Vector2 standingOffset;
        Vector3 visualRest; // the visual's own position; lowered on slopes (see UpdateVisualOnSlope)
        readonly Collider2D[] standHits = new Collider2D[4];

        /// <summary>
        /// Lowers her body to <paramref name="height"/> units (sliding), keeping her feet where they are, or brings it
        /// back to standing height. Check <see cref="CanStandUp"/> before standing under a ceiling.
        /// </summary>
        public void SetLowBody(bool low, float height = 0.9f)
        {
            if (bodyCollider == null || low == LowBody) return;
            LowBody = low;
            if (low)
            {
                float h = Mathf.Max(height, standingSize.x); // a vertical capsule can't be shorter than it is wide
                float bottom = standingOffset.y - standingSize.y * 0.5f;
                bodyCollider.size = new Vector2(standingSize.x, h);
                bodyCollider.offset = new Vector2(standingOffset.x, bottom + h * 0.5f);
            }
            else
            {
                bodyCollider.size = standingSize;
                bodyCollider.offset = standingOffset;
            }
        }

        /// <summary>True if her standing body would fit where she is: no solid ground (one-way floors aside) above the low body.</summary>
        public bool CanStandUp()
        {
            if (!LowBody || settings == null) return true;
            float lowTop = bodyCollider.offset.y + bodyCollider.size.y * 0.5f;
            float standTop = standingOffset.y + standingSize.y * 0.5f;
            Vector2 pos = body.position;
            var centre = new Vector2(pos.x + standingOffset.x, pos.y + (lowTop + standTop) * 0.5f + 0.02f);
            var size = new Vector2(standingSize.x * 0.9f, standTop - lowTop - 0.04f);
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(settings.groundLayers & ~settings.oneWayLayers);
            return Physics2D.OverlapBox(centre, size, 0f, filter, standHits) == 0;
        }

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
            carriedVelocity = Vector2.zero;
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
            body.linearVelocity = velocity + carriedVelocity; // relative to any moving ground
            if (velocity.y > 0.01f) launched = true; // thrown up: not stuck back to the ground
            controlLockTimer = Mathf.Max(controlLockTimer, controlLockSeconds);
            jumpRising = false;
            jumpBufferTimer = 0f;
        }

        /// <summary>
        /// Sends the player straight up to about <paramref name="height"/> units, keeping their sideways speed (a
        /// bouncing down attack). Releasing Jump doesn't cut it short. It counts as a fresh jump from the ground (the user,
        /// 2026-12-02): the air jumps are refilled, and <see cref="Bounced"/> lets the other air moves refill.
        /// </summary>
        public void Bounce(float height)
        {
            if (settings == null || IsOverridden) return;
            Vector2 v = body.linearVelocity;
            v.y = Mathf.Sqrt(2f * settings.Gravity * Mathf.Max(0f, height));
            body.linearVelocity = v;
            IsGrounded = false;
            launched = true;
            jumpRising = false;
            AirJumpsLeft = settings.airJumps;
            Bounced?.Invoke();
        }

        /// <summary>Sets horizontal speed only (e.g. pushed back by your own attack) and briefly ignores move input.</summary>
        public void ApplyRecoil(float horizontalSpeed, float seconds)
        {
            Vector2 v = body.linearVelocity;
            v.x = horizontalSpeed + carriedVelocity.x; // relative to any moving ground
            body.linearVelocity = v;
            horizontalLockTimer = Mathf.Max(horizontalLockTimer, seconds);
        }

        void Awake()
        {
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CapsuleCollider2D>();
            standingSize = bodyCollider.size;
            standingOffset = bodyCollider.offset;
            if (visual != null) visualRest = visual.localPosition;
            TryGetComponent(out abilities);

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
            UpdateDropThrough(dt);

            if (IsOverridden)
            {
                carriedVelocity = Vector2.zero;
                // A level override (a dash, a lunge) runs along the ground she's on, slopes too; others (the slam) don't.
                bool level = overrideVelocity.y == 0f;
                UpdateGrounded(overrideVelocity, dt, stickToGround: level);
                UpdatePassingBy(overrideVelocity.x, dt);
                jumpPressedSinceLastStep = false; // PressJump already started the buffer; it waits for the override to end
                body.gravityScale = 0f;
                body.linearVelocity = level && IsOnSlope ? AlongGround() * overrideVelocity.x : overrideVelocity;
                return;
            }

            if (IsAirHeld && !IsGrounded && controlLockTimer <= 0f)
            {
                // The air hold: her share of sideways speed, and a slow sink (gravity by hand, so the physics step can't
                // carry her past it); the jump's rise is cut.
                carriedVelocity = Vector2.zero;
                v.y = Mathf.Min(v.y, 0f);
                UpdateGrounded(v, dt, stickToGround: false);
                UpdatePassingBy(v.x, dt);
                jumpRising = false;
                jumpPressedSinceLastStep = false;
                jumpBufferTimer -= dt;
                v.y = Mathf.Max(v.y - settings.Gravity * settings.fallGravityMultiplier * dt, -airHeldFallSpeed);
                v.x = airHeldSpeedX;
                body.gravityScale = 0f;
                body.linearVelocity = v;
                return;
            }

            // Work in the player's own velocity: take off what moving ground added last step. Teleports (respawn,
            // room changes) zero the body's velocity, so then there's nothing to take off.
            if (v == Vector2.zero) carriedVelocity = Vector2.zero;
            Vector2 carried = carriedVelocity;
            v -= carried;
            carriedVelocity = Vector2.zero;

            UpdateGrounded(v, dt, stickToGround: true);
            UpdatePassingBy(Mathf.Max(Mathf.Abs(v.x), settings.maxRunSpeed), dt);
            UpdateWall(dt);
            bool onSlope = IsOnSlope;
            if (IsGrounded)
            {
                float away = Vector2.Dot(v, GroundNormal);
                if (away > 0f) v -= GroundNormal * away; // stuck back to the ground: nothing carries her off it
            }
            if (onSlope)
            {
                // On a slope her speed runs along the surface, so she neither slides down it nor hops off it.
                Vector2 along = AlongGround();
                v = along * ComputeHorizontalVelocity(Vector2.Dot(v, along), dt);
            }
            else
            {
                v.x = ComputeHorizontalVelocity(v.x, dt);
            }
            v = ComputeVerticalVelocity(v, dt);

            if (IsGrounded)
                carriedVelocity = GroundVelocity(); // ride what's underfoot (zero on still ground)
            else if (carried.x != 0f && !IsOnWall && !TouchingWall(carried.x > 0f ? 1 : -1))
                carriedVelocity = new Vector2(carried.x, 0f); // in the air, keep moving ground's sideways speed until landing

            bool hanging = IsOnWall && wallStickTimer > 0f;
            bool standingOnSlope = onSlope && IsGrounded; // no gravity there, or she'd slide down (a jump turns it back on)
            float gravity = hanging || standingOnSlope ? 0f : settings.Gravity * (v.y < 0f ? settings.fallGravityMultiplier : 1f);
            body.gravityScale = gravity / Mathf.Max(0.0001f, Mathf.Abs(Physics2D.gravity.y));
            body.linearVelocity = v + carriedVelocity;
        }

        /// <summary>Velocity of the kinematic body under the feet (a moving platform), or zero (uses this step's ground check).</summary>
        Vector2 GroundVelocity()
        {
            for (int i = 0; i < groundHitCount; i++)
            {
                Rigidbody2D ground = groundHits[i].rigidbody;
                if (ground != null && ground != body && ground.bodyType == RigidbodyType2D.Kinematic)
                    return ground.linearVelocity;
            }
            return Vector2.zero;
        }

        /// <summary>
        /// On a slope the body's rounded bottom touches the surface off-centre, so her feet would hang above it by
        /// r(1/cos a - 1) (about 0.17 units at 45 degrees). The visual is lowered by that much, so she stands on the
        /// surface at her centre: the uphill foot a little into it, the downhill one a little above.
        /// </summary>
        void UpdateVisualOnSlope()
        {
            if (visual == null) return;
            float radius = bodyCollider.size.x * 0.5f;
            float sink = IsOnSlope ? radius * (1f / Mathf.Max(0.1f, GroundNormal.y) - 1f) : 0f;
            visual.localPosition = visualRest + Vector3.down * sink;
        }

        /// <summary>The ground's surface direction, pointing right (flat ground: right).</summary>
        Vector2 AlongGround() => new Vector2(GroundNormal.y, -GroundNormal.x);

        /// <summary>
        /// Checks for ground underfoot. With <paramref name="stickToGround"/>, a player who was on the ground and didn't
        /// leave it on purpose stays on it when it drops away by up to the snap distance (over a slope's crest, down a
        /// slope, off a small step): she's moved down onto it instead of hopping into the air.
        /// </summary>
        void UpdateGrounded(Vector2 v, float dt, bool stickToGround)
        {
            bool wasGrounded = IsGrounded;
            // Moving away from the ground never counts as grounded; this stops a jump from "landing" on its first frame.
            bool found = CheckGround(settings.groundCheckDistance);
            IsGrounded = found && Vector2.Dot(v, foundNormal) <= 0.01f;
            if (!IsGrounded && wasGrounded && stickToGround && !launched && CheckGround(settings.groundSnapDistance))
            {
                body.position += Vector2.down * foundDistance;
                IsGrounded = true;
            }
            GroundNormal = IsGrounded ? foundNormal : Vector2.up;
            UpdateVisualOnSlope();

            if (IsGrounded)
            {
                launched = false;
                coyoteTimer = settings.coyoteTime;
                jumpRising = false;
                AirJumpsLeft = settings.airJumps;
                IsOnWall = false;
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
            if (IsOnWall) return WallSide; // a gentle push keeps the player against the wall

            float inputX = !InputLocked && Mathf.Abs(MoveInput.x) >= settings.moveDeadzone ? Mathf.Sign(MoveInput.x) : 0f;
            if (inputX != 0f && !FacingLocked && !FacingHeld) SetFacing(inputX > 0f ? 1 : -1);

            float accel = IsGrounded ? settings.groundAcceleration : settings.airAcceleration;
            float decel = IsGrounded ? settings.groundDeceleration : settings.airDeceleration;
            bool turningAround = inputX != 0f && Mathf.Abs(vx) > 0.01f && Mathf.Sign(vx) != inputX;
            float rate = inputX == 0f || turningAround ? decel : accel;

            float top = (IsWalking ? settings.walkSpeed : settings.maxRunSpeed * SprintMultiplier) * SpeedMultiplier * AttackSpeedMultiplier;
            return Mathf.MoveTowards(vx, inputX * top, rate * dt);
        }

        /// <summary>
        /// Sticks to a wall the player touches in the air (needs the wall jump ability), keeps them on it, and lets go
        /// after they press away for a moment. Being on a wall refills the air jumps and starts the wall-jump coyote window.
        /// </summary>
        void UpdateWall(float dt)
        {
            WallSide = 0;
            wallCoyoteTimer -= dt;
            wallRegrabTimer -= dt;
            if (IsGrounded || !HasAbility(AbilityId.WallJump) || controlLockTimer > 0f || InputLocked)
            {
                IsOnWall = false; // landing, knockback and healing all take the player off the wall
                if (IsGrounded) wallCoyoteTimer = 0f;
                return;
            }

            int side = TouchingWall(FacingDirection) ? FacingDirection : TouchingWall(-FacingDirection) ? -FacingDirection : 0;
            if (side == 0 || wallRegrabTimer > 0f)
            {
                IsOnWall = false;
                return;
            }

            bool justStuck = !IsOnWall;
            IsOnWall = true;
            WallSide = side;
            wallCoyoteSide = side;
            wallCoyoteTimer = settings.wallCoyoteTime;
            AirJumpsLeft = settings.airJumps;
            if (justStuck)
            {
                wallStickTimer = settings.wallStickTime;
                wallDetachTimer = 0f;
                jumpRising = false;
                SetFacing(-side); // face out, ready to kick off or attack away from the wall
            }
            else
            {
                wallStickTimer -= dt;
            }

            bool pressingAway = !InputLocked && Mathf.Abs(MoveInput.x) >= settings.moveDeadzone && Mathf.Sign(MoveInput.x) == -side;
            wallDetachTimer = pressingAway ? wallDetachTimer + dt : 0f;
            if (wallDetachTimer >= settings.wallDetachTime)
            {
                IsOnWall = false; // the coyote window still allows a wall jump
                WallSide = 0;
                wallRegrabTimer = settings.wallRegrabCooldown;
            }
        }

        Vector2 ComputeVerticalVelocity(Vector2 v, float dt)
        {
            bool freshPress = jumpPressedSinceLastStep;
            bool wantsJump = freshPress || jumpBufferTimer > 0f; // the buffer feeds ground and wall jumps, not air jumps
            jumpPressedSinceLastStep = false;
            bool free = !IsControlLocked && !JumpBlocked;

            if (wantsJump && free && IsGrounded && MoveInput.y <= -settings.dropThroughInput && TryDropThrough())
            {
                // Down + Jump on a one-way floor: drop through it instead of jumping.
                v.y = Mathf.Min(v.y, -settings.dropThroughSpeed);
                IsGrounded = false;
                launched = true;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
            }
            else if (wantsJump && free && (IsGrounded || coyoteTimer > 0f))
            {
                v.y = settings.JumpVelocity;
                IsGrounded = false;
                launched = true;
                coyoteTimer = 0f;
                jumpBufferTimer = 0f;
                jumpRising = true;
                Jumped?.Invoke();
            }
            else if (wantsJump && free && CanWallJump(out int wall))
            {
                v.x = -wall * settings.wallJumpSpeed;
                v.y = settings.JumpVelocity;
                WallSide = 0;
                IsOnWall = false;
                wallCoyoteTimer = 0f;
                wallRegrabTimer = settings.wallRegrabCooldown;
                horizontalLockTimer = Mathf.Max(horizontalLockTimer, settings.wallJumpSteeringLock);
                jumpBufferTimer = 0f;
                jumpRising = true;
                SetFacing(-wall);
                WallJumped?.Invoke();
            }
            else if (freshPress && free && AirJumpsLeft > 0 && HasAbility(AbilityId.DoubleJump))
            {
                v.y = settings.JumpVelocity * settings.airJumpVelocityMultiplier;
                AirJumpsLeft--;
                jumpBufferTimer = 0f;
                jumpRising = true;
                AirJumped?.Invoke();
            }
            else
            {
                jumpBufferTimer -= dt;
            }

            if (jumpRising)
            {
                if (v.y <= 0f)
                {
                    jumpRising = false;
                }
                else if (!JumpHeld)
                {
                    v.y *= settings.jumpCutMultiplier;
                    jumpRising = false;
                }
            }

            if (IsOnWall)
            {
                jumpRising = false;
                v.y = wallStickTimer > 0f ? 0f : Mathf.Max(Mathf.Min(v.y, 0f), -settings.wallSlideMaxSpeed); // hang, then slide
            }
            v.y = Mathf.Max(v.y, -settings.maxFallSpeed);
            return v;
        }

        bool CanWallJump(out int wall)
        {
            wall = WallSide != 0 ? WallSide : wallCoyoteTimer > 0f ? wallCoyoteSide : 0;
            return wall != 0 && HasAbility(AbilityId.WallJump);
        }

        bool HasAbility(AbilityId ability) => abilities != null && abilities.Has(ability);

        /// <summary>A near-vertical surface on the ground layers within wallCheckDistance on that side.</summary>
        bool TouchingWall(int side)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(settings.groundLayers & ~settings.oneWayLayers); // a floor's edge is never a wall
            int count = bodyCollider.Cast(Vector2.right * side, filter, wallHits, settings.wallCheckDistance);
            for (int i = 0; i < count; i++)
                if (Mathf.Abs(wallHits[i].normal.x) > 0.9f) return true;
            return false;
        }

        /// <summary>
        /// Looks for ground (a surface no steeper than the steepest ground angle) within <paramref name="distance"/> below
        /// the body. Keeps the hits for moving ground and dropping through, and the closest one's normal and distance
        /// (on a tie, the flatter one).
        /// </summary>
        bool CheckGround(float distance)
        {
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(settings.groundLayers);
            filter.SetNormalAngle(90f - settings.maxGroundAngle, 90f + settings.maxGroundAngle);
            int count = bodyCollider.Cast(Vector2.down, filter, groundHits, distance);

            // A one-way floor only counts when her feet are on top of it: not while rising, dropping or walking past it.
            // One that rises above her feet (jump-through stairs) counts only when she stands on its surface where she
            // touches it, and not when other ground that carries on past its foot is underfoot too: where stairs meet a floor
            // that goes on, the floor wins; where the floor ends at their foot, they're the way on.
            float feet = bodyCollider.bounds.min.y;
            int kept = 0;
            bool otherGround = false;
            for (int i = 0; i < count; i++)
            {
                Collider2D floor = groundHits[i].collider;
                bool stairs = RisesAboveFeet(floor, feet);
                if (IsOneWay(floor) && (droppingThrough.Contains(floor) || passingBy.Contains(floor)))
                    continue;
                if (stairs && !OnSurfaceOf(floor, feet, groundHits[i].point.x, ContactTolerance))
                    continue;
                if (!stairs) otherGround = true;
                groundHits[kept++] = groundHits[i];
            }
            if (otherGround)
            {
                int floors = 0;
                Bounds body = bodyCollider.bounds;
                for (int i = 0; i < kept; i++)
                {
                    Collider2D floor = groundHits[i].collider;
                    if (!RisesAboveFeet(floor, feet) || !FloorCarriesOnPast(floor, body, feet)) groundHits[floors++] = groundHits[i];
                }
                kept = floors;
            }
            for (int i = 0; i < kept; i++)
            {
                RaycastHit2D hit = groundHits[i];
                bool closer = i == 0 || hit.distance < foundDistance - 0.001f;
                bool tie = !closer && hit.distance <= foundDistance + 0.001f;
                if (closer || (tie && hit.normal.y > foundNormal.y))
                {
                    foundDistance = hit.distance;
                    foundNormal = hit.normal;
                }
            }
            groundHitCount = kept;
            if (kept == 0) foundNormal = Vector2.up;
            return kept > 0;
        }

        bool IsOneWay(Collider2D c) => c != null && (settings.oneWayLayers.value & (1 << c.gameObject.layer)) != 0;

        /// <summary>A one-way surface whose top is above her feet: jump-through stairs, or a jump-through floor overhead.</summary>
        bool RisesAboveFeet(Collider2D c, float feet) => IsOneWay(c) && c.bounds.max.y > feet + settings.groundCheckDistance;

        /// <summary>
        /// Her feet are on (or above) <paramref name="surface"/> straight under her centre: a ray down from inside her body
        /// meets its top no higher than her feet. False while she's below it or partway through it.
        /// </summary>
        bool OnSurfaceOf(Collider2D surface, float feet) => OnSurfaceOf(surface, feet, bodyCollider.bounds.center.x, SurfaceTolerance);

        /// <summary>
        /// Her rounded bottom touches a slope off her centre, a little above her feet: up to r(1 - cos a) at the steepest
        /// ground angle, plus <see cref="SurfaceTolerance"/>. Measured where she touches stairs, so at their foot (her centre
        /// still over the floor) she counts as on them.
        /// </summary>
        float ContactTolerance => bodyCollider.size.x * 0.5f * (1f - Mathf.Cos(settings.maxGroundAngle * Mathf.Deg2Rad)) + SurfaceTolerance;

        /// <summary>Her feet are on (or above) <paramref name="surface"/> at <paramref name="x"/>, within <paramref name="tolerance"/>.</summary>
        bool OnSurfaceOf(Collider2D surface, float feet, float x, float tolerance)
        {
            float radius = bodyCollider.size.x * 0.5f;
            var origin = new Vector2(x, feet + radius);
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(settings.oneWayLayers);
            int count = Physics2D.Raycast(origin, Vector2.down, filter, surfaceHits, radius + 1f);
            for (int i = 0; i < count; i++)
                if (surfaceHits[i].collider == surface)
                    return surfaceHits[i].point.y <= feet + tolerance;
            return false;
        }

        /// <summary>
        /// Jump-through stairs she meets while on other ground don't catch her: she walks past their foot and under them
        /// (their collision with her is switched off). They catch her again once she's in the air and falling with her
        /// feet over them (she jumped onto them), or once she's clear of them.
        /// </summary>
        void UpdatePassingBy(float speedX, float dt)
        {
            float feet = bodyCollider.bounds.min.y;
            for (int i = passingBy.Count - 1; i >= 0; i--)
            {
                Collider2D stairs = passingBy[i];
                bool near = stairs != null && stairs.enabled && bodyCollider.Distance(stairs).distance < PassMargin;
                bool landingOnIt = near && !IsGrounded && body.linearVelocity.y <= 0f && OnSurfaceOf(stairs, feet);
                if (near && !landingOnIt) continue;
                if (stairs != null) Physics2D.IgnoreCollision(bodyCollider, stairs, false);
                passingBy.RemoveAt(i);
            }
            if (!IsGrounded) return;

            Bounds b = bodyCollider.bounds;
            float reach = PassMargin + Mathf.Abs(speedX) * dt;
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(settings.oneWayLayers);
            int count = Physics2D.OverlapBox(b.center, new Vector2(b.size.x + 2f * reach, b.size.y + 0.1f), 0f, filter, nearOneWay);
            for (int i = 0; i < count; i++)
            {
                Collider2D stairs = nearOneWay[i];
                if (!RisesAboveFeet(stairs, feet) || passingBy.Contains(stairs) || droppingThrough.Contains(stairs) || IsUnderfoot(stairs)
                    || !IsSloped(stairs, b.center) || !FloorCarriesOnPast(stairs, b, feet))
                    continue; // a level jump-through floor above her (a landing) is left alone: she walks onto it from stairs;
                              // and where her floor ends at the stairs' foot, they're the only way on: she takes them
                Physics2D.IgnoreCollision(bodyCollider, stairs, true);
                passingBy.Add(stairs);
            }
        }

        /// <summary>The one-way surface <paramref name="c"/> slopes where it's nearest to <paramref name="from"/> (stairs, not a level floor).</summary>
        bool IsSloped(Collider2D c, Vector2 from)
        {
            Vector2 p = c.ClosestPoint(from);
            p.x += Mathf.Sign(c.bounds.center.x - p.x) * 0.05f; // just inside its end, so the probe can't miss it
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(settings.oneWayLayers);
            int count = Physics2D.Raycast(new Vector2(p.x, p.y + 0.5f), Vector2.down, filter, surfaceHits, 1f);
            for (int i = 0; i < count; i++)
                if (surfaceHits[i].collider == c) return surfaceHits[i].normal.y < FlatGroundNormalY;
            return false;
        }

        /// <summary>
        /// The ground she's on carries on past <paramref name="stairs"/>' foot: there's ground at her feet's height a little
        /// beyond her, toward the stairs (the floor under a flight). Where it ends there (a landing that ends at the next
        /// flight), the stairs are the only way on, so she takes them (the user, 2026-12-02: "if it's only stairs take stairs").
        /// </summary>
        bool FloorCarriesOnPast(Collider2D stairs, Bounds body, float feet)
        {
            float toward = Mathf.Sign(stairs.bounds.center.x - body.center.x);
            if (toward == 0f) toward = FacingDirection;
            var origin = new Vector2(body.center.x + toward * (body.extents.x + 0.5f), feet + 0.1f);
            var filter = new ContactFilter2D { useTriggers = false };
            filter.SetLayerMask(settings.groundLayers);
            int count = Physics2D.Raycast(origin, Vector2.down, filter, surfaceHits, 0.3f);
            for (int i = 0; i < count; i++)
                if (surfaceHits[i].collider != stairs && !RisesAboveFeet(surfaceHits[i].collider, feet)) return true;
            return false;
        }

        bool IsUnderfoot(Collider2D c)
        {
            for (int i = 0; i < groundHitCount; i++)
                if (groundHits[i].collider == c) return true;
            return false;
        }

        /// <summary>Starts dropping through the one-way floors underfoot. Refused when any solid ground is underfoot too.</summary>
        bool TryDropThrough()
        {
            if (groundHitCount == 0) return false;
            for (int i = 0; i < groundHitCount; i++)
                if (!IsOneWay(groundHits[i].collider)) return false;
            for (int i = 0; i < groundHitCount; i++)
            {
                Collider2D floor = groundHits[i].collider;
                if (droppingThrough.Contains(floor)) continue;
                Physics2D.IgnoreCollision(bodyCollider, floor, true);
                droppingThrough.Add(floor);
            }
            dropTimer = settings.dropThroughSeconds;
            return true;
        }

        /// <summary>Stops ignoring dropped-through floors once the time is up and the body is clear of them.</summary>
        void UpdateDropThrough(float dt)
        {
            if (droppingThrough.Count == 0) return;
            dropTimer -= dt;
            if (dropTimer > 0f) return;
            for (int i = droppingThrough.Count - 1; i >= 0; i--)
            {
                Collider2D floor = droppingThrough[i];
                if (floor != null && bodyCollider.Distance(floor).distance < 0.02f) continue; // still in it (stairs: not just their box)
                if (floor != null) Physics2D.IgnoreCollision(bodyCollider, floor, false);
                droppingThrough.RemoveAt(i);
            }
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
