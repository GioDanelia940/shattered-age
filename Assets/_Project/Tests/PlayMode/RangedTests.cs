using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The ranged attack and its meter (docs/design/combat.md). Built in code (D11).</summary>
    public class RangedTests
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
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
        }

        [UnityTest]
        public IEnumerator MeleeHitsThatLand_FillTheMeter()
        {
            yield return PlayerFacingRight();
            world.CreateTarget(new Vector2(1.2f, 1f));
            Assert.That(player.Ranged.Meter, Is.EqualTo(0f), "the meter starts empty");

            player.Combat.PressAttack();
            yield return WaitSeconds(world.Attack.TotalDuration + 0.05f);
            player.Combat.PressAttack();
            yield return WaitSeconds(world.Attack.TotalDuration + 0.05f);

            Assert.That(player.Ranged.Meter, Is.EqualTo(2f * world.Ranged.meterPerHit).Within(0.001f), "each hit that lands fills a part");
            Assert.That(player.Ranged.ShotsAvailable, Is.EqualTo(1), "two hits pay for one shot");
        }

        [UnityTest]
        public IEnumerator AShot_SpendsMeter_AndHitsAnEnemyOutOfMeleeReach()
        {
            yield return PlayerFacingRight();
            Health far = world.CreateTarget(new Vector2(8f, 1.1f));
            player.Ranged.AddMeter(1f);

            player.Ranged.PressShoot();
            yield return WaitUntil(() => far.Current < far.Max, 1.5f, "the shot never reached the target 8 units away");

            Assert.That(far.Current, Is.EqualTo(far.Max - 1), "a shot deals 1");
            Assert.That(player.Ranged.Meter, Is.EqualTo(1f - world.Ranged.meterPerShot).Within(0.001f), "a shot costs its part of the meter");
        }

        [UnityTest]
        public IEnumerator WithoutEnoughMeter_NothingIsFired()
        {
            yield return PlayerFacingRight();
            int fired = 0;
            player.Ranged.Fired += _ => fired++;
            player.Ranged.AddMeter(world.Ranged.meterPerShot * 0.5f);

            player.Ranged.PressShoot();
            yield return WaitSeconds(0.1f);

            Assert.That(fired, Is.EqualTo(0), "half a shot's worth isn't enough");
        }

        [UnityTest]
        public IEnumerator AShot_HasLimitedRange()
        {
            yield return PlayerFacingRight();
            Health tooFar = world.CreateTarget(new Vector2(20f, 1.1f)); // beyond 16 units/s for 0.75 s
            player.Ranged.AddMeter(1f);

            player.Ranged.PressShoot();
            yield return WaitSeconds(1.5f);

            Assert.That(tooFar.Current, Is.EqualTo(tooFar.Max), "the shot should fade out before 20 units");
        }
    }
}
