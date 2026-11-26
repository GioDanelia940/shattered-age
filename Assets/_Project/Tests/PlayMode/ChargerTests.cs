using System.Collections;
using NUnit.Framework;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The Charger (docs/design/enemies.md): a patrolling walker with a telegraphed lunge. Built in code (D11).</summary>
    public class ChargerTests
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
        public IEnumerator SeesThePlayerInFront_WindsUpInPlace_ThenLunges_ThenRecovers()
        {
            world.CreateGround(-20f, 30f);
            TestPlayer player = world.CreatePlayer(new Vector2(6f, 0.02f));
            player.Health.Invincible = true; // only the charger's movement matters here
            Lunger charger = world.CreateCharger(new Vector2(0f, 0.02f));
            var body = charger.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => charger.CurrentPhase == Lunger.Phase.Windup, 1f, "never noticed the player in front");
            float windupX = body.position.x;
            yield return WaitSeconds(0.3f);
            Assert.That(charger.CurrentPhase, Is.EqualTo(Lunger.Phase.Windup), "the windup should last about 0.5 s");
            Assert.That(body.position.x, Is.EqualTo(windupX).Within(0.1f), "it stands still while winding up (the telegraph)");

            yield return WaitUntil(() => charger.CurrentPhase == Lunger.Phase.Lunge, 0.5f, "the lunge never came");
            float lungeStartX = body.position.x;
            yield return WaitUntil(() => charger.CurrentPhase == Lunger.Phase.Recovery, 1f, "the lunge never ended");
            Assert.That(body.position.x - lungeStartX, Is.GreaterThan(4f), "a lunge covers several units fast");

            float recoveryX = body.position.x;
            yield return WaitSeconds(0.5f);
            Assert.That(charger.CurrentPhase, Is.EqualTo(Lunger.Phase.Recovery), "it stays open for a while after the lunge");
            Assert.That(body.position.x, Is.EqualTo(recoveryX).Within(0.1f), "and stands still meanwhile");
        }

        [UnityTest]
        public IEnumerator TheLunge_HurtsThePlayer()
        {
            world.CreateGround(-20f, 30f);
            TestPlayer player = world.CreatePlayer(new Vector2(5f, 0.02f));
            world.CreateCharger(new Vector2(0f, 0.02f));

            yield return WaitUntil(() => player.Health.Current < player.Health.Max, 2f, "the lunge never hit the player");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - 1), "one hit of contact damage");
        }

        [UnityTest]
        public IEnumerator IgnoresAPlayerBehindIt_OrOutOfRange()
        {
            world.CreateGround(-30f, 30f);
            world.CreateBlock(new Vector2(-6f, 2f), new Vector2(1f, 4f)); // keeps it from patrolling far left
            world.CreatePlayer(new Vector2(-3f, 0.02f));                   // behind it
            world.CreatePlayer(new Vector2(20f, 0.02f));                   // far ahead
            Lunger charger = world.CreateCharger(new Vector2(0f, 0.02f));

            for (int i = 0; i < Steps(0.8f); i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(charger.CurrentPhase, Is.EqualTo(Lunger.Phase.Patrol), "nothing in front within range: keep patrolling");
            }
        }

        [UnityTest]
        public IEnumerator AWallBetween_BlocksItsView()
        {
            world.CreateGround(-20f, 30f);
            world.CreateBlock(new Vector2(3f, 2f), new Vector2(0.5f, 4f)); // a wall between them
            world.CreatePlayer(new Vector2(5f, 0.02f));
            Lunger charger = world.CreateCharger(new Vector2(0f, 0.02f));

            for (int i = 0; i < Steps(0.6f); i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(charger.CurrentPhase, Is.Not.EqualTo(Lunger.Phase.Windup), "it can't see through the wall");
            }
        }

        [UnityTest]
        public IEnumerator TheLunge_StopsAtALedge()
        {
            world.CreateGround(-20f, 3f); // its floor ends at x = 3
            world.CreateGround(7f, 20f);  // the player's floor across a gap
            TestPlayer player = world.CreatePlayer(new Vector2(8f, 0.02f));
            player.Health.Invincible = true;
            Lunger charger = world.CreateCharger(new Vector2(0f, 0.02f));
            var body = charger.GetComponent<Rigidbody2D>();

            yield return WaitUntil(() => charger.CurrentPhase == Lunger.Phase.Recovery, 2f, "never lunged");
            yield return WaitSeconds(0.3f);
            Assert.That(body.position.y, Is.GreaterThan(-0.5f), "it shouldn't lunge off the ledge");
            Assert.That(body.position.x, Is.LessThan(3f), "it stops at the edge");
        }
    }
}
