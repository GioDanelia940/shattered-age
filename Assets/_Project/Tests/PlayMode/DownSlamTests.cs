using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.World;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The down slam (docs/design/abilities.md) and weak floors. Built in code with default settings (D11).</summary>
    public class DownSlamTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            world.PlayerAbilities.Add(AbilityId.DownSlam);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return null;
        }

        [UnityTest]
        public IEnumerator Slam_PlungesStraightDownFast_EndsOnLanding_ThenRecovers()
        {
            world.CreateGround(-10f, 10f);
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 8f));
            yield return WaitSeconds(0.1f); // falling

            player.Slam.PressSlam();
            yield return WaitUntil(() => player.Slam.IsSlamming, 0.2f, "the slam never started");
            yield return new WaitForFixedUpdate();
            Assert.That(player.Controller.Velocity.y, Is.EqualTo(-world.Slam.plungeSpeed).Within(0.5f), "plunges at the plunge speed");
            Assert.That(player.Controller.Velocity.x, Is.EqualTo(0f).Within(0.01f), "straight down");

            yield return WaitUntil(() => !player.Slam.IsSlamming, 1f, "the slam never landed");
            Assert.That(player.Feet.y, Is.EqualTo(0f).Within(0.1f), "should end on the ground");
            Assert.That(player.Feet.x, Is.EqualTo(0f).Within(0.05f), "without drifting sideways");
            Assert.That(player.Slam.IsRecovering && player.Controller.IsControlLocked, Is.True, "a short recovery after landing");

            yield return WaitSeconds(world.Slam.recoverySeconds + 0.05f);
            Assert.That(player.Controller.IsControlLocked, Is.False, "control comes back after the recovery");
        }

        [UnityTest]
        public IEnumerator Slam_DamagesEnemiesAroundTheLandingSpot()
        {
            world.CreateGround(-10f, 10f);
            Health near = world.CreateTarget(new Vector2(1f, 0.5f));  // within the 3-wide impact area
            Health far = world.CreateTarget(new Vector2(4f, 0.5f));   // outside it
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 6f));
            yield return WaitSeconds(0.05f);

            player.Slam.PressSlam();
            yield return WaitUntil(() => player.Slam.IsSlamming, 0.2f, "the slam never started");
            yield return WaitUntil(() => !player.Slam.IsSlamming, 1f, "the slam never landed");

            Assert.That(near.Current, Is.EqualTo(near.Max - world.Slam.damage), "the nearby enemy takes the slam's damage once");
            Assert.That(far.Current, Is.EqualTo(far.Max), "an enemy outside the impact area is untouched");
        }

        [UnityTest]
        public IEnumerator Slam_BreaksAWeakFloor_AndThePlayerFallsThrough()
        {
            world.CreateGround(-10f, 10f, top: -6f); // the floor below
            var weak = world.CreateBlock(new Vector2(0f, -0.5f), new Vector2(4f, 1f)); // weak floor, top at y = 0
            weak.AddComponent<Health>().Configure(1, 0f);
            weak.AddComponent<WeakFloor>();
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p); // stands on the weak floor

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.25f);
            player.Slam.PressSlam();
            yield return WaitUntil(() => player.Slam.IsSlamming, 0.2f, "the slam never started");
            yield return WaitUntil(() => !player.Slam.IsSlamming, 1f, "the slam never landed");
            yield return WaitSeconds(0.5f);

            Assert.That(weak.activeSelf, Is.False, "the weak floor should break");
            Assert.That(player.Feet.y, Is.LessThan(-3f), "the player should fall through where it was");
        }

        [UnityTest]
        public IEnumerator Slam_NeedsTheAbility_AndTheAir()
        {
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            player.Slam.PressSlam();
            yield return WaitSeconds(0.1f);
            Assert.That(player.Slam.IsSlamming, Is.False, "no slam on the ground");

            player.Abilities.SetWithoutSession(AbilityId.DownSlam, false);
            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.2f);
            player.Slam.PressSlam();
            yield return WaitSeconds(0.1f);
            Assert.That(player.Slam.IsSlamming, Is.False, "no slam without the ability");
        }
    }
}
