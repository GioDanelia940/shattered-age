using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text.RegularExpressions;
using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.UIElements;

namespace ShatteredAge.UI
{
    /// <summary>
    /// The title menu (D25), the game's first screen: Start opens the save slots (three, each one whole campaign), Quit
    /// leaves. Playing a filled slot continues its campaign at her last rest point; playing an empty one starts a new
    /// campaign. A filled slot can be erased after a confirmation. Choices go out on the save-slot channel, and
    /// <see cref="GameFlow"/> carries them out. It opens when the title-requested channel is raised, and while open it
    /// raises the menu channel, so time and player input stop. Intent through <see cref="IMenu"/> (driven by
    /// <see cref="MenuInputReader"/>, or tests); the mouse works too. The view is a UIDocument with
    /// <c>UI/TitleMenu/TitleMenu.uxml</c>; without one the menu still works, unseen (tests).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class TitleMenu : MonoBehaviour, IMenu
    {
        public enum Screen { Main, Slots, ConfirmErase }

        /// <summary>The main screen's items, top to bottom.</summary>
        public enum MainItem { Start, Quit }

        const string HiddenClass = "title-menu--hidden";
        const string ScreenHiddenClass = "title-menu__screen--hidden";
        const string ItemClass = "menu-item";
        const string SelectedClass = "menu-item--selected";

        [Tooltip("The view: a UIDocument showing TitleMenu.uxml.")]
        [SerializeField] UIDocument document;
        [Tooltip("Raised by GameFlow: show the title.")]
        [SerializeField] EventChannel titleRequested;
        [Tooltip("Raised with true when the menu opens and false when it closes.")]
        [SerializeField] BoolEventChannel menuOpen;
        [Tooltip("Raised with the slot to play or erase.")]
        [SerializeField] SaveSlotChannel slotRequests;

        public bool IsOpen { get; private set; }
        public Screen Current { get; private set; }
        public MainItem SelectedMainItem { get; private set; }
        public int SelectedSlot { get; private set; }
        /// <summary>On the slot screen: false is Play, true is Erase (only on a filled slot).</summary>
        public bool EraseSelected { get; private set; }
        /// <summary>On the erase confirmation: false is No (the default), true is Yes.</summary>
        public bool YesSelected { get; private set; }

        /// <summary>The save slots: the session's unless set (tests).</summary>
        public SaveStore Store
        {
            get
            {
                if (store != null) return store;
                GameSession session = GameSession.Current;
                return session != null ? session.Store : null;
            }
            set => store = value;
        }

        /// <summary>What each slot holds, as last read (null: empty).</summary>
        public IReadOnlyList<SaveData> Slots => slots;

        readonly SaveData[] slots = new SaveData[SaveStore.SlotCount];
        readonly List<VisualElement> mainRows = new List<VisualElement>();
        readonly List<VisualElement> slotRows = new List<VisualElement>();
        readonly List<VisualElement> eraseButtons = new List<VisualElement>();
        readonly List<VisualElement> confirmRows = new List<VisualElement>();
        SaveStore store;
        VisualElement root, mainScreen, slotsScreen, confirmScreen, mainList, slotList, confirmList;

        /// <summary>Set up from code (tests). Call before it's enabled.</summary>
        public void Configure(EventChannel title, BoolEventChannel openState, SaveSlotChannel requests, UIDocument view = null)
        {
            titleRequested = title;
            menuOpen = openState;
            slotRequests = requests;
            document = view;
        }

        void OnEnable()
        {
            if (titleRequested != null) titleRequested.Raised += Open;
        }

        void Start() => BindView(); // the UIDocument builds its tree in its own OnEnable

        void OnDisable()
        {
            if (titleRequested != null) titleRequested.Raised -= Open;
            Close();
        }

        public void Open()
        {
            if (IsOpen) return;
            IsOpen = true;
            BindView();
            BuildMain();
            Show(Screen.Main);
            SelectedMainItem = MainItem.Start;
            Refresh();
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
            if (!IsOpen) return;
            switch (Current)
            {
                case Screen.Main:
                    if (dy != 0) SelectedMainItem = (MainItem)Wrap((int)SelectedMainItem + dy, 2);
                    break;
                case Screen.Slots:
                    if (dy != 0)
                    {
                        SelectedSlot = Wrap(SelectedSlot + dy, SaveStore.SlotCount);
                        EraseSelected = false;
                    }
                    if (dx != 0) EraseSelected = dx > 0 && slots[SelectedSlot] != null;
                    break;
                case Screen.ConfirmErase:
                    if (dx != 0 || dy != 0) YesSelected = !YesSelected;
                    break;
            }
            Refresh();
        }

        public void Confirm()
        {
            if (!IsOpen) return;
            switch (Current)
            {
                case Screen.Main:
                    if (SelectedMainItem == MainItem.Start) OpenSlots();
                    else QuitGame();
                    break;
                case Screen.Slots:
                    if (EraseSelected && slots[SelectedSlot] != null)
                    {
                        YesSelected = false;
                        Show(Screen.ConfirmErase);
                        BuildConfirm();
                        Refresh();
                        break;
                    }
                    int slot = SelectedSlot;
                    Close();
                    if (slotRequests != null) slotRequests.Raise(new SaveSlotRequest(slot, SaveSlotAction.Play));
                    break;
                case Screen.ConfirmErase:
                    if (YesSelected && slotRequests != null)
                        slotRequests.Raise(new SaveSlotRequest(SelectedSlot, SaveSlotAction.Erase));
                    EraseSelected = false;
                    OpenSlots(keepSelection: true);
                    break;
            }
        }

        public void Back()
        {
            if (!IsOpen) return;
            if (Current == Screen.ConfirmErase) OpenSlots(keepSelection: true);
            else if (Current == Screen.Slots) Show(Screen.Main);
            Refresh();
        }

        void OpenSlots(bool keepSelection = false)
        {
            ReadSlots();
            if (!keepSelection)
            {
                // the most recent campaign first: what a returning player most likely wants
                SelectedSlot = 0;
                string latest = null;
                for (int i = 0; i < slots.Length; i++)
                    if (slots[i] != null && string.CompareOrdinal(slots[i].savedAt, latest) > 0)
                    {
                        latest = slots[i].savedAt;
                        SelectedSlot = i;
                    }
                EraseSelected = false;
            }
            Show(Screen.Slots);
            BuildSlots();
            Refresh();
        }

        void ReadSlots()
        {
            SaveStore source = Store;
            for (int i = 0; i < slots.Length; i++) slots[i] = source != null ? source.Load(i) : null;
        }

        void Show(Screen screen)
        {
            Current = screen;
            mainScreen?.EnableInClassList(ScreenHiddenClass, screen != Screen.Main);
            slotsScreen?.EnableInClassList(ScreenHiddenClass, screen != Screen.Slots);
            confirmScreen?.EnableInClassList(ScreenHiddenClass, screen != Screen.ConfirmErase);
        }

        static int Wrap(int value, int count) => (value % count + count) % count;

        static void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }

