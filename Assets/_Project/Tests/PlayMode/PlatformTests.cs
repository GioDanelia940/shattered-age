using System.Collections;
using NUnit.Framework;
using ShatteredAge.World;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>Moving and crumbling platforms (docs/design/world-elements.md). Built in code (D11).</summary>
    public class PlatformTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null;
        }

        static float Top(Component platform) => platform.GetComponent<Collider2D>().bounds.max.y;

        // ---------- Moving platforms ----------

        [UnityTest]
        public IEnumerator AMovingPlatform_ShuttlesBetweenItsEnds_PausingAtEach()
        {
            MovingPlatform platform = world.CreateMovingPlatform(new Vector2(0f, 2f), new Vector2(3f, 0.5f), new Vector2(6f, 0f));
            var body = platform.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => platform.IsPaused, 2.3f, "never reached the far end (6 units at 3 units/s)");
            Assert.That(body.position.x, Is.EqualTo(6f).Within(0.01f), "it stops exactly at the far end");
            yield return WaitSeconds(0.3f);
            Assert.That(body.position.x, Is.EqualTo(6f).Within(0.01f), "and waits there");

            yield return WaitUntil(() => body.position.x < 0.01f && platform.IsPaused, 2.6f, "never came back to the start");
            Assert.That(body.position.y, Is.EqualTo(2f).Within(0.01f), "it keeps to its line");
        }

        [UnityTest]
        public IEnumerator APlayerStandingOnIt_RidesAlong()
        {
            MovingPlatform platform = world.CreateMovingPlatform(new Vector2(0f, 2f), new Vector2(4f, 0.5f), new Vector2(10f, 0f), pause: 0f);
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 2.27f));
            yield return WaitUntilGrounded(player.Controller);
            var platformBody = platform.GetComponent<Rigidbody2D>();
            float offset = player.Feet.x - platformBody.position.x;
            float startX = platformBody.position.x;

            for (int i = 0; i < Steps(1f); i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(player.Controller.IsGrounded, Is.True, "the player stays standing on it");
            }

            Assert.That(platformBody.position.x - startX, Is.GreaterThan(2.5f), "the platform moved");
            Assert.That(player.Feet.x - platformBody.position.x, Is.EqualTo(offset).Within(0.1f), "the player moved with it, without sliding");
            Assert.That(player.Controller.CarriedVelocity.x, Is.EqualTo(platform.Speed).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator ALift_CarriesThePlayerUpAndDown_AndTheyStayOnIt()
        {
            MovingPlatform lift = world.CreateMovingPlatform(new Vector2(0f, 0f), new Vector2(4f, 0.5f), new Vector2(0f, 5f));
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 0.27f));
            yield return WaitUntilGrounded(player.Controller);

            // Ride one round trip: up, wait, down, until it waits at the bottom again.
            float highest = player.Feet.y;
            float trip = 2f * 5f / lift.Speed + 2f * lift.PauseSeconds;
            bool backAtBottom = false;
            for (int i = 0; i < Steps(trip + 0.5f) && !backAtBottom; i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(player.Controller.IsGrounded, Is.True, $"the player stays on the lift (step {i})");
                Assert.That(player.Feet.y - Top(lift), Is.LessThan(0.1f), $"standing on it, not bouncing off (step {i})");
                highest = Mathf.Max(highest, player.Feet.y);
                backAtBottom = highest > 5f && lift.IsPaused && lift.HeadingToEnd;
            }
            Assert.That(backAtBottom, Is.True, "the lift never finished a round trip");
            Assert.That(highest, Is.EqualTo(5.25f).Within(0.1f), "it carried the player to the top");
            Assert.That(player.Feet.y, Is.EqualTo(0.25f).Within(0.1f), "and back down");
        }

        [UnityTest]
        public IEnumerator JumpingFromAMovingPlatform_KeepsItsSpeed_SoYouLandBackOnIt()
        {
            MovingPlatform platform = world.CreateMovingPlatform(new Vector2(0f, 2f), new Vector2(4f, 0.5f), new Vector2(12f, 0f), pause: 0f);
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 2.27f));
            yield return WaitUntilGrounded(player.Controller);
            yield return WaitSeconds(0.2f);
            var platformBody = platform.GetComponent<Rigidbody2D>();
            float offset = player.Feet.x - platformBody.position.x;

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => !player.Controller.IsGrounded, 0.2f, "the jump never started");
            yield return WaitUntil(() => player.Controller.IsGrounded, 1.5f, "never landed");

            Assert.That(player.Feet.y, Is.EqualTo(Top(platform)).Within(0.1f), "landed back on the platform");
            Assert.That(player.Feet.x - platformBody.position.x, Is.EqualTo(offset).Within(0.3f), "carried along through the air at the platform's speed");
        }

        // ---------- Crumbling platforms ----------

        [UnityTest]
        public IEnumerator StandingOnACrumblingPlatform_ShakesIt_ThenItFallsAway()
        {
            world.CreateGround(-10f, 10f);
            CrumblingPlatform crumbling = world.CreateCrumblingPlatform(new Vector2(0f, 2.75f), new Vector2(3f, 0.5f));
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 3.02f));

            yield return WaitUntil(() => crumbling.IsShaking, 0.5f, "standing on it never started the shake");
            int steps = 0;
            while (crumbling.IsSolid && steps < Steps(2f))
            {
                yield return new WaitForFixedUpdate();
                steps++;
            }
            Assert.That(crumbling.IsSolid, Is.False, "it never fell");
            Assert.That(steps * Time.fixedDeltaTime, Is.EqualTo(crumbling.ShakeSeconds).Within(0.06f), "it falls after about half a second of standing");

            yield return WaitUntil(() => player.Controller.IsGrounded && player.Feet.y < 0.1f, 1.5f, "the player should drop to the floor below");
        }

        [UnityTest]
        public IEnumerator HoppingOnACrumblingPlatform_NeverBreaksIt()
        {
            world.CreateGround(-10f, 10f);
            CrumblingPlatform crumbling = world.CreateCrumblingPlatform(new Vector2(0f, 2.75f), new Vector2(3f, 0.5f));
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 3.02f));
            yield return WaitUntilGrounded(player.Controller);

            // Three stands of 0.3 s each: more than 0.5 s in total, but never that long at once.
            for (int hop = 0; hop < 3; hop++)
            {
                yield return WaitSeconds(0.3f);
                Assert.That(crumbling.IsSolid, Is.True, $"still solid before hop {hop}");
                player.Controller.JumpHeld = true;
                player.Controller.PressJump();
                yield return WaitUntil(() => !player.Controller.IsGrounded, 0.2f, "the jump never started");
                yield return WaitSeconds(0.1f);
                Assert.That(crumbling.StandTime, Is.EqualTo(0f), "stepping off lets it settle");
                yield return WaitUntil(() => player.Controller.IsGrounded, 1.5f, "never landed");
                Assert.That(player.Feet.y, Is.GreaterThan(2.9f), "landed back on the platform");
            }
            Assert.That(crumbling.IsSolid, Is.True, "quick hops never break it");
        }

        [UnityTest]
        public IEnumerator ACrumbledPlatform_ComesBack_ButNotInsideThePlayer()
        {
            world.CreateGround(-10f, 10f);
            CrumblingPlatform crumbling = world.CreateCrumblingPlatform(new Vector2(0f, 1.25f), new Vector2(3f, 0.5f));
            yield return new WaitForFixedUpdate();

            crumbling.Crumble();
            yield return WaitSeconds(crumbling.ReturnSeconds - 0.2f);
            Assert.That(crumbling.IsSolid, Is.False, "it stays gone for a while");
            yield return WaitSeconds(0.3f);
            Assert.That(crumbling.IsSolid, Is.True, "then it comes back");

            crumbling.Crumble();
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 0.02f)); // standing where it would reappear
            yield return WaitSeconds(crumbling.ReturnSeconds + 0.5f);
            Assert.That(crumbling.IsSolid, Is.False, "it waits while the player is in its space");

            player.Body.position = new Vector2(5f, 0.02f);
            yield return WaitSeconds(0.1f);
            Assert.That(crumbling.IsSolid, Is.True, "it comes back once the space is clear");
        }

        [UnityTest]
        public IEnumerator SafeGround_IsNeverRememberedOnAPlatform_SoAHazardSendsYouBackToSolidGround()
        {
            world.CreateGround(-10f, 2f);
            CrumblingPlatform crumbling = world.CreateCrumblingPlatform(new Vector2(4.5f, -0.25f), new Vector2(5f, 0.5f)); // flush with the floor
            world.CreateHazard(2f, 10f, -4f, -3.5f);
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 0.02f)); // not Invincible: that would also block the hazard
            yield return WaitUntilGrounded(player.Controller);
            yield return WaitSeconds(0.1f);

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Feet.x > 4f, 1f, "never walked onto the platform");
            player.Controller.MoveInput = Vector2.zero;
            yield return WaitUntil(() => player.Controller.IsGrounded && crumbling.IsShaking, 0.5f, "never stood on the platform");
            Assert.That(player.SafeGround.LastSafePosition.x, Is.LessThan(2f), "standing on a crumbling platform isn't safe ground");

            yield return WaitUntil(() => !crumbling.IsSolid, 1f, "it never crumbled");
            yield return WaitUntil(() => player.Feet.x < 2f && player.Feet.y > -0.1f, 2f, "the hazard should send the player back to solid ground");
        }
    }
}
