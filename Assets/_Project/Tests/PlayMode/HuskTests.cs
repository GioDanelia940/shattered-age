using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The Burnished Husk's pieces (docs/design/enemies.md): a <see cref="PatrolWalker"/> that stands a moment at each
    /// turn, and the <see cref="WalkerAnimator"/> that shows him walking or standing.
    /// </summary>
    public class HuskTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        PatrolWalker CreateHusk(Vector2 feet, float turnPause)
        {
            PatrolWalker walker = world.CreateWalker(feet); // walks right
            walker.GetComponent<Collider2D>().sharedMaterial = new PhysicsMaterial2D { friction = 0f }; // as the prefab's
            walker.MoveSpeed = 1.2f;
            walker.TurnPauseSeconds = turnPause;
            walker.gameObject.AddComponent<WalkerAnimator>();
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

        [UnityTest]
        public IEnumerator Animator_ShowsTheWalk_WhileHeWalks_AndIdle_WhileHeStandsOrIsStunned()
        {
            world.CreateGround(-10f, 10f);
            world.CreateBlock(new Vector2(3f, 1.5f), new Vector2(2f, 3f));
            PatrolWalker walker = CreateHusk(new Vector2(-2f, 0.02f), 1f);
            var view = walker.GetComponent<WalkerAnimator>();

            yield return WaitSeconds(0.2f);
            Assert.That(view.Current, Is.EqualTo(WalkerAnimator.Walk));

            walker.GetComponent<Health>().TryTakeDamage(new DamageInfo(1, walker.transform.position + Vector3.left));
            yield return WaitSeconds(0.1f);
            Assert.That(view.Current, Is.EqualTo(WalkerAnimator.Idle), "stunned by the hit");

            yield return WaitUntil(() => walker.IsPausingToTurn, 6f, "he should reach the wall");
            yield return WaitSeconds(0.1f);
            Assert.That(view.Current, Is.EqualTo(WalkerAnimator.Idle), "standing at the turn");
        }
    }
}
