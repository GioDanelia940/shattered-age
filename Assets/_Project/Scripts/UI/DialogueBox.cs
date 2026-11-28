using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShatteredAge.UI
{
    /// <summary>
    /// Shows dialogue from the dialogue channel (an NPC's greeting) in a box at the bottom of the screen, then hides
    /// it after a few seconds; a new line replaces the current one. It doesn't pause anything. The view is a UIDocument
    /// with <c>UI/DialogueBox/DialogueBox.uxml</c>; without one it still tracks what it would show (tests).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DialogueBox : MonoBehaviour
    {
        const string HiddenClass = "dialogue-box--hidden";

        [Tooltip("The view: a UIDocument showing DialogueBox.uxml.")]
        [SerializeField] UIDocument document;
        [Tooltip("Lines to show.")]
        [SerializeField] DialogueChannel dialogue;
        [Tooltip("Seconds a line stays up.")]
        [SerializeField, Min(0.5f)] float showSeconds = 4f;

        public bool IsShowing { get; private set; }
        public DialogueLine Current { get; private set; }

        VisualElement root;
        Label speaker;
        Label text;
        float hideTimer;

        /// <summary>Set up from code (tests). Call before it's enabled.</summary>
        public void Configure(DialogueChannel channel, float seconds, UIDocument view = null)
        {
            dialogue = channel;
            showSeconds = Mathf.Max(0.5f, seconds);
            document = view;
        }

        void OnEnable()
        {
            if (dialogue != null) dialogue.Raised += Show;
        }

        void OnDisable()
        {
            if (dialogue != null) dialogue.Raised -= Show;
            Hide();
        }

        public void Show(DialogueLine line)
        {
            Current = line;
            IsShowing = true;
            hideTimer = showSeconds;
            Bind();
            if (root == null) return;
            speaker.text = line.Speaker;
            text.text = line.Text;
            root.RemoveFromClassList(HiddenClass);
        }

        public void Hide()
        {
            IsShowing = false;
            root?.AddToClassList(HiddenClass);
        }

        void Update()
        {
            if (!IsShowing) return;
            hideTimer -= Time.deltaTime;
            if (hideTimer <= 0f) Hide();
        }

        void Bind()
        {
            if (root != null) return;
            VisualElement tree = document != null ? document.rootVisualElement : null;
            if (tree == null || tree.childCount == 0) return;
            root = tree.Q<VisualElement>("dialogueBox");
            speaker = tree.Q<Label>("speaker");
            text = tree.Q<Label>("text");
            if (root == null || speaker == null || text == null)
            {
                Debug.LogError($"{name}: the dialogue box's UXML needs elements named dialogueBox, speaker and text.", this);
                root = null;
            }
        }
    }
}
