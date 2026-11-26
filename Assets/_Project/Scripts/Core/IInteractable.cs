using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Something the player uses with the Interact button: doors, levers, rest points.
    /// Its trigger collider sits on the Interactable layer, where PlayerInteractor looks for it.
    /// </summary>
    public interface IInteractable
    {
        void Interact(GameObject interactor);
    }
}
