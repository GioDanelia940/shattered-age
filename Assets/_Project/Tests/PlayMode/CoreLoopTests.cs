using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.World;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The core loop (docs/design/core-loop.md): heal charges, rest points, enemies that stay defeated until a rest,
    /// currency dropped on death and recovered, and hazards. Built in code with default settings (D11).
    /// </summary>
    public class CoreLoopTests
    {
        TestWorld world;
        EventChannel rested;
        RoomTransitionChannel transitions;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            rested = world.Track(ScriptableObject.CreateInstance<EventChannel>());
            transitions = world.Track(ScriptableObject.CreateInstance<RoomTransitionChannel>());
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null; // let Destroy finish, so the next test's GameSession doesn't meet this one
        }

        // ---------- Healing ----------

        [UnityTest]
        public IEnumerator Healing_SpendsACharge_AndHealsAfterTheUseTime()
        {
            TestPlayer player = null;
            yield return HurtPlayerOnGround(3, p => player = p); // 5 -> 2 HP

            player.Healing.PressHeal();
            yield return WaitSeconds(world.Healing.useSeconds * 0.5f);
            Assert.That(player.Healing.IsHealing, Is.True, "healing should be under way");
            Assert.That(player.Health.Current, Is.EqualTo(2), "no health until the use time has passed");

            yield return WaitUntil(() => !player.Healing.IsHealing, world.Healing.useSeconds + 0.2f, "healing never finished");
            Assert.That(player.Health.Current, Is.EqualTo(2 + world.Healing.healAmount), "one charge should heal healAmount");
            Assert.That(player.Healing.Charges, Is.EqualTo(world.Healing.maxCharges - 1), "one charge should be spent");
        }

        [UnityTest]
        public IEnumerator Healing_DoesNothingAtFullHealth()
        {
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Healing.PressHeal();
            yield return WaitSeconds(0.1f);

            Assert.That(player.Healing.IsHealing, Is.False, "healing at full health would waste a charge");
            Assert.That(player.Healing.Charges, Is.EqualTo(world.Healing.maxCharges));
        }

        [UnityTest]
        public IEnumerator Healing_DoesNothingWithoutCharges()
        {
            world.Healing.maxCharges = 0;
            TestPlayer player = null;
            yield return HurtPlayerOnGround(3, p => player = p);

            player.Healing.PressHeal();
            yield return WaitSeconds(world.Healing.useSeconds + 0.2f);

            Assert.That(player.Health.Current, Is.EqualTo(2), "no charges, no healing");
        }

        [UnityTest]
        public IEnumerator GettingHitWhileHealing_CancelsIt_AndKeepsTheCharge()
        {
            TestPlayer player = null;
            yield return HurtPlayerOnGround(3, p => player = p);
            yield return WaitUntil(() => !player.Health.IsInvulnerable, 2f, "invulnerability never ended");

            player.Healing.PressHeal();
            yield return WaitSeconds(world.Healing.useSeconds * 0.3f);
            Assert.That(player.Healing.IsHealing, Is.True, "healing should be under way");
            player.Health.TryTakeDamage(new DamageInfo(1, player.Feet + Vector2.right));
            yield return WaitSeconds(world.Healing.useSeconds);

            Assert.That(player.Healing.IsHealing, Is.False, "the hit should cancel healing");
            Assert.That(player.Health.Current, Is.EqualTo(1), "the heal shouldn't land after being cancelled");
            Assert.That(player.Healing.Charges, Is.EqualTo(world.Healing.maxCharges), "a cancelled heal keeps its charge");
        }

        [UnityTest]
        public IEnumerator WhileHealing_ThePlayerCantMove()
        {
            TestPlayer player = null;
            yield return HurtPlayerOnGround(3, p => player = p);
            float startX = player.Feet.x;

            player.Healing.PressHeal();
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(world.Healing.useSeconds * 0.8f);

            Assert.That(player.Healing.IsHealing, Is.True, "still healing");
            Assert.That(player.Feet.x - startX, Is.LessThan(0.1f), "move input should be ignored while healing");
        }

        // ---------- Resting ----------

        [UnityTest]
        public IEnumerator Resting_RefillsChargesAndHealth_SetsTheRespawn_AndBringsEnemiesBack()
        {
            GameSession session = CreateSession(new RoomTransitionRequest("Elsewhere", "start"));
            session.MarkDefeated("room/enemy", forever: false);
            TestPlayer player = null;
            yield return HurtPlayerOnGround(3, p => player = p, rested);
            player.Healing.PressHeal();
            yield return WaitUntil(() => player.Healing.Charges < world.Healing.maxCharges, 2f, "the heal never used a charge");
            Assert.That(player.Healing.Charges, Is.LessThan(world.Healing.maxCharges), "setup: a charge should be spent");

            RestPoint restPoint = CreateRestPoint(player.Feet, "rest"); // where the knockback left the player
            yield return new WaitForFixedUpdate();
            player.Interactor.PressInteract();
            yield return WaitSeconds(0.1f);

            Assert.That(player.Healing.Charges, Is.EqualTo(world.Healing.maxCharges), "resting refills heal charges");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "resting refills health");
            Assert.That(session.Respawn.Room, Is.EqualTo(restPoint.gameObject.scene.name), "the rest point's room becomes the respawn");
            Assert.That(session.Respawn.Spawn, Is.EqualTo("rest"), "the rest point's spawn becomes the respawn");
            Assert.That(session.IsDefeated("room/enemy"), Is.False, "resting brings defeated enemies back");
        }

        // ---------- Enemies that stay defeated ----------

        [UnityTest]
        public IEnumerator DefeatedEnemy_GivesCurrency_AndStaysGoneUntilTheNextRest()
        {
            GameSession session = CreateSession(new RoomTransitionRequest("Room", "start"));
            Health enemy = CreateRememberedEnemy("room/crawler", permanent: false, reward: 10);

            enemy.TryTakeDamage(new DamageInfo(99, Vector2.zero));
            yield return null;
            Assert.That(session.Currency, Is.EqualTo(10), "killing it should give its currency");
            Assert.That(session.IsDefeated("room/crawler"), Is.True, "it should be remembered as defeated");

            Health reloaded = CreateRememberedEnemy("room/crawler", permanent: false, reward: 10);
            Assert.That(reloaded.gameObject.activeSelf, Is.False, "a defeated enemy shouldn't come back when its room reloads");

            session.Rest(session.Respawn);
            Health afterRest = CreateRememberedEnemy("room/crawler", permanent: false, reward: 10);
            Assert.That(afterRest.gameObject.activeSelf, Is.True, "after a rest it should be back");
        }

        [UnityTest]
        public IEnumerator PermanentlyDefeatedEnemy_StaysGoneEvenAfterResting()
        {
            GameSession session = CreateSession(new RoomTransitionRequest("Room", "start"));
            Health boss = CreateRememberedEnemy("room/boss", permanent: true, reward: 0);

            boss.TryTakeDamage(new DamageInfo(99, Vector2.zero));
            yield return null;
            session.Rest(session.Respawn);

            Health reloaded = CreateRememberedEnemy("room/boss", permanent: true, reward: 0);
            Assert.That(reloaded.gameObject.activeSelf, Is.False, "bosses never come back");
        }

        // ---------- Death and dropped currency ----------

        [Test]
        public void DyingAgainBeforeRecovering_LosesTheEarlierDrop()
        {
            GameSession session = CreateSession(new RoomTransitionRequest("Room", "start"));
            session.AddCurrency(30);
            session.HandlePlayerDeath(new Vector2(1f, 0f));
            Assert.That(session.Dropped.Amount, Is.EqualTo(30), "first death drops everything carried");
            Assert.That(session.Currency, Is.EqualTo(0));

            session.AddCurrency(5);
            RoomTransitionRequest respawn = session.HandlePlayerDeath(new Vector2(2f, 0f));
            Assert.That(session.Dropped.Amount, Is.EqualTo(5), "the new drop replaces the old one");
            Assert.That(session.Dropped.Position, Is.EqualTo(new Vector2(2f, 0f)));
            Assert.That(respawn.Room, Is.EqualTo("Room"), "death sends the player to the respawn");
            Assert.That(respawn.Reload, Is.True, "the respawn room reloads so it starts fresh");

            session.RecoverDroppedCurrency();
            Assert.That(session.Currency, Is.EqualTo(5), "only the latest drop can be recovered");
            Assert.That(session.Dropped.Exists, Is.False);
        }

        [UnityTest]
        public IEnumerator Death_DropsCurrencyAtTheLastSafeGround_RefillsCharges_AndRespawnsThroughTheRoomSystem()
        {
            GameSession session = CreateSession(new RoomTransitionRequest("RespawnRoom", "rest"));
            session.AddCurrency(30);
            TestPlayer player = null;
            yield return HurtPlayerOnGround(3, p => player = p, rested);
            player.DamageResponse.RoomTransitions = transitions;
            player.Healing.PressHeal();
            yield return WaitUntil(() => player.Healing.Charges < world.Healing.maxCharges, 2f, "the heal never used a charge");
            var requests = new List<RoomTransitionRequest>();
            transitions.Raised += requests.Add;
            yield return WaitUntil(() => !player.Health.IsInvulnerable, 2f, "invulnerability never ended");
            Vector2 safe = player.SafeGround.LastSafePosition;

            player.Health.TryTakeDamage(new DamageInfo(99, player.Feet + Vector2.right));
            yield return WaitUntil(() => requests.Count > 0, 3f, "death never sent the player anywhere");

            Assert.That(requests[0].Room, Is.EqualTo("RespawnRoom"), "should go to the respawn room");
            Assert.That(requests[0].Reload, Is.True, "the respawn room should reload");
            Assert.That(session.Currency, Is.EqualTo(0), "everything carried is dropped");
            Assert.That(session.Dropped.Amount, Is.EqualTo(30));
            Assert.That(Vector2.Distance(session.Dropped.Position, safe), Is.LessThan(0.5f), "the drop should be at the last safe ground");
            Assert.That(player.Healing.Charges, Is.EqualTo(world.Healing.maxCharges), "dying counts as resting: charges refill");
        }

        [UnityTest]
        public IEnumerator CurrencyMarker_GivesTheDropBack_WhenThePlayerWalksIntoIt()
        {
            GameSession session = CreateSession(new RoomTransitionRequest("Room", "start"));
            session.AddCurrency(30);
            session.HandlePlayerDeath(new Vector2(5f, 0f)); // dropped in the current room ("" here: no RoomLoader)
            world.CreateGround(-10f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            CreateMarker();

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Feet.x > 7f, 2f, "player never walked past the marker");

            Assert.That(session.Currency, Is.EqualTo(30), "walking into the marker gives the currency back");
            Assert.That(session.Dropped.Exists, Is.False, "the marker should be gone");
        }

        [UnityTest]
        public IEnumerator CurrencyMarker_InAnotherRoom_CantBePickedUpHere()
        {
            GameSession session = CreateSession(new RoomTransitionRequest("Room", "start"));
            session.NotifyRoomEntered("RoomB");
            session.AddCurrency(30);
            session.HandlePlayerDeath(new Vector2(5f, 0f)); // dropped in RoomB
            session.NotifyRoomEntered("RoomA");
            world.CreateGround(-10f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            CreateMarker();

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Feet.x > 7f, 2f, "player never walked past the spot");

            Assert.That(session.Dropped.Exists, Is.True, "the drop belongs to RoomB");
            Assert.That(session.Currency, Is.EqualTo(0));
        }

        // ---------- Hazards ----------

        [UnityTest]
        public IEnumerator Hazard_HurtsThePlayer_AndPutsThemBackOnSafeGround()
        {
            world.CreateGround(-10f, 30f);
            world.CreateHazard(6f, 9f, 0f, 0.5f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Health.Current < player.Health.Max, 2f, "the spikes never hurt the player");
            player.Controller.MoveInput = Vector2.zero;
            yield return WaitSeconds(0.8f);

            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - 1), "spikes deal 1 damage");
            Assert.That(player.Feet.x, Is.LessThan(6f - 0.3f), "should be back on the safe ground before the spikes");
            Assert.That(player.Feet.x, Is.GreaterThan(4f), "should be back where they last stood, not at the start");
            Assert.That(player.Controller.IsGrounded, Is.True, "should be standing again");
        }

        [UnityTest]
        public IEnumerator Hazard_StillSendsThePlayerBack_WhileTheyreInvulnerable()
        {
            world.CreateGround(-10f, 30f);
            world.CreateHazard(6f, 9f, 0f, 0.5f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Health.MakeInvulnerable(5f); // as if just hit by an enemy, or dodging

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Health.Current < player.Health.Max, 2f, "spikes should hurt even an invulnerable player");
            player.Controller.MoveInput = Vector2.zero;
            yield return WaitSeconds(0.8f);

            Assert.That(player.Feet.x, Is.LessThan(6f - 0.3f), "should be back on safe ground, not stuck in the spikes");
        }

        // ---------- Helpers ----------

        /// <summary>A player on flat ground, hurt by <paramref name="damage"/>, once knockback is over and they stand again.</summary>
        IEnumerator HurtPlayerOnGround(int damage, System.Action<TestPlayer> created, EventChannel restedChannel = null)
        {
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p, restedChannel);
            created(player);
            player.Health.TryTakeDamage(new DamageInfo(damage, player.Feet + Vector2.right));
            yield return WaitUntil(() => player.Controller.IsGrounded && !player.Controller.IsControlLocked, 2f,
                "player never recovered from the knockback");
        }

        GameSession CreateSession(RoomTransitionRequest respawn)
        {
            var go = world.Track(new GameObject("TestSession"));
            go.SetActive(false);
            var session = go.AddComponent<GameSession>();
            session.Configure(respawn, rested);
            go.SetActive(true);
            return session;
        }

        RestPoint CreateRestPoint(Vector2 feet, string spawnId)
        {
            var go = world.Track(new GameObject("TestRestPoint") { layer = world.InteractableLayer });
            go.transform.position = feet;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2f, 3f);
            trigger.offset = new Vector2(0f, 1.5f);
            var spawn = new GameObject("Spawn").AddComponent<RoomSpawnPoint>();
            spawn.transform.SetParent(go.transform, false);
            spawn.Id = spawnId;
            var restPoint = go.AddComponent<RestPoint>();
            restPoint.SpawnPoint = spawn;
            return restPoint;
        }

        /// <summary>An enemy-like object that's remembered when defeated. Created inactive, configured, then activated (its Awake checks the session).</summary>
        Health CreateRememberedEnemy(string id, bool permanent, int reward)
        {
            var go = world.Track(new GameObject("TestEnemy") { layer = world.EnemyLayer });
            go.SetActive(false);
            var health = go.AddComponent<Health>();
            health.Configure(1, 0f);
            go.AddComponent<PersistentId>().Id = id;
            go.AddComponent<StayDefeatedUntilRest>().Permanent = permanent;
            go.AddComponent<CurrencyReward>().Amount = reward;
            go.SetActive(true);
            return health;
        }

        void CreateMarker()
        {
            var go = world.Track(new GameObject("TestCurrencyMarker"));
            go.AddComponent<CurrencyMarker>().Configure(null, 1 << world.PlayerLayer, null);
        }
    }
}
