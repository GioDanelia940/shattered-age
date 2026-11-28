using System;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// A townsperson (docs/design/hub.md). Interact shows their next line of dialogue on the dialogue channel, cycling
    /// through their lines. For now they only greet; their services (shops, upgrades) come later. Needs a trigger
    /// on the Interactable layer.
    /// </summary>
    [RequireComponent(typeof(Collider2D))]
    [DisallowMultipleComponent]
    public sealed class Npc : MonoBehaviour, IInteractable
    {
        [Tooltip("The name shown with their lines.")]
        [SerializeField] string displayName = "Stranger";
        [Tooltip("What they say, one line per Interact, in order, looping.")]
        [SerializeField, TextArea(2, 4)] string[] lines = { "..." };
        [Tooltip("Where their lines are shown (the dialogue box listens).")]
        [SerializeField] DialogueChannel dialogue;

        /// <summary>Raised after each line, for sound and effects.</summary>
        public event Action<DialogueLine> Spoke;

        public string DisplayName => displayName;
        public string Prompt => "Talk";
        int next;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(string name, string[] spokenLines, DialogueChannel channel)
        {
            displayName = name;
            lines = spokenLines;
            dialogue = channel;
            next = 0;
        }

        public void Interact(GameObject interactor)
        {
            if (lines == null || lines.Length == 0) return;
            var line = new DialogueLine(displayName, lines[next % lines.Length]);
            next = (next + 1) % lines.Length;
            if (dialogue != null) dialogue.Raise(line);
            Spoke?.Invoke(line);
        }
    }
}
