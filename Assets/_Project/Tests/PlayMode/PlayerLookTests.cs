using System.Collections;
using NUnit.Framework;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>Crouch and look up, and the camera pan that follows them (2026-11-30).</summary>
    public class PlayerLookTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        IEnumerator Player()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
        }

        float TargetY => player.Look.PanOffset;

        [UnityTest]
        public IEnumerator HoldingDown_Crouches_AndAfterTheDelayTheCameraPansDown()
        {
            yield return Player();
            player.Controller.MoveInput = Vector2.down;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Look.IsCrouching, Is.True);
            Assert.That(TargetY, Is.Zero, "the pan waits a moment");

            yield return WaitUntil(() => TargetY <= -player.Look.DownDistance + 0.01f, player.Look.PanDelay + 1.5f,
                "the camera should pan down by the full distance");

            player.Controller.MoveInput = Vector2.zero;
            yield return new WaitForFixedUpdate();
            Assert.That(player.Look.IsCrouching, Is.False);
            yield return WaitUntil(() => Mathf.Approximately(TargetY, 0f), 1.5f, "the camera should come back");
        }

        [UnityTest]
        public IEnumerator HoldingUp_LooksUp_AndTheCameraPansUp()
        {
            yield return Player();
            player.Controller.MoveInput = Vector2.up;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Look.IsLookingUp, Is.True);
            yield return WaitUntil(() => TargetY >= player.Look.UpDistance - 0.01f, player.Look.PanDelay + 1.5f,
                "the camera should pan up by the full distance");
        }

        [UnityTest]
        public IEnumerator Moving_OrBeingInTheAir_IsNeverACrouch()
        {
            yield return Player();
            player.Controller.MoveInput = new Vector2(1f, -1f).normalized; // down-right on a stick: she runs
            yield return WaitSeconds(0.3f);
            Assert.That(player.Look.IsCrouching, Is.False, "running");

            player.Controller.MoveInput = Vector2.zero;
            yield return WaitSeconds(0.3f);
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => !player.Controller.IsGrounded, 0.3f, "she should jump");
            player.Controller.MoveInput = Vector2.down;
            yield return WaitSeconds(0.1f);
            Assert.That(player.Look.IsCrouching, Is.False, "in the air");
        }

        [UnityTest]
        public IEnumerator AnAttack_EndsTheCrouch_AndTheCameraComesBack()
        {
            yield return Player();
            player.Controller.MoveInput = Vector2.down;
            yield return WaitUntil(() => TargetY < -1f, player.Look.PanDelay + 1f, "the camera should pan down");
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the attack should start");
            yield return new WaitForFixedUpdate();
            Assert.That(player.Look.IsCrouching, Is.False);
            yield return WaitUntil(() => TargetY > -0.5f, 1f, "the camera should head back");
        }

        [UnityTest]
        public IEnumerator Crouching_AndLookingUp_ShowTheirStates()
        {
            yield return Player();
            var view = player.GameObject.AddComponent<PlayerAnimator>();
            player.Controller.MoveInput = Vector2.down;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Crouch, 0.3f, "crouch");
            player.Controller.MoveInput = Vector2.up;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.LookUp, 0.3f, "look up");
            player.Controller.MoveInput = Vector2.zero;
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Idle, 0.3f, "back to idle");
        }
    }
}
