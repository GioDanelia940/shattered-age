using System;
using System.Collections;
using System.IO;
using NUnit.Framework;
using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The game's flow (D25): the title from Core, playing a save slot (a new campaign or a saved one), quitting to the
    /// title, erasing a slot, and Play pressed in a room skipping the title. Rooms are built in code (<see cref="CodeRooms"/>).
    /// </summary>
    public class GameFlowTests
    {
        TestWorld world;
        CodeRooms rooms;
        string folder;
        SaveStore store;
        RoomTransitionChannel channel;
        EventChannel title;
        SaveSlotChannel slots;
        EventChannel quit;
        int titleShown;

        GameSession session;
        RoomLoader loader;
        GameFlow flow;
        TestPlayer player;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            rooms = new CodeRooms(world.GroundLayer);
            folder = Path.Combine(Application.temporaryCachePath, "flow-tests-" + Guid.NewGuid().ToString("N"));
            store = new SaveStore(folder);
            channel = world.Track(ScriptableObject.CreateInstance<RoomTransitionChannel>());
            title = world.Track(ScriptableObject.CreateInstance<EventChannel>());
            slots = world.Track(ScriptableObject.CreateInstance<SaveSlotChannel>());
            quit = world.Track(ScriptableObject.CreateInstance<EventChannel>());
            titleShown = 0;
            title.Raised += CountTitle;
        }

        void CountTitle() => titleShown++;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            title.Raised -= CountTitle;
            world.Cleanup();
            yield return rooms.UnloadAll();
            yield return null;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        /// <summary>A player, a session starting at "Start"/"start", a room loader and the flow, as in the Core scene.</summary>
        void CreateGame()
        {
            player = world.CreatePlayer(new Vector2(0f, 0.02f));
            var go = world.Track(new GameObject("TestGame"));
            go.SetActive(false); // configure before Awake/OnEnable
            session = go.AddComponent<GameSession>();
            session.Configure(new RoomTransitionRequest("Start", "start"));
            session.Store = store;
            loader = go.AddComponent<RoomLoader>();
            loader.Configure(channel, player.Body);
            loader.SceneSource = rooms;
            flow = go.AddComponent<GameFlow>();
            flow.Configure(session, loader, title, slots, quit);
            go.SetActive(true);
        }

        IEnumerator Play(int slot)
        {
            slots.Raise(new SaveSlotRequest(slot, SaveSlotAction.Play));
            yield return WaitUntil(() => loader.CurrentRoom != null && !loader.IsTransitioning, 2f, "the slot's room should load");
        }

        [UnityTest]
        public IEnumerator FromCore_TheTitleShows_AndNoRoomLoads()
        {
            CreateGame();
            yield return null; // Start
            Assert.That(titleShown, Is.EqualTo(1), "the title is the first screen");
            Assert.That(flow.OnTitle, Is.True);
            yield return WaitSeconds(0.2f);
            Assert.That(rooms.Loads, Is.Zero, "nothing loads until a slot is played");
            Assert.That(loader.CurrentRoom, Is.Null);
        }

        [UnityTest]
        public IEnumerator PlayingAnEmptySlot_StartsANewCampaign_InTheStartRoom()
        {
            rooms.Define("Start", ("start", 5f));
            CreateGame();
            yield return null;
            yield return Play(1);
            Assert.That(loader.CurrentRoom.Id, Is.EqualTo("Start"));
            Assert.That(player.Feet.x, Is.EqualTo(5f).Within(0.05f), "on the start's spawn point");
            Assert.That(session.ActiveSlot, Is.EqualTo(1));
            Assert.That(store.Exists(1), Is.True, "the new campaign is saved in its slot");
            Assert.That(flow.OnTitle, Is.False);
        }

        [UnityTest]
        public IEnumerator PlayingASavedSlot_ContinuesAtItsLastRestPoint()
        {
            store.Save(0, new SaveData { respawnRoom = "Chapel", respawnSpawn = "altar", currency = 9, abilities = { "Dash" } });
            rooms.Define("Chapel", ("west", 2f), ("altar", 12f));
            CreateGame();
            yield return null;
            yield return Play(0);
            Assert.That(loader.CurrentRoom.Id, Is.EqualTo("Chapel"));
            Assert.That(player.Feet.x, Is.EqualTo(12f).Within(0.05f), "at the rest point");
            Assert.That(session.Currency, Is.EqualTo(9));
            Assert.That(session.HasAbility(AbilityId.Dash), Is.True);
        }

        [UnityTest]
        public IEnumerator QuitToTitle_SavesLeavesTheRoom_AndShowsTheTitle()
        {
            rooms.Define("Start", ("start", 5f));
            CreateGame();
            yield return null;
            yield return Play(0);
            Scene room = loader.CurrentRoom.gameObject.scene;
            session.AddCurrency(4); // not written yet: small changes wait for the interval

            quit.Raise();
            yield return WaitUntil(() => titleShown == 2, 2f, "the title should show again");
            Assert.That(loader.CurrentRoom, Is.Null, "no room behind the title");
            Assert.That(room.isLoaded, Is.False, "the room was unloaded");
            Assert.That(store.Load(0).currency, Is.EqualTo(4), "quitting saves what wasn't written yet");
            Assert.That(session.ActiveSlot, Is.EqualTo(-1));
            Assert.That(flow.OnTitle, Is.True);

            yield return Play(0);
            Assert.That(loader.CurrentRoom.Id, Is.EqualTo("Start"), "and a slot can be played again");
            Assert.That(session.Currency, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator ErasingASlot_DeletesItsSave()
        {
            store.Save(2, new SaveData { currency = 1 });
            CreateGame();
            yield return null;
            slots.Raise(new SaveSlotRequest(2, SaveSlotAction.Erase));
            Assert.That(store.Exists(2), Is.False);
        }

        [UnityTest]
        public IEnumerator PlayPressedInARoom_SkipsTheTitle_AndSavesNothing()
        {
            rooms.Define("Dev", ("start", 3f));
            yield return rooms.Load("Dev", _ => { }); // the room scene Play was pressed in
            CreateGame();
            yield return null;
            yield return WaitUntil(() => loader.CurrentRoom != null, 1f, "the loader should enter the open room");
            Assert.That(titleShown, Is.Zero, "no title");
            Assert.That(loader.CurrentRoom.Id, Is.EqualTo("Dev"));
            Assert.That(session.ActiveSlot, Is.EqualTo(-1), "a development session: no slot");
        }
    }
}
