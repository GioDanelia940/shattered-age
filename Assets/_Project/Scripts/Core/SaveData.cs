using System;
using System.Collections.Generic;

namespace ShatteredAge.Core
{
    /// <summary>
    /// One campaign's progress as it's written to its save slot (D8, D25): plain fields, no Unity object references.
    /// <see cref="GameSession"/> fills it and reads it back. Enums are stored by name, so reordering them doesn't
    /// break old saves. A new field needs a default that suits saves written before it existed (they load with that
    /// default); a change that can't work that way bumps <see cref="CurrentVersion"/> and migrates in
    /// <see cref="GameSession"/>.
    /// </summary>
    [Serializable]
    public sealed class SaveData
    {
        public const int CurrentVersion = 1;

        public int version = CurrentVersion;
        /// <summary>When it was last written, UTC, ISO 8601 (for the slot list).</summary>
        public string savedAt = string.Empty;
        /// <summary>Seconds played in this campaign (game time: menus and pauses don't count).</summary>
        public double playSeconds;

        /// <summary>The rest point she comes back to: where a load puts her.</summary>
        public string respawnRoom = string.Empty;
        public string respawnSpawn = string.Empty;

        public int currency;
        /// <summary>Currency dropped on her last death, waiting where she fell (amount 0: none).</summary>
        public string droppedRoom = string.Empty;
        public float droppedX, droppedY;
        public int droppedAmount;

        public List<string> abilities = new List<string>();
        public List<string> weapons = new List<string>();
        public string equippedWeapon = string.Empty;
        /// <summary>Enemies beaten for good (bosses), by <see cref="PersistentId"/>.</summary>
        public List<string> defeatedForever = new List<string>();
    }
}
