using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The Burnished Husk's pieces (docs/design/enemies.md): a <see cref="PatrolWalker"/> that stands a moment at each
    /// turn, the <see cref="MeleeAttacker"/> that chases and swings (at random, sometimes at nothing), and the
    /// <see cref="WalkerAnimator"/> that shows him walking, standing or attacking.
    /// </summary>
    public class HuskTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        PatrolWalker CreateHusk(Vector2 feet, float turnPause, bool withAnimator = true)
        {
            PatrolWalker walker = world.CreateWalker(feet); // walks right
            walker.GetComponent<Collider2D>().sharedMaterial = new PhysicsMaterial2D { friction = 0f }; // as the prefab's
            walker.MoveSpeed = 1.2f;
            walker.TurnPauseSeconds = turnPause;
            if (withAnimator) walker.gameObject.AddComponent<WalkerAnimator>();
            return walker;
        }

        [UnityTest]
        public IEnumerator Walker_WithATurnPause_StandsAtTheWall_ThenWalksBack()
        {
            const float pause = 1f;
            world.CreateGround(-10f, 10f);
            world.CreateBlock(new Vector2(3f, 1.5f), new Vector2(2f, 3f)); // a wall from x = 2
            PatrolWalker walker = CreateHusk(new Vector2(0.5f, 0.02f), pause);
            var body = walker.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => walker.IsPausingToTurn, 2f, "he should reach the wall and stop");
            float stoppedAt = body.position.x;
            Assert.That(walker.Direction, Is.EqualTo(1), "he faces the wall while he stands");

            yield return WaitSeconds(pause * 0.8f);
            Assert.That(walker.IsPausingToTurn, Is.True, "still standing");
            Assert.That(body.position.x, Is.EqualTo(stoppedAt).Within(0.02f), "standing still");
            Assert.That(walker.IsWalking, Is.False);

            yield return WaitUntil(() => walker.Direction == -1, pause * 0.4f, "he should turn when the pause ends");
            yield return WaitSeconds(0.3f);
            Assert.That(walker.IsWalking, Is.True);
            Assert.That(body.linearVelocity.x, Is.EqualTo(-1.2f).Within(0.05f), "walking back at his speed");
        }

        [UnityTest]
        public IEnumerator Walker_WithoutATurnPause_TurnsAtTheWallStraightAway()
        {
            world.CreateGround(-10f, 10f);
            world.CreateBlock(new Vector2(3f, 1.5f), new Vector2(2f, 3f));
            PatrolWalker walker = CreateHusk(new Vector2(0.5f, 0.02f), 0f);

            yield return WaitUntil(() => walker.Direction == -1, 2f, "he should turn at the wall");
            Assert.That(walker.IsPausingToTurn, Is.False);
            yield return new WaitForFixedUpdate();
            Assert.That(walker.IsWalking, Is.True, "a walker with no pause walks straight back");
        }

        /// <summary>
        /// A walker with <see cref="Senses"/> (default ranges: sight 6 ahead, hearing 6, touch 0.6, 0.35 s to react)
        /// and a <see cref="MeleeAttacker"/>, facing right: a fixed 0.5 s rest between attacks, no aimless swings, and
        /// no contact damage (so only its attacks hurt).
        /// </summary>
        MeleeAttacker CreateFighter(Vector2 feet, float chaseSpeed, params MeleeAttacker.Attack[] attacks)
        {
            PatrolWalker walker = CreateHusk(feet, 1f, withAnimator: false);
            walker.MoveSpeed = 0.97f;
            walker.GetComponent<ContactDamage>().enabled = false;
            walker.gameObject.AddComponent<Senses>().Configure(1 << world.PlayerLayer, 1 << world.GroundLayer);
            var attacker = walker.gameObject.AddComponent<MeleeAttacker>();
            attacker.Configure(chaseSpeed, attacks);
            attacker.SetRestSeconds(0.5f, 0.5f);
            attacker.AimlessChancePerSecond = 0f;
            walker.gameObject.AddComponent<WalkerAnimator>(); // after the attacker, so its Awake finds it
            return attacker;
        }

        static MeleeAttacker.Attack Swing(string name = "slash", float maxReach = 1.6f) => new MeleeAttacker.Attack
        {
            name = name, minReach = 0f, maxReach = maxReach,
            windupSeconds = 0.5f, activeSeconds = 0.25f, recoverySeconds = 0.4f,
            damage = 1, hitOffset = new Vector2(0.9f, 1f), hitSize = new Vector2(1.6f, 1.4f),
        };

        static MeleeAttacker.Attack RunningGrab() => new MeleeAttacker.Attack
        {
            name = "seize", minReach = 2f, maxReach = 4f, onlyWhileChasing = true,
            windupSeconds = 0.4f, activeSeconds = 0.5f, recoverySeconds = 0.5f,
            windupMoveSpeed = 1.45f, activeMoveSpeed = 4f,
            damage = 2, hitOffset = new Vector2(1f, 1.2f), hitSize = new Vector2(1.2f, 0.9f),
        };

        [UnityTest]
        public IEnumerator Fighter_SeesThePlayerAhead_ChasesHer_WithItsWalkSpedUp_AndTurnsToFollow()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(5f, p => player = p);
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 1.45f, Swing(maxReach: 1f));
            var walker = fighter.GetComponent<PatrolWalker>();
            var view = fighter.GetComponent<WalkerAnimator>();
            var body = fighter.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => fighter.IsChasing, 1f, "he should see her 5 units ahead");
            yield return WaitSeconds(0.3f);
            Assert.That(body.linearVelocity.x, Is.EqualTo(1.45f).Within(0.05f), "closing in at his chase speed");
            Assert.That(view.Current, Is.EqualTo(WalkerAnimator.Walk));
            Assert.That(view.Speed, Is.EqualTo(1.45f / 0.97f).Within(0.01f), "his walk plays faster to match the chase");

            player.Body.position = new Vector2(-4f, player.Body.position.y); // she's behind him now
            yield return WaitUntil(() => walker.Direction == -1, 0.5f, "he should turn to follow her");
            yield return WaitSeconds(0.2f);
            Assert.That(body.linearVelocity.x, Is.EqualTo(-1.45f).Within(0.05f), "and go after her");

            player.Body.position = new Vector2(19f, player.Body.position.y); // far away
            yield return WaitUntil(() => !fighter.IsChasing, 0.5f, "he should give up when she's out of range");
        }

        [UnityTest]
        public IEnumerator Fighter_DoesNotSeeThePlayerBehindIt()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(-3f, _ => { });
            yield return WaitSeconds(0.4f); // past her landing, which he'd hear
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 1.45f, Swing());

            yield return WaitSeconds(0.6f);
            Assert.That(fighter.IsChasing, Is.False);
            Assert.That(fighter.CurrentAttack, Is.Null);
        }

        /// <summary>A stand-in player for the senses: a body on the Player layer making as much noise as it's told.</summary>
        sealed class Noisy : MonoBehaviour, INoiseSource
        {
            public float NoiseRadius { get; set; }
        }

        Noisy CreateNoisy(Vector2 feet)
        {
            var go = world.Track(new GameObject("Noisy") { layer = world.PlayerLayer });
            go.transform.position = feet;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 1.9f);
            box.offset = new Vector2(0f, 0.95f);
            go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            go.AddComponent<Health>().Configure(5, 0f);
            return go.AddComponent<Noisy>();
        }

        [UnityTest]
        public IEnumerator Senses_HearHerRunningBehindHim_AndHeTurnsAfterABeat()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(-5f, p => player = p);
            yield return WaitSeconds(0.4f); // past her landing, which he'd hear
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 0f, Swing(maxReach: 0.5f));
            fighter.GetComponent<PatrolWalker>().MoveSpeed = 0f;
            var senses = fighter.GetComponent<Senses>();
            var walker = fighter.GetComponent<PatrolWalker>();

            yield return WaitSeconds(0.3f);
            Assert.That(senses.Target, Is.Null, "standing behind him, silent");

            player.Controller.MoveInput = Vector2.right; // she runs at his back
            yield return WaitUntil(() => senses.Target != null, 1f, "he should hear her footsteps");
            player.Controller.MoveInput = Vector2.zero;
            Assert.That(senses.NoticedBy, Is.EqualTo(Senses.Sense.Hearing));
            Assert.That(walker.Direction, Is.EqualTo(1), "a beat before he turns");
            yield return WaitUntil(() => walker.Direction == -1, 0.6f, "then he turns to her");
        }

        [UnityTest]
        public IEnumerator Senses_DoNotHearHerSlowWalk()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(-4.5f, p => player = p);
            yield return WaitSeconds(0.4f); // past her landing, which he'd hear
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 0f, Swing(maxReach: 0.5f));
            fighter.GetComponent<PatrolWalker>().MoveSpeed = 0f;
            var senses = fighter.GetComponent<Senses>();

            player.Controller.WalkHeld = true;
            player.Controller.MoveInput = Vector2.right; // she sneaks up on his back
            yield return WaitUntil(() => player.Body.position.x > -2f, 4f, "she should walk up behind him");
            player.Controller.MoveInput = Vector2.zero;
            Assert.That(senses.Target, Is.Null, "walking is silent");
        }

        [UnityTest]
        public IEnumerator Senses_FeelHerRightAgainstHisBack()
        {
            world.CreateGround(-20f, 20f);
            CreateNoisy(new Vector2(-0.9f, 0f)); // silent
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 0f, Swing(maxReach: 0.5f));
            fighter.GetComponent<PatrolWalker>().MoveSpeed = 0f;
            var senses = fighter.GetComponent<Senses>();

            yield return WaitUntil(() => senses.Target != null, 0.5f, "he should feel her");
            Assert.That(senses.NoticedBy, Is.EqualTo(Senses.Sense.Touch));
        }

        [UnityTest]
        public IEnumerator Senses_ForgetHerWhenHeCanNoLongerSenseHer()
        {
            world.CreateGround(-20f, 20f);
            world.CreateBlock(new Vector2(-2f, 1.5f), new Vector2(0.4f, 3f)); // a wall between them: no sight
            Noisy noisy = CreateNoisy(new Vector2(-3.5f, 0f));
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 1.45f, Swing(maxReach: 0.5f));
            var senses = fighter.GetComponent<Senses>();
            senses.ConfigureRanges(6f, 6f, 0.6f, 0.35f, 0.5f); // forgets after 0.5 s
            fighter.GetComponent<PatrolWalker>().MoveSpeed = 0f;

            noisy.NoiseRadius = 6f;
            yield return WaitUntil(() => senses.Target != null, 0.5f, "he should hear her through the wall");
            noisy.NoiseRadius = 0f;
            yield return WaitSeconds(0.3f);
            Assert.That(senses.Target, Is.Not.Null, "he remembers her a while");
            yield return WaitUntil(() => senses.Target == null, 1f, "then forgets her");
        }

        [UnityTest]
        public IEnumerator HitFromBehind_HeKnowsWhoHitHim_ShowsTheBackFlinch_AndTurnsOnceHeRecovers()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(-1.5f, p => player = p);
            yield return WaitSeconds(0.4f); // past her landing, which he'd hear
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 0f, Swing(maxReach: 0.5f));
            var walker = fighter.GetComponent<PatrolWalker>();
            walker.MoveSpeed = 0f;
            var senses = fighter.GetComponent<Senses>();
            var view = fighter.GetComponent<WalkerAnimator>();
            yield return WaitSeconds(0.2f);
            Assert.That(senses.Target, Is.Null, "she's behind him, silent");

            fighter.GetComponent<Health>().TryTakeDamage(new DamageInfo(1, player.Body.position, player.GameObject));
            yield return new WaitForFixedUpdate();
            yield return null;
            Assert.That(senses.Target, Is.Not.Null, "he knows who hit him");
            Assert.That(view.LastFlinchFromBehind, Is.True, "the flinch for a hit in the back");
            Assert.That(walker.Direction, Is.EqualTo(1), "still facing away while he flinches");
            yield return WaitUntil(() => walker.Direction == -1, 1.5f, "he should turn to her once he recovers");
        }

        [UnityTest]
        public IEnumerator Attack_HurtsOnlyAfterItsWindup_AndOnlyOnce_AndItsClipPlays()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(1.5f, p => player = p);
            player.Health.Configure(5, 0f); // no invulnerability: only the attack's once-per-swing rule stops repeats
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 0f, Swing());
            var view = fighter.GetComponent<WalkerAnimator>();

            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Windup, 0.5f, "she's in reach");
            yield return null;
            Assert.That(view.Current, Is.EqualTo("slash"), "his attack's clip plays");
            yield return WaitSeconds(0.4f);
            Assert.That(player.Health.Current, Is.EqualTo(5), "no damage during the windup");

            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Recovery, 0.5f, "the swing should end");
            Assert.That(player.Health.Current, Is.EqualTo(4), "one hit for one swing");
            yield return WaitUntil(() => fighter.CurrentAttack == null, 0.6f, "the recovery should end");
            Assert.That(player.Health.Current, Is.EqualTo(4));
        }

        [UnityTest]
        public IEnumerator Attack_ReportsItsHitBox_OnlyWhileItsOut()
        {
            world.CreateGround(-20f, 20f);
            yield return world.CreatePlayerOnGround(1.5f, _ => { });
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 0f, Swing());
            var boxes = new System.Collections.Generic.List<Rect>();

            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Windup, 0.5f, "she's in reach");
            fighter.GetActiveHitboxes(boxes);
            Assert.That(boxes, Is.Empty, "nothing during the windup");
            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Active, 1f, "the swing should come out");
            fighter.GetActiveHitboxes(boxes);
            Assert.That(boxes.Count, Is.EqualTo(1));
            Vector2 feet = fighter.GetComponent<Rigidbody2D>().position;
            Assert.That(boxes[0].center.x - feet.x, Is.EqualTo(0.9f).Within(0.01f), "its hit box, in front of him");
            Assert.That(boxes[0].size, Is.EqualTo(new Vector2(1.6f, 1.4f)));
        }

        [UnityTest]
        public IEnumerator RunningAttack_IsUsedWhileChasing_CarriesHimForward_AndHurtsFromAfar()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(3.4f, p => player = p); // her near edge 3 units ahead
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 1.45f, Swing(maxReach: 1f), RunningGrab());
            var body = fighter.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Active, 1.5f, "he should lunge at her");
            Assert.That(fighter.CurrentAttack.name, Is.EqualTo("seize"));
            float lungeFrom = body.position.x;
            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Recovery, 1f, "the lunge should end");
            Assert.That(player.Health.Current, Is.EqualTo(3), "the grab deals 2");
            float lunged = body.position.x - lungeFrom;
            Assert.That(lunged, Is.InRange(0.3f, 1.8f), "the lunge stops where the grab lands, short of its full 2 units");
        }

        [UnityTest]
        public IEnumerator RunningAttack_ThatMisses_CarriesHimTheWholeLunge()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(3.4f, p => player = p);
            player.Health.Invincible = true; // she dodges it
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 1.45f, RunningGrab());
            var body = fighter.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Active, 1.5f, "he should lunge at her");
            float lungeFrom = body.position.x;
            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Recovery, 1f, "the lunge should end");
            Assert.That(body.position.x - lungeFrom, Is.EqualTo(2f).Within(0.2f), "0.5 s at 4 units/s");
        }

        [UnityTest]
        public IEnumerator Aimless_HeSwingsAtNothing_ButNeverWithARunningAttack()
        {
            world.CreateGround(-20f, 20f);
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 1.45f, RunningGrab(), Swing());
            fighter.AimlessChancePerSecond = 1000f; // every step

            yield return WaitUntil(() => fighter.CurrentAttack != null, 0.2f, "he should swing with no one there");
            Assert.That(fighter.IsAimless, Is.True);
            Assert.That(fighter.CurrentAttack.name, Is.EqualTo("slash"), "the running grab needs a chase");
        }

        [UnityTest]
        public IEnumerator AHit_StopsHisAttack()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(1.5f, p => player = p);
            MeleeAttacker fighter = CreateFighter(new Vector2(0f, 0.02f), 0f, Swing());

            yield return WaitUntil(() => fighter.CurrentPhase == MeleeAttacker.Phase.Windup, 0.5f, "she's in reach");
            fighter.GetComponent<Health>().TryTakeDamage(new DamageInfo(1, player.Body.position, player.GameObject));
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();
            Assert.That(fighter.CurrentAttack, Is.Null, "the hit stops the swing");
            yield return WaitSeconds(0.4f);
            Assert.That(player.Health.Current, Is.EqualTo(5), "so it never lands");
        }

        [UnityTest]
        public IEnumerator Hit_ShovesHimBackALittle_FeetOnTheFloor()
        {
            world.CreateGround(-10f, 10f);
            PatrolWalker walker = CreateHusk(new Vector2(0f, 0.02f), 1f);
            walker.MoveSpeed = 0f;
            walker.ConfigureHitReaction(new Vector2(3f, 0f), 0.35f, 12f);
            var body = walker.GetComponent<Rigidbody2D>();
            yield return WaitSeconds(0.2f); // settled on the ground
            Vector2 before = body.position;

            walker.GetComponent<Health>().TryTakeDamage(new DamageInfo(1, before + Vector2.left)); // from his left
            float highest = before.y;
            while (walker.IsStunned)
            {
                yield return new WaitForFixedUpdate();
                highest = Mathf.Max(highest, body.position.y);
            }
            Assert.That(highest - before.y, Is.LessThan(0.02f), "no hop");
            Assert.That(body.position.x - before.x, Is.EqualTo(3f * 3f / (2f * 12f)).Within(0.06f), "pushed away, slowing to a stop");
            Assert.That(body.linearVelocity.x, Is.EqualTo(0f).Within(0.01f));
        }

        [UnityTest]
        public IEnumerator Hit_JoltsHisSprite_ThenPutsItBack()
        {
            world.CreateGround(-10f, 10f);
            PatrolWalker walker = CreateHusk(new Vector2(0f, 0.02f), 1f);
            var sprite = new GameObject("Sprite").transform;
            sprite.SetParent(walker.transform, false);
            sprite.localPosition = new Vector3(0f, -0.03f, 0f);
            var shake = walker.gameObject.AddComponent<HitShake>();
            shake.Configure(sprite);

            walker.GetComponent<Health>().TryTakeDamage(new DamageInfo(1, walker.transform.position + Vector3.left));
            yield return null;
            yield return null;
            Assert.That(shake.IsShaking, Is.True);
            yield return WaitSeconds(0.3f);
            Assert.That(shake.IsShaking, Is.False);
            Assert.That(sprite.localPosition, Is.EqualTo(new Vector3(0f, -0.03f, 0f)), "back where it was");
        }

        [UnityTest]
        public IEnumerator Hit_ThrowsShardsAwayFromTheHit_AndDeath_ShattersHim_LeavingTheShards()
        {
            world.CreateGround(-10f, 10f);
            PatrolWalker walker = CreateHusk(new Vector2(0f, 0.02f), 1f);
            walker.MoveSpeed = 0f;
            var system = new GameObject("Shards").AddComponent<ParticleSystem>();
            world.Track(system.gameObject);
            system.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = system.main;
            main.playOnAwake = false;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.startSpeed = 0f;
            main.gravityModifier = 0f;
            var emission = system.emission;
            emission.enabled = false;
            system.transform.SetParent(walker.transform, false);
            var burst = walker.gameObject.AddComponent<ShardBurst>();
            burst.Configure(system);
            var health = walker.GetComponent<Health>();

            health.TryTakeDamage(new DamageInfo(1, walker.transform.position + Vector3.left)); // from his left
            Assert.That(burst.LastBurst, Is.InRange(6, 10));
            Assert.That(system.particleCount, Is.EqualTo(burst.LastBurst));
            var flying = new ParticleSystem.Particle[system.particleCount];
            system.GetParticles(flying);
            foreach (ParticleSystem.Particle shard in flying)
            {
                Assert.That(shard.velocity.x, Is.GreaterThan(0f), "away from the hit");
                Assert.That(shard.velocity.y, Is.GreaterThanOrEqualTo(-0.01f), "and not down");
            }

            health.TryTakeDamage(new DamageInfo(10, walker.transform.position + Vector3.left));
            Assert.That(burst.LastBurst, Is.EqualTo(28), "he shatters");
            Assert.That(system.transform.parent, Is.Null, "the shards are let go of");
            yield return WaitSeconds(0.5f);
            Assert.That(walker == null, Is.True, "his body is gone");
            Assert.That(system != null && system.particleCount > 0, Is.True, "his shards are still falling");
        }

        [UnityTest]
        public IEnumerator Animator_ShowsTheWalk_WhileHeWalks_IdleWhileHeStands_AndFreezesWhenHit()
        {
            world.CreateGround(-10f, 10f);
            world.CreateBlock(new Vector2(3f, 1.5f), new Vector2(2f, 3f));
            PatrolWalker walker = CreateHusk(new Vector2(-2f, 0.02f), 1f);
            var view = walker.GetComponent<WalkerAnimator>();

            yield return WaitSeconds(0.2f);
            Assert.That(view.Current, Is.EqualTo(WalkerAnimator.Walk));

            walker.GetComponent<Health>().TryTakeDamage(new DamageInfo(1, walker.transform.position + Vector3.left));
            yield return WaitSeconds(0.1f);
            Assert.That(view.Current, Is.EqualTo(WalkerAnimator.Walk), "stunned by the hit, he holds the pose it caught him in");
            Assert.That(view.Speed, Is.EqualTo(0f), "frozen");
            yield return WaitUntil(() => !walker.IsStunned, 1f, "the stun should end");
            yield return null;
            Assert.That(view.Speed, Is.EqualTo(1f), "and walks on");

            yield return WaitUntil(() => walker.IsPausingToTurn, 6f, "he should reach the wall");
            yield return WaitSeconds(0.1f);
            Assert.That(view.Current, Is.EqualTo(WalkerAnimator.Idle), "standing at the turn");
        }
    }
}
