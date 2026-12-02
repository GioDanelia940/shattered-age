using System;
using System.Collections.Generic;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>Which swing: forward, up, down (in the air), or the crouch attack (Down on the ground).</summary>
    public enum AttackDirection { Forward, Up, Down, Crouch }

    /// <summary>
    /// Melee attack with the equipped <see cref="WeaponDefinition"/> (D13): startup, active (hitbox out), recovery.
    /// Aims up when Up is held, down when Down is held in the air, otherwise forward; Down on the ground is the crouch
    /// attack. Each swing hits each target at most once. On the ground the forward attack is the weapon's combo
    /// (<see cref="WeaponDefinition.combo"/>): a press during a hit, or within <c>comboGraceSeconds</c> after it,
    /// chains to the next (<see cref="ComboStep"/>). In the air the forward attack is the weapon's air combo
    /// (<see cref="WeaponDefinition.airCombo"/>, <see cref="IsAirCombo"/>), chained the same way: it cuts her jump short,
    /// and while its hits swing she nearly hangs, drifting and sinking slowly (<see cref="IsHoldingInAir"/>,
    /// <see cref="WeaponDefinition.airComboMomentum"/>, <see cref="WeaponDefinition.airComboFallShare"/>); when it ends
    /// she carries on at most of the sideways speed she had (<see cref="WeaponDefinition.airComboExitMomentum"/>). She gets one
    /// per time in the air (landing, a wall, a double jump or a down-attack bounce gives it back; until then Attack in the
    /// air does nothing, <see cref="AirComboUsed"/>).
    /// The up and crouch attacks on the ground are the weapon's ground
    /// moves (<see cref="WeaponDefinition.groundUp"/>, <see cref="WeaponDefinition.crouch"/>), each with its own
    /// timing, hit area and damage; the other swings use the weapon's single-swing numbers.
    /// On the ground a weapon that roots her stops her walking and turning while swinging; only a hit's own step
    /// moves her. Landed hits fill the target's <see cref="Posture"/>. A dash can cut a recovery short
    /// (<see cref="InRecovery"/>, <see cref="Cancel"/>). Charged attack: keep holding Attack (<see cref="AttackHeld"/>)
    /// after a swing and a charge builds; releasing a full charge does the weapon's charged attack (tagged Heavy): a
    /// heavy swing, or a dash-strike or lunge that carries the player forward with the hitbox out. Weapon traits
    /// handled here: every hit heavy, and a down attack that bounces.
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerCombat : MonoBehaviour, IHitboxSource
    {
        [SerializeField] WeaponDefinition settings;
        [Tooltip("Optional placeholder drawn over the hitbox while it is active (a 1x1-unit sprite).")]
        [SerializeField] SpriteRenderer slashVisual;
        [Tooltip("Optional placeholder shown while charging; it brightens when the charge is full.")]
        [SerializeField] SpriteRenderer chargeVisual;
        [Tooltip("Hit areas cut from her attack clips' frames (Hero.hitshapes.json, tools/art/hit_shapes.py; D23). While a " +
                 "swing's hit is out, it hits with the boxes of the frame on screen (the clip the animator plays: the weapon's " +
                 "prefix and combo1, air_combo1, up, heavy...). Without them, or for a clip they don't have, the move's box.")]
        [SerializeField] TextAsset hitShapes;

        public event Action<AttackDirection> AttackStarted;
        public event Action<Health> HitLanded;
        /// <summary>A swing hit something that blocked it (armour): no damage, and the player bounces back.</summary>
        public event Action<Health> HitBlocked;
        public event Action HeavyStarted;
        /// <summary>Raised once per charge, the moment it's full.</summary>
        public event Action ChargeFilled;
        /// <summary>A down attack bounced the player up (spear).</summary>
        public event Action Bounced;

        /// <summary>Set each frame by whatever drives the player: is Attack held?</summary>
        public bool AttackHeld { get; set; }

        public bool IsCharging { get; private set; }
        public bool IsCharged => IsCharging && settings != null && chargeTimer >= settings.chargeSeconds;

        /// <summary>0 to 1 while charging.</summary>
        public float ChargeProgress => IsCharging && settings != null ? Mathf.Clamp01(chargeTimer / settings.chargeSeconds) : 0f;

        /// <summary>The current (or last) swing is a heavy one.</summary>
        public bool IsHeavy { get; private set; }

        /// <summary>The equipped weapon. Changing it cancels any attack or charge in progress.</summary>
        public WeaponDefinition Weapon
        {
            get => settings;
            set
            {
                if (value == settings) return;
                CancelAttack();
                settings = value;
            }
        }

        public bool IsAttacking => phase != Phase.Idle;

        /// <summary>While true, new attacks can't start (the player is blocking).</summary>
        public bool Suppressed { get; set; }
        public bool IsHitboxActive => phase == Phase.Active;
        public AttackDirection CurrentDirection { get; private set; }

        /// <summary>The combo hit being swung, from 1; 0 when the swing isn't a combo hit.</summary>
        public int ComboStep { get; private set; }

        /// <summary>The combo being swung is the air combo (<see cref="ComboStep"/> counts its hits).</summary>
        public bool IsAirCombo { get; private set; }

        /// <summary>An air combo hit is swinging and holding her in the air (knockback ends it for that combo).</summary>
        public bool IsHoldingInAir => holdChain && IsAirCombo && phase != Phase.Idle;

        /// <summary>She has used her air combo since she last touched the ground or a wall, or bounced: Attack in the air does nothing.</summary>
        public bool AirComboUsed => airComboUsed;

        /// <summary>The swing is in its recovery, which a dash may cut short.</summary>
        public bool InRecovery => phase == Phase.Recovery;

        enum Phase { Idle, Startup, Active, Recovery }

        PlayerController2D controller;
        Rigidbody2D body;
        Health ownHealth;
        readonly List<Collider2D> overlaps = new List<Collider2D>(8);
        CapsuleCollider2D bodyCollider;
        float hitElapsed; // seconds since this swing began (its clip started with it)
        HitShapeSet shapes;
        readonly List<Rect> areas = new List<Rect>(16);
        readonly HashSet<Health> hitThisSwing = new HashSet<Health>();
        Phase phase;
        float phaseTimer;
        float bufferTimer;
        bool pressedSinceLastStep;
        int swingFacing = 1;
        float chargeTimer;
        bool travelling;      // a dash-strike or lunge is carrying the player (a movement override)
        bool bouncedThisSwing;
        ComboHit comboHit;    // the combo hit being swung, or null
        ComboHit move;        // whose numbers this swing uses: a combo hit or a ground move; null = the single swing
        int nextComboIndex;
        float comboGraceTimer;
        bool rooted;          // this swing roots her (started on the ground with a rooting weapon)
        bool comboQueued;     // Attack was pressed during a combo hit: the next hit follows it
        bool comboInAir;      // the last combo hit was the air combo's (switching between them starts over)
        bool airComboUsed;    // her air combo has started since she last touched the ground or a wall
        bool holdChain;       // the air combo being swung holds her in the air (until knockback)
        bool momentumTaken;   // this air combo has noted her sideways speed (at hit 1, not again for hit 2)
        float airStartSpeedX; // her sideways speed when this air combo started

        /// <summary>Hit areas cut from her clips (see the field's tooltip); null for the moves' boxes.</summary>
        public TextAsset HitShapes
        {
            get => hitShapes;
            set
            {
                hitShapes = value;
                shapes = null;
            }
        }

        /// <summary>Request an attack. Starts now if possible, or within the attack buffer window.</summary>
        public void PressAttack()
        {
            pressedSinceLastStep = true;
            if (settings != null) bufferTimer = settings.attackBufferTime;
        }

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            body = GetComponent<Rigidbody2D>();
            bodyCollider = GetComponent<CapsuleCollider2D>();
            TryGetComponent(out ownHealth);
            if (slashVisual != null) slashVisual.enabled = false;
            if (settings == null)
                Debug.LogError($"{name}: PlayerCombat has no WeaponDefinition assigned.", this);
        }

        void OnEnable()
        {
            if (controller != null) controller.AirJumped += OnAirJumped;
        }

        void OnDisable()
        {
            if (controller != null) controller.AirJumped -= OnAirJumped;
            AttackHeld = false;
            CancelAttack();
        }

        void OnAirJumped() => airComboUsed = false; // a double jump gives the air combo back (the user, 2026-12-02)

        /// <summary>Stops the swing now (a dash cutting its recovery short). The combo starts over.</summary>
        public void Cancel() => CancelAttack();

        void CancelAttack()
        {
            EndTravel();
            phase = Phase.Idle;
            bufferTimer = 0f;
            pressedSinceLastStep = false;
            comboHit = null;
            move = null;
            ComboStep = 0;
            nextComboIndex = 0;
            comboGraceTimer = 0f;
            comboQueued = false;
            IsAirCombo = false;
            holdChain = false;
            rooted = false;
            if (controller != null)
            {
                controller.FacingLocked = false;
                controller.EndAirHold();
            }
            StopCharging();
            if (slashVisual != null) slashVisual.enabled = false;
        }

        void FixedUpdate()
        {
            if (settings == null) return;
            float dt = Time.fixedDeltaTime;

            // A press at any point of a combo hit queues the next one; otherwise the usual buffer applies.
            if (pressedSinceLastStep && phase != Phase.Idle && comboHit != null) comboQueued = true;
            bool wantsAttack = pressedSinceLastStep || bufferTimer > 0f || (comboQueued && phase == Phase.Idle);
            pressedSinceLastStep = false;
            bufferTimer -= dt;
            if (phase == Phase.Idle && comboGraceTimer > 0f)
            {
                comboGraceTimer -= dt;
                if (comboGraceTimer <= 0f) nextComboIndex = 0; // paused too long: the combo starts over
            }

            if (controller.IsGrounded || controller.IsOnWall) airComboUsed = false;
            if (phase == Phase.Idle)
            {
                bool canAttack = CanAttack();
                if (wantsAttack && canAttack && !AirComboSpent()) Begin();
                else UpdateCharge(canAttack, dt);
            }
            else
            {
                phaseTimer -= dt;
                hitElapsed += dt;
                AdvancePhases();
                // A queued or buffered press starts the next swing in the step this one ends, so no idle frame shows
                // between combo hits.
                if (phase == Phase.Idle && (comboQueued || bufferTimer > 0f) && CanAttack() && !AirComboSpent()) Begin();
            }

            if (phase == Phase.Active) DealHits();
            if (!IsCharging) controller.AttackSpeedMultiplier = phase != Phase.Idle && !IsHeavy && !rooted ? settings.swingMoveMultiplier : 1f;
            controller.FacingLocked = phase != Phase.Idle;
            if (rooted && phase != Phase.Idle) HoldInPlace();
            if (IsHoldingInAir && controller.IsControlLocked) holdChain = false; // knocked back: she falls from there
            bool hold = IsHoldingInAir && !controller.IsGrounded;
            if (hold && !controller.IsAirHeld)
            {
                // Her speed is noted once per combo, at hit 1; a hit 2 after a pause works from the same speed.
                if (!momentumTaken) airStartSpeedX = controller.Velocity.x;
                momentumTaken = true;
                controller.BeginAirHold(airStartSpeedX * settings.airComboMomentum, settings.airComboFallShare);
            }
            else if (!hold && controller.IsAirHeld) controller.EndAirHold(airStartSpeedX * settings.airComboExitMomentum);
            UpdateVisual();
        }

        bool CanAttack() => !Suppressed && !controller.IsControlLocked && (ownHealth == null || !ownHealth.IsDead);

        /// <summary>
        /// A forward press in the air once her air combo is used (and not continuing it): nothing happens until she
        /// lands or touches a wall, so the combo can't be repeated to hang in the air.
        /// </summary>
        bool AirComboSpent() =>
            airComboUsed && !controller.IsGrounded && settings.airCombo != null && settings.airCombo.Length > 0
            && ChooseDirection() == AttackDirection.Forward && !(comboInAir && nextComboIndex > 0);

        /// <summary>
        /// Rooted: no walking during the swing. A combo hit lunges her forward by its step instead: from partway into
        /// the wind-up to the end of the hit, fast at first and easing out, and never into an enemy in front of her.
        /// </summary>
        void HoldInPlace()
        {
            float speed = 0f;
            if (move != null && move.step > 0f)
            {
                float from = move.startup * move.lungeFrom;
                float window = Mathf.Max(0.01f, move.startup + move.active - from);
                float t = (hitElapsed - from) / window;
                if (t >= 0f && t < 1f && !EnemyAhead())
                    speed = 2f * move.step / window * (1f - t); // a linear ease-out covering the step
            }
            controller.ApplyRecoil(swingFacing * speed, Time.fixedDeltaTime * 1.5f);
        }

        /// <summary>An enemy's body within the weapon's lunge-stop gap in front of her.</summary>
        bool EnemyAhead()
        {
            if (settings.lungeStopGap <= 0f || bodyCollider == null) return false;
            Bounds bounds = bodyCollider.bounds;
            var centre = new Vector2(bounds.center.x + swingFacing * (bounds.extents.x + settings.lungeStopGap * 0.5f),
                                     bounds.center.y);
            // anything with health counts (shots have none): an enemy's hurtbox may be a trigger (the Husk's, D24)
            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(settings.targetLayers);
            int count = Physics2D.OverlapBox(centre, new Vector2(settings.lungeStopGap, bounds.size.y * 0.8f), 0f, filter, overlaps);
            for (int i = 0; i < count; i++)
            {
                Health other = CombatQueries.FindHealth(overlaps[i]);
                if (other != null && other != ownHealth && !other.IsDead) return true;
            }
            return false;
        }

        /// <summary>Holding Attack while idle charges; letting go swings a heavy hit if the charge is full.</summary>
        void UpdateCharge(bool canAttack, float dt)
        {
            if (!canAttack)
            {
                StopCharging(); // blocked, knocked back, healing, dashing or dead
                return;
            }
            if (AttackHeld)
            {
                if (!IsCharging)
                {
                    IsCharging = true;
                    chargeTimer = 0f;
                    controller.AttackSpeedMultiplier = settings.chargeMoveMultiplier;
                }
                bool wasFull = chargeTimer >= settings.chargeSeconds;
                chargeTimer += dt;
                if (!wasFull && chargeTimer >= settings.chargeSeconds) ChargeFilled?.Invoke();
                return;
            }
            if (!IsCharging) return;
            bool full = chargeTimer >= settings.chargeSeconds;
            StopCharging();
            if (full) BeginHeavy();
        }

        void StopCharging()
        {
            IsCharging = false;
            chargeTimer = 0f;
            if (controller != null) controller.AttackSpeedMultiplier = 1f;
            if (chargeVisual != null) chargeVisual.enabled = false;
        }

        void BeginHeavy()
        {
            bufferTimer = 0f;
            swingFacing = controller.FacingDirection;
            CurrentDirection = AttackDirection.Forward;
            IsHeavy = true;
            hitElapsed = 0f;
            comboHit = null;
            move = null;
            ComboStep = 0;
            nextComboIndex = 0;
            IsAirCombo = false;
            holdChain = false;
            rooted = settings.rootWhileSwinging && controller.IsGrounded && !settings.ChargedAttackTravels;
            hitThisSwing.Clear();
            bouncedThisSwing = false;
            phase = Phase.Startup;
            phaseTimer = settings.heavyStartup;
            AdvancePhases();
            HeavyStarted?.Invoke();
            AttackStarted?.Invoke(CurrentDirection);
        }

        void Begin()
        {
            bufferTimer = 0f;
            comboQueued = false;
            hitElapsed = 0f;
            StopCharging();
            IsHeavy = false;
            swingFacing = controller.FacingDirection;
            CurrentDirection = ChooseDirection();
            hitThisSwing.Clear();
            bouncedThisSwing = false;
            rooted = settings.rootWhileSwinging && controller.IsGrounded;
            PickMove();
            phase = Phase.Startup;
            phaseTimer = move != null ? move.startup : settings.startup;
            AdvancePhases(); // handles a startup of 0
            AttackStarted?.Invoke(CurrentDirection);
        }

        /// <summary>
        /// The forward attack plays the weapon's combo on the ground and its air combo in the air (a queued press
        /// continues it); anything else ends it. The up and crouch attacks on the ground and the down attack use the
        /// weapon's own moves; the rest, the single swing. An air combo's first hit uses up her air combo until she
        /// lands or touches a wall, and its hits nearly hold her still in the air.
        /// </summary>
        void PickMove()
        {
            bool grounded = controller.IsGrounded;
            ComboHit[] chain = CurrentDirection != AttackDirection.Forward ? null : grounded ? settings.combo : settings.airCombo;
            if (chain == null || chain.Length == 0)
            {
                comboHit = null;
                ComboStep = 0;
                nextComboIndex = 0;
                IsAirCombo = false;
                holdChain = false;
                move = CurrentDirection == AttackDirection.Crouch ? settings.crouch
                     : CurrentDirection == AttackDirection.Up && grounded ? settings.groundUp
                     : CurrentDirection == AttackDirection.Down ? settings.airDown
                     : null;
                return;
            }
            if (comboInAir == grounded) nextComboIndex = 0; // from the ground combo to the air one, or back: start over
            comboInAir = !grounded;
            int index = Mathf.Clamp(nextComboIndex, 0, chain.Length - 1);
            comboHit = chain[index];
            move = comboHit;
            ComboStep = index + 1;
            nextComboIndex = (index + 1) % chain.Length;
            IsAirCombo = !grounded;
            if (!IsAirCombo) holdChain = false;
            else if (index == 0)
            {
                holdChain = true;
                momentumTaken = false;
                airComboUsed = true;
            }
        }

        void AdvancePhases()
        {
            while (phase != Phase.Idle && phaseTimer <= 0f)
            {
                switch (phase)
                {
                    case Phase.Startup:
                        phase = Phase.Active;
                        phaseTimer += IsHeavy ? settings.heavyActive : move != null ? move.active : settings.active;
                        if (IsHeavy) StartTravel();
                        break;
                    case Phase.Active:
                        phase = Phase.Recovery;
                        phaseTimer += IsHeavy ? settings.heavyRecovery : move != null ? move.recovery : settings.recovery;
                        EndTravel();
                        break;
                    default:
                        phase = Phase.Idle;
                        rooted = false;
                        if (comboHit != null) comboGraceTimer = settings.comboGraceSeconds;
                        break;
                }
            }
        }

        /// <summary>Dash-strike and lunge thrust: the player travels the weapon's distance during the active phase.</summary>
        void StartTravel()
        {
            if (!settings.ChargedAttackTravels || controller.IsOverridden) return;
            float speed = settings.chargedTravel / Mathf.Max(0.01f, settings.heavyActive);
            controller.BeginOverride(new Vector2(swingFacing * speed, 0f));
            travelling = true;
        }

        void EndTravel()
        {
            if (!travelling) return;
            travelling = false;
            if (controller != null && controller.IsOverridden) controller.EndOverride(Vector2.zero);
        }

        AttackDirection ChooseDirection()
        {
            float y = controller.MoveInput.y;
            if (y >= settings.aimThreshold) return AttackDirection.Up;
            if (y <= -settings.aimThreshold) return controller.IsGrounded ? AttackDirection.Crouch : AttackDirection.Down;
            return AttackDirection.Forward;
        }

        void GetHitbox(out Vector2 offset, out Vector2 size)
        {
            switch (CurrentDirection)
            {
                case AttackDirection.Up:
                    offset = move != null ? move.offset : settings.upOffset;
                    size = move != null ? move.size : settings.upSize;
                    break;
                case AttackDirection.Down:
                    offset = move != null ? move.offset : settings.downOffset;
                    size = move != null ? move.size : settings.downSize;
                    break;
                default: // forward, or the crouch attack (always a ground move)
                    offset = move != null ? move.offset : settings.forwardOffset;
                    size = move != null ? move.size : settings.forwardSize;
                    if (IsHeavy)
                    {
                        // Longer reach: the box grows forward from the same near edge. Taller: it grows both ways.
                        float extra = size.x * (settings.heavyReachMultiplier - 1f);
                        size.x += extra;
                        offset.x += extra * 0.5f;
                        size.y *= settings.heavyHeightMultiplier;
                    }
                    break;
            }
            // A move drawn facing the camera looks the same whichever way she faces, so its hit area stays put too.
            if (move == null || !move.drawnFacingCamera) offset.x *= swingFacing;
        }

        /// <summary>Her swing's hit areas while its hit is out (the hitbox overlay).</summary>
        public void GetActiveHitboxes(List<Rect> boxes)
        {
            if (phase != Phase.Active || settings == null) return;
            GetHitAreas(boxes);
        }

        /// <summary>
        /// Where this swing hits now: the boxes cut from the frame of its clip on screen, or, without them, the move's box.
        /// </summary>
        void GetHitAreas(List<Rect> into)
        {
            HitShapeClip clip = ShapeClip();
            if (clip != null)
            {
                // A move drawn facing the camera looks the same whichever way she faces (its _left clip is drawn
                // mirrored), so its areas stay put; the others mirror with her.
                bool mirror = swingFacing < 0 && (move == null || !move.drawnFacingCamera);
                clip.AddRects(hitElapsed, body.position, mirror, into);
                return;
            }
            GetHitbox(out Vector2 offset, out Vector2 size);
            into.Add(Hitboxes.Around(body.position + offset, size));
        }

        /// <summary>The cut-out areas of the clip this swing plays (named as the animator names it), or null.</summary>
        HitShapeClip ShapeClip()
        {
            if (hitShapes == null || settings == null || string.IsNullOrEmpty(settings.animationPrefix)) return null;
            shapes ??= HitShapeSet.Parse(hitShapes);
            if (shapes == null) return null;
            string state;
            if (IsHeavy) state = "heavy";
            else if (comboHit != null) state = (IsAirCombo ? "air_combo" : "combo") + ComboStep;
            else state = CurrentDirection switch
            {
                AttackDirection.Up => "up",
                AttackDirection.Down => "down",
                AttackDirection.Crouch => "crouch",
                _ => "forward",
            };
            return shapes.Find(settings.animationPrefix + "_" + state);
        }

        void DealHits()
        {
            var filter = new ContactFilter2D { useTriggers = true }; // projectiles are triggers on EnemyHitbox
            filter.SetLayerMask(settings.targetLayers);
            areas.Clear();
            GetHitAreas(areas);
            foreach (Rect area in areas)
            {
                int count = Physics2D.OverlapBox(area.center, area.size, 0f, filter, overlaps);
                for (int i = 0; i < count; i++) Strike(overlaps[i]);
            }

            if (CurrentDirection == AttackDirection.Down && settings.downHitBounces && !bouncedThisSwing) TryBounce();
        }

        void Strike(Collider2D hit)
        {
            Health target = CombatQueries.FindHealth(hit);
            if (target == null || target == ownHealth || !hitThisSwing.Add(target)) return;
            int damage = IsHeavy ? settings.heavyDamage : move != null ? move.damage : settings.damage;
            HitTags tags = IsHeavy || settings.allHitsHeavy ? HitTags.Heavy : HitTags.None;
            if (CurrentDirection == AttackDirection.Down) tags |= HitTags.FromAbove;
            HitOutcome outcome = target.TakeHit(new DamageInfo(damage, body.position, gameObject, false, tags));
            if (outcome == HitOutcome.Blocked)
            {
                HitBlocked?.Invoke(target);
                if (CurrentDirection == AttackDirection.Forward && settings.blockedHitRecoil > 0f)
                {
                    rooted = false; // armour throws her back: the one push back that stays (docs/design/combat.md)
                    controller.ApplyRecoil(-swingFacing * settings.blockedHitRecoil, settings.recoilSeconds * 1.5f);
                }
                return;
            }
            if (outcome != HitOutcome.Landed && outcome != HitOutcome.Chipped) return;

            HitLanded?.Invoke(target);
            if (target.TryGetComponent(out Posture posture))
                posture.Add(IsHeavy ? settings.heavyPosture : move != null ? move.posture : settings.posture, gameObject);
            if (CurrentDirection == AttackDirection.Forward && settings.forwardHitRecoil > 0f && !travelling)
                controller.ApplyRecoil(-swingFacing * settings.forwardHitRecoil, settings.recoilSeconds);
        }

        /// <summary>
        /// A down attack touching an enemy, a shot or spikes bounces the player up (the spear's thrust, the sword's slash),
        /// once per swing and only while its hit is out, so a bounce takes timing. Uses the areas DealHits just gathered.
        /// </summary>
        void TryBounce()
        {
            var filter = new ContactFilter2D { useTriggers = true }; // shots and spikes are triggers
            filter.SetLayerMask(settings.bounceLayers);
            bool touching = false;
            foreach (Rect area in areas)
                if (Physics2D.OverlapBox(area.center, area.size, 0f, filter, overlaps) > 0)
                {
                    touching = true;
                    break;
                }
            if (!touching) return;
            bouncedThisSwing = true;
            airComboUsed = false; // a bounce counts as a fresh jump (the user, 2026-12-02)
            controller.Bounce(settings.bounceHeight);
            Bounced?.Invoke();
        }

        void UpdateVisual()
        {
            if (chargeVisual != null)
            {
                chargeVisual.enabled = IsCharging;
                if (IsCharging)
                {
                    float p = ChargeProgress;
                    chargeVisual.color = IsCharged ? new Color(1f, 1f, 0.75f, 0.9f) : new Color(1f, 0.85f, 0.35f, 0.25f + 0.4f * p);
                    chargeVisual.transform.localScale = Vector3.one * (0.8f + 0.6f * p);
                }
            }
            if (slashVisual == null) return;
            bool show = phase == Phase.Active;
            slashVisual.enabled = show;
            if (!show) return;

            GetHitbox(out Vector2 offset, out Vector2 size);
            Transform t = slashVisual.transform;
            t.localPosition = new Vector3(offset.x, offset.y, t.localPosition.z);
            t.localScale = new Vector3(size.x, size.y, 1f);
        }

        void OnDrawGizmosSelected()
        {
            if (settings == null) return;
            Vector3 feet = transform.position;
            int facing = Application.isPlaying && controller != null ? controller.FacingDirection : 1;
            Gizmos.color = new Color(1f, 0.4f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(feet + new Vector3(settings.forwardOffset.x * facing, settings.forwardOffset.y), settings.forwardSize);
            Gizmos.DrawWireCube(feet + (Vector3)settings.upOffset, settings.upSize);
            Gizmos.DrawWireCube(feet + (Vector3)settings.downOffset, settings.downSize);
        }
    }
}
