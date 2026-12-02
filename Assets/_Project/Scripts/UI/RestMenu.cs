using System;
using System.Collections.Generic;
using ShatteredAge.Core;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShatteredAge.UI
{
    /// <summary>
    /// The rest menu (D14): opens when the player rests at a rest point, lists the weapons they own, and equips the
    /// chosen one by raising the weapon channel (the <see cref="GameSession"/> equips it). While it's open it raises
    /// the menu channel, so player input and time stop. Intent: <see cref="MoveSelection"/>, <see cref="Confirm"/>,
    /// <see cref="Close"/> (driven by <see cref="MenuInputReader"/>, or by tests). The view is a UIDocument with
    /// <c>UI/RestMenu/RestMenu.uxml</c>; without one the menu still works, unseen (tests).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RestMenu : MonoBehaviour, IMenu
    {
        const string HiddenClass = "rest-menu--hidden";
        const string RowClass = "weapon-row";
        const string SelectedClass = "weapon-row--selected";
        const string TagHiddenClass = "weapon-row__tag--hidden";

        [Tooltip("The view: a UIDocument showing RestMenu.uxml.")]
        [SerializeField] UIDocument document;
        [Tooltip("Raised by rest points: open the menu.")]
        [SerializeField] EventChannel openRequested;
        [Tooltip("Raised with true when the menu opens and false when it closes.")]
        [SerializeField] BoolEventChannel menuOpen;
        [Tooltip("Raised with the chosen weapon.")]
        [SerializeField] WeaponChannel weaponChosen;
        [Tooltip("The player's weapons: what can be chosen (read only).")]
        [SerializeField] PlayerWeapons playerWeapons;

        public event Action Opened;
        public event Action Closed;

        public bool IsOpen { get; private set; }
        public int SelectedIndex { get; private set; }
        public IReadOnlyList<WeaponDefinition> Options => options;
        public WeaponDefinition Selected => IsOpen && SelectedIndex < options.Count ? options[SelectedIndex] : null;

        readonly List<WeaponDefinition> options = new List<WeaponDefinition>();
        readonly List<VisualElement> rows = new List<VisualElement>();
        VisualElement root;
        VisualElement list;

        /// <summary>Set up from code (tests). Call before it's enabled.</summary>
        public void Configure(PlayerWeapons weapons, EventChannel openChannel, BoolEventChannel openState, WeaponChannel chosen,
            UIDocument view = null)
        {
            playerWeapons = weapons;
            openRequested = openChannel;
            menuOpen = openState;
            weaponChosen = chosen;
            document = view;
        }

        void OnEnable()
        {
            if (openRequested != null) openRequested.Raised += Open;
        }

        void Start() => BindView(); // the UIDocument builds its tree in its own OnEnable

        void OnDisable()
        {
            if (openRequested != null) openRequested.Raised -= Open;
            Close();
        }

        /// <summary>Shows the owned weapons, with the equipped one selected.</summary>
        public void Open()
        {
            if (IsOpen || playerWeapons == null) return;
            options.Clear();
            options.AddRange(playerWeapons.Owned());
            if (options.Count == 0) return;

            IsOpen = true;
            SelectedIndex = Mathf.Max(0, options.IndexOf(playerWeapons.Equipped));
            BindView();
            BuildRows();
            root?.RemoveFromClassList(HiddenClass);
            if (menuOpen != null) menuOpen.Raise(true);
            Opened?.Invoke();
        }

        /// <summary>The UI map's step (<see cref="IMenu"/>): up and down move through the weapons.</summary>
        public void Navigate(int dx, int dy)
        {
            if (dy != 0) MoveSelection(dy);
        }

        /// <summary>Cancel: closes without changing anything.</summary>
        public void Back() => Close();

        /// <summary>Moves the selection by <paramref name="delta"/> rows (+1 is down), wrapping around.</summary>
        public void MoveSelection(int delta)
        {
            if (!IsOpen || options.Count == 0) return;
            Select(((SelectedIndex + delta) % options.Count + options.Count) % options.Count);
        }

        public void Select(int index)
        {
            if (!IsOpen || index < 0 || index >= options.Count) return;
            SelectedIndex = index;
            RefreshRows();
        }

        /// <summary>Equips the selected weapon and closes.</summary>
        public void Confirm()
        {
            WeaponDefinition chosen = Selected;
            if (chosen == null) return;
            if (weaponChosen != null) weaponChosen.Raise(chosen.id);
            Close();
        }

        /// <summary>Closes without changing anything.</summary>
        public void Close()
        {
            if (!IsOpen) return;
            IsOpen = false;
            root?.AddToClassList(HiddenClass);
            if (menuOpen != null) menuOpen.Raise(false);
            Closed?.Invoke();
        }

        void BindView()
        {
            root = null;
            list = null;
            VisualElement tree = document != null ? document.rootVisualElement : null;
            if (tree == null || tree.childCount == 0) return;
            root = tree.Q<VisualElement>("restMenu");
            list = tree.Q<VisualElement>("weaponList");
            if (root == null || list == null)
            {
                Debug.LogError($"{name}: the rest menu's UXML needs elements named restMenu and weaponList.", this);
                root = null;
                list = null;
                return;
            }
            if (IsOpen) root.RemoveFromClassList(HiddenClass);
            else root.AddToClassList(HiddenClass);
        }

        void BuildRows()
        {
            rows.Clear();
            if (list == null) return;
            list.Clear();
            for (int i = 0; i < options.Count; i++)
            {
                WeaponDefinition weapon = options[i];
                int index = i;

                var row = new VisualElement();
                row.AddToClassList(RowClass);
                var header = new VisualElement();
                header.AddToClassList("weapon-row__header");
                var title = new Label(weapon.displayName);
                title.AddToClassList("weapon-row__name");
                var tag = new Label("Equipped") { name = "equippedTag" };
                tag.AddToClassList("weapon-row__tag");
                header.Add(title);
                header.Add(tag);
                var description = new Label(weapon.description);
                description.AddToClassList("weapon-row__description");
                row.Add(header);
                row.Add(description);

                row.RegisterCallback<PointerEnterEvent>(_ => Select(index));
                row.RegisterCallback<ClickEvent>(_ =>
                {
                    Select(index);
                    Confirm();
                });
                list.Add(row);
                rows.Add(row);
            }
            RefreshRows();
        }

        void RefreshRows()
        {
            WeaponDefinition equipped = playerWeapons != null ? playerWeapons.Equipped : null;
            for (int i = 0; i < rows.Count; i++)
            {
                rows[i].EnableInClassList(SelectedClass, i == SelectedIndex);
                rows[i].Q<Label>("equippedTag")?.EnableInClassList(TagHiddenClass, options[i] != equipped);
            }
        }
    }
}
