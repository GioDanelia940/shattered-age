using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>Gives the player currency when this object's Health dies (enemies, later breakables).</summary>
    [RequireComponent(typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class CurrencyReward : MonoBehaviour
    {
        [Tooltip("Currency the player gets when this dies.")]
        [SerializeField, Min(0)] int amount = 10;

        public int Amount
        {
            get => amount;
            set => amount = value;
        }

        Health health;

        void Awake() => health = GetComponent<Health>();

        void OnEnable() => health.Died += OnDied;

        void OnDisable() => health.Died -= OnDied;

        void OnDied()
        {
            GameSession session = GameSession.Current;
            if (session != null) session.AddCurrency(amount);
        }
    }
}
