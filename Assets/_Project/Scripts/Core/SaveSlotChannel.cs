using UnityEngine;

namespace ShatteredAge.Core
{
    public enum SaveSlotAction
    {
        /// <summary>Play the slot: continue its campaign, or start a new one if it's empty.</summary>
        Play,
        /// <summary>Erase the slot's campaign.</summary>
        Erase,
    }

    /// <summary>What the title menu asks of a save slot (D25).</summary>
    public readonly struct SaveSlotRequest
    {
        public readonly int Slot;
        public readonly SaveSlotAction Action;

        public SaveSlotRequest(int slot, SaveSlotAction action)
        {
            Slot = slot;
            Action = action;
        }
    }

    /// <summary>Save-slot requests from the title menu; <see cref="GameFlow"/> carries them out (D14, D25).</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Events/Save Slot Channel")]
    public sealed class SaveSlotChannel : EventChannel<SaveSlotRequest>
    {
    }
}
