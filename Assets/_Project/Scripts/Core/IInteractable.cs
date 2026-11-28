using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Something the player uses with the Interact button: doors, levers, rest points.
    /// Its trigger collider sits on the Interactable layer, where PlayerInteractor looks for it.
    /// </summary>
    public interface IInteractable
    {
        /// <summary>What Interact does here, shown above it while the player can use it: "Rest", "Talk", "Enter: Hub".</summary>
        string Prompt { get; }

        void Interact(GameObject interactor);
    }
}
