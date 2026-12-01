using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// A walking enemy's animation view (D16): plays "walk" while its <see cref="PatrolWalker"/> walks under its own
    /// power, and "idle" while it stands (at a turn, stunned, or held still by another behaviour). It never drives
    /// gameplay. The Burnished Husk uses it.
    /// </summary>
    [RequireComponent(typeof(PatrolWalker))]
    [DisallowMultipleComponent]
    public sealed class WalkerAnimator : MonoBehaviour
    {
        public const string Idle = "idle", Walk = "walk";

        [Tooltip("The Animator on its sprite (states named idle and walk).")]
        [SerializeField] Animator animator;

        /// <summary>The state playing now, for tests.</summary>
        public string Current { get; private set; }

        PatrolWalker walker;

        public void Configure(Animator target) => animator = target;

        void Awake() => walker = GetComponent<PatrolWalker>();

        void Update()
        {
            string next = walker.IsWalking ? Walk : Idle;
            if (next != Current) Play(next);
        }

        void Play(string state)
        {
            Current = state;
            if (animator == null || animator.runtimeAnimatorController == null) return;
            int hash = Animator.StringToHash(state);
            if (animator.HasState(0, hash)) animator.Play(hash, 0, 0f);
        }
    }
}
