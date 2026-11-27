using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The Flyer (docs/design/enemies.md): hovers above the player, shudders, dives, climbs back. Built in code (D11).</summary>
    public class FlyerTests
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

        IEnumerator PlayerAtOrigin(bool invincible)
        {
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            player.Health.Invincible = invincible;
        }

        /// <summary>A flyer already in diving position: up and to the right of the player.</summary>
        Diver FlyerInPosition() => world.CreateFlyer(new Vector2(2f, player.Feet.y + 4.5f));

        static float Height(Diver flyer, TestPlayer p) => flyer.GetComponent<Rigidbody2D>().position.y - p.Feet.y;

        [UnityTest]
        public IEnumerator WithoutSeeingThePlayer_ItHoversInPlace()
        {
            world.CreateGround(-20f, 30f);
            yield return world.CreatePlayerOnGround(20f, p => player = p); // beyond its notice radius
            Diver flyer = world.CreateFlyer(new Vector2(0f, 4f));
            var body = flyer.GetComponent<Rigidbody2D>();

            for (int i = 0; i < Steps(1f); i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(flyer.IsTracking, Is.False, "the player is out of range");
                Assert.That(flyer.CurrentPhase, Is.EqualTo(Diver.Phase.Hover));
                Assert.That(Vector2.Distance(body.position, new Vector2(0f, 4f)), Is.LessThan(0.4f), "it bobs where it was placed");
            }
        }

        [UnityTest]
        public IEnumerator SeesThePlayer_DriftsOverThem_OutOfReachOfAStandingUpAttack()
        {
            yield return PlayerAtOrigin(invincible: true);
            Diver flyer = world.CreateFlyer(new Vector2(6f, 1.5f)); // low and to the side
            var bounds = flyer.GetComponent<Collider2D>();

            yield return WaitUntil(() => flyer.IsTracking, 0.5f, "never noticed the player 6 units away");
            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Windup, 4f, "never got into position to dive");

            Assert.That(Height(flyer, player), Is.GreaterThanOrEqualTo(flyer.MinDiveHeight), "it winds up from above the player's head");
            Assert.That(flyer.transform.position.x, Is.LessThan(6f), "it drifted toward the player");
            float standingUpReach = world.Attack.upOffset.y + world.Attack.upSize.y * 0.5f;
            Assert.That(bounds.bounds.min.y - player.Feet.y, Is.GreaterThan(standingUpReach), "a standing up attack can't reach it: it takes a jump");
        }

        [UnityTest]
        public IEnumerator WindsUpInPlace_DivesStraightAtWhereThePlayerWas_ThenClimbsBack()
        {
            yield return PlayerAtOrigin(invincible: true);
            Diver flyer = FlyerInPosition();
            var body = flyer.GetComponent<Rigidbody2D>();
            var telegraph = flyer.transform.Find("Telegraph").gameObject;

            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Windup, 1f, "never wound up");
            Vector2 windupPosition = body.position;
            yield return WaitSeconds(0.3f);
            Assert.That(flyer.CurrentPhase, Is.EqualTo(Diver.Phase.Windup), "the windup lasts about 0.5 s");
            Assert.That(Vector2.Distance(body.position, windupPosition), Is.LessThan(0.05f), "it holds still while it winds up");
            Assert.That(telegraph.activeSelf, Is.True, "the telegraph shows during the windup");

            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Dive, 0.5f, "the dive never came");
            Vector2 start = body.position;
            Vector2 playerCentre = player.Feet + Vector2.up * 1f;
            Assert.That(Vector2.Distance(flyer.DiveTarget, playerCentre), Is.LessThan(0.3f), "it aims at where the player is");
            Assert.That(telegraph.activeSelf, Is.False);

            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Recovery, 1f, "the dive never ended");
            Vector2 end = body.position;
            Vector2 line = (flyer.DiveTarget - start).normalized;
            Vector2 offset = end - start;
            float offLine = Mathf.Abs(offset.x * line.y - offset.y * line.x);
            Assert.That(offLine, Is.LessThan(0.25f), "the dive is a straight line through where the player was");
            Assert.That(flyer.GetComponent<Collider2D>().bounds.min.y, Is.LessThan(0.3f), "it carries on until it hits the floor");

            yield return WaitSeconds(0.3f);
            Assert.That(flyer.CurrentPhase, Is.EqualTo(Diver.Phase.Recovery), "it stays open for a moment after the dive");
            Assert.That(Vector2.Distance(body.position, end), Is.LessThan(0.05f), "and holds still meanwhile");

            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Hover, 3f, "it never climbed back up");
            Assert.That(Height(flyer, player), Is.GreaterThanOrEqualTo(flyer.MinDiveHeight), "it climbs back above the player's head");
        }

        [UnityTest]
        public IEnumerator TheDive_HurtsThePlayer_ButNeverOtherEnemies()
        {
            yield return PlayerAtOrigin(invincible: false);
            Health otherEnemy = world.CreateTarget(new Vector2(0f, 1f)); // right where the dive lands
            Diver flyer = FlyerInPosition();

            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Dive, 1.5f, "the dive never came");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "hovering and winding up don't hurt");

            yield return WaitUntil(() => player.Health.Current < player.Health.Max, 1f, "the dive never hit the player");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - 1), "one hit of contact damage");
            Assert.That(otherEnemy.Current, Is.EqualTo(otherEnemy.Max), "it never hurts other enemies");
        }

        [UnityTest]
        public IEnumerator AHitDuringTheWindup_CancelsTheDive_AndKnocksItAway()
        {
            yield return PlayerAtOrigin(invincible: true);
            Diver flyer = FlyerInPosition();
            var body = flyer.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Windup, 1f, "never wound up");
            Vector2 hitAt = body.position;
            flyer.GetComponent<Health>().TakeHit(new DamageInfo(1, hitAt + Vector2.down)); // from below, like an up attack
            Assert.That(flyer.CurrentPhase, Is.EqualTo(Diver.Phase.Climb), "the windup is cancelled");
            Assert.That(flyer.IsStunned, Is.True);

            yield return WaitSeconds(0.15f);
            Assert.That(body.position.y, Is.GreaterThan(hitAt.y + 0.3f), "knocked away from the hit");
            for (int i = 0; i < Steps(0.6f); i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(flyer.CurrentPhase, Is.Not.EqualTo(Diver.Phase.Dive), "no dive right after being interrupted");
            }
        }

        [UnityTest]
        public IEnumerator PerfectParry_StopsTheDive_AndLeavesItOpen()
        {
            yield return PlayerAtOrigin(invincible: false);
            Diver flyer = FlyerInPosition();
            var body = flyer.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Dive, 1.5f, "the dive never came");
            Vector2 playerCentre = player.Feet + Vector2.up;
            yield return WaitUntil(() => Vector2.Distance(body.position, playerCentre) < 1.9f, 1f, "the dive never got close");
            player.Guard.PressParry();
            yield return WaitUntil(() => flyer.CurrentPhase == Diver.Phase.Recovery, 0.5f, "the parry should stop the dive");

            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "the parried dive deals nothing");
            Assert.That(flyer.GetComponent<Health>().IsVulnerable, Is.True, "the parried flyer takes extra damage for a while");
            Vector2 stoppedAt = body.position;
            yield return WaitSeconds(0.6f);
            Assert.That(flyer.CurrentPhase, Is.EqualTo(Diver.Phase.Recovery), "it hangs there, open, for the parry stun");
            Assert.That(Vector2.Distance(body.position, stoppedAt), Is.LessThan(0.05f));
        }

        [UnityTest]
        public IEnumerator AJumpWithAnUpAttack_ReachesItsHoverHeight()
        {
            yield return PlayerAtOrigin(invincible: true);
            Diver flyer = world.CreateFlyer(new Vector2(0f, player.Feet.y + 4.5f));
            flyer.enabled = false; // held still at hover height, straight above
            Health health = flyer.GetComponent<Health>();

            player.Controller.MoveInput = Vector2.up;
            player.Combat.PressAttack();
            yield return WaitSeconds(world.Attack.TotalDuration + 0.1f);
            Assert.That(health.Current, Is.EqualTo(health.Max), "a standing up attack falls short");

            player.Controller.MoveInput = Vector2.zero;
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.1f);
            player.Controller.MoveInput = Vector2.up;
            player.Combat.PressAttack();
            yield return WaitSeconds(world.Attack.TotalDuration + 0.1f);
            Assert.That(health.Current, Is.EqualTo(health.Max - 1), "a jump with an up attack reaches it");
        }

        [UnityTest]
        public IEnumerator TwoHits_KillIt_AndItIsRemoved()
        {
            Diver flyer = world.CreateFlyer(new Vector2(0f, 4f));
            Health health = flyer.GetComponent<Health>();
            int deaths = 0;
            health.Died += () => deaths++;

            health.TakeHit(new DamageInfo(1, new Vector2(0f, 3f)));
            Assert.That(health.IsDead, Is.False, "one hit isn't enough");
            health.TakeHit(new DamageInfo(1, new Vector2(0f, 3f)));
            Assert.That(health.IsDead, Is.True, "2 HP");

            yield return WaitSeconds(0.3f);
            Assert.That(deaths, Is.EqualTo(1));
            Assert.That(flyer == null, Is.True, "removed shortly after dying");
        }
    }
}
