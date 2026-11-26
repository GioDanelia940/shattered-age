using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// The running game's progress, held in the Core scene. <see cref="Current"/> is the only global accessor
    /// in runtime code (D9). Progress is in memory for now; saving to disk comes with D8.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameSession : MonoBehaviour
    {
        [Tooltip("Where the player respawns until a rest point sets another place.")]
        [SerializeField] RoomTransitionRequest defaultRespawn;

        public static GameSession Current { get; private set; }

        /// <summary>Scene name of the room the player is in, or empty before the first room.</summary>
        public string CurrentRoom { get; private set; } = string.Empty;

        /// <summary>Where the player comes back after dying.</summary>
        public RoomTransitionRequest Respawn { get; private set; }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        static void ResetStatics() => Current = null;

        public void SetRespawn(RoomTransitionRequest at) => Respawn = at;

        /// <summary>Called by the RoomLoader once the player stands in a new room.</summary>
        public void NotifyRoomEntered(string room) => CurrentRoom = room ?? string.Empty;

        /// <summary>Set up from code (tests).</summary>
        public void Configure(RoomTransitionRequest respawn)
        {
            defaultRespawn = respawn;
            Respawn = respawn;
        }

        void Awake()
        {
            if (Current != null && Current != this)
                Debug.LogWarning($"{name}: a second GameSession replaced the one on {Current.name}.", this);
            Current = this;
            Respawn = defaultRespawn;
        }

        void OnDestroy()
        {
            if (Current == this) Current = null;
        }
    }
}
