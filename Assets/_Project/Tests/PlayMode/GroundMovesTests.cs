using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The sword's ground moves (docs/design/weapons.md, 2026-11-30): the crouch attack (Down + Attack on the ground, a
    /// reverse-grip sweep along the floor, 2026-12-02) and the up attack on the ground (a fan over her head), each with its own timing and hit area.
    /// </summary>
    public class GroundMovesTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        WeaponDefinition Sword => world.Weapons[WeaponId.Sword];

        IEnumerator SwordPlayer()
        {
            world.CreateGround(-30f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Weapons.Configure(new[] { Sword });
        }

        /// <summary>Presses Attack and returns, through <paramref name="seconds"/>, how long the swing lasted.</summary>
        IEnumerator TimeOneSwing(System.Action<float> seconds)
        {
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the press should start a swing");
            float start = Time.time;
            yield return WaitUntil(() => !player.Combat.IsAttacking, 2f, "the swing should end");
            seconds(Time.time - start);
        }

        [UnityTest]
        public IEnumerator DownAndAttack_OnTheGround_IsTheCrouchSweep_WithItsOwnTiming()
        {
            yield return SwordPlayer();
            player.Controller.MoveInput = Vector2.down;
            float lasted = 0f;
            player.Combat.PressAttack();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Combat.CurrentDirection, Is.EqualTo(AttackDirection.Crouch), "Down on the ground: the crouch attack");
            Assert.That(player.Combat.ComboStep, Is.Zero, "not a combo hit");
            yield return WaitUntil(() => !player.Combat.IsAttacking, 2f, "the crouch attack should end");

            yield return TimeOneSwing(s => lasted = s);
            Assert.That(lasted, Is.EqualTo(Sword.crouch.Duration).Within(0.06f), "its own wind-up, hit and recovery");
        }

        [UnityTest]
        public IEnumerator TheCrouchSweep_HitsLowInFront_NotAboveHerKnees()
        {
            yield return SwordPlayer();
            Health low = world.CreateTarget(new Vector2(1.6f, 0.45f));
            Health high = world.CreateTarget(new Vector2(1.6f, 2.1f));
            player.Controller.MoveInput = Vector2.down;
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the crouch attack should start");
            yield return WaitUntil(() => !player.Combat.IsAttacking, 2f, "the crouch attack should end");

            Assert.That(low.Max - low.Current, Is.EqualTo(Sword.crouch.damage), "a low target in front is hit");
            Assert.That(high.Current, Is.EqualTo(high.Max), "a target at head height isn't");
        }

        [UnityTest]
        public IEnumerator TheCrouchSweep_StartsBehindHer_WhereItsTrailIsDrawn()
        {
            yield return SwordPlayer();
            // The reverse-grip sweep comes from behind her: its trail runs along the floor from 1 unit back.
            Health behind = world.CreateTarget(new Vector2(-1.1f, 0.4f));
            Health knee = world.CreateTarget(new Vector2(1f, 1.4f));
            player.Controller.MoveInput = Vector2.down;
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the crouch attack should start");
            yield return WaitUntil(() => !player.Combat.IsAttacking, 2f, "the crouch attack should end");

            Assert.That(behind.Max - behind.Current, Is.EqualTo(Sword.crouch.damage), "a low target just behind her is swept");
            Assert.That(knee.Current, Is.EqualTo(knee.Max), "the sweep stays under her knees");
        }

        [UnityTest]
        public IEnumerator UpAndAttack_OnTheGround_IsTheFan_CoveringAboveHerOnBothSides()
        {
            yield return SwordPlayer();
            Health front = world.CreateTarget(new Vector2(0.9f, 2.1f));
            Health behind = world.CreateTarget(new Vector2(-0.9f, 2.1f));
            player.Controller.MoveInput = Vector2.up;
            float lasted = 0f;
            yield return TimeOneSwing(s => lasted = s);

            Assert.That(player.Combat.CurrentDirection, Is.EqualTo(AttackDirection.Up));
            Assert.That(lasted, Is.EqualTo(Sword.groundUp.Duration).Within(0.06f), "the ground move's own timing");
            Assert.That(front.Current, Is.LessThan(front.Max), "above her, in front");
            Assert.That(behind.Current, Is.LessThan(behind.Max), "above her, behind");
        }

        [UnityTest]
        public IEnumerator TheFan_FacingLeft_IsNotMirrored_SoItsHitAreaStaysWhereItIsDrawn()
        {
            yield return SwordPlayer();
            player.Controller.MoveInput = Vector2.left;
            yield return WaitUntil(() => player.Controller.FacingDirection == -1, 0.3f, "setup: facing left");
            // The fan is drawn reaching further to the screen's right (her left hand's side, facing the camera).
            Health screenRight = world.CreateTarget(player.Feet + new Vector2(1.8f, 2.1f));
            Health screenLeft = world.CreateTarget(player.Feet + new Vector2(-1.8f, 2.1f));
            player.Controller.MoveInput = Vector2.up;
            yield return TimeOneSwing(_ => { });

            Assert.That(screenRight.Current, Is.LessThan(screenRight.Max), "the fan reaches the screen's right, as drawn");
            Assert.That(screenLeft.Current, Is.EqualTo(screenLeft.Max), "a mirrored hit area would have reached the left instead");
        }

        [UnityTest]
        public IEnumerator UpAndAttack_InTheAir_IsStillTheSingleSwing()
        {
            yield return SwordPlayer();
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.1f);
            player.Controller.MoveInput = Vector2.up;
            float lasted = 0f;
            yield return TimeOneSwing(s => lasted = s);

            Assert.That(lasted, Is.EqualTo(Sword.TotalDuration).Within(0.06f), "the ground move is for the ground only");
        }

        [UnityTest]
        public IEnumerator TheCrouchAttack_ShowsItsOwnAnimationState()
        {
            yield return SwordPlayer();
            var view = player.GameObject.AddComponent<PlayerAnimator>();
            player.Controller.MoveInput = Vector2.down;
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.AttackCrouch, 0.2f,
                "Down + Attack on the ground should show the crouch attack");
        }
    }
}
