using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;
using Object = UnityEngine.Object;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// Saving (D8, D25): three slots on disk, each one whole campaign, and the session keeping its slot up to date by
    /// itself. Every test writes to a folder of its own, deleted afterwards.
    /// </summary>
    public class SaveTests
    {
        TestWorld world;
        string folder;
        SaveStore store;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            folder = Path.Combine(Application.temporaryCachePath, "save-tests-" + Guid.NewGuid().ToString("N"));
            store = new SaveStore(folder);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null; // let the sessions go before the next test makes its own
            if (Directory.Exists(folder)) Directory.Delete(folder, true);
        }

        GameSession Session()
        {
            GameSession session = world.CreateSession(new RoomTransitionRequest("Yard", "shrine"));
            session.Store = store;
            return session;
        }

        [Test]
        public void TheStore_WritesReadsOverwritesAndErasesASlot()
        {
            Assert.That(store.Exists(1), Is.False);
            store.Save(1, new SaveData { currency = 42, respawnRoom = "Yard", abilities = { "Dash" } });
            Assert.That(File.Exists(Path.Combine(folder, "slot2.json")), Is.True, "on disk, slots count from 1");

            SaveData back = store.Load(1);
            Assert.That(back.currency, Is.EqualTo(42));
            Assert.That(back.respawnRoom, Is.EqualTo("Yard"));
            Assert.That(back.abilities, Does.Contain("Dash"));

            store.Save(1, new SaveData { currency = 7 });
            Assert.That(store.Load(1).currency, Is.EqualTo(7), "a new write replaces the old");
            Assert.That(File.Exists(store.PathOf(1) + ".tmp"), Is.False, "no temporary file left behind");

            store.Delete(1);
            Assert.That(store.Exists(1), Is.False);
            Assert.That(store.Load(1), Is.Null);
            Assert.That(store.Exists(SaveStore.SlotCount), Is.False, "there are only three slots");
        }

        [Test]
        public void AFileThatCantBeRead_LoadsAsEmpty_WithAWarning()
        {
            Directory.CreateDirectory(folder);
            File.WriteAllText(store.PathOf(0), "{ not json");
            LogAssert.Expect(LogType.Warning, new Regex("couldn't be read"));
            Assert.That(store.Load(0), Is.Null);
        }

        [UnityTest]
        public IEnumerator ANewCampaign_BeginsAtTheStart_AndItsSlotIsWrittenAtOnce()
        {
            GameSession session = Session();
            Assert.That(session.ActiveSlot, Is.EqualTo(-1), "no slot until one is played");
            session.Begin(2);
            Assert.That(session.ActiveSlot, Is.EqualTo(2));
            Assert.That(session.Respawn.Room, Is.EqualTo("Yard"), "a new campaign starts at the start");
            Assert.That(store.Exists(2), Is.True, "the slot shows as used at once");
            Assert.That(session.HasAbility(AbilityId.Dash), Is.False, "nothing unlocked yet");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Progress_SurvivesQuitting_AndALoadPutsHerAtHerLastRestPoint()
        {
            GameSession first = Session();
            first.Begin(0);
            first.NotifyRoomEntered("Chapel");
            first.UnlockAbility(AbilityId.Dash);
            first.AddCurrency(30);
            first.MarkDefeated("boss", forever: true);
            first.MarkDefeated("crawler", forever: false);
            first.Rest(new RoomTransitionRequest("Chapel", "altar"));
            first.AddCurrency(5); // after the rest: still kept
            first.End();
            Object.Destroy(first.gameObject);
            yield return null;

            GameSession second = Session();
            second.Begin(0);
            Assert.That(second.HasAbility(AbilityId.Dash), Is.True);
            Assert.That(second.Currency, Is.EqualTo(35));
            Assert.That(second.Respawn.Room, Is.EqualTo("Chapel"), "she comes back at her last rest point");
            Assert.That(second.Respawn.Spawn, Is.EqualTo("altar"));
            Assert.That(second.IsDefeated("boss"), Is.True, "a boss stays beaten");
            Assert.That(second.IsDefeated("crawler"), Is.False, "regular enemies are back: a load is a rest");
        }

        [UnityTest]
        public IEnumerator Resting_Dying_AndUnlocks_AreWrittenAtOnce()
        {
            GameSession session = Session();
            session.Begin(0);
            session.NotifyRoomEntered("Cave");

            session.UnlockAbility(AbilityId.DoubleJump);
            Assert.That(store.Load(0).abilities, Does.Contain("DoubleJump"), "an unlock");

            session.Rest(new RoomTransitionRequest("Chapel", "altar"));
            Assert.That(store.Load(0).respawnRoom, Is.EqualTo("Chapel"), "a rest");

            session.AddCurrency(12);
            session.HandlePlayerDeath(new Vector2(3f, 1f));
            SaveData data = store.Load(0);
            Assert.That(data.currency, Is.Zero, "a death: what she carried dropped");
            Assert.That(data.droppedAmount, Is.EqualTo(12));
            Assert.That(data.droppedRoom, Is.EqualTo("Cave"));
            Assert.That(data.droppedX, Is.EqualTo(3f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator SmallChanges_AreWrittenWithinTheInterval()
        {
            GameSession session = Session();
            session.Begin(0);
            session.AddCurrency(5);
            Assert.That(store.Load(0).currency, Is.Zero, "not on every coin");
            yield return WaitUntil(() => store.Load(0).currency == 5, 3f, "currency should be written within the interval");
        }

        [UnityTest]
        public IEnumerator PlayTime_Counts_AndIsSaved()
        {
            GameSession session = Session();
            session.Begin(1);
            yield return WaitSeconds(0.5f);
            session.End();
            Assert.That(session.ActiveSlot, Is.EqualTo(-1), "ended: no slot");
            Assert.That(store.Load(1).playSeconds, Is.GreaterThan(0.4));
        }

        [UnityTest]
        public IEnumerator ASessionWithoutASlot_WritesNothing()
        {
            GameSession session = Session();
            session.UnlockAbility(AbilityId.Dash);
            session.AddCurrency(10);
            session.Rest(new RoomTransitionRequest("Chapel", "altar"));
            yield return WaitSeconds(0.1f);
            Assert.That(Directory.Exists(folder), Is.False, "development sessions and tests never save");
        }
    }
}
