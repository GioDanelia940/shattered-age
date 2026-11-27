using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>An on/off event, e.g. "a menu opened (true) or closed (false)" (D14).</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Events/Bool Event Channel")]
    public sealed class BoolEventChannel : EventChannel<bool>
    {
    }
}
