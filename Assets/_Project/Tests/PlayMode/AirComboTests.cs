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
    /// slashes, and while they swing she falls slowly, once per time in the air (landing renews it).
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

        [UnityTest]
        public IEnumerator InTheAir_TwoPresses_ChainBothHits_ThenItStartsOver()
        {
            SwordPlayerHigh();
            Assert.That(Sword.airCombo.Length, Is.EqualTo(2), "setup: the sword has a two-hit air combo");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "the first press starts hit 1");
            Assert.That(player.Combat.IsAirCombo, Is.True, "in the air it's the air combo");
            player.Combat.PressAttack(); // during hit 1: queued
            yield return WaitUntil(() => player.Combat.ComboStep == 2, Sword.airCombo[0].Duration + 0.3f, "a press during hit 1 chains to hit 2");
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.airCombo[1].Duration + 0.3f, "hit 2 should end");
            Assert.That(player.Controller.IsGrounded, Is.False, "setup: still in the air");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "a new press attacks again");
            Assert.That(player.Combat.ComboStep, Is.EqualTo(1), "after hit 2 the air combo starts over");
        }

        [UnityTest]
        public IEnumerator WhileItSwings_SheFallsNoFasterThanItsLimit_ThenFallsFastAgain()
        {
            SwordPlayerHigh();
            float limit = Sword.airComboFallSpeed;
            yield return WaitUntil(() => player.Controller.Velocity.y < -10f, 2f, "setup: falling fast");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "the air combo starts");
            Assert.That(player.Combat.IsSlowingFall, Is.True, "the first air combo of a fall slows it");
            yield return new WaitForFixedUpdate(); // the limit applies from the next physics step
            yield return new WaitForFixedUpdate();
            while (player.Combat.IsAttacking)
            {
                Assert.That(player.Controller.Velocity.y, Is.GreaterThanOrEqualTo(-limit - 0.01f),
                    "while it swings she falls no faster than the limit");
                yield return new WaitForFixedUpdate();
            }
            yield return WaitUntil(() => player.Controller.Velocity.y < -limit - 2f, 0.5f, "after it she falls at her normal speed");
        }

        [UnityTest]
        public IEnumerator OnlyTheFirstAirComboOfAFall_SlowsIt()
        {
            SwordPlayerHigh();
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "hit 1");
            Assert.That(player.Combat.IsSlowingFall, Is.True, "the first air combo slows her fall");
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.airCombo[0].Duration + 0.3f, "hit 1 should end");
            yield return WaitSeconds(Sword.comboGraceSeconds + 0.1f); // the combo lapses

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "a new air combo");
            Assert.That(player.Combat.IsSlowingFall, Is.False, "a second air combo in the same fall doesn't slow it");
            yield return WaitUntil(() => player.Controller.Velocity.y < -Sword.airComboFallSpeed - 2f, 0.4f,
                "she keeps falling at her normal speed");
        }

        [UnityTest]
        public IEnumerator Landing_RenewsTheSlowedFall()
        {
            yield return SwordPlayerOnGround();
            for (int jump = 1; jump <= 2; jump++)
            {
                player.Controller.JumpHeld = true;
                player.Controller.PressJump();
                yield return WaitUntil(() => !player.Controller.IsGrounded, 0.2f, $"jump {jump} should leave the ground");
                yield return WaitSeconds(0.15f);
                player.Combat.PressAttack();
                yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, $"an air combo in jump {jump}");
                Assert.That(player.Combat.IsSlowingFall, Is.True, $"the first air combo of jump {jump} slows her fall");
                yield return WaitUntil(() => player.Controller.IsGrounded && !player.Combat.IsAttacking, 4f, $"landing after jump {jump}");
                player.Controller.JumpHeld = false;
                yield return WaitSeconds(0.1f);
            }
        }

        [UnityTest]
        public IEnumerator TheFirstHit_ReachesOverHerHeadInFront_NotLowInFront()
        {
            const float spawn = 40f;
            SwordPlayerHigh(spawn);
            // Hit 1's crescent sweeps from over her shoulder to the front, at head height (1.15 to 2 above her feet). She
            // sinks about 0.4 during it, at the slowed fall.
            Health high = world.CreateTarget(new Vector2(1.3f, spawn + 1.7f));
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
            Assert.That(player.Controller.FallSpeedLimit, Is.Zero, "no slowed fall on the ground");
        }
    }
}
