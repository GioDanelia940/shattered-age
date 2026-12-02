using System;
using System.Collections.Generic;
using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShatteredAge.UI
{
    /// <summary>
    /// The pause menu (D25): Pause (Esc, Start) opens it; Resume, Quit to title (the game saves first) or Quit game.
    /// Cancel resumes. There's no save or load here: the campaign saves by itself (<see cref="GameSession"/>). It opens
    /// on the pause channel and, while open, raises the menu channel, so time and player input stop; Quit to title
    /// raises the quit-to-title channel (<see cref="GameFlow"/>). Intent through <see cref="IMenu"/>; the mouse works
    /// too. The view is a UIDocument with <c>UI/PauseMenu/PauseMenu.uxml</c>; without one it works unseen (tests).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PauseMenu : MonoBehaviour, IMenu
    {
        public enum Item { Resume, QuitToTitle, QuitGame }

        const string HiddenClass = "pause-menu--hidden";
        const string ItemClass = "menu-item";
        const string SelectedClass = "menu-item--selected";

        [Tooltip("The view: a UIDocument showing PauseMenu.uxml.")]
        [SerializeField] UIDocument document;
        [Tooltip("Raised when Pause is pressed: open the menu.")]
        [SerializeField] EventChannel pauseRequested;
        [Tooltip("Raised with true when the menu opens and false when it closes.")]
        [SerializeField] BoolEventChannel menuOpen;
        [Tooltip("Raised by Quit to title.")]
        [SerializeField] EventChannel quitToTitle;

        public bool IsOpen { get; private set; }
        public Item Selected { get; private set; }

        static readonly Item[] Items = { Item.Resume, Item.QuitToTitle, Item.QuitGame };
        readonly List<VisualElement> rows = new List<VisualElement>();
        VisualElement root, list;
        Label note;

        /// <summary>Set up from code (tests). Call before it's enabled.</summary>
        public void Configure(EventChannel pause, BoolEventChannel openState, EventChannel quit, UIDocument view = null)
        {
            pauseRequested = pause;
            menuOpen = openState;
            quitToTitle = quit;
            document = view;
        }

        void OnEnable()
        {
            if (pauseRequested != null) pauseRequested.Raised += Open;
        }

        void Start() => BindView();

        void OnDisable()
        {
            if (pauseRequested != null) pauseRequested.Raised -= Open;
            Close();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            Selected = Item.Resume;
            BindView();
            BuildRows();
            if (note != null)
            {
                GameSession session = GameSession.Current;
                note.text = session != null && session.ActiveSlot >= 0
                    ? $"Slot {session.ActiveSlot + 1}: your journey saves as you play."
                    : "Development session: nothing is saved.";
            }
            root?.RemoveFromClassList(HiddenClass);
            if (menuOpen != null) menuOpen.Raise(true);
        }

        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            root?.AddToClassList(HiddenClass);
            if (menuOpen != null) menuOpen.Raise(false);
        }

        public void Navigate(int dx, int dy)
        {
            if (!IsOpen || dy == 0) return;
            Selected = Items[((Array.IndexOf(Items, Selected) + dy) % Items.Length + Items.Length) % Items.Length];
            Refresh();
        }

        public void Confirm()
        {
            if (!IsOpen) return;
            switch (Selected)
            {
                case Item.Resume:
                    Close();
                    break;
                case Item.QuitToTitle:
                    Close();
                    if (quitToTitle != null) quitToTitle.Raise();
                    break;
                case Item.QuitGame:
                    Close();
#if UNITY_EDITOR
                    UnityEditor.EditorApplication.isPlaying = false;
#else
                    Application.Quit(); // the session saves on quit
#endif
                    break;
            }
        }

        /// <summary>Cancel resumes.</summary>
        public void Back() => Close();

        void BindView()
        {
            root = null;
            VisualElement tree = document != null ? document.rootVisualElement : null;
            if (tree == null || tree.childCount == 0) return;
            root = tree.Q<VisualElement>("pauseMenu");
            list = tree.Q<VisualElement>("pauseList");
            note = tree.Q<Label>("saveNote");
            if (root == null || list == null)
            {
                Debug.LogError($"{name}: PauseMenu.uxml needs elements named pauseMenu and pauseList.", this);
                root = null;
                return;
            }
            root.EnableInClassList(HiddenClass, !IsOpen);
        }

        void BuildRows()
        {
            rows.Clear();
            if (list == null) return;
            list.Clear();
            foreach (Item item in Items)
            {
                Item it = item;
                var row = new Label(item == Item.Resume ? "Resume" : item == Item.QuitToTitle ? "Quit to title" : "Quit game");
                row.AddToClassList(ItemClass);
                row.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    Selected = it;
                    Refresh();
                });
                row.RegisterCallback<ClickEvent>(_ =>
                {
                    Selected = it;
                    Confirm();
                });
                list.Add(row);
                rows.Add(row);
            }
            Refresh();
        }

        void Refresh()
        {
            for (int i = 0; i < rows.Count; i++) rows[i].EnableInClassList(SelectedClass, Items[i] == Selected);
        }
    }
}