        // ---------- What a slot shows ----------

        /// <summary>A room's name for the slot list: "TestingGround_DoubleJump" shows as "Double Jump".</summary>
        public static string PlaceName(string room)
        {
            if (string.IsNullOrEmpty(room)) return "Unknown";
            string last = room.Substring(room.LastIndexOf('_') + 1);
            return Regex.Replace(last, "(?<=[a-z])(?=[A-Z])", " ");
        }

        /// <summary>Play time as "3h 07m", or "12m" under an hour.</summary>
        public static string PlayTime(double seconds)
        {
            var minutes = (long)(Math.Max(0, seconds) / 60);
            return minutes >= 60 ? $"{minutes / 60}h {minutes % 60:00}m" : $"{minutes}m";
        }

        static string SavedOn(string iso)
        {
            return DateTime.TryParse(iso, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out DateTime when)
                ? when.ToLocalTime().ToString("d MMM yyyy, HH:mm", CultureInfo.InvariantCulture)
                : string.Empty;
        }

        // ---------- The view ----------

        void BindView()
        {
            root = null;
            VisualElement tree = document != null ? document.rootVisualElement : null;
            if (tree == null || tree.childCount == 0) return;
            root = tree.Q<VisualElement>("titleMenu");
            mainScreen = tree.Q<VisualElement>("mainScreen");
            slotsScreen = tree.Q<VisualElement>("slotsScreen");
            confirmScreen = tree.Q<VisualElement>("confirmScreen");
            mainList = tree.Q<VisualElement>("mainList");
            slotList = tree.Q<VisualElement>("slotList");
            confirmList = tree.Q<VisualElement>("confirmList");
            if (root == null || mainList == null || slotList == null || confirmList == null)
            {
                Debug.LogError($"{name}: TitleMenu.uxml needs titleMenu, mainList, slotList and confirmList.", this);
                root = null;
                return;
            }
            root.EnableInClassList(HiddenClass, !IsOpen);
            Show(Current);
        }

