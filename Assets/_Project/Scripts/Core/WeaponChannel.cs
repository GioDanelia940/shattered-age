using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>A weapon choice, e.g. from the rest menu. <see cref="GameSession"/> listens and equips it (D14).</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Events/Weapon Channel")]
    public sealed class WeaponChannel : EventChannel<WeaponId>
    {
    }
}
