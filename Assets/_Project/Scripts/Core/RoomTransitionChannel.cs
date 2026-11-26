using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Requests to move the player to another room or spawn point. Exits, doors, death and the debug menu
    /// raise it; the RoomLoader in the Core scene handles it.
    /// </summary>
    [CreateAssetMenu(menuName = "Shattered Age/Events/Room Transition Channel")]
    public sealed class RoomTransitionChannel : EventChannel<RoomTransitionRequest>
    {
    }
}
