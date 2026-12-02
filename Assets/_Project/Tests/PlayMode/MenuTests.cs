using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using NUnit.Framework;
using ShatteredAge.Core;
using ShatteredAge.UI;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The title and pause menus (D25), driven through their intent (<see cref="IMenu"/>), without a UIDocument (D11).
    /// </summary>
    public class MenuTests
    {
        TestWorld world;
        string folder;
        SaveStore store;
        BoolEventChannel menuOpen;
        readonly List<bool> menuStates = new List<bool>();
        readonly List<SaveSlotRequest> requests = new List<SaveSlotRequest>();
        EventChannel title;
        SaveSlotChannel slots;
        EventChannel pause;
        EventChannel quit;
        int quits;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            folder = Path.Combine(Application.temporaryCachePath, "menu-tests-" + Guid.NewGuid().ToString("N"));
            store = new SaveStore(folder);
            menuOpen = world.Track(ScriptableObject.CreateInstance<BoolEventChannel>());
            title = world.Track(ScriptableObject.CreateInstance<EventChannel>());
            slots = world.Track(ScriptableObject.CreateInstance<SaveSlotChannel>());
            pause = world.Track(ScriptableObject.CreateInstance<EventChannel>());
            quit = world.Track(ScriptableObject.CreateInstance<EventChannel>());
            menuStates.Clear();
            requests.Clear();
            quits = 0;
            menuOpen.Raised += menuStates.Add;
            slots.Raised += requests.Add;
            quit.Raised += CountQuit;
        }

        void CountQuit() => quits++;

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            menuOpen.Raised -= menuStates.Add;
            slots.Raised -= requests.Add;
            quit.Raised -= CountQuit;
            world.Cleanup();
            yield return null;
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        TitleMenu CreateTitle()
        {
            var go = world.Track(new GameObject("TestTitleMenu"));
            go.SetActive(false);
            var menu = go.AddComponent<TitleMenu>();
            menu.Configure(title, menuOpen, slots);
            menu.Store = store;
            go.SetActive(true);
            return menu;
        }

        PauseMenu CreatePause()
        {
            var go = world.Track(new GameObject("TestPauseMenu"));
            go.SetActive(false);
            var menu = go.AddComponent<PauseMenu>();
            menu.Configure(pause, menuOpen, quit);
            go.SetActive(true);
            return menu;
        }

        // ---------- Title ----------

        [Test]
        public void Title_OpensOnItsChannel_OnStart_AndTakesTheInput()
        {
            TitleMenu menu = CreateTitle();
            title.Raise();
            Assert.That(menu.IsOpen, Is.True);
            Assert.That(menu.Current, Is.EqualTo(TitleMenu.Screen.Main));
            Assert.That(menu.SelectedMainItem, Is.EqualTo(TitleMenu.MainItem.Start));
            Assert.That(menuStates, Is.EqualTo(new[] { true }), "it raises the menu channel: time and player input stop");
        }

        [Test]
        public void Title_Start_ShowsTheSlots_AndAnEmptySlotPlaysANewCampaign()
        {
            TitleMenu menu = CreateTitle();
            menu.Open();
            menu.Confirm(); // Start
            Assert.That(menu.Current, Is.EqualTo(TitleMenu.Screen.Slots));
            Assert.That(menu.Slots.Count, Is.EqualTo(3), "three slots");
            Assert.That(menu.Slots, Has.All.Null, "all empty");

            menu.Navigate(0, 1); // slot 2
            menu.Confirm();
            Assert.That(requests.Count, Is.EqualTo(1));
            Assert.That(requests[0].Slot, Is.EqualTo(1));
            Assert.That(requests[0].Action, Is.EqualTo(SaveSlotAction.Play));
            Assert.That(menu.IsOpen, Is.False, "it closes: the game begins");
            Assert.That(menuStates, Is.EqualTo(new[] { true, false }));
        }

        [Test]
        public void Title_TheSlotList_StartsOnTheMostRecentSave()
        {
            store.Save(0, new SaveData { savedAt = "2026-01-01T10:00:00.0000000Z" });
            store.Save(2, new SaveData { savedAt = "2026-06-01T10:00:00.0000000Z" });
            TitleMenu menu = CreateTitle();
            menu.Open();
            menu.Confirm();
            Assert.That(menu.SelectedSlot, Is.EqualTo(2));
            Assert.That(menu.Slots[1], Is.Null);
            Assert.That(menu.Slots[0], Is.Not.Null);
        }

        [Test]
        public void Title_ErasingAsksFirst_AndOnlyYesErases()
        {
            store.Save(1, new SaveData { savedAt = "2026-06-01T10:00:00.0000000Z" });
            TitleMenu menu = CreateTitle();
            menu.Open();
            menu.Confirm();
            Assert.That(menu.SelectedSlot, Is.EqualTo(1), "the saved slot");

            menu.Navigate(1, 0); // to Erase
            Assert.That(menu.EraseSelected, Is.True);
            menu.Confirm();
            Assert.That(menu.Current, Is.EqualTo(TitleMenu.Screen.ConfirmErase));
            Assert.That(menu.YesSelected, Is.False, "No is the default");
            menu.Confirm(); // No
            Assert.That(menu.Current, Is.EqualTo(TitleMenu.Screen.Slots));
            Assert.That(requests, Is.Empty, "kept");

            menu.Navigate(1, 0);
            menu.Confirm();
            menu.Navigate(1, 0); // to Yes
            menu.Confirm();
            Assert.That(requests.Count, Is.EqualTo(1));
            Assert.That(requests[0].Action, Is.EqualTo(SaveSlotAction.Erase));
            Assert.That(requests[0].Slot, Is.EqualTo(1));
            Assert.That(menu.Current, Is.EqualTo(TitleMenu.Screen.Slots), "back to the slots");
            Assert.That(menu.IsOpen, Is.True);
        }

        [Test]
        public void Title_AnEmptySlot_HasNothingToErase()
        {
            TitleMenu menu = CreateTitle();
            menu.Open();
            menu.Confirm();
            menu.Navigate(1, 0);
            Assert.That(menu.EraseSelected, Is.False);
            menu.Confirm();
            Assert.That(requests.Count, Is.EqualTo(1));
            Assert.That(requests[0].Action, Is.EqualTo(SaveSlotAction.Play), "it just plays");
        }

        [Test]
        public void Title_BackGoesUpAScreen_AndSelectionsWrap()
        {
            TitleMenu menu = CreateTitle();
            menu.Open();
            menu.Navigate(0, 1);
            Assert.That(menu.SelectedMainItem, Is.EqualTo(TitleMenu.MainItem.Quit));
            menu.Navigate(0, 1);
            Assert.That(menu.SelectedMainItem, Is.EqualTo(TitleMenu.MainItem.Start), "wraps");
            menu.Confirm();
            menu.Navigate(0, -1);
            Assert.That(menu.SelectedSlot, Is.EqualTo(2), "wraps to the last slot");
            menu.Back();
            Assert.That(menu.Current, Is.EqualTo(TitleMenu.Screen.Main));
            menu.Back();
            Assert.That(menu.IsOpen, Is.True, "the title can't be closed with Cancel");
        }

        [Test]
        public void Title_SlotText()
        {
            Assert.That(TitleMenu.PlaceName("TestingGround_DoubleJump"), Is.EqualTo("Double Jump"));
            Assert.That(TitleMenu.PlaceName("Chapel"), Is.EqualTo("Chapel"));
            Assert.That(TitleMenu.PlayTime(125), Is.EqualTo("2m"));
            Assert.That(TitleMenu.PlayTime(3 * 3600 + 7 * 60 + 5), Is.EqualTo("3h 07m"));
        }

        // ---------- Pause ----------

        [Test]
        public void Pause_OpensOnPause_AndCancelResumes()
        {
            PauseMenu menu = CreatePause();
            pause.Raise();
            Assert.That(menu.IsOpen, Is.True);
            Assert.That(menu.Selected, Is.EqualTo(PauseMenu.Item.Resume));
            menu.Back();
            Assert.That(menu.IsOpen, Is.False);
            Assert.That(menuStates, Is.EqualTo(new[] { true, false }), "time and input stop, then run again");
        }

        [Test]
        public void Pause_QuitToTitle_ClosesAndAsksTheFlow()
        {
            PauseMenu menu = CreatePause();
            menu.Open();
            menu.Navigate(0, 1);
            Assert.That(menu.Selected, Is.EqualTo(PauseMenu.Item.QuitToTitle));
            menu.Confirm();
            Assert.That(quits, Is.EqualTo(1));
            Assert.That(menu.IsOpen, Is.False);
        }

        [Test]
        public void Pause_SelectionWraps_AndResumeCloses()
        {
            PauseMenu menu = CreatePause();
            menu.Open();
            menu.Navigate(0, -1);
            Assert.That(menu.Selected, Is.EqualTo(PauseMenu.Item.QuitGame), "up from Resume wraps to the bottom");
            menu.Navigate(0, 1);
            menu.Confirm(); // Resume
            Assert.That(menu.IsOpen, Is.False);
            Assert.That(quits, Is.Zero);
        }
    }
}
