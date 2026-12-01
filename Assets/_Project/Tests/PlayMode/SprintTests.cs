using System.Collections;
using NUnit.Framework;
using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>Sprint, the unlockable upgrade of the run (docs/design/abilities.md, 2026-11-29).</summary>
    public class SprintTests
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
            world.CreateGround(-20f, 200f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
        }

        float RunSpeed => world.Movement.maxRunSpeed;
        float SprintSpeed => world.Movement.maxRunSpeed * world.Sprint.speedMultiplier;

        IEnumerator SprintRight()
        {
            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Sprint.IsSprinting, world.Sprint.secondsToSprint + 0.5f, "she should sprint");
        }

        [UnityTest]
        public IEnumerator WithoutTheAbility_RunningNeverTurnsIntoASprint()
        {
            yield return Player();
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(world.Sprint.secondsToSprint + 1f);
            Assert.That(player.Sprint.IsSprinting, Is.False);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(RunSpeed).Within(0.2f), "still the run speed");
        }

        [UnityTest]
        public IEnumerator WithTheAbility_SheSprintsAfterRunningForTheSetTime_AtTheSprintSpeed()
        {
            yield return Player(AbilityId.Sprint);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(world.Sprint.secondsToSprint - 0.3f);
            Assert.That(player.Sprint.IsSprinting, Is.False, "not before the set time");
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(RunSpeed).Within(0.2f));

            yield return WaitUntil(() => player.Sprint.IsSprinting, 0.6f, "she should sprint once the time is up");
            yield return WaitSeconds(0.6f);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(SprintSpeed).Within(0.3f), "1.5 times the run speed");
        }

        [UnityTest]
        public IEnumerator LettingGo_EndsTheSprint_AndTheCountStartsOver()
        {
            yield return Player(AbilityId.Sprint);
            yield return SprintRight();
            player.Controller.MoveInput = Vector2.zero;
            yield return new WaitForFixedUpdate();
            Assert.That(player.Sprint.IsSprinting, Is.False);
            Assert.That(player.Sprint.RunSeconds, Is.Zero);

            yield return WaitSeconds(0.5f);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(world.Sprint.secondsToSprint * 0.5f);
            Assert.That(player.Sprint.IsSprinting, Is.False, "the full run time again");
        }

        [UnityTest]
        public IEnumerator TurningRound_EndsTheSprint()
        {
            yield return Player(AbilityId.Sprint);
            yield return SprintRight();
            player.Controller.MoveInput = Vector2.left;
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Sprint.IsSprinting, Is.False);
            yield return WaitSeconds(1f);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(-RunSpeed).Within(0.2f), "running back at run speed");
        }

        [UnityTest]
        public IEnumerator AnAttack_EndsTheSprint()
        {
            yield return Player(AbilityId.Sprint);
            yield return SprintRight();
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the attack should start");
            Assert.That(player.Sprint.IsSprinting, Is.False);
            Assert.That(player.Sprint.RunSeconds, Is.Zero);
        }

        [UnityTest]
        public IEnumerator RunningIntoAWall_NeverSprints()
        {
            yield return Player(AbilityId.Sprint);
            world.CreateBlock(new Vector2(4f, 1.5f), new Vector2(1f, 3f));
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(world.Sprint.secondsToSprint + 1f);
            Assert.That(player.Sprint.IsSprinting, Is.False, "pressing against a wall isn't running");
        }

        [UnityTest]
        public IEnumerator ADashEndingWithItsDirectionHeld_GoesStraightIntoTheSprint()
        {
            yield return Player(AbilityId.Sprint, AbilityId.Dash);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.2f);
            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the dash should start");
            yield return WaitUntil(() => !player.Dash.IsDashing, 1f, "the dash should end");
            yield return new WaitForFixedUpdate();
            Assert.That(player.Sprint.IsSprinting, Is.True, "no run-up needed after a dash");
        }

        [UnityTest]
        public IEnumerator ADashWithNothingHeld_DoesntSprint_NorDoesOneWithoutTheAbility()
        {
            yield return Player(AbilityId.Sprint, AbilityId.Dash);
            player.Dash.PressDash(); // standing, nothing held: dashes the way she faces
            yield return WaitUntil(() => player.Dash.IsDashing, 0.2f, "the dash should start");
            yield return WaitUntil(() => !player.Dash.IsDashing, 1f, "the dash should end");
            yield return new WaitForFixedUpdate();
            Assert.That(player.Sprint.IsSprinting, Is.False, "nothing held");

            player.Abilities.SetWithoutSession(AbilityId.Sprint, false);
            yield return WaitSeconds(player.Dash.Settings.cooldown + 0.1f); // the dash's cooldown
            player.Controller.MoveInput = Vector2.right;
            player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.6f, "the second dash should start");
            yield return WaitUntil(() => !player.Dash.IsDashing, 1f, "the second dash should end");
            yield return new WaitForFixedUpdate();
            Assert.That(player.Sprint.IsSprinting, Is.False, "no sprint without the ability");
        }

        [UnityTest]
        public IEnumerator AJump_KeepsTheSprint()
        {
            yield return Player(AbilityId.Sprint);
            yield return SprintRight();
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => !player.Controller.IsGrounded, 0.3f, "she should jump");
            yield return WaitSeconds(0.2f);
            Assert.That(player.Sprint.IsSprinting, Is.True);
            Assert.That(player.Controller.Velocity.x, Is.GreaterThan(RunSpeed * 1.2f), "sprint speed carried into the air");
        }
    }
}
