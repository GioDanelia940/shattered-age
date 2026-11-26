using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// A door into another room, used with the Interact button. Needs a trigger collider on the Interactable layer.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class Door : MonoBehaviour, IInteractable
    {
        [SerializeField] RoomTransitionChannel transitions;
        [SerializeField] RoomTransitionRequest destination;

        public RoomTransitionRequest Destination => destination;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(RoomTransitionChannel channel, RoomTransitionRequest to)
        {
            transitions = channel;
            destination = to;
        }

        public void Interact(GameObject interactor)
        {
            if (transitions != null) transitions.Raise(destination);
        }
    }
}
