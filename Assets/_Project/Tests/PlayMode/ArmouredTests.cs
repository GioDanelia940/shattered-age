using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The Armoured enemy (docs/design/enemies.md): its front stops normal hits. Built in code (D11).</summary>
    public class ArmouredTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null;
        }

        [UnityTest]
        public IEnumerator ANormalHitFromTheFront_BouncesOff_AndThePlayerRecoils()
        {
            world.CreateGround(-20f, 20f);
            // The armoured walker faces right; the player stands to its right, facing left, so they meet front to front.
            PatrolWalker armoured = world.CreateArmoured(new Vector2(0f, 0.02f));
            var armour = armoured.GetComponent<Health>();
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(1.6f, p => player = p);
            player.Health.Invincible = true; // its contact damage isn't the point here
            player.Controller.Face(-1);
            bool blocked = false;
            player.Combat.HitBlocked += _ => blocked = true;
            float x = player.Feet.x;

            player.Combat.PressAttack();
            yield return WaitSeconds(world.Attack.TotalDuration + 0.05f);

            Assert.That(blocked, Is.True, "the swing should be blocked by the armour");
            Assert.That(armour.Current, Is.EqualTo(armour.Max), "no damage through the front");
            Assert.That(player.Feet.x, Is.GreaterThan(x + 0.2f), "the player bounces back");
        }

        [UnityTest]
        public IEnumerator AHitFromBehind_Lands()
        {
            PatrolWalker armoured = world.CreateArmoured(Vector2.zero);
            var armour = armoured.GetComponent<Health>();

            HitOutcome outcome = armour.TakeHit(new DamageInfo(1, new Vector2(-1.5f, 1f)));
            yield return null;

            Assert.That(outcome, Is.EqualTo(HitOutcome.Landed), "it faces right, so a hit from the left is from behind");
            Assert.That(armour.Current, Is.EqualTo(armour.Max - 1));
        }

        [UnityTest]
        public IEnumerator HeavyHitsAndHitsFromAbove_LandEvenFromTheFront()
        {
            PatrolWalker armoured = world.CreateArmoured(Vector2.zero);
            var armour = armoured.GetComponent<Health>();
            Vector2 front = new Vector2(1.5f, 1f);

            HitOutcome heavy = armour.TakeHit(new DamageInfo(3, front, null, false, HitTags.Heavy));
            HitOutcome fromAbove = armour.TakeHit(new DamageInfo(1, front, null, false, HitTags.FromAbove));
            HitOutcome normal = armour.TakeHit(new DamageInfo(1, front));
            yield return null;

            Assert.That(heavy, Is.EqualTo(HitOutcome.Landed), "the charged attack breaks through");
            Assert.That(fromAbove, Is.EqualTo(HitOutcome.Landed), "the down attack gets over it");
            Assert.That(normal, Is.EqualTo(HitOutcome.Blocked), "a normal front hit doesn't");
            Assert.That(armour.Current, Is.EqualTo(armour.Max - 4));
        }
    }
}
