using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The charged attack (docs/design/combat.md): hold Attack after a swing, release for a heavy hit. Built in code (D11).</summary>
    public class ChargedAttackTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null;
        }

        IEnumerator PlayerFacingRight()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
        }

        /// <summary>Press and keep holding: the normal swing, then the charge.</summary>
        IEnumerator SwingThenHold(float holdAfterSwing)
        {
            player.Combat.AttackHeld = true;
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsCharging, world.Attack.TotalDuration + 0.2f, "holding after the swing should start charging");
            yield return WaitSeconds(holdAfterSwing);
        }

        [UnityTest]
        public IEnumerator HoldingAfterASwing_Charges_AndReleasing_SwingsAHeavyHit_WithMoreDamageAndReach()
        {
            yield return PlayerFacingRight();
            Health far = world.CreateTarget(new Vector2(2.5f, 1f)); // beyond a normal swing, inside a heavy one
            DamageInfo landed = default;
            far.Damaged += hit => landed = hit;

            yield return SwingThenHold(world.Attack.chargeSeconds + 0.05f);
            Assert.That(far.Current, Is.EqualTo(far.Max), "the normal swing doesn't reach that far");
            Assert.That(player.Combat.IsCharged, Is.True, "fully charged");

            player.Combat.AttackHeld = false;
            yield return WaitUntil(() => !player.Combat.IsAttacking && player.Combat.IsHeavy, 1f, "the heavy swing never finished");
            Assert.That(far.Current, Is.EqualTo(far.Max - world.Attack.heavyDamage), "the heavy swing reaches it and deals heavy damage");
            Assert.That(landed.Has(HitTags.Heavy), Is.True, "heavy hits are tagged, for armour");
        }

        [UnityTest]
        public IEnumerator AFullCharge_IsAnnouncedOnce()
        {
            yield return PlayerFacingRight();
            int fills = 0;
            player.Combat.ChargeFilled += () => fills++;
            yield return SwingThenHold(world.Attack.chargeSeconds * 0.5f);
            Assert.That(fills, Is.Zero, "not full yet");
            yield return WaitSeconds(world.Attack.chargeSeconds);
            Assert.That(fills, Is.EqualTo(1), "announced the moment it filled, and only once while held");
            player.Combat.AttackHeld = false;
        }

        [UnityTest]
        public IEnumerator ReleasingBeforeTheChargeIsFull_DoesNothingExtra()
        {
            yield return PlayerFacingRight();
            Health far = world.CreateTarget(new Vector2(2.5f, 1f));

            yield return SwingThenHold(world.Attack.chargeSeconds * 0.4f);
            player.Combat.AttackHeld = false;
            yield return WaitSeconds(0.5f);

            Assert.That(player.Combat.IsAttacking, Is.False, "no heavy swing from a partial charge");
            Assert.That(far.Current, Is.EqualTo(far.Max));
        }

        [UnityTest]
        public IEnumerator WhileCharging_ThePlayerMovesSlower()
        {
            yield return PlayerFacingRight();
            yield return SwingThenHold(0f);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.4f);

            Assert.That(player.Combat.IsCharging, Is.True, "still charging");
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.maxRunSpeed * world.Attack.chargeMoveMultiplier).Within(0.1f),
                "charging slows the run");
        }

        [UnityTest]
        public IEnumerator GettingHitWhileCharging_CancelsTheCharge()
        {
            yield return PlayerFacingRight();
            yield return SwingThenHold(world.Attack.chargeSeconds * 0.5f);

            player.Health.TryTakeDamage(new DamageInfo(1, player.Feet + Vector2.right));
            yield return WaitSeconds(0.05f);

            Assert.That(player.Combat.IsCharging, Is.False, "knockback cancels the charge");
        }

        [UnityTest]
        public IEnumerator TheDownAttack_IsTaggedFromAbove()
        {
            world.CreateGround(-20f, 20f);
            Health below = world.CreateTarget(new Vector2(0f, 0.5f));
            DamageInfo landed = default;
            below.Damaged += hit => landed = hit;
            TestPlayer p = world.CreatePlayer(new Vector2(0f, 2.2f)); // falling onto the target
            p.Controller.MoveInput = Vector2.down;
            p.Combat.PressAttack();
            yield return WaitUntil(() => below.Current < below.Max, 1f, "the down attack never hit");

            Assert.That(landed.Has(HitTags.FromAbove), Is.True, "down attacks are tagged, for armour");
        }
    }
}