        VisualElement Item(string text, Action hover, Action click)
        {
            var row = new Label(text);
            row.AddToClassList(ItemClass);
            row.RegisterCallback<PointerEnterEvent>(_ => hover());
            row.RegisterCallback<ClickEvent>(_ => click());
            return row;
        }

        void BuildMain()
        {
            mainRows.Clear();
            if (mainList == null) return;
            mainList.Clear();
            foreach (MainItem item in new[] { MainItem.Start, MainItem.Quit })
            {
                MainItem it = item;
                VisualElement row = Item(item == MainItem.Start ? "Start" : "Quit", () => { SelectedMainItem = it; Refresh(); },
                    () => { SelectedMainItem = it; Confirm(); });
                mainList.Add(row);
                mainRows.Add(row);
            }
        }

        void BuildSlots()
        {
            slotRows.Clear();
            eraseButtons.Clear();
            if (slotList == null) return;
            slotList.Clear();
            for (int i = 0; i < slots.Length; i++)
            {
                int index = i;
                SaveData data = slots[i];
                var row = new VisualElement();
                row.AddToClassList("slot-row");
                var text = new VisualElement();
                text.AddToClassList("slot-row__text");
                var title = new Label($"Slot {i + 1}");
                title.AddToClassList("slot-row__title");
                var detail = new Label(data == null
                    ? "Empty: a new journey"
                    : $"{PlaceName(data.respawnRoom)}   ·   {PlayTime(data.playSeconds)}   ·   Currency {data.currency}");
                detail.AddToClassList("slot-row__detail");
                text.Add(title);
                text.Add(detail);
                if (data != null)
                {
                    var saved = new Label("Last played " + SavedOn(data.savedAt));
                    saved.AddToClassList("slot-row__saved");
                    text.Add(saved);
                }
                row.Add(text);
                row.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    if (SelectedSlot != index) EraseSelected = false;
                    SelectedSlot = index;
                    Refresh();
                });
                row.RegisterCallback<ClickEvent>(_ =>
                {
                    SelectedSlot = index;
                    EraseSelected = false;
                    Confirm();
                });

                var erase = new Label("Erase");
                erase.AddToClassList("slot-row__erase");
                erase.EnableInClassList("slot-row__erase--hidden", data == null);
                erase.RegisterCallback<PointerEnterEvent>(_ =>
                {
                    SelectedSlot = index;
                    EraseSelected = true;
                    Refresh();
                });
                erase.RegisterCallback<ClickEvent>(e =>
                {
                    e.StopPropagation();
                    SelectedSlot = index;
                    EraseSelected = true;
                    Confirm();
                });
                row.Add(erase);
                slotList.Add(row);
                slotRows.Add(row);
                eraseButtons.Add(erase);
            }
        }

        void BuildConfirm()
        {
            confirmRows.Clear();
            if (confirmList == null) return;
            confirmList.Clear();
            foreach (bool yes in new[] { false, true })
            {
                bool choice = yes;
                VisualElement row = Item(yes ? "Erase it" : "Keep it", () => { YesSelected = choice; Refresh(); },
                    () => { YesSelected = choice; Confirm(); });
                confirmList.Add(row);
                confirmRows.Add(row);
            }
        }

        void Refresh()
        {
            for (int i = 0; i < mainRows.Count; i++) mainRows[i].EnableInClassList(SelectedClass, i == (int)SelectedMainItem);
            for (int i = 0; i < slotRows.Count; i++)
            {
                slotRows[i].EnableInClassList("slot-row--selected", i == SelectedSlot && !EraseSelected);
                eraseButtons[i].EnableInClassList("slot-row__erase--selected", i == SelectedSlot && EraseSelected);
            }
            for (int i = 0; i < confirmRows.Count; i++) confirmRows[i].EnableInClassList(SelectedClass, (i == 1) == YesSelected);
        }
    }
}
