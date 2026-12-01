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
    /// The sword's 3-hit combo, rooting while swinging, no push back on hits, and the dash cancel
    /// (docs/design/weapons.md, combat.md, 2026-11-29).
    /// </summary>
    public class SwordComboTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        IEnumerator PlayerWith(WeaponId weapon, float x = 0f)
        {
            world.CreateGround(-30f, 30f);
            yield return world.CreatePlayerOnGround(x, p => player = p);
            player.Weapons.Configure(new[] { world.Weapons[weapon] });
        }

        WeaponDefinition Sword => world.Weapons[WeaponId.Sword];

        [UnityTest]
        public IEnumerator PressingDuringEachHit_ChainsAllThreeHits_ThenTheComboStartsOver()
        {
            yield return PlayerWith(WeaponId.Sword);
            Assert.That(Sword.combo.Length, Is.EqualTo(3), "setup: the sword has a 3-hit combo");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "the first press starts hit 1");
            player.Combat.PressAttack(); // early in hit 1: queued, not lost
            yield return WaitUntil(() => player.Combat.ComboStep == 2, Sword.combo[0].Duration + 0.3f, "a press during hit 1 chains to hit 2");
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 3, Sword.combo[1].Duration + 0.3f, "a press during hit 2 chains to hit 3");

            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.combo[2].Duration + 0.3f, "the finisher should end");
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "a new press attacks again");
            Assert.That(player.Combat.ComboStep, Is.EqualTo(1), "after the finisher the combo starts over");
        }

        [UnityTest]
        public IEnumerator ChainedHits_FollowEachOtherWithoutAnIdleStep()
        {
            yield return PlayerWith(WeaponId.Sword);
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "hit 1");
            for (int next = 2; next <= 3; next++)
            {
                player.Combat.PressAttack(); // queued during the current hit
                for (int steps = 0; player.Combat.ComboStep < next; steps++)
                {
                    Assert.That(steps, Is.LessThan(100), $"hit {next} never started");
                    Assert.That(player.Combat.IsAttacking, Is.True, $"an idle step before hit {next} would flash the idle pose");
                    yield return new WaitForFixedUpdate();
                }
            }
        }

        [UnityTest]
        public IEnumerator APause_StartsTheComboOver()
        {
            yield return PlayerWith(WeaponId.Sword);
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.ComboStep == 1, 0.2f, "hit 1");
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.combo[0].Duration + 0.3f, "hit 1 should end");
            yield return WaitSeconds(Sword.comboGraceSeconds + 0.1f);

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "a new press attacks again");
            Assert.That(player.Combat.ComboStep, Is.EqualTo(1), "too late to chain: hit 1 again");
        }

        [UnityTest]
        public IEnumerator EachComboHit_DealsItsOwnDamage()
        {
            yield return PlayerWith(WeaponId.Sword);
            Health target = world.CreateTarget(new Vector2(1.6f, 1.2f)); // inside all three hits' areas
            for (int i = 0; i < 3; i++)
            {
                player.Combat.PressAttack();
                int step = i + 1;
                yield return WaitUntil(() => player.Combat.ComboStep == step, 1.5f, $"hit {step} should start");
            }
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.combo[2].Duration + 0.3f, "the combo should end");

            int expected = 0;
            foreach (ComboHit hit in Sword.combo) expected += hit.damage;
            Assert.That(target.Max - target.Current, Is.EqualTo(expected), "1 + 1 + 2");
        }

        [UnityTest]
        public IEnumerator OnTheGround_SwingingRootsHer_AndSheCantTurn()
        {
            yield return PlayerWith(WeaponId.Sword);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.4f);
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.maxRunSpeed).Within(0.3f), "setup: running");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "hit 1 should start");
            player.Controller.MoveInput = Vector2.left; // trying to run back the other way mid-swing
            yield return WaitUntil(() => player.Combat.InRecovery, Sword.combo[0].startup + Sword.combo[0].active + 0.2f, "hit 1 should reach its recovery");
            Assert.That(Mathf.Abs(player.Controller.Velocity.x), Is.LessThan(0.1f), "rooted: only the hit's own lunge moved her");
            Assert.That(player.Controller.FacingDirection, Is.EqualTo(1), "she can't turn mid-swing");

            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.combo[0].recovery + 0.2f, "the swing should end");
            yield return WaitSeconds(0.3f);
            Assert.That(player.Controller.Velocity.x, Is.LessThan(-1f), "free again afterwards");
        }

        [UnityTest]
        public IEnumerator AComboHit_LungesHerForwardByItsStep_ThenSheStands()
        {
            yield return PlayerWith(WeaponId.Sword);
            float x = player.Feet.x;
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.InRecovery, Sword.combo[0].startup + Sword.combo[0].active + 0.2f,
                "hit 1 should reach its recovery");
            Assert.That(player.Feet.x - x, Is.EqualTo(Sword.combo[0].step).Within(0.15f), "hit 1 lunges her forward by its step");

            float atRecovery = player.Feet.x;
            yield return WaitUntil(() => !player.Combat.IsAttacking, Sword.combo[0].recovery + 0.2f, "hit 1 should end");
            Assert.That(player.Feet.x, Is.EqualTo(atRecovery).Within(0.05f), "she stands still through the recovery");
        }

        [UnityTest]
        public IEnumerator TheLunge_StopsShortOfAnEnemyInFront_AndTheHitStillLands()
        {
            yield return PlayerWith(WeaponId.Sword);
            Health target = world.CreateTarget(new Vector2(1.6f, 1f)); // a 1-unit box: its near side is at x 1.1
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.InRecovery, Sword.combo[0].startup + Sword.combo[0].active + 0.2f,
                "hit 1 should reach its recovery");
            float front = player.Body.GetComponent<Collider2D>().bounds.max.x;
            Assert.That(front, Is.LessThanOrEqualTo(1.1f), "she stops before running into it");
            Assert.That(target.Current, Is.LessThan(target.Max), "and the hit still lands");
        }

        [UnityTest]
        public IEnumerator InTheAir_TheForwardAttackIsTheAirCombo_AndSheNearlyHangs()
        {
            yield return PlayerWith(WeaponId.Sword);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.3f);
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.1f);

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "an air swing");
            yield return WaitSeconds(0.1f);
            Assert.That(player.Combat.IsAirCombo, Is.True, "the air combo, not the ground one");
            Assert.That(player.Combat.ComboStep, Is.EqualTo(1), "its first hit");
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.maxRunSpeed * Sword.airComboMomentum).Within(0.05f),
                "her run all but stops while it swings");
            Assert.That(player.Controller.Velocity.y, Is.LessThanOrEqualTo(0f), "her jump stops rising");
        }

        [UnityTest]
        public IEnumerator AHitThatLands_DoesntPushHerBack()
        {
            yield return PlayerWith(WeaponId.TwinDaggers); // not rooted, so nothing else holds her still
            Health target = world.CreateTarget(new Vector2(0.9f, 1f));
            float x = player.Feet.x;
            player.Combat.PressAttack();
            yield return WaitUntil(() => target.Current < target.Max, 0.5f, "the hit should land");
            yield return WaitSeconds(0.15f);
            Assert.That(player.Feet.x, Is.EqualTo(x).Within(0.05f), "no push back");
        }

        [UnityTest]
        public IEnumerator ADash_CutsARecoveryShort_ButNotTheWindUp()
        {
            world.PlayerAbilities.Add(AbilityId.Dash);
            yield return PlayerWith(WeaponId.Sword);

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsAttacking, 0.2f, "hit 1");
            player.Dash.PressDash();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Dash.IsDashing, Is.False, "no dash during the wind-up");

            yield return WaitUntil(() => player.Combat.InRecovery || player.Dash.IsDashing,
                Sword.combo[0].startup + Sword.combo[0].active + 0.2f, "the recovery, or the buffered dash");
            if (!player.Dash.IsDashing) player.Dash.PressDash();
            yield return WaitUntil(() => player.Dash.IsDashing, 0.1f, "a dash during the recovery should start at once");
            Assert.That(player.Combat.IsAttacking, Is.False, "the dash ended the swing");
            Assert.That(player.Combat.ComboStep, Is.Zero, "and the combo");
        }
    }
}
