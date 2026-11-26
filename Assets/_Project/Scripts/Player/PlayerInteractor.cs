using System.Collections.Generic;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Uses the nearest <see cref="IInteractable"/> the player overlaps (doors, levers, rest points) when
    /// <see cref="PressInteract"/> is called. Driven by PlayerInputReader, tests or cutscenes.
    /// </summary>
    [RequireComponent(typeof(CapsuleCollider2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerInteractor : MonoBehaviour
    {
        [Tooltip("Layers holding interactable triggers (normally Interactable).")]
        [SerializeField] LayerMask interactableLayers;

        public LayerMask InteractableLayers
        {
            get => interactableLayers;
            set => interactableLayers = value;
        }

        Collider2D bodyCollider;
        readonly List<Collider2D> hits = new List<Collider2D>(4);
        bool pressed;

        /// <summary>Request an interaction; it happens on the next physics step.</summary>
        public void PressInteract() => pressed = true;

        void Awake() => bodyCollider = GetComponent<CapsuleCollider2D>();

        void OnDisable() => pressed = false;

        void FixedUpdate()
        {
            if (!pressed) return;
            pressed = false;

            var filter = new ContactFilter2D { useTriggers = true };
            filter.SetLayerMask(interactableLayers);
            int count = bodyCollider.Overlap(filter, hits);

            IInteractable nearest = null;
            float nearestDistance = float.MaxValue;
            for (int i = 0; i < count; i++)
            {
                if (!hits[i].TryGetComponent(out IInteractable interactable)) continue;
                float distance = Vector2.Distance(hits[i].bounds.center, bodyCollider.bounds.center);
                if (distance >= nearestDistance) continue;
                nearest = interactable;
                nearestDistance = distance;
            }
            nearest?.Interact(gameObject);
        }
    }
}
