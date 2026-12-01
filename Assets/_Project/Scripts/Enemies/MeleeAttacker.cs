using System;
using System.Collections.Generic;
using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// A mindless melee fighter, added to a <see cref="PatrolWalker"/> with <see cref="Senses"/> (the Burnished Husk,
    /// docs/design/enemies.md). It patrols until its senses give it the player, then chases, turning to follow (after a
    /// beat, if it only heard or felt them). When the player is in reach of its attacks, it picks one at random (by
    /// weight) and plays it: windup, active (its hit box hurts the player once), recovery. An attack can carry it
    /// forward (a lunge, which stops where the hit lands), and a running attack is only used while chasing. Now and then
    /// it swings at nothing, chasing or not (<see cref="AimlessChancePerSecond"/>): not every attack is aimed. A hit or a parry stops its attack (the
    /// walker's knockback and stun play out).
    /// </summary>
    [RequireComponent(typeof(PatrolWalker), typeof(Senses), typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class MeleeAttacker : MonoBehaviour, IParryable, IHitboxSource
    {
        public enum Phase { None, Windup, Active, Recovery }

        /// <summary>One attack: when it's chosen, its timings (matching its animation), how it moves, and its hit box.</summary>
        [Serializable]
        public sealed class Attack
        {
            [Tooltip("Its animation state.")]
            public string name = "attack";
            [Tooltip("Chosen when the player's near edge is at least this far in front of its feet, units.")]
            [Min(0f)] public float minReach;
            [Tooltip("... and at most this far, units.")]
            [Min(0f)] public float maxReach = 1.4f;
            [Tooltip("A running attack: only chosen while chasing, never as an aimless swing.")]
            public bool onlyWhileChasing;
            [Tooltip("How often it's chosen against the other attacks in reach.")]
            [Min(0f)] public float weight = 1f;
            [Tooltip("Seconds before the hit box comes out: the tell.")]
            [Min(0f)] public float windupSeconds = 0.5f;
            [Tooltip("Seconds the hit box is out.")]
            [Min(0.02f)] public float activeSeconds = 0.25f;
            [Tooltip("Seconds standing after it: the opening to punish it.")]
            [Min(0f)] public float recoverySeconds = 0.4f;
            [Tooltip("Forward speed during the windup, units/s (0: it stands).")]
            [Min(0f)] public float windupMoveSpeed;
            [Tooltip("Forward speed while the hit box is out, units/s (a lunge; 0: it stands). The lunge stops when the hit lands.")]
            [Min(0f)] public float activeMoveSpeed;
            [Min(1)] public int damage = 1;
            [Tooltip("The hit box's centre from its feet, facing right (mirrored facing left), units.")]
            public Vector2 hitOffset = new Vector2(0.8f, 1.2f);
            [Tooltip("The hit box's size, units.")]
            public Vector2 hitSize = new Vector2(1.2f, 1f);

            public float TotalSeconds => windupSeconds + activeSeconds + recoverySeconds;
        }

        [Header("Chase")]
        [Tooltip("Chasing speed, units/s. Its walk plays faster to match (chase speed / walk speed), so its feet don't slide.")]
        [SerializeField, Min(0f)] float chaseSpeed = 1.45f;
        [Tooltip("It stops closing in when the player's centre is this close, units (inside its close attacks' reach, so it doesn't walk into them).")]
        [SerializeField, Min(0f)] float stopDistance = 1f;
        [Tooltip("Its attacks reach the player only if they overlap this height from its feet up, units.")]
        [SerializeField, Min(0.1f)] float reachHeight = 2.5f;

        [Header("Attacks")]
        [SerializeField] Attack[] attacks = Array.Empty<Attack>();
        [Tooltip("Seconds between attacks, at random between these two.")]
        [SerializeField] Vector2 restSeconds = new Vector2(0.6f, 1.4f);
        [Tooltip("Chance per second of swinging at nothing (a random attack that isn't a running one), chasing or not.")]
        [SerializeField, Min(0f)] float aimlessChancePerSecond = 0.08f;
        [Tooltip("Hit areas cut from its attack clips' frames (<Name>.hitshapes.json, tools/art/hit_shapes.py; D23), by attack " +
                 "name. While an attack's hit is out it hits with the boxes of the frame on screen; without them, its hit box.")]
        [SerializeField] TextAsset hitShapes;

        /// <summary>The attack playing now, or null.</summary>
        public Attack CurrentAttack { get; private set; }
        public Phase CurrentPhase { get; private set; }
        /// <summary>Counts attacks started, so a view can tell one attack from the next of the same kind.</summary>
        public int AttackCount { get; private set; }
        /// <summary>The attack playing now was a swing at nothing.</summary>
        public bool IsAimless { get; private set; }
        /// <summary>Its senses have the player: it's after them.</summary>
        public bool IsChasing => senses.Target != null;
        /// <summary>It's moving under its own power while chasing (not standing at a wall, a ledge or the player).</summary>
        public bool IsClosingIn { get; private set; }
        public float ChaseSpeed => chaseSpeed;

        public float AimlessChancePerSecond
        {
            get => aimlessChancePerSecond;
            set => aimlessChancePerSecond = Mathf.Max(0f, value);
        }

        PatrolWalker walker;
        Senses senses;
        Rigidbody2D body;
        Health health;
        float phaseTimer;
        float restTimer;
        int direction = 1;
        bool connected;
        float attackElapsed; // seconds since this attack began (its clip started with it)
        HitShapeSet shapes;
        readonly List<Rect> areas = new List<Rect>(16);
        readonly HashSet<Health> hitThisAttack = new HashSet<Health>();
        readonly List<Attack> candidates = new List<Attack>();

        /// <summary>Set up from code (tests, builders). Its senses are set up on <see cref="Senses"/>.</summary>
        public void Configure(float chase, params Attack[] moves)
        {
            chaseSpeed = Mathf.Max(0f, chase);
            attacks = moves ?? Array.Empty<Attack>();
        }

        /// <summary>Hit areas cut from its clips (see the field's tooltip); null for the attacks' boxes.</summary>
        public TextAsset HitShapes
        {
            get => hitShapes;
            set
            {
                hitShapes = value;
                shapes = null;
            }
        }

        /// <summary>Seconds between attacks, at random between <paramref name="min"/> and <paramref name="max"/>.</summary>
        public void SetRestSeconds(float min, float max) => restSeconds = new Vector2(Mathf.Max(0f, min), Mathf.Max(min, max));

        void Awake()
        {
            walker = GetComponent<PatrolWalker>();
            senses = GetComponent<Senses>();
            body = GetComponent<Rigidbody2D>();
            health = GetComponent<Health>();
        }

        void OnDisable()
        {
            Stop();
            IsClosingIn = false;
            if (walker != null) walker.Paused = false;
        }

        void FixedUpdate()
        {
            IsClosingIn = false;
            if (health.IsDead) return;
            if (walker.IsStunned)
            {
                Stop(); // hit or parried: the walker's knockback and stun play out
                return;
            }

            float dt = Time.fixedDeltaTime;
            restTimer -= dt;
            Collider2D target = senses.Target;

            if (CurrentAttack != null)
            {
                StepAttack(dt);
                return;
            }

            if (restTimer <= 0f)
            {
                Attack pick = target != null ? PickInReach(target) : null;
                bool aimless = pick == null && aimlessChancePerSecond > 0f && UnityEngine.Random.value < aimlessChancePerSecond * dt;
                if (aimless) pick = Pick(0f, aimless: true);
                if (pick != null)
                {
                    Begin(pick, aimless);
                    return;
                }
            }

            if (target == null) walker.Paused = false;
            else if (senses.IsReacting) Stand();
            else Chase(target);
        }

        /// <summary>An attack that reaches the player in front of it, or null (behind it, it turns first: the chase does).</summary>
        Attack PickInReach(Collider2D target)
        {
            Bounds b = target.bounds;
            Vector2 feet = body.position;
            if (b.max.y < feet.y || b.min.y > feet.y + reachHeight) return null; // above or below its reach
            int side = b.center.x >= feet.x ? 1 : -1;
            if (side != walker.Direction) return null;
            float near = side > 0 ? b.min.x - feet.x : feet.x - b.max.x;
            return Pick(Mathf.Max(0f, near), aimless: false);
        }

        Attack Pick(float reach, bool aimless)
        {
            candidates.Clear();
            float total = 0f;
            foreach (Attack a in attacks)
            {
                if (a == null || a.weight <= 0f) continue;
                bool fits = aimless ? !a.onlyWhileChasing : reach >= a.minReach && reach <= a.maxReach;
                if (!fits) continue;
                candidates.Add(a);
                total += a.weight;
            }
            if (candidates.Count == 0) return null;
            float roll = UnityEngine.Random.value * total;
            foreach (Attack a in candidates)
            {
                roll -= a.weight;
                if (roll <= 0f) return a;
            }
            return candidates[candidates.Count - 1];
        }

        void Stand()
        {
            walker.Paused = true;
            Move(0f);
        }

        void Chase(Collider2D target)
        {
            walker.Paused = true;
            float dx = target.bounds.center.x - body.position.x;
            if (Mathf.Abs(dx) > 0.05f) walker.Face(dx > 0f ? 1 : -1);
            IsClosingIn = chaseSpeed > 0f && Mathf.Abs(dx) > stopDistance && !walker.PathBlockedAhead;
            Move(IsClosingIn ? chaseSpeed : 0f);
        }

        void Begin(Attack attack, bool aimless)
        {
            walker.Paused = true;
            CurrentAttack = attack;
            IsAimless = aimless;
            AttackCount++;
            direction = walker.Direction;
            connected = false;
            attackElapsed = 0f;
            hitThisAttack.Clear();
            Enter(Phase.Windup, attack.windupSeconds);
        }

        void StepAttack(float dt)
        {
            phaseTimer -= dt;
            attackElapsed += dt;
            bool timeUp = phaseTimer <= dt * 0.5f; // under half a step left counts as done (float rounding)
            switch (CurrentPhase)
            {
                case Phase.Windup:
                    Move(CurrentAttack.windupMoveSpeed);
                    if (timeUp) Enter(Phase.Active, CurrentAttack.activeSeconds);
                    break;
                case Phase.Active:
                    Move(connected ? 0f : CurrentAttack.activeMoveSpeed); // a grab that lands holds there
                    DealHits();
                    if (timeUp) Enter(Phase.Recovery, CurrentAttack.recoverySeconds);
                    break;
                case Phase.Recovery:
                    Move(0f);
                    if (timeUp) Finish();
                    break;
            }
        }

        void Enter(Phase phase, float seconds)
        {
            CurrentPhase = phase;
            phaseTimer = seconds;
        }

        void Finish()
        {
            Stop();
            restTimer = UnityEngine.Random.Range(restSeconds.x, restSeconds.y);
        }

        void Stop()
        {
            if (CurrentAttack != null) restTimer = Mathf.Max(restTimer, restSeconds.x);
            CurrentAttack = null;
            CurrentPhase = Phase.None;
            IsAimless = false;
        }

        void Move(float speed)
        {
            if (speed > 0f && walker.PathBlockedAhead) speed = 0f;
            Vector2 v = body.linearVelocity;
            v.x = walker.Direction * speed;
            body.linearVelocity = v;
        }

        /// <summary>Where this attack hits now: the boxes cut from the frame of its clip on screen, or its hit box.</summary>
        void GetHitAreas(List<Rect> into)
        {
            if (hitShapes != null) shapes ??= HitShapeSet.Parse(hitShapes);
            HitShapeClip clip = shapes?.Find(CurrentAttack.name);
            if (clip != null)
            {
                clip.AddRects(attackElapsed, body.position, direction < 0, into);
                return;
            }
            into.Add(Hitboxes.Around(body.position + new Vector2(CurrentAttack.hitOffset.x * direction, CurrentAttack.hitOffset.y),
                CurrentAttack.hitSize));
        }

        void DealHits()
        {
            areas.Clear();
            GetHitAreas(areas);
            foreach (Rect area in areas)
            {
                Collider2D hit = Physics2D.OverlapBox(area.center, area.size, 0f, senses.PlayerLayers);
                Health victim = hit != null ? CombatQueries.FindHealth(hit) : null;
                if (victim == null || hitThisAttack.Contains(victim)) continue;
                // A hit they dodged (invulnerable) doesn't count: the swing goes on, and can still catch them.
                if (victim.TakeHit(new DamageInfo(CurrentAttack.damage, body.position, gameObject)) == HitOutcome.Ignored) continue;
                hitThisAttack.Add(victim);
                connected = true;
            }
        }

        /// <summary>Its attack's hit areas while the hit is out (the hitbox overlay).</summary>
        public void GetActiveHitboxes(List<Rect> boxes)
        {
            if (CurrentAttack == null || CurrentPhase != Phase.Active) return;
            GetHitAreas(boxes);
        }

        /// <summary>Parried: the attack stops (the walker's stun holds it still).</summary>
        public void OnParried(GameObject by, float stunSeconds) => Stop();

        void OnDrawGizmosSelected()
        {
            if (CurrentAttack == null || CurrentPhase != Phase.Active) return;
            Gizmos.color = Color.red;
            areas.Clear();
            GetHitAreas(areas);
            foreach (Rect area in areas) Gizmos.DrawWireCube(area.center, area.size);
        }
    }
}
