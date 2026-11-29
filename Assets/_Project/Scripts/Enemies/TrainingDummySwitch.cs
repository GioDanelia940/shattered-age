using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Enemies
{
    /// <summary>
    /// Interact with a <see cref="TrainingDummy"/> to switch its mode. Sits on a child with a trigger on the
    /// Interactable layer, because the dummy's own collider is on the Enemy layer. The prompt shows the current mode.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TrainingDummySwitch : MonoBehaviour, IInteractable
    {
        [Tooltip("The dummy this switches (normally the parent).")]
        [SerializeField] TrainingDummy dummy;

        public string Prompt => dummy != null ? "Mode: " + dummy.CurrentMode : "Mode";

        public void Configure(TrainingDummy target) => dummy = target;

        void Awake()
        {
            if (dummy == null) dummy = GetComponentInParent<TrainingDummy>();
        }

        public void Interact(GameObject interactor)
        {
            if (dummy != null) dummy.NextMode();
        }
    }
}
