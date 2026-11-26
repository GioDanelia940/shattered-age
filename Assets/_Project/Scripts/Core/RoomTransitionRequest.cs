using System;
using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>A place to send the player: a room (its scene name) and a spawn point in it.</summary>
    [Serializable]
    public struct RoomTransitionRequest
    {
        [Tooltip("Scene name of the target room. Scene names must be unique in the project.")]
        [SerializeField] string room;
        [Tooltip("Id of a RoomSpawnPoint in that room. Empty uses the room's default spawn point.")]
        [SerializeField] string spawn;

        bool reload; // not serialized: only code asks for it (respawning)

        public RoomTransitionRequest(string room, string spawn, bool reload = false)
        {
            this.room = room;
            this.spawn = spawn;
            this.reload = reload;
        }

        public string Room => room;
        public string Spawn => spawn;
        public bool IsValid => !string.IsNullOrEmpty(room);

        /// <summary>Reload the room even if the player is already in it, so everything in it starts fresh.</summary>
        public bool Reload => reload;

        public RoomTransitionRequest WithReload() => new RoomTransitionRequest(room, spawn, true);

        public override string ToString() => string.IsNullOrEmpty(spawn) ? room : room + "/" + spawn;
    }
}
