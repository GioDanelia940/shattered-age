using System.Collections;
using NUnit.Framework;
using ShatteredAge.Core;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>Walking: Walk held (Ctrl) or a light stick tilt; running stays the default (2026-11-29).</summary>
    public class WalkTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        IEnumerator Player(params AbilityId[] abilities)
        {
            world.PlayerAbilities.AddRange(abilities);
            world.CreateGround(-20f, 120f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
        }

        [UnityTest]
        public IEnumerator HoldingWalk_MovesAtWalkSpeed_AndLettingGoRunsAgain()
        {
            yield return Player();
            player.Controller.WalkHeld = true;
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.4f);
            Assert.That(player.Controller.IsWalking, Is.True);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.walkSpeed).Within(0.1f));

            player.Controller.WalkHeld = false;
            yield return WaitSeconds(0.4f);
            Assert.That(player.Controller.IsWalking, Is.False);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.maxRunSpeed).Within(0.2f));
        }

        [UnityTest]
        public IEnumerator ALightStickTilt_Walks_AFullTiltRuns()
        {
            yield return Player();
            player.Controller.MoveInput = new Vector2((world.Movement.moveDeadzone + world.Movement.walkTiltThreshold) * 0.5f, 0f);
            yield return WaitSeconds(0.4f);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.walkSpeed).Within(0.1f), "a light tilt walks");

            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.4f);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.maxRunSpeed).Within(0.2f), "a full tilt runs");
        }

        [UnityTest]
        public IEnumerator Walking_NeverTurnsIntoASprint()
        {
            yield return Player(AbilityId.Sprint);
            player.Controller.WalkHeld = true;
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(world.Sprint.secondsToSprint + 1f);
            Assert.That(player.Sprint.IsSprinting, Is.False, "walking isn't running");
        }

        [UnityTest]
        public IEnumerator Walking_ShowsTheWalkState()
        {
            yield return Player();
            var view = player.GameObject.AddComponent<PlayerAnimator>();
            player.Controller.WalkHeld = true;
            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Walk, 0.5f, "she should show the walk");
        }
    }
}
