using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// The training dummy's animation view (D16): plays its Animator state from what the <see cref="TrainingDummy"/>
    /// is doing. In Strike mode its strike phases win (windup, strike, recover; a stun shows as the hit wobble);
    /// otherwise a hit plays the wobble for <c>hitSeconds</c>, then idle. It never drives gameplay.
    /// </summary>
    [RequireComponent(typeof(TrainingDummy))]
    [DisallowMultipleComponent]
    public sealed class TrainingDummyAnimator : MonoBehaviour
    {
        public const string Idle = "idle", Hit = "hit", Windup = "windup", Strike = "strike", Recover = "recover";

        [Tooltip("The Animator on its sprite (states named idle, hit, windup, strike, recover).")]
        [SerializeField] Animator animator;
        [Tooltip("Seconds the hit wobble plays (the hit clip's length).")]
        [SerializeField, Min(0f)] float hitSeconds = 0.45f;

        /// <summary>The state playing now, for tests.</summary>
        public string Current { get; private set; }

        TrainingDummy dummy;
        float hitUntil = float.NegativeInfinity;

        public void Configure(Animator target) => animator = target;

        void Awake() => dummy = GetComponent<TrainingDummy>();

        void OnEnable() => dummy.HitRecorded += OnHit;

        void OnDisable() => dummy.HitRecorded -= OnHit;

        void OnHit(TrainingDummy.Hit hit)
        {
            hitUntil = Time.time + hitSeconds;
            string next = Pick();
            if (next == Hit) Play(Hit); // a new hit restarts the wobble
        }

        void Update()
        {
            string next = Pick();
            if (next != Current) Play(next);
        }

        string Pick()
        {
            if (dummy.CurrentMode == TrainingDummy.Mode.Strike)
            {
                switch (dummy.CurrentStrikePhase)
                {
                    case TrainingDummy.StrikePhase.Windup: return Windup;
                    case TrainingDummy.StrikePhase.Active: return Strike;
                    case TrainingDummy.StrikePhase.Recovery: return Recover;
                    case TrainingDummy.StrikePhase.Stunned: return Hit;
                }
            }
            return Time.time < hitUntil ? Hit : Idle;
        }

        void Play(string state)
        {
            Current = state;
            if (animator == null || animator.runtimeAnimatorController == null) return;
            int hash = Animator.StringToHash(state);
            if (!animator.HasState(0, hash)) hash = Animator.StringToHash(Idle);
            if (animator.HasState(0, hash)) animator.Play(hash, 0, 0f);
        }
    }
}
