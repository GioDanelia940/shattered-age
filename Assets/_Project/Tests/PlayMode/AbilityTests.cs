using System.Collections;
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
    /// Movement abilities (docs/design/abilities.md) and how they're unlocked. Built in code with default settings
    /// (D11); without a GameSession the test player has every ability.
    /// </summary>
    public class AbilityTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            world.PlayerAbilities.AddRange((AbilityId[])System.Enum.GetValues(typeof(AbilityId)));
        }

        [Test]
        public void ADevelopmentSession_StartsWithEveryAbility_ANormalOneWithNone()
        {
            var dev = new GameObject("DevSession");
            dev.SetActive(false);
            var devSession = dev.AddComponent<GameSession>();
            devSession.StartWithAllAbilities = true;
            dev.SetActive(true);
            try
            {
                foreach (AbilityId ability in System.Enum.GetValues(typeof(AbilityId)))
                    Assert.That(devSession.HasAbility(ability), Is.True, $"{ability} while testing");
            }
            finally
            {
                Object.DestroyImmediate(dev);
            }

            var normal = new GameObject("Session").AddComponent<GameSession>();
            try
            {
                Assert.That(normal.HasAbility(AbilityId.Dash), Is.False, "the real game starts with none");
            }
            finally
            {
                Object.DestroyImmediate(normal.gameObject);
            }
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null; // let Destroy finish before the next test
        }

        // ---------- Dash ----------

        [UnityTest]
        public IEnumerator Dash_OnTheGround_CoversTheConfiguredDistance_AtTheSameHeight()
        {
            world.CreateGround(-10f, 40f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            float startX = player.Feet.x;

            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the dash never started");
            yield return WaitUntil(() => !player.Dash.IsDashing, 1f, "the dash never ended");

            Assert.That(player.Feet.x - startX, Is.EqualTo(world.Dash.distance).Within(0.4f), "a dash should cover its distance");
            Assert.That(player.Feet.y, Is.EqualTo(0f).Within(0.05f), "a ground dash stays on the ground");
            Assert.That(player.Controller.IsOverridden, Is.False, "control should be handed back after the dash");
        }

        [UnityTest]
        public IEnumerator Dash_GoesTheHeldDirection_AndTurnsThePlayer()
        {
            world.CreateGround(-40f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            Assert.That(player.Controller.FacingDirection, Is.EqualTo(1), "setup: facing right");

            player.Controller.MoveInput = Vector2.left;
            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the dash never started");
            yield return WaitUntil(() => !player.Dash.IsDashing, 1f, "the dash never ended");

            Assert.That(player.Feet.x, Is.LessThan(-world.Dash.distance * 0.8f), "should dash left, the held direction");
            Assert.That(player.Controller.FacingDirection, Is.EqualTo(-1), "should face the dash direction");
        }

        [UnityTest]
        public IEnumerator Dash_InTheAir_HappensOncePerJump_AndRefillsOnLanding()
        {
            world.Dash.cooldown = 0f; // isolate the air limit from the cooldown
            world.CreateGround(-10f, 40f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.1f);
            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the air dash never started");
            yield return WaitUntil(() => !player.Dash.IsDashing, 1f, "the air dash never ended");
            Assert.That(player.Controller.IsGrounded, Is.False, "setup: still in the air");

            player.Dash.PressDash();
            yield return WaitSeconds(0.1f);
            Assert.That(player.Dash.IsDashing, Is.False, "a second air dash shouldn't happen before landing");

            player.Controller.JumpHeld = false;
            yield return WaitUntilGrounded(player.Controller);
            yield return new WaitForFixedUpdate();
            Assert.That(player.Dash.AirDashesLeft, Is.EqualTo(world.Dash.airDashes), "landing refills the air dash");
        }

        [UnityTest]
        public IEnumerator Dash_HasACooldown()
        {
            world.CreateGround(-10f, 60f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the first dash never started");
            yield return WaitUntil(() => !player.Dash.IsDashing, 1f, "the first dash never ended");

            player.Dash.PressDash();
            yield return WaitSeconds(world.Dash.bufferSeconds + 0.05f);
            Assert.That(player.Dash.IsDashing, Is.False, "no dash during the cooldown");

            yield return WaitSeconds(world.Dash.cooldown);
            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "after the cooldown the dash should work again");
        }

        [UnityTest]
        public IEnumerator Dash_MakesThePlayerBrieflyInvulnerable_ButNotToHazards()
        {
            world.CreateGround(-10f, 40f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the dash never started");
            bool enemyHitLanded = player.Health.TryTakeDamage(new DamageInfo(1, player.Feet + Vector2.right));
            bool hazardHitLanded = player.Health.TryTakeDamage(new DamageInfo(1, player.Feet, null, returnsToSafeGround: true));

            Assert.That(enemyHitLanded, Is.False, "an attack during the dash's start should miss (a dodge)");
            Assert.That(hazardHitLanded, Is.True, "hazards ignore the dodge");
        }

        [UnityTest]
        public IEnumerator Dash_StopsAtAWall()
        {
            world.CreateGround(-10f, 40f);
            world.CreateBlock(new Vector2(3.5f, 2f), new Vector2(1f, 4f)); // wall from x = 3 to 4
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the dash never started");
            yield return WaitUntil(() => !player.Dash.IsDashing, 1f, "the dash never ended");

            Assert.That(player.Feet.x, Is.LessThan(3f - 0.35f), "the dash shouldn't go through the wall");
        }

        [UnityTest]
        public IEnumerator Dash_NeedsTheAbility()
        {
            world.CreateGround(-10f, 40f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Abilities.SetWithoutSession(AbilityId.Dash, false);

            player.Dash.PressDash();
            yield return WaitSeconds(0.2f);

            Assert.That(player.Dash.IsDashing, Is.False, "no dash without the ability");
            Assert.That(player.Feet.x, Is.EqualTo(0f).Within(0.05f));
        }

        // ---------- Unlocking ----------

        [UnityTest]
        public IEnumerator WithAGameSession_TheSessionsUnlocksCount_AndAPickupUnlocks()
        {
            GameSession session = CreateSession();
            world.CreateGround(-10f, 40f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            Assert.That(player.Abilities.Has(AbilityId.Dash), Is.False, "with a session, only its unlocks count");

            var pickup = world.Track(new GameObject("TestPickup"));
            pickup.transform.position = new Vector2(4f, 0f);
            pickup.AddComponent<AbilityPickup>().Configure(AbilityId.Dash, null, 1 << world.PlayerLayer);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Feet.x > 6f, 2f, "player never walked past the pickup");

            Assert.That(session.HasAbility(AbilityId.Dash), Is.True, "walking into the pickup unlocks dash");
            Assert.That(player.Abilities.Has(AbilityId.Dash), Is.True, "and the player has it");
        }

        GameSession CreateSession()
        {
            var go = world.Track(new GameObject("TestSession"));
            go.SetActive(false);
            var session = go.AddComponent<GameSession>();
            session.Configure(new RoomTransitionRequest("Room", "start"));
            go.SetActive(true);
            return session;
        }
    }
}
