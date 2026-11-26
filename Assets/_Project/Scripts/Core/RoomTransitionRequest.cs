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

        public RoomTransitionRequest(string room, string spawn)
        {
            this.room = room;
            this.spawn = spawn;
        }

        public string Room => room;
        public string Spawn => spawn;
        public bool IsValid => !string.IsNullOrEmpty(room);

        public override string ToString() => string.IsNullOrEmpty(spawn) ? room : room + "/" + spawn;
    }
}
