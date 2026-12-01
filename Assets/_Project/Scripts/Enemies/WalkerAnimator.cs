using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// A walking enemy's animation view (D16): plays "walk" while its <see cref="PatrolWalker"/> walks under its own
    /// power, and "idle" while it stands (at a turn, or held still by another behaviour). Stunned (hit or parried), it
    /// plays "hurt", or "hurt_back" after a hit from behind, if the controller has it, or else holds the pose it was
    /// in, frozen. With a <see cref="MeleeAttacker"/>, it also plays each attack (the state named after it) from the
    /// start, and the walk while it chases, sped up to the chase speed so its feet don't slide. It never drives
    /// gameplay. The Burnished Husk uses it.
    /// </summary>
    [RequireComponent(typeof(PatrolWalker))]
    [DisallowMultipleComponent]
    public sealed class WalkerAnimator : MonoBehaviour
    {
        public const string Idle = "idle", Walk = "walk", Hurt = "hurt", HurtFromBehind = "hurt_back";

        /// <summary>The last stun it showed was for a hit from behind (<see cref="HurtFromBehind"/>), for tests.</summary>
        public bool LastFlinchFromBehind { get; private set; }

        [Tooltip("The Animator on its sprite (states named idle, walk and after each attack).")]
        [SerializeField] Animator animator;

        /// <summary>The state playing now, for tests.</summary>
        public string Current { get; private set; }

        /// <summary>The playback speed now (above 1 while it chases), for tests.</summary>
        public float Speed { get; private set; } = 1f;

        PatrolWalker walker;
        MeleeAttacker attacker;
        int attackShown;
        bool stunned;
        bool hitFromBehind;
        Health health;

        public void Configure(Animator target) => animator = target;

        void Awake()
        {
            walker = GetComponent<PatrolWalker>();
            health = GetComponent<Health>();
            TryGetComponent(out attacker);
        }

        void OnEnable() => health.Damaged += OnDamaged;

        void OnDisable() => health.Damaged -= OnDamaged;

        void OnDamaged(DamageInfo hit)
        {
            float side = hit.SourcePosition.x - transform.position.x;
            hitFromBehind = Mathf.Abs(side) > 0.01f && (side > 0f ? 1 : -1) != walker.Direction;
        }

        void Update()
        {
            if (walker.IsStunned)
            {
                if (stunned) return;
                stunned = true;
                LastFlinchFromBehind = hitFromBehind;
                hitFromBehind = false; // a parry's stun, with no hit, shows the front one
                string hurt = LastFlinchFromBehind && HasState(HurtFromBehind) ? HurtFromBehind : Hurt;
                if (HasState(hurt)) Play(hurt, 1f);
                else SetSpeed(0f); // frozen in the pose the hit caught it in
                return;
            }
            stunned = false;

            if (attacker != null && attacker.CurrentAttack != null)
            {
                if (attackShown != attacker.AttackCount)
                {
                    attackShown = attacker.AttackCount;
                    Play(attacker.CurrentAttack.name, 1f);
                }
                return;
            }

            bool chasing = attacker != null && attacker.IsClosingIn;
            string next = chasing || walker.IsWalking ? Walk : Idle;
            float speed = chasing && walker.MoveSpeed > 0f ? attacker.ChaseSpeed / walker.MoveSpeed : 1f;
            if (next != Current) Play(next, speed);
            else SetSpeed(speed);
        }

        void Play(string state, float speed)
        {
            Current = state;
            SetSpeed(speed);
            if (HasState(state)) animator.Play(Animator.StringToHash(state), 0, 0f);
        }

        bool HasState(string state) =>
            animator != null && animator.runtimeAnimatorController != null && animator.HasState(0, Animator.StringToHash(state));

        void SetSpeed(float speed)
        {
            Speed = speed;
            if (animator != null) animator.speed = speed;
        }
    }
}
