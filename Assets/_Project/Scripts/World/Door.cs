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
        [Tooltip("Where it leads, for the prompt above it (\"Enter: Movement wing\"). Empty: just \"Enter\".")]
        [SerializeField] string label;

        public RoomTransitionRequest Destination => destination;
        public string Prompt => string.IsNullOrEmpty(label) ? "Enter" : "Enter: " + label;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(RoomTransitionChannel channel, RoomTransitionRequest to, string destinationLabel = null)
        {
            transitions = channel;
            destination = to;
            label = destinationLabel;
        }

        public void Interact(GameObject interactor)
        {
            if (transitions != null) transitions.Raise(destination);
        }
    }
}
