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
    /// The sword's two-hit air combo (docs/design/weapons.md, the user, 2026-12-02): Attack in the air chains two
    /// slashes; the combo cuts her jump short and holds her still in the air while it swings; one per jump, so it
    /// can't be repeated to hang in the air (landing gives it back).
    /// </summary>
    public class AirComboTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        WeaponDefinition Sword => world.Weapons[WeaponId.Sword];

        /// <summary>The player with the sword, high in the air, falling from rest.</summary>
        void SwordPlayerHigh(float height = 40f)
        {
            world.CreateGround(-30f, 30f);
            player = world.CreatePlayer(new Vector2(0f, height));
            player.Weapons.Configure(new[] { Sword });
        }

        IEnumerator SwordPlayerOnGround()
        {
            world.CreateGround(-30f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Weapons.Configure(new[] { Sword });
        }

        IEnumerator Jump()
        {
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitUntil(() => !player.Controller.IsGrounded, 0.2f, "the jump should leave the ground");
        }

        [UnityTest]
        public IEnumerator InTheAir_TwoPresses_ChainBothHits()
        {
            SwordPlayerHigh();
            Assert.That(Sword.airCombo.Length, Is.EqualTo(2), "setup: the sword has a two-hit air combo");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "the first press starts hit 1");
            Assert.That(player.Combat.IsAirCombo, Is.True, "in the air it's the air combo");
            player.Combat.PressAttack(); // during hit 1: queued
            yield return WaitUntil(() => player.Combat.ComboStep == 2, Sword.airCombo[0].Duration + 0.3f, "a press during hit 1 chains to hit 2");
            Assert.That(player.Combat.IsSuspending, Is.True, "hit 2 holds her in the air too");
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.airCombo[1].Duration + 0.3f, "hit 2 should end");
        }

        [UnityTest]
        public IEnumerator WhileItSwings_SheHangsStill_ThenFallsFromRest()
        {
            SwordPlayerHigh();
            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Controller.Velocity.y < -10f, 2f, "setup: falling fast");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the air combo starts");
            yield return new WaitForFixedUpdate(); // it holds her from the next physics step
            yield return new WaitForFixedUpdate();
            Vector2 held = player.Feet;
            while (player.Combat.IsAttacking)
            {
                Assert.That(player.Controller.Velocity.magnitude, Is.LessThan(0.01f), "no fall and no drift while it swings");
                Assert.That(Vector2.Distance(player.Feet, held), Is.LessThan(0.01f), "she stays where the combo caught her");
                yield return new WaitForFixedUpdate();
            }
            yield return WaitUntil(() => player.Controller.Velocity.y < -2f, 0.3f, "after it she falls again");
        }

        [UnityTest]
        public IEnumerator StartingIt_CutsTheJumpShort()
        {
            yield return SwordPlayerOnGround();
            yield return Jump();
            yield return WaitSeconds(0.08f);
            Assert.That(player.Controller.Velocity.y, Is.GreaterThan(3f), "setup: rising fast");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the air combo starts");
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            float top = player.Feet.y;
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.airCombo[0].Duration + 0.3f, "hit 1 should end");
            Assert.That(player.Feet.y, Is.LessThanOrEqualTo(top + 0.01f), "her jump doesn't carry on rising");
            yield return WaitSeconds(0.1f);
            Assert.That(player.Feet.y, Is.LessThan(top), "she falls from where the combo held her");
        }

        [UnityTest]
        public IEnumerator OnePerJump_AttackInTheAirThenDoesNothing_UntilSheLands()
        {
            yield return SwordPlayerOnGround();
            yield return Jump();
            yield return WaitUntil(() => player.Controller.Velocity.y < 0.5f, 1f, "setup: the top of the jump");
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "the air combo");
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 2, Sword.airCombo[0].Duration + 0.3f, "hit 2");
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.airCombo[1].Duration + 0.3f, "hit 2 should end");
            Assert.That(player.Controller.IsGrounded, Is.False, "setup: still in the air");

            player.Combat.PressAttack();
            for (int i = 0; i < 10; i++)
            {
                Assert.That(player.Combat.IsAttacking, Is.False, "a second air combo in the same jump doesn't start");
                yield return new WaitForFixedUpdate();
            }
            Assert.That(player.Combat.AirComboUsed, Is.True);

            yield return WaitUntil(() => player.Controller.IsGrounded, 3f, "landing");
            Assert.That(player.Combat.AirComboUsed, Is.False, "landing gives it back");
            player.Controller.JumpHeld = false;
            yield return WaitSeconds(0.1f);
            yield return Jump();
            yield return WaitSeconds(0.1f);
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the next jump has its air combo again");
            Assert.That(player.Combat.IsSuspending, Is.True);
        }

        [UnityTest]
        public IEnumerator AfterTheAirCombo_TheDownSlashStillWorks()
        {
            SwordPlayerHigh();
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "the air combo");
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.airCombo[0].Duration + 0.3f, "hit 1 should end");
            yield return WaitSeconds(Sword.comboGraceSeconds + 0.05f);

            player.Controller.MoveInput = Vector2.down;
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "Down + Attack is its own move, not the combo");
            Assert.That(player.Combat.CurrentDirection, Is.EqualTo(AttackDirection.Down));
        }

        [UnityTest]
        public IEnumerator TheFirstHit_ReachesOverHerHeadInFront_NotLowInFront()
        {
            const float spawn = 40f;
            SwordPlayerHigh(spawn);
            // Hit 1's crescent sweeps from over her shoulder to the front, at head height (1.15 to 2 above her feet).
            Health high = world.CreateTarget(new Vector2(1.3f, spawn + 1.6f));
            Health low = world.CreateTarget(new Vector2(1.3f, spawn));
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "hit 1");
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.airCombo[0].Duration + 0.3f, "hit 1 should end");

            Assert.That(high.Max - high.Current, Is.EqualTo(Sword.airCombo[0].damage), "a target at head height in front is hit");
            Assert.That(low.Current, Is.EqualTo(low.Max), "one at her feet isn't (hit 2's sweep reaches lower)");
        }

        [UnityTest]
        public IEnumerator TheAirCombo_ShowsItsOwnAnimationStates()
        {
            SwordPlayerHigh();
            var view = player.GameObject.AddComponent<PlayerAnimator>();
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.AirCombo1, 0.2f, "hit 1 shows air_combo1");
            player.Combat.PressAttack();
            yield return WaitUntil(() => view.Current == PlayerAnimator.State.AirCombo2, Sword.airCombo[0].Duration + 0.3f,
                "hit 2 shows air_combo2");
        }

        [UnityTest]
        public IEnumerator OnTheGround_TheForwardAttackIsStillTheGroundCombo()
        {
            yield return SwordPlayerOnGround();
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "hit 1");
            Assert.That(player.Combat.IsAirCombo, Is.False);
            Assert.That(player.Controller.Suspended, Is.False, "nothing holds her on the ground");
        }
    }
}
