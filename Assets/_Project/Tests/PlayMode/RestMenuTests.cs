using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShatteredAge.Core;
using ShatteredAge.Player;
using ShatteredAge.UI;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The rest menu (D14): opens on a rest, lists owned weapons, equips through the session, pauses input and time.
    /// Driven through its intent API, without a UIDocument (D11).
    /// </summary>
    public class RestMenuTests
    {
        TestWorld world;
        TestPlayer player;
        GameSession session;
        EventChannel openRequested;
        BoolEventChannel menuOpen;
        WeaponChannel weaponChosen;
        RestMenu menu;
        readonly List<bool> menuStates = new List<bool>();

        [UnitySetUp]
        public IEnumerator SetUp()
        {
            world = new TestWorld();
            openRequested = world.Track(ScriptableObject.CreateInstance<EventChannel>());
            menuOpen = world.Track(ScriptableObject.CreateInstance<BoolEventChannel>());
            weaponChosen = world.Track(ScriptableObject.CreateInstance<WeaponChannel>());
            menuStates.Clear();
            menuOpen.Raised += menuStates.Add;

            session = world.CreateSession(new RoomTransitionRequest("Room", "start"), weaponChosen: weaponChosen);
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            var go = world.Track(new GameObject("TestRestMenu"));
            go.SetActive(false);
            menu = go.AddComponent<RestMenu>();
            menu.Configure(player.Weapons, openRequested, menuOpen, weaponChosen);
            go.SetActive(true);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            menuOpen.Raised -= menuStates.Add;
            world.Cleanup();
            Time.timeScale = 1f;
            yield return null;
        }

        [UnityTest]
        public IEnumerator Resting_OpensTheMenu_WithTheOwnedWeapons_AndTheEquippedOneSelected()
        {
            session.UnlockWeapon(WeaponId.Spear);

            openRequested.Raise();

            Assert.That(menu.IsOpen, Is.True);
            Assert.That(menu.Options.Count, Is.EqualTo(2), "the sword and shield, and the spear: only what's owned");
            Assert.That(menu.Options[0].id, Is.EqualTo(WeaponId.SwordAndShield));
            Assert.That(menu.Options[1].id, Is.EqualTo(WeaponId.Spear));
            Assert.That(menu.Selected.id, Is.EqualTo(session.EquippedWeapon), "the equipped weapon starts selected");
            Assert.That(menuStates, Is.EqualTo(new[] { true }), "opening tells the game a menu is up");
            yield return null;
        }

        [UnityTest]
        public IEnumerator ConfirmingAChoice_EquipsIt_ThroughTheSession_AndCloses()
        {
            session.UnlockWeapon(WeaponId.Spear);
            openRequested.Raise();

            menu.MoveSelection(1);
            Assert.That(menu.Selected.id, Is.EqualTo(WeaponId.Spear));
            menu.Confirm();

            Assert.That(menu.IsOpen, Is.False, "confirming closes the menu");
            Assert.That(session.EquippedWeapon, Is.EqualTo(WeaponId.Spear));
            Assert.That(menuStates, Is.EqualTo(new[] { true, false }));
            yield return new WaitForFixedUpdate();
            Assert.That(player.Combat.Weapon.id, Is.EqualTo(WeaponId.Spear), "the player now holds the spear");
        }

        [UnityTest]
        public IEnumerator Closing_ChangesNothing()
        {
            session.UnlockWeapon(WeaponId.Greatsword);
            openRequested.Raise();
            menu.MoveSelection(1);

            menu.Close();

            Assert.That(menu.IsOpen, Is.False);
            Assert.That(session.EquippedWeapon, Is.EqualTo(GameSession.StartingWeapon), "backing out keeps the weapon");
            Assert.That(menuStates, Is.EqualTo(new[] { true, false }));
            yield return null;
        }

        [UnityTest]
        public IEnumerator TheSelection_WrapsAround()
        {
            session.UnlockWeapon(WeaponId.Greatsword);
            session.UnlockWeapon(WeaponId.TwinDaggers);
            openRequested.Raise();

            menu.MoveSelection(-1);
            Assert.That(menu.SelectedIndex, Is.EqualTo(2), "up from the top goes to the bottom");
            menu.MoveSelection(1);
            Assert.That(menu.SelectedIndex, Is.EqualTo(0), "down from the bottom goes to the top");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WhileTheMenuIsOpen_PlayerInputIsOff_AndTimeStops()
        {
            // The input reader must have the channel before it's enabled.
            player.GameObject.SetActive(false);
            var reader = player.GameObject.AddComponent<PlayerInputReader>();
            reader.MenuOpenChannel = menuOpen;
            player.GameObject.SetActive(true);
            var pauseObject = world.Track(new GameObject("TestMenuPause"));
            pauseObject.SetActive(false);
            pauseObject.AddComponent<MenuPause>().Configure(menuOpen);
            pauseObject.SetActive(true);

            openRequested.Raise();
            Assert.That(reader.MenuOpen, Is.True, "the reader knows a menu has the input");
            Assert.That(player.Controller.MoveInput, Is.EqualTo(Vector2.zero), "the player's intent is cleared");
            Assert.That(Time.timeScale, Is.EqualTo(0f), "time stops while the menu is open");
            yield return null;

            menu.Close();
            Assert.That(reader.MenuOpen, Is.False);
            Assert.That(Time.timeScale, Is.EqualTo(1f), "time runs again");
        }

        [UnityTest]
        public IEnumerator Dying_DoesntOpenTheMenu()
        {
            var rested = world.Track(ScriptableObject.CreateInstance<EventChannel>());
            session.Configure(new RoomTransitionRequest("Room", "start"), rested, weaponChosen);

            session.HandlePlayerDeath(player.Feet); // counts as a rest, but isn't a rest point

            Assert.That(menu.IsOpen, Is.False, "only resting at a rest point opens the menu");
            yield return null;
        }
    }
}
