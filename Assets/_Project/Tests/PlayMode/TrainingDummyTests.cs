using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.DebugTools;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The training dummy (docs/design/world.md, the mechanics phase): its tally, its guard, its strike and its modes.</summary>
    public class TrainingDummyTests
    {
        const float Windup = 0.3f;

        TestWorld world;
        TestPlayer player;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        /// <summary>A dummy facing right with its feet at <paramref name="feet"/>: 10 HP, short timings, optionally a Shooter.</summary>
        TrainingDummy CreateDummy(Vector2 feet, bool withShooter = false, float posture = 0f)
        {
            var go = world.Track(new GameObject("TestDummy") { layer = world.EnemyLayer });
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 2f);
            box.offset = new Vector2(0f, 1f);
            go.AddComponent<Health>().Configure(10, 0f);

            Shooter shooter = null;
            if (withShooter)
            {
                shooter = go.AddComponent<Shooter>();
                shooter.Configure(1 << world.PlayerLayer, 1 << world.GroundLayer, world.CreateProjectileTemplate());
                shooter.Fired += shot => world.Track(shot.gameObject);
            }

            var dummy = go.AddComponent<TrainingDummy>();
            dummy.Configure(1 << world.PlayerLayer, shooter);
            dummy.ConfigureTimings(resetAfter: 0.3f, windup: Windup, active: 0.1f, recovery: 0.2f, rest: 0.2f);

            var modeSwitch = new GameObject("ModeSwitch") { layer = world.InteractableLayer };
            modeSwitch.transform.SetParent(go.transform, false);
            var trigger = modeSwitch.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2.6f, 2f);
            trigger.offset = new Vector2(0f, 1f);
            modeSwitch.AddComponent<TrainingDummySwitch>().Configure(dummy);

            if (posture > 0f) go.AddComponent<Posture>().Configure(posture);
            go.AddComponent<TrainingDummyReadout>();
            go.SetActive(true);
            return dummy;
        }

        static DamageInfo FromFront(int amount, HitTags tags = HitTags.None) =>
            new DamageInfo(amount, new Vector2(2f, 1f), null, false, tags);

        [UnityTest]
        public IEnumerator ItTalliesEachRoundOfHits_WithTheirKind_AndStartsOverAfterAPause()
        {
            TrainingDummy dummy = CreateDummy(Vector2.zero);
            var health = dummy.GetComponent<Health>();
            Assert.That(dummy.HasHit, Is.False);

            health.TakeHit(FromFront(2));
            yield return WaitSeconds(0.1f);
            health.TakeHit(FromFront(3, HitTags.Heavy));
            Assert.That(dummy.LastHit.Damage, Is.EqualTo(3));
            Assert.That(dummy.LastHit.Tags, Is.EqualTo(HitTags.Heavy));
            Assert.That(dummy.RoundDamage, Is.EqualTo(5));
            Assert.That(dummy.RoundHits, Is.EqualTo(2));
            Assert.That(dummy.RoundSeconds, Is.GreaterThan(0.05f), "the round spans from its first hit to its last");
            string readout = dummy.GetComponent<TrainingDummyReadout>().Describe();
            Assert.That(readout, Does.Contain("Hit 3").And.Contain("heavy").And.Contain("5 dmg in 2 hits"));

            yield return WaitUntil(() => dummy.RoundOver, 1f, "a pause without hits should end the round");
            Assert.That(health.Current, Is.EqualTo(health.Max), "its health refills when the round ends");
            Assert.That(dummy.RoundDamage, Is.EqualTo(5), "the finished round's tally stays readable");

            health.TakeHit(FromFront(1));
            Assert.That(dummy.RoundDamage, Is.EqualTo(1), "the next hit starts a new round");
            Assert.That(dummy.RoundHits, Is.EqualTo(1));
        }

        [UnityTest]
        public IEnumerator ItNeverDies()
        {
            TrainingDummy dummy = CreateDummy(Vector2.zero);
            var health = dummy.GetComponent<Health>();
            int deaths = 0;
            health.Died += () => deaths++;

            health.TakeHit(FromFront(25));
            yield return null;
            Assert.That(health.IsDead, Is.False);
            Assert.That(deaths, Is.Zero);
            Assert.That(health.Current, Is.EqualTo(health.Max));
            Assert.That(dummy.LastHit.Damage, Is.EqualTo(25), "the hit still counts in full");
        }

        [UnityTest]
        public IEnumerator InGuardMode_FrontHitsAreBlocked_ButNotHeavyOnesFromAboveOrFromBehind()
        {
            TrainingDummy dummy = CreateDummy(Vector2.zero);
            var health = dummy.GetComponent<Health>();
            Assert.That(health.TakeHit(FromFront(1)), Is.EqualTo(HitOutcome.Landed), "idle, it doesn't guard");

            dummy.SetMode(TrainingDummy.Mode.Guard);
            yield return null;
            Assert.That(health.TakeHit(FromFront(1)), Is.EqualTo(HitOutcome.Blocked));
            Assert.That(dummy.LastHit.Blocked, Is.True);
            Assert.That(dummy.GetComponent<TrainingDummyReadout>().Describe(), Does.Contain("Blocked"));
            Assert.That(health.TakeHit(new DamageInfo(1, new Vector2(2f, 1f), null, false, HitTags.Shot)), Is.EqualTo(HitOutcome.Blocked),
                "shots from the front are blocked too");
            Assert.That(dummy.LastHit.FromShot, Is.True);
            Assert.That(health.TakeHit(FromFront(1, HitTags.Heavy)), Is.EqualTo(HitOutcome.Landed), "heavy hits break the guard");
            Assert.That(health.TakeHit(FromFront(1, HitTags.FromAbove)), Is.EqualTo(HitOutcome.Landed), "hits from above get over it");
            Assert.That(health.TakeHit(new DamageInfo(1, new Vector2(-2f, 1f))), Is.EqualTo(HitOutcome.Landed), "hits from behind land");
        }

        [UnityTest]
        public IEnumerator InStrikeMode_ItStrikesThePlayerInFront()
        {
            world.CreateGround(-10f, 10f);
            TrainingDummy dummy = CreateDummy(Vector2.zero);
            yield return world.CreatePlayerOnGround(1.2f, p => player = p);
            int full = player.Health.Current;

            dummy.SetMode(TrainingDummy.Mode.Strike);
            yield return WaitUntil(() => dummy.LastStrike != TrainingDummy.StrikeResult.None, 2f, "it should strike");
            Assert.That(dummy.LastStrike, Is.EqualTo(TrainingDummy.StrikeResult.Landed));
            Assert.That(player.Health.Current, Is.EqualTo(full - 1));
        }

        [UnityTest]
        public IEnumerator InStrikeMode_APerfectParryStunsIt_AndItTakesExtraDamage()
        {
            world.CreateGround(-10f, 10f);
            TrainingDummy dummy = CreateDummy(Vector2.zero);
            yield return world.CreatePlayerOnGround(1.2f, p => player = p);
            player.Controller.Face(-1); // a parry needs the strike in front of her
            int full = player.Health.Current;

            dummy.SetMode(TrainingDummy.Mode.Strike);
            yield return WaitUntil(() => dummy.CurrentStrikePhase == TrainingDummy.StrikePhase.Windup, 2f, "it should wind up");
            yield return WaitSeconds(Windup - 0.1f); // press inside the parry window before the strike
            player.Guard.PressParry();
            yield return WaitUntil(() => dummy.LastStrike != TrainingDummy.StrikeResult.None, 1f, "the strike should resolve");

            Assert.That(dummy.LastStrike, Is.EqualTo(TrainingDummy.StrikeResult.Parried));
            Assert.That(dummy.CurrentStrikePhase, Is.EqualTo(TrainingDummy.StrikePhase.Stunned));
            Assert.That(player.Health.Current, Is.EqualTo(full), "a parried strike does no damage");

            dummy.GetComponent<Health>().TakeHit(FromFront(1));
            Assert.That(dummy.LastHit.Stunned, Is.True);
            Assert.That(dummy.LastHit.Damage, Is.EqualTo(world.Guard.stunnedDamageMultiplier), "stunned, it takes extra damage");
        }

        [UnityTest]
        public IEnumerator WithPosture_APerfectBlockThatBreaksIt_StaggersTheDummy()
        {
            world.CreateGround(-10f, 10f);
            TrainingDummy dummy = CreateDummy(Vector2.zero, posture: world.Guard.perfectBlockPosture);
            yield return world.CreatePlayerOnGround(1.2f, p => player = p);
            player.Controller.Face(-1);

            dummy.SetMode(TrainingDummy.Mode.Strike);
            yield return WaitUntil(() => dummy.CurrentStrikePhase == TrainingDummy.StrikePhase.Windup, 2f, "it should wind up");
            yield return WaitSeconds(Windup - 0.1f);
            player.Guard.PressParry();
            yield return WaitUntil(() => dummy.LastStrike != TrainingDummy.StrikeResult.None, 1f, "the strike should resolve");

            Assert.That(dummy.LastStrike, Is.EqualTo(TrainingDummy.StrikeResult.Parried));
            Assert.That(dummy.GetComponent<Posture>().IsBroken, Is.True, "the perfect block broke its posture");
            Assert.That(dummy.IsStaggered, Is.True);
            Assert.That(dummy.CurrentStrikePhase, Is.EqualTo(TrainingDummy.StrikePhase.Stunned));
            Assert.That(dummy.GetComponent<TrainingDummyReadout>().Describe(), Does.Contain("POSTURE BROKEN"));
        }

        [UnityTest]
        public IEnumerator InShootMode_ItFiresAtThePlayer_AndOnlyThen()
        {
            world.CreateGround(-10f, 10f);
            TrainingDummy dummy = CreateDummy(Vector2.zero, withShooter: true);
            yield return world.CreatePlayerOnGround(4f, p => player = p);
            var shooter = dummy.GetComponent<Shooter>();
            int shots = 0;
            shooter.Fired += _ => shots++;

            yield return WaitSeconds(1.5f);
            Assert.That(shots, Is.Zero, "idle, it holds its fire");

            dummy.SetMode(TrainingDummy.Mode.Shoot);
            yield return WaitUntil(() => shots > 0, 2.5f, "in Shoot mode it should fire at the player");
        }

        [UnityTest]
        public IEnumerator Interacting_SwitchesItsMode_AndThePromptShowsIt()
        {
            world.CreateGround(-10f, 10f);
            TrainingDummy dummy = CreateDummy(Vector2.zero);
            var modeSwitch = dummy.GetComponentInChildren<TrainingDummySwitch>();
            Assert.That(modeSwitch.Prompt, Is.EqualTo("Mode: Idle"));

            yield return world.CreatePlayerOnGround(0.8f, p => player = p);
            yield return WaitUntil(() => ReferenceEquals(player.Interactor.Current, modeSwitch), 1f, "standing at the dummy, Interact should reach its switch");
            player.Interactor.PressInteract();
            yield return WaitUntil(() => dummy.CurrentMode == TrainingDummy.Mode.Strike, 1f, "Interact should switch it to Strike");
            Assert.That(modeSwitch.Prompt, Is.EqualTo("Mode: Strike"));

            modeSwitch.Interact(null);
            modeSwitch.Interact(null);
            Assert.That(dummy.CurrentMode, Is.EqualTo(TrainingDummy.Mode.Guard));
            modeSwitch.Interact(null);
            Assert.That(dummy.CurrentMode, Is.EqualTo(TrainingDummy.Mode.Idle), "after Guard it goes back to Idle");
        }
    }
}
