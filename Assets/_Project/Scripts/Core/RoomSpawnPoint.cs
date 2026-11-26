using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>A place in a room where the player arrives: its position is where the feet go.</summary>
    [DisallowMultipleComponent]
    public sealed class RoomSpawnPoint : MonoBehaviour
    {
        [Tooltip("Name used by exits and doors that lead here, e.g. \"from-hub\". Unique within the room.")]
        [SerializeField] string id;

        public string Id
        {
            get => id;
            set => id = value;
        }

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(0.3f, 1f, 0.5f, 0.8f);
            Vector3 feet = transform.position;
            Gizmos.DrawWireCube(feet + new Vector3(0f, 0.95f, 0f), new Vector3(0.8f, 1.9f, 0f));
        }
    }
}
