using System.Collections;
using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// The game's top level (D25), in the Core scene. Started from Core it shows the title (raising
    /// <c>titleRequested</c>; the title menu opens). A save-slot request then plays a slot (the session begins its
    /// campaign and the room loader takes her to her rest point, or to the start) or erases one; quit-to-title saves,
    /// leaves the room and shows the title again. Pressing Play in a room scene skips the title: a development session
    /// in that room, which is never saved.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class GameFlow : MonoBehaviour
    {
        [SerializeField] GameSession session;
        [SerializeField] RoomLoader loader;
        [Tooltip("Raised to show the title menu.")]
        [SerializeField] EventChannel titleRequested;
        [Tooltip("Play or erase a save slot (the title menu).")]
        [SerializeField] SaveSlotChannel slotRequests;
        [Tooltip("Save and go back to the title (the pause menu).")]
        [SerializeField] EventChannel quitToTitle;

        /// <summary>True from the title until a slot is played.</summary>
        public bool OnTitle { get; private set; }

        /// <summary>Set up from code (tests). Call before it's enabled.</summary>
        public void Configure(GameSession gameSession, RoomLoader roomLoader, EventChannel title, SaveSlotChannel slots,
            EventChannel quit)
        {
            session = gameSession;
            loader = roomLoader;
            titleRequested = title;
            slotRequests = slots;
            quitToTitle = quit;
        }

        void OnEnable()
        {
            if (slotRequests != null) slotRequests.Raised += OnSlotRequested;
            if (quitToTitle != null) quitToTitle.Raised += OnQuitToTitle;
        }

        void OnDisable()
        {
            if (slotRequests != null) slotRequests.Raised -= OnSlotRequested;
            if (quitToTitle != null) quitToTitle.Raised -= OnQuitToTitle;
        }

        void Start()
        {
            if (session == null || loader == null)
            {
                Debug.LogError($"{name}: GameFlow needs the GameSession and the RoomLoader.", this);
                return;
            }
            if (RoomLoader.FindOpenRoom() != null) return; // Play pressed in a room: the loader starts her there
            ShowTitle();
        }

        void ShowTitle()
        {
            OnTitle = true;
            if (titleRequested != null) titleRequested.Raise();
        }

        void OnSlotRequested(SaveSlotRequest request)
        {
            if (session == null || !SaveStore.IsSlot(request.Slot)) return;
            if (request.Action == SaveSlotAction.Erase)
            {
                if (request.Slot != session.ActiveSlot) session.Store.Delete(request.Slot);
                return;
            }
            if (!OnTitle) return;
            OnTitle = false;
            session.Begin(request.Slot);
            loader.Go(session.Respawn.WithReload());
        }

        void OnQuitToTitle()
        {
            if (OnTitle || session == null) return;
            OnTitle = true; // at once, so a second request doesn't start a second exit
            session.End();
            StartCoroutine(LeaveForTitle());
        }

        IEnumerator LeaveForTitle()
        {
            yield return loader.LeaveRoom();
            ShowTitle();
        }
    }
}
