using System.Collections;
using NUnit.Framework;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// Jump-through stairs (the user, 2026-12-02: "take flat surface if stairs meet, but if it's only stairs take stairs,
    /// in this case we will need to jump up for stairs"): walking along a floor she passes their foot and goes under
    /// them; she jumps onto them to take them, walks up and down them, and drops through them with Down + Jump.
    /// Stairs that are the only way are solid slopes (<see cref="SlopeTests"/>).
    /// </summary>
    public class StairsTests
    {
        // Stairs at 45 degrees from (5, 0) up to a landing at (11, 6); the floor carries on under them.
        const float Foot = 5f, Top = 11f, Height = 6f;

        TestWorld world;
        TestPlayer player;
        PlayerController2D controller;

        Vector2 Feet => player.Feet;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            world.CreateGround(-20f, 40f);
            world.CreateJumpThroughStairs(new Vector2(Foot, 0f), new Vector2(Top, Height));
            // the landing, 11 to 17: jump-through, as stairs' landings usually are (the floor carries on under them)
            world.CreateOneWayPlatform(new Vector2(14f, Height - 0.25f), new Vector2(6f, 0.5f));
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        IEnumerator Spawn(Vector2 feet)
        {
            player = world.CreatePlayer(feet + new Vector2(0f, 0.05f));
            controller = player.Controller;
            yield return WaitUntilGrounded(controller);
            yield return WaitSeconds(0.1f);
        }

        IEnumerator RunTo(float x, float maxSeconds)
        {
            controller.MoveInput = new Vector2(Mathf.Sign(x - Feet.x), 0f);
            float dir = controller.MoveInput.x;
            yield return WaitUntil(() => (x - Feet.x) * dir <= 0f, maxSeconds, $"she should reach x = {x}");
            controller.MoveInput = Vector2.zero;
        }

        [UnityTest]
        public IEnumerator WalkingAlongTheFloor_SheKeepsToIt_PastTheFootAndUnderTheStairs()
        {
            yield return Spawn(new Vector2(0f, 0f));
            float highest = Feet.y;
            controller.MoveInput = Vector2.right;
            for (int guard = Steps(3f); guard > 0 && Feet.x < 13f; guard--)
            {
                yield return new WaitForFixedUpdate();
                highest = Mathf.Max(highest, Feet.y);
            }
            Assert.That(Feet.x, Is.GreaterThan(13f), "under the stairs and out past them");
            Assert.That(highest, Is.LessThan(0.05f), "never up the stairs");
            Assert.That(controller.IsGrounded, Is.True);
        }

        [UnityTest]
        public IEnumerator JumpingOntoTheStairs_SheLands_AndWalksUpThem()
        {
            yield return Spawn(new Vector2(2f, 0f));
            yield return RunTo(Foot + 1.5f, 2f); // under the stairs, their surface 1.5 above her feet
            yield return WaitSeconds(0.2f);
            Assert.That(Feet.y, Is.EqualTo(0f).Within(0.05f));
            controller.JumpHeld = true;
            controller.PressJump();
            yield return WaitUntil(() => !controller.IsGrounded, 0.2f, "she should take off");
            yield return WaitUntil(() => controller.IsGrounded, 2f, "she should land");
            controller.JumpHeld = false;
            Assert.That(Feet.y, Is.GreaterThan(1f), "on the stairs, not back on the floor");
            Assert.That(controller.IsOnSlope, Is.True);

            yield return RunTo(14f, 3f);
            Assert.That(Feet.y, Is.EqualTo(Height).Within(0.05f), "up on the landing");
        }

        [UnityTest]
        public IEnumerator WalkingDownTheStairs_SheStepsOntoTheFloor_AndCanThenGoUnderThem()
        {
            yield return Spawn(new Vector2(14f, Height));
            yield return RunTo(2f, 4f);
            Assert.That(Feet.y, Is.EqualTo(0f).Within(0.05f), "down on the floor");

            yield return RunTo(12f, 3f);
            Assert.That(Feet.y, Is.EqualTo(0f).Within(0.05f), "back the other way she keeps to the floor");
        }

        [UnityTest]
        public IEnumerator DownAndJump_OnTheStairs_DropsThroughThem()
        {
            yield return Spawn(new Vector2(14f, Height));
            yield return RunTo(8f, 3f); // halfway down: the floor is 3 below
            yield return WaitUntilGrounded(controller);
            Assert.That(Feet.y, Is.GreaterThan(2f));

            controller.MoveInput = Vector2.down;
            controller.PressJump();
            yield return WaitSeconds(0.1f);
            controller.MoveInput = Vector2.zero;
            yield return WaitUntil(() => controller.IsGrounded && Feet.y < 0.1f, 2f, "she should drop to the floor");
        }

        [UnityTest]
        public IEnumerator WhereHerFloorEndsAtTheirFoot_SheTakesTheStairs()
        {
            // A floor that ends where a flight starts (a landing and the next flight), away from the set-up's stairs.
            world.CreateGround(90f, 100f, 0f);
            world.CreateJumpThroughStairs(new Vector2(100f, 0f), new Vector2(106f, 6f));
            yield return Spawn(new Vector2(95f, 0f));
            controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => Feet.x > 103f || Feet.y < -0.5f, 3f, "she should get to the stairs");
            Assert.That(Feet.y, Is.EqualTo(Feet.x - 100f).Within(0.3f), "on the stairs, going up them, not off the floor's end");
            Assert.That(controller.IsGrounded, Is.True);
        }

        [UnityTest]
        public IEnumerator AJumpThroughFloorLevelWithHerFeet_StillCarriesHer()
        {
            world.CreateOneWayPlatform(new Vector2(-25f, -0.25f), new Vector2(10f, 0.5f)); // a bridge off the floor's left end
            yield return Spawn(new Vector2(-15f, 0f));
            yield return RunTo(-25f, 3f);
            Assert.That(Feet.y, Is.EqualTo(0f).Within(0.05f), "on the bridge");
            Assert.That(controller.IsGrounded, Is.True);
        }
    }
}
