using ShatteredAge.Combat;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// A floor that breaks when hit hard enough: it has a <see cref="Health"/> on the Ground layer and disappears
    /// when it dies. Only attacks whose target layers include Ground reach it (the down slam). Add a
    /// <see cref="ShatteredAge.Core.PersistentId"/> and a permanent <see cref="StayDefeatedUntilRest"/> to keep it broken.
    /// </summary>
    [RequireComponent(typeof(Health), typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class WeakFloor : MonoBehaviour
    {
        Health health;

        void Awake() => health = GetComponent<Health>();

        void OnEnable() => health.Died += Break;

        void OnDisable() => health.Died -= Break;

        void Break() => gameObject.SetActive(false);
    }
}
