using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Root of a room scene (D6). Holds the camera bounds and the room's spawn points.
    /// The room's id is its scene name, which must be unique in the project.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class Room : MonoBehaviour
    {
        [Tooltip("The camera stays inside this shape: a trigger collider on the RoomBounds layer.")]
        [SerializeField] Collider2D bounds;
        [Tooltip("Where the player arrives when no spawn id is given (starting here, debug jumps). Empty uses the first spawn point.")]
        [SerializeField] RoomSpawnPoint defaultSpawn;

        public string Id => gameObject.scene.name;

        public Collider2D Bounds
        {
            get => bounds;
            set => bounds = value;
        }

        public RoomSpawnPoint DefaultSpawn
        {
            get => defaultSpawn != null ? defaultSpawn : GetComponentInChildren<RoomSpawnPoint>();
            set => defaultSpawn = value;
        }

        /// <summary>The spawn point with this id, or the default spawn when the id is empty or unknown.</summary>
        public RoomSpawnPoint FindSpawn(string id)
        {
            if (!string.IsNullOrEmpty(id))
            {
                foreach (RoomSpawnPoint spawn in GetComponentsInChildren<RoomSpawnPoint>())
                    if (spawn.Id == id) return spawn;
                Debug.LogWarning($"Room '{Id}' has no spawn point '{id}'; using the default one.", this);
            }
            return DefaultSpawn;
        }

        /// <summary>The Room at the root of <paramref name="scene"/>, or null if it isn't a room scene.</summary>
        public static Room FindIn(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) return null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out Room room)) return room;
            return null;
        }
    }
}
