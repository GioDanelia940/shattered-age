using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>Block and perfect parry (docs/design/combat.md). Built in code with default settings (D11).</summary>
    public class ParryTests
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

        /// <summary>A player on flat ground facing right (+x).</summary>
        IEnumerator PlayerFacingRight()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            Assert.That(player.Controller.FacingDirection, Is.EqualTo(1), "setup: facing right");
        }

        DamageInfo HitFrom(float dx, int amount = 1, GameObject source = null) =>
            new DamageInfo(amount, player.Feet + new Vector2(dx, 1f), source);

        // ---------- Block ----------

        [UnityTest]
        public IEnumerator Blocking_AOneDamageHitFromTheFront_TakesNoDamage_AndPushesBack()
        {
            yield return PlayerFacingRight();
            player.Guard.ParryHeld = true;
            yield return WaitSeconds(world.Guard.parryWindow + 0.1f); // holding, but not a fresh press
            Assert.That(player.Guard.IsBlocking, Is.True, "holding Parry blocks");
            float x = player.Feet.x;

            HitOutcome outcome = player.Health.TakeHit(HitFrom(1f));
            yield return WaitSeconds(0.1f);

            Assert.That(outcome, Is.EqualTo(HitOutcome.Blocked));
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "a 1-damage hit is fully blocked");
            Assert.That(player.Feet.x, Is.LessThan(x - 0.2f), "a block pushes the player back");
        }

        [UnityTest]
        public IEnumerator Blocking_AHeavierHit_LetsSomeDamageThrough()
        {
            yield return PlayerFacingRight();
            player.Guard.ParryHeld = true;
            yield return WaitSeconds(world.Guard.parryWindow + 0.1f);

            HitOutcome outcome = player.Health.TakeHit(HitFrom(1f, amount: 3));

            Assert.That(outcome, Is.EqualTo(HitOutcome.Chipped));
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - (3 - world.Guard.blockDamageReduction)), "damage minus the reduction gets through");
        }

        [UnityTest]
        public IEnumerator Blocking_DoesntStopHitsFromBehind()
        {
            yield return PlayerFacingRight();
            player.Guard.ParryHeld = true;
            yield return WaitSeconds(world.Guard.parryWindow + 0.1f);

            HitOutcome outcome = player.Health.TakeHit(HitFrom(-1f));

            Assert.That(outcome, Is.EqualTo(HitOutcome.Landed), "only the front is guarded");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - 1));
        }

        [UnityTest]
        public IEnumerator WhileBlocking_MovesAtReducedSpeed_AndCantAttack()
        {
            yield return PlayerFacingRight();
            player.Guard.ParryHeld = true;
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.5f);

            Assert.That(player.Controller.Velocity.x, Is.EqualTo(world.Movement.maxRunSpeed * world.Guard.blockMoveMultiplier).Within(0.1f),
                "blocking slows the run");
            player.Combat.PressAttack();
            yield return WaitSeconds(0.1f);
            Assert.That(player.Combat.IsAttacking, Is.False, "no attacking while blocking");
        }

        [UnityTest]
        public IEnumerator Hazards_IgnoreTheGuard()
        {
            yield return PlayerFacingRight();
            player.Guard.ParryHeld = true;
            player.Guard.PressParry();

            HitOutcome outcome = player.Health.TakeHit(new DamageInfo(1, player.Feet + Vector2.right, null, returnsToSafeGround: true));

            Assert.That(outcome, Is.EqualTo(HitOutcome.Landed), "spikes can't be blocked or parried");
        }

        // ---------- Perfect parry ----------

        [UnityTest]
        public IEnumerator PerfectParry_JustBeforeAHit_NoDamage_StunsTheAttacker_WhoThenTakesDoubleDamage()
        {
            yield return PlayerFacingRight();
            var walker = world.CreateWalker(new Vector2(1.5f, 0.02f));
            var walkerHealth = walker.GetComponent<Health>();
            yield return WaitSeconds(0.05f);

            player.Guard.PressParry();
            yield return WaitSeconds(world.Guard.parryWindow * 0.5f);
            HitOutcome outcome = player.Health.TakeHit(HitFrom(1.5f, source: walker.gameObject));

            Assert.That(outcome, Is.EqualTo(HitOutcome.Parried));
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "a parried hit deals nothing");
            Assert.That(walker.IsStunned, Is.True, "the attacker is stunned");
            walkerHealth.TakeHit(new DamageInfo(1, player.Feet, player.GameObject));
            Assert.That(walkerHealth.Current, Is.EqualTo(walkerHealth.Max - 2 * 1), "a stunned attacker takes double damage");
        }

        [UnityTest]
        public IEnumerator WithPerfectBlocksOff_ATimelyPress_IsJustABlock()
        {
            world.Guard.perfectBlock = false; // as in the game for now (docs/todo.md)
            yield return PlayerFacingRight();
            var walker = world.CreateWalker(new Vector2(1.5f, 0.02f));
            yield return WaitSeconds(0.05f);

            player.Guard.ParryHeld = true;
            player.Guard.PressParry();
            yield return WaitSeconds(world.Guard.parryWindow * 0.5f);
            HitOutcome outcome = player.Health.TakeHit(HitFrom(1.5f, source: walker.gameObject));

            Assert.That(outcome, Is.EqualTo(HitOutcome.Blocked), "no parry: the guard blocks it");
            Assert.That(walker.IsStunned, Is.False, "the attacker isn't staggered");
        }

        [UnityTest]
        public IEnumerator APressTooEarly_IsJustABlock()
        {
            yield return PlayerFacingRight();
            player.Guard.ParryHeld = true;
            player.Guard.PressParry();
            yield return WaitSeconds(world.Guard.parryWindow + 0.15f);

            HitOutcome outcome = player.Health.TakeHit(HitFrom(1f));

            Assert.That(outcome, Is.EqualTo(HitOutcome.Blocked), "outside the window it's a block, not a parry");
        }

        [UnityTest]
        public IEnumerator PerfectParry_OnTheCharger_CancelsItsLunge()
        {
            yield return PlayerFacingRight();
            Lunger charger = world.CreateCharger(new Vector2(6f, 0.02f));
            yield return WaitSeconds(0.05f);
            // Turn the charger to face the player: it patrols right by default, so put a wall behind it.
            world.CreateBlock(new Vector2(7.6f, 2f), new Vector2(0.5f, 4f));
            yield return WaitUntil(() => charger.CurrentPhase == Lunger.Phase.Lunge, 3f, "the charger never lunged at the player");

            // Parry just before contact.
            var chargerBody = charger.GetComponent<Rigidbody2D>();
            yield return WaitUntil(() => chargerBody.position.x - player.Feet.x < 2.2f, 1f, "the lunge never got close");
            player.Guard.PressParry();
            yield return WaitUntil(() => charger.CurrentPhase == Lunger.Phase.Recovery, 0.5f, "the lunge should be cut short");

            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "the parried lunge deals nothing");
            Assert.That(charger.GetComponent<Health>().IsVulnerable, Is.True, "the parried charger takes extra damage for a while");
        }

        [UnityTest]
        public IEnumerator PerfectParry_SendsAShotBackAtTheShooter()
        {
            yield return PlayerFacingRight();
            Shooter shooter = world.CreateShooter(new Vector2(8f, 0.02f), world.CreateProjectileTemplate());
            var shooterHealth = shooter.GetComponent<Health>();
            Projectile fired = null;
            shooter.Fired += shot => fired = shot;

            yield return WaitUntil(() => fired != null, 2f, "never fired");
            yield return WaitUntil(() => fired == null || Vector2.Distance(fired.transform.position, player.Feet + Vector2.up) < 1.2f, 3f, "the shot never came close");
            Assert.That(fired, Is.Not.Null, "setup: the shot should still be flying");
            player.Guard.PressParry();

            yield return WaitUntil(() => shooterHealth.Current < shooterHealth.Max, 3f, "the parried shot never hit the shooter");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "the parried shot dealt nothing to the player");
        }
    }
}
