using System;
using System.IO;
using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// The save slots on disk (D8, D25): <see cref="SlotCount"/> slots, each one whole campaign, one JSON file each
    /// (<c>slot1.json</c> to <c>slot3.json</c>) in <see cref="Directory"/>. A write goes to a temporary file first and
    /// then replaces the old one, so a crash mid-write leaves the last good save. A file that can't be read loads as
    /// nothing (with a warning) rather than stopping the game. Slots are numbered from 0.
    /// </summary>
    public sealed class SaveStore
    {
        public const int SlotCount = 3;

        /// <summary>Where the game keeps its saves: a folder in <see cref="Application.persistentDataPath"/>.</summary>
        public static string DefaultDirectory => Path.Combine(Application.persistentDataPath, "saves");

        public string Directory { get; }

        public SaveStore(string directory) => Directory = directory;

        public static bool IsSlot(int slot) => slot >= 0 && slot < SlotCount;

        public string PathOf(int slot) => Path.Combine(Directory, $"slot{slot + 1}.json");

        public bool Exists(int slot) => IsSlot(slot) && File.Exists(PathOf(slot));

        /// <summary>The slot's campaign, or null if it's empty or can't be read.</summary>
        public SaveData Load(int slot)
        {
            if (!Exists(slot)) return null;
            try
            {
                var data = JsonUtility.FromJson<SaveData>(File.ReadAllText(PathOf(slot)));
                if (data == null) throw new InvalidDataException("empty file");
                return data;
            }
            catch (Exception e)
            {
                Debug.LogWarning($"Save slot {slot + 1} couldn't be read ({e.Message}); it shows as empty. File: {PathOf(slot)}");
                return null;
            }
        }

        public void Save(int slot, SaveData data)
        {
            if (!IsSlot(slot) || data == null) return;
            System.IO.Directory.CreateDirectory(Directory);
            string path = PathOf(slot);
            string temporary = path + ".tmp";
            File.WriteAllText(temporary, JsonUtility.ToJson(data, true));
            if (File.Exists(path)) File.Replace(temporary, path, null);
            else File.Move(temporary, path);
        }

        public void Delete(int slot)
        {
            if (Exists(slot)) File.Delete(PathOf(slot));
        }
    }
}
