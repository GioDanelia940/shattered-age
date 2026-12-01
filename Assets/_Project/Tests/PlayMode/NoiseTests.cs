using System.Collections;
using NUnit.Framework;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The player's noise (<see cref="PlayerNoise"/>), which enemies hear: running is loud, walking silent.</summary>
    public class NoiseTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator Running_IsHeard_WalkingAndStanding_AreSilent()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            var noise = player.GameObject.GetComponent<PlayerNoise>();
            yield return WaitSeconds(0.4f); // past her landing
            Assert.That(noise.NoiseRadius, Is.EqualTo(0f), "standing");

            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.3f);
            Assert.That(noise.NoiseRadius, Is.GreaterThan(0f), "running");

            player.Controller.WalkHeld = true;
            yield return WaitSeconds(0.3f);
            Assert.That(noise.NoiseRadius, Is.EqualTo(0f), "walking");
        }

        [UnityTest]
        public IEnumerator Landing_IsHeard()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 3f));
            var noise = player.GameObject.GetComponent<PlayerNoise>();
            yield return WaitUntilGrounded(player.Controller);
            Assert.That(noise.NoiseRadius, Is.GreaterThan(0f));
        }
    }
}
