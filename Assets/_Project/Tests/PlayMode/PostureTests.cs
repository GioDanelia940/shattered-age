using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>Enemy posture and the heroine's guard meter (docs/design/combat.md, 2026-11-29).</summary>
    public class PostureTests
    {
        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        IEnumerator Player()
        {
            world.CreateGround(-30f, 30f);
            yield return world.CreatePlayerOnGround(0f, p => player = p);
        }

        DamageInfo FromFront(int amount, GameObject source = null) =>
            new DamageInfo(amount, player.Feet + new Vector2(1f, 1f), source);

        // ---------- Enemy posture ----------

        [UnityTest]
        public IEnumerator APerfectBlock_FillsTheAttackersPosture_AndABreakStaggersIt()
        {
            yield return Player();
            PatrolWalker walker = world.CreateWalker(new Vector2(4f, 0.02f));
            Posture posture = walker.gameObject.AddComponent<Posture>();
            posture.Configure(world.Guard.perfectBlockPosture);

            player.Guard.PressParry();
            Assert.That(player.Health.TakeHit(FromFront(1, walker.gameObject)), Is.EqualTo(HitOutcome.Parried));
            Assert.That(posture.IsBroken, Is.True, "a perfect block deals enough posture to break a small enemy");
            Assert.That(walker.IsStunned, Is.True, "a broken posture staggers it");
            Assert.That(walker.GetComponent<Health>().IsVulnerable, Is.True, "and it takes extra damage");
            yield return null;
        }

        [UnityTest]
        public IEnumerator WithMorePosture_OnePerfectBlockOnlyFillsIt()
        {
            yield return Player();
            PatrolWalker walker = world.CreateWalker(new Vector2(4f, 0.02f));
            Posture posture = walker.gameObject.AddComponent<Posture>();
            posture.Configure(world.Guard.perfectBlockPosture * 2f);

            player.Guard.PressParry();
            player.Health.TakeHit(FromFront(1, walker.gameObject));
            Assert.That(posture.Current, Is.EqualTo(world.Guard.perfectBlockPosture));
            Assert.That(posture.IsBroken, Is.False);
            Assert.That(walker.IsStunned, Is.False, "not staggered until its posture breaks");
            yield return null;
        }

        [UnityTest]
        public IEnumerator Hits_FillPosture_AndItDrainsBackAfterAPause()
        {
            yield return Player();
            Health target = world.CreateTarget(new Vector2(1f, 1f));
            Posture posture = target.gameObject.AddComponent<Posture>();
            posture.Configure(10f, breakFor: 1f, recoverAfter: 0.3f, drainPerSecond: 10f);

            player.Combat.PressAttack();
            yield return WaitUntil(() => posture.Current > 0f, 0.5f, "a landed hit should fill posture");
            Assert.That(posture.Current, Is.EqualTo(world.Attack.posture));
            yield return WaitUntil(() => posture.Current <= 0f, 1.5f, "it should drain back after a pause");
        }

        [UnityTest]
        public IEnumerator ABrokenPosture_DoublesTheDamageTaken_ThenWearsOff()
        {
            yield return Player();
            Health target = world.CreateTarget(new Vector2(3f, 1f));
            Posture posture = target.gameObject.AddComponent<Posture>();
            posture.Configure(1f, breakFor: 0.3f);

            posture.Add(1f);
            Assert.That(posture.IsBroken, Is.True);
            target.TakeHit(new DamageInfo(1, Vector2.zero));
            Assert.That(target.Max - target.Current, Is.EqualTo(2), "double damage while broken");

            yield return WaitSeconds(0.4f);
            Assert.That(posture.IsBroken, Is.False, "the stagger wears off");
            int before = target.Current;
            target.TakeHit(new DamageInfo(1, Vector2.zero));
            Assert.That(before - target.Current, Is.EqualTo(1), "normal damage again");
        }

        // ---------- Her guard meter ----------

        [UnityTest]
        public IEnumerator BlockingFillsHerGuard_AndAFullMeterBreaksIt()
        {
            yield return Player();
            player.Guard.ParryHeld = true;
            yield return WaitSeconds(0.3f); // holding: blocks, not perfect blocks

            int blocks = 0;
            while (!player.Guard.IsGuardBroken && blocks < 10)
            {
                player.Health.TakeHit(FromFront(1));
                blocks++;
                if (!player.Guard.IsGuardBroken) Assert.That(player.Guard.GuardMeter, Is.EqualTo(blocks));
                yield return WaitSeconds(world.Guard.guardInvulnerableSeconds + 0.05f);
            }
            Assert.That(blocks, Is.EqualTo(Mathf.CeilToInt(world.Guard.guardMax)), "each blocked hit fills it by its damage");
            Assert.That(player.Guard.IsBlocking, Is.False, "a broken guard can't block");

            yield return WaitUntil(() => !player.Health.IsInvulnerable, 0.5f, "the last block's invulnerability should pass");
            Assert.That(player.Guard.IsGuardBroken, Is.True, "still broken");
            int before = player.Health.Current;
            player.Health.TakeHit(FromFront(1));
            Assert.That(player.Health.Current, Is.EqualTo(before - 1), "she's open: the hit lands");
        }

        [UnityTest]
        public IEnumerator HerGuard_DrainsWhenSheStopsBlockingHits()
        {
            yield return Player();
            player.Guard.ParryHeld = true;
            yield return WaitSeconds(0.3f);
            player.Health.TakeHit(FromFront(1));
            Assert.That(player.Guard.GuardMeter, Is.EqualTo(1f));
            yield return WaitUntil(() => player.Guard.GuardMeter <= 0f,
                world.Guard.guardRecoverDelay + 1f / world.Guard.guardRecoverPerSecond + 0.3f, "her guard should drain");
        }

        [UnityTest]
        public IEnumerator PerfectBlocks_DontFillHerGuard()
        {
            yield return Player();
            player.Guard.PressParry();
            Assert.That(player.Health.TakeHit(FromFront(1)), Is.EqualTo(HitOutcome.Parried));
            Assert.That(player.Guard.GuardMeter, Is.Zero);
            yield return null;
        }
    }
}
