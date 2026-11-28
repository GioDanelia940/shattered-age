using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>One line of dialogue: who says it and what they say.</summary>
    public readonly struct DialogueLine
    {
        public readonly string Speaker;
        public readonly string Text;

        public DialogueLine(string speaker, string text)
        {
            Speaker = speaker;
            Text = text;
        }
    }

    /// <summary>Dialogue to show (an NPC's greeting). The dialogue box in the Core scene listens (D14).</summary>
    [CreateAssetMenu(menuName = "Shattered Age/Events/Dialogue Channel")]
    public sealed class DialogueChannel : EventChannel<DialogueLine>
    {
    }
}
