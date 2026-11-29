using System.Collections;
using NUnit.Framework;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The slide: Down while running, a low body, and crawling out from under low ceilings (2026-11-30).</summary>
    public class SlideTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        IEnumerator Player()
        {
            world.CreateGround(-20f, 60f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
        }

        float BodyHeight => player.Body.GetComponent<Collider2D>().bounds.size.y;

        IEnumerator RunRight(float seconds = 0.4f)
        {
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(seconds);
        }

        [UnityTest]
        public IEnumerator DownWhileRunning_Slides_LowAndFast_ThenSheStandsUp()
        {
            yield return Player();
            yield return RunRight();
            float x = player.Feet.x;
            player.Controller.MoveInput = new Vector2(1f, -1f);
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Slide.IsSliding, Is.True);
            Assert.That(BodyHeight, Is.EqualTo(world.Slide.lowHeight).Within(0.05f), "her body is low");
            Assert.That(player.Controller.Velocity.x, Is.GreaterThan(world.Movement.maxRunSpeed), "faster than a run at first");

            yield return WaitUntil(() => !player.Slide.IsSliding, world.Slide.duration + 0.3f, "the slide should end");
            Assert.That(player.Feet.x - x, Is.EqualTo(world.Slide.Distance).Within(0.8f), "about its distance");
            Assert.That(player.Controller.LowBody, Is.False, "she stands up on open ground");
            Assert.That(BodyHeight, Is.EqualTo(1.9f).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator DownStandingStill_Crouches_AndDownWhileWalking_DoesntSlide()
        {
            yield return Player();
            player.Controller.MoveInput = Vector2.down;
            yield return WaitSeconds(0.2f);
            Assert.That(player.Slide.IsSliding, Is.False);
            Assert.That(player.Look.IsCrouching, Is.True, "standing still, Down is the crouch");

            player.Controller.MoveInput = Vector2.zero;
            player.Controller.WalkHeld = true;
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.4f);
            player.Controller.MoveInput = new Vector2(1f, -1f);
            yield return WaitSeconds(0.1f);
            Assert.That(player.Slide.IsSliding, Is.False, "walking is too slow to slide");
        }

        [UnityTest]
        public IEnumerator UnderALowCeiling_SheStaysLowAndCrawlsOut_AndCantJumpThere()
        {
            yield return Player();
            // A tunnel from x 3 to 12 whose roof starts 1.3 above the floor: too low to stand, high enough to slide.
            world.CreateBlock(new Vector2(7.5f, 1.3f + 1f), new Vector2(9f, 2f));
            yield return RunRight(0.3f);
            player.Controller.MoveInput = new Vector2(1f, -1f);
            yield return WaitUntil(() => player.Slide.IsCrawling, world.Slide.duration + 0.5f, "the slide should end under the roof");
            Assert.That(player.Feet.x, Is.InRange(3f, 12f), "inside the tunnel");
            Assert.That(player.Controller.LowBody, Is.True, "she can't stand up there");

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.15f);
            Assert.That(player.Controller.IsGrounded, Is.True, "no jumping into the roof");
            player.Controller.JumpHeld = false;

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => !player.Controller.LowBody, 8f, "she should crawl out and stand");
            Assert.That(player.Feet.x, Is.GreaterThan(12f), "she stands once clear of the roof");
        }

        [UnityTest]
        public IEnumerator JumpingOutOfASlide_Works_OnOpenGround()
        {
            yield return Player();
            yield return RunRight();
            player.Controller.MoveInput = new Vector2(1f, -1f);
            yield return WaitUntil(() => player.Slide.IsSliding, 0.2f, "the slide should start");
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => !player.Controller.IsGrounded, 0.3f, "she should jump out");
            yield return new WaitForFixedUpdate();
            Assert.That(player.Slide.IsSliding, Is.False);
            Assert.That(player.Controller.LowBody, Is.False, "standing again in the air");
        }

        [UnityTest]
        public IEnumerator Sliding_ShowsTheSlideState()
        {
            yield return Player();
            var view = player.GameObject.AddComponent<PlayerAnimator>();
            yield return RunRight();
            player.Controller.MoveInput = new Vector2(1f, -1f);
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.Slide, 0.3f, "she should show the slide");
        }
    }
}
