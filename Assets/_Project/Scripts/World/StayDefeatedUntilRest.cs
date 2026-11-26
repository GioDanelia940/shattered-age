using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// Keeps a defeated enemy gone when its room loads again, until the player rests (docs/design/core-loop.md).
    /// Bosses use <c>permanent</c> and never come back. Needs a <see cref="PersistentId"/> with an id;
    /// without one, the enemy is simply back every time.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(PersistentId))]
    [DisallowMultipleComponent]
    public sealed class StayDefeatedUntilRest : MonoBehaviour
    {
        [Tooltip("Never comes back, even after resting (bosses).")]
        [SerializeField] bool permanent;

        public bool Permanent
        {
            get => permanent;
            set => permanent = value;
        }

        Health health;
        PersistentId persistentId;

        void Awake()
        {
            health = GetComponent<Health>();
            persistentId = GetComponent<PersistentId>();

            GameSession session = GameSession.Current;
            if (session != null && persistentId.IsSet && session.IsDefeated(persistentId.Id))
                gameObject.SetActive(false);
        }

        void OnEnable() => health.Died += OnDied;

        void OnDisable() => health.Died -= OnDied;

        void OnDied()
        {
            GameSession session = GameSession.Current;
            if (session != null && persistentId.IsSet) session.MarkDefeated(persistentId.Id, permanent);
        }
    }
}
