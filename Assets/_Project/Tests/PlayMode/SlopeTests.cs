using System.Collections;
using NUnit.Framework;
using ShatteredAge.Core;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// Slopes (the user, 2026-12-02: "we should be able to walk on slopes"): she walks up and down them without leaving
    /// the ground, stands still on them, runs at her usual speed along them, jumps off them, sticks to the ground over a
    /// crest or down a small step, and slides off slopes steeper than the steepest ground angle.
    /// </summary>
    public class SlopeTests
    {
        const float Start = 5f, Run = 6f, Angle = 30f;

        TestWorld world;
        PlayerMovementSettings settings;
        TestPlayer player;
        PlayerController2D controller;
        int airborneSteps, landings;

        Vector2 Feet => player.Feet;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            settings = world.Movement;
            airborneSteps = 0;
            landings = 0;
        }

        [TearDown]
        public void TearDown()
        {
            if (controller != null) controller.Landed -= CountLanding;
            world.Cleanup();
        }

        void CountLanding() => landings++;

        IEnumerator Spawn(Vector2 feet)
        {
            player = world.CreatePlayer(feet + new Vector2(0f, 0.05f));
            controller = player.Controller;
            yield return WaitUntilGrounded(controller);
            yield return WaitSeconds(0.1f); // settle
            controller.Landed += CountLanding;
        }

        /// <summary>Waits until <paramref name="done"/>, counting the steps she spends off the ground.</summary>
        IEnumerator RunUntil(System.Func<bool> done, float maxSeconds, string fail)
        {
            for (int guard = Steps(maxSeconds); guard > 0 && !done(); guard--)
            {
                yield return new WaitForFixedUpdate();
                if (!controller.IsGrounded) airborneSteps++;
            }
            Assert.That(done(), Is.True, fail);
        }

        static float SlopeY(float x, float height) => Mathf.Clamp((x - Start) / Run, 0f, 1f) * height;

        [UnityTest]
        public IEnumerator RunningUpASlope_NeverLeavesTheGround_AndEndsOnTop()
        {
            float height = world.CreateHill(Start, Run, Angle);
            yield return Spawn(new Vector2(0f, 0f));

            controller.MoveInput = Vector2.right;
            yield return RunUntil(() => Feet.x > Start + Run + 3f, 4f, "she should get up the slope");
            Assert.That(airborneSteps, Is.Zero, "no hops: at the foot, on the slope or over the crest");
            Assert.That(landings, Is.Zero);
            Assert.That(Feet.y, Is.EqualTo(height).Within(0.05f), "on the top");
        }

        [UnityTest]
        public IEnumerator RunningDownASlope_FollowsIt_FromTheCrestToTheFoot()
        {
            float height = world.CreateHill(Start, Run, Angle);
            yield return Spawn(new Vector2(Start + Run + 3f, height));

            controller.MoveInput = Vector2.left;
            yield return RunUntil(() => Feet.x < Start - 2f, 4f, "she should get down the slope");
            Assert.That(airborneSteps, Is.Zero, "she runs down it, not off it");
            Assert.That(landings, Is.Zero);
            Assert.That(Feet.y, Is.EqualTo(0f).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator OnASlope_HerSpeedRunsAlongIt()
        {
            float height = world.CreateHill(Start, Run, Angle);
            yield return Spawn(new Vector2(0f, 0f));

            controller.MoveInput = Vector2.right;
            yield return RunUntil(() => Feet.x > Start + Run * 0.6f, 3f, "she should be well up the slope");
            Assert.That(controller.IsOnSlope, Is.True);
            Assert.That(Vector2.Angle(controller.GroundNormal, Vector2.up), Is.EqualTo(Angle).Within(0.5f));
            Assert.That(controller.Velocity.magnitude, Is.EqualTo(settings.maxRunSpeed).Within(0.1f), "full speed, along the slope");
            Assert.That(Vector2.Angle(controller.Velocity, new Vector2(1f, Mathf.Tan(Angle * Mathf.Deg2Rad))), Is.LessThan(1f));
            Assert.That(Feet.y, Is.EqualTo(SlopeY(Feet.x, height)).Within(0.12f), "on the surface (a capsule sits a little above it)");
        }

        [UnityTest]
        public IEnumerator StandingOnASlope_SheDoesntSlide()
        {
            float height = world.CreateHill(Start, Run, Angle);
            yield return Spawn(new Vector2(Start + Run * 0.5f, SlopeY(Start + Run * 0.5f, height) + 0.1f));

            Vector2 before = Feet;
            for (int i = 0; i < Steps(1f); i++)
            {
                yield return new WaitForFixedUpdate();
                if (!controller.IsGrounded) airborneSteps++;
            }
            Assert.That(controller.IsOnSlope, Is.True);
            Assert.That(Vector2.Distance(Feet, before), Is.LessThan(0.02f), "still where she stood");
            Assert.That(airborneSteps, Is.Zero);
        }

        [UnityTest]
        public IEnumerator JumpingFromASlope_GoesUpAndLandsBackOnIt()
        {
            float height = world.CreateHill(Start, Run, Angle);
            yield return Spawn(new Vector2(Start + Run * 0.5f, SlopeY(Start + Run * 0.5f, height) + 0.1f));

            float startY = Feet.y, apex = startY;
            controller.JumpHeld = true;
            controller.PressJump();
            yield return WaitUntil(() => !controller.IsGrounded, 0.2f, "she should take off");
            for (int guard = Steps(2f); guard > 0 && !controller.IsGrounded; guard--)
            {
                yield return new WaitForFixedUpdate();
                apex = Mathf.Max(apex, Feet.y);
            }
            Assert.That(controller.IsGrounded, Is.True, "she should land");
            Assert.That(apex - startY, Is.GreaterThan(settings.jumpHeight * 0.85f), "a full jump");
            Assert.That(landings, Is.EqualTo(1));
            Assert.That(controller.IsOnSlope, Is.True, "back on the slope");
        }

        [UnityTest]
        public IEnumerator ASlopeTooSteepToStandOn_SheSlidesDown()
        {
            float steep = settings.maxGroundAngle + 10f;
            float height = world.CreateHill(Start, 2f, steep);
            player = world.CreatePlayer(new Vector2(Start + 1f, height * 0.5f + 0.1f));
            controller = player.Controller;
            yield return WaitSeconds(0.1f);
            Assert.That(controller.IsGrounded, Is.False, "too steep to be ground");
            yield return WaitUntil(() => controller.IsGrounded, 2f, "she should slide to the foot");
            Assert.That(Feet.y, Is.EqualTo(0f).Within(0.05f));
            Assert.That(Feet.x, Is.LessThan(Start + 0.5f));
        }

        [UnityTest]
        public IEnumerator ALowStepDown_SheStaysOnTheGround_ButALedgeStillDrops()
        {
            world.CreateGround(-20f, 3f, 0.25f); // a 0.25 step down at x = 3
            world.CreateGround(3f, 12f, 0f);
            world.CreateGround(12f, 40f, -1f);   // then a 1-unit ledge at x = 12
            yield return Spawn(new Vector2(0f, 0.25f));

            controller.MoveInput = Vector2.right;
            yield return RunUntil(() => Feet.x > 8f, 2f, "past the step");
            Assert.That(airborneSteps, Is.Zero, "the low step doesn't throw her into the air");
            Assert.That(Feet.y, Is.EqualTo(0f).Within(0.05f));

            yield return RunUntil(() => Feet.x > 16f, 2f, "past the ledge");
            Assert.That(airborneSteps, Is.GreaterThan(2), "a ledge is a drop: she falls");
            Assert.That(landings, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator AKnockbackOnASlope_StillThrowsHerUp()
        {
            float height = world.CreateHill(Start, Run, Angle);
            yield return Spawn(new Vector2(Start + Run * 0.5f, SlopeY(Start + Run * 0.5f, height) + 0.1f));

            float startY = Feet.y;
            controller.ApplyKnockback(new Vector2(-4f, 8f), 0.3f);
            yield return WaitSeconds(0.15f);
            Assert.That(controller.IsGrounded, Is.False, "thrown off the slope, not stuck to it");
            Assert.That(Feet.y, Is.GreaterThan(startY + 0.5f));
        }

        [UnityTest]
        public IEnumerator ADashDownASlope_RunsAlongIt()
        {
            world.PlayerAbilities.Add(AbilityId.Dash);
            float height = world.CreateHill(Start, 10f, Angle);
            yield return Spawn(new Vector2(Start + 10f + 1f, height));

            controller.Face(-1);
            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the dash should start");
            yield return RunUntil(() => !player.Dash.IsDashing, 1f, "the dash should end");
            Assert.That(airborneSteps, Is.Zero, "down the slope, not off it into the air");
            Assert.That(Feet.y, Is.LessThan(height - 1f), "she went down with it");
        }
    }
}
