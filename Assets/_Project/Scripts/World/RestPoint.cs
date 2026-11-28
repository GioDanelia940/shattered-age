using System;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// A place to rest, used with Interact (docs/design/core-loop.md). Resting refills health and heal charges,
    /// makes this the respawn, and brings defeated regular enemies back. Then it asks for the rest menu (weapon
    /// choice, D14). Needs a trigger on the Interactable layer and a <see cref="RoomSpawnPoint"/> where the player
    /// respawns.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class RestPoint : MonoBehaviour, IInteractable
    {
        [Tooltip("Where the player respawns after resting here.")]
        [SerializeField] RoomSpawnPoint spawnPoint;
        [Tooltip("Raised after resting here, to open the rest menu (in the Core scene).")]
        [SerializeField] EventChannel restMenuRequested;

        /// <summary>Raised after a rest, for effects and sound.</summary>
        public event Action Rested;

        public RoomSpawnPoint SpawnPoint
        {
            get => spawnPoint;
            set => spawnPoint = value;
        }

        public EventChannel RestMenuRequested
        {
            get => restMenuRequested;
            set => restMenuRequested = value;
        }

        public string Prompt => "Rest";

        public void Interact(GameObject interactor)
        {
            GameSession session = GameSession.Current;
            if (session == null || spawnPoint == null) return;
            session.Rest(new RoomTransitionRequest(gameObject.scene.name, spawnPoint.Id));
            Rested?.Invoke();
            if (restMenuRequested != null) restMenuRequested.Raise();
        }
    }
}
