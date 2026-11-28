using ShatteredAge.Core;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShatteredAge.UI
{
    /// <summary>
    /// Shows what Interact would do, above whatever the player can use right now (doors, NPCs, rest points): the key
    /// and the target's <see cref="IInteractable.Prompt"/>, e.g. "E  Rest". Hidden while a menu is open. The view is a
    /// UIDocument with <c>UI/InteractPrompt/InteractPrompt.uxml</c>; without one it still tracks what it would show
    /// (tests).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class InteractPrompt : MonoBehaviour
    {
        const string HiddenClass = "interact-prompt--hidden";

        [Tooltip("The view: a UIDocument showing InteractPrompt.uxml.")]
        [SerializeField] UIDocument document;
        [Tooltip("Whose target to show (the player's).")]
        [SerializeField] PlayerInteractor interactor;
        [Tooltip("Where the key's name comes from. Empty: the fallback key.")]
        [SerializeField] PlayerInputReader input;
        [Tooltip("Raised with true when a menu opens and false when it closes (D14); the prompt hides meanwhile.")]
        [SerializeField] BoolEventChannel menuOpen;
        [Tooltip("Units above the target's trigger where the prompt sits.")]
        [SerializeField, Min(0f)] float heightAbove = 0.3f;
        [Tooltip("The key shown when the input reader can't name one.")]
        [SerializeField] string fallbackKey = "E";

        public bool IsShowing { get; private set; }
        public string Key { get; private set; }
        public string Action { get; private set; }

        VisualElement root;
        Label keyLabel;
        Label actionLabel;
        bool menuIsOpen;

        /// <summary>Set up from code (tests). Call before it's enabled.</summary>
        public void Configure(PlayerInteractor target, UIDocument view = null, BoolEventChannel menu = null)
        {
            interactor = target;
            document = view;
            menuOpen = menu;
        }

        void OnEnable()
        {
            if (menuOpen != null) menuOpen.Raised += OnMenu;
        }

        void OnDisable()
        {
            if (menuOpen != null) menuOpen.Raised -= OnMenu;
            Hide();
        }

        void OnMenu(bool open) => menuIsOpen = open;

        void LateUpdate()
        {
            IInteractable target = interactor != null && interactor.isActiveAndEnabled ? interactor.Current : null;
            if (target == null || (target is Object unityObject && unityObject == null) || menuIsOpen)
            {
                Hide();
                return;
            }

            string key = input != null ? input.InteractKeyName : "";
            Key = string.IsNullOrEmpty(key) ? fallbackKey : key;
            Action = target.Prompt;
            IsShowing = true;

            Bind();
            if (root == null) return;
            keyLabel.text = Key;
            actionLabel.text = Action;
            root.RemoveFromClassList(HiddenClass);
            Place(interactor.CurrentBounds);
        }

        void Place(Bounds bounds)
        {
            Camera cam = Camera.main;
            VisualElement screen = root.panel?.visualTree;
            if (cam == null || screen == null) return;
            // Viewport coordinates map onto the whole panel, whatever the pixel-perfect camera's upscaling does.
            Vector3 viewport = cam.WorldToViewportPoint(new Vector3(bounds.center.x, bounds.max.y + heightAbove, 0f));
            root.style.left = viewport.x * screen.layout.width;
            root.style.top = (1f - viewport.y) * screen.layout.height;
        }

        void Hide()
        {
            IsShowing = false;
            root?.AddToClassList(HiddenClass);
        }

        void Bind()
        {
            if (root != null) return;
            VisualElement tree = document != null ? document.rootVisualElement : null;
            if (tree == null || tree.childCount == 0) return;
            root = tree.Q<VisualElement>("interactPrompt");
            keyLabel = tree.Q<Label>("key");
            actionLabel = tree.Q<Label>("action");
            if (root == null || keyLabel == null || actionLabel == null)
            {
                Debug.LogError($"{name}: the prompt's UXML needs elements named interactPrompt, key and action.", this);
                root = null;
            }
        }
    }
}
