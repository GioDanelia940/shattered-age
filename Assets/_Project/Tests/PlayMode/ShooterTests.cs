using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>The Shooter and its projectiles (docs/design/enemies.md). Built in code (D11).</summary>
    public class ShooterTests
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
        public IEnumerator SeesThePlayer_WindsUp_ThenFiresAShotThatHurtsThem()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = world.CreatePlayer(new Vector2(6f, 0.02f));
            Shooter shooter = world.CreateShooter(new Vector2(0f, 0.02f), world.CreateProjectileTemplate());
            int shots = 0;
            shooter.Fired += _ => shots++;

            yield return WaitUntil(() => shooter.CurrentPhase == Shooter.Phase.Windup, 0.5f, "never noticed the player");
            yield return WaitSeconds(0.3f);
            Assert.That(shots, Is.EqualTo(0), "no shot during the windup (the telegraph)");

            yield return WaitUntil(() => shots == 1, 1f, "never fired");
            yield return WaitUntil(() => player.Health.Current < player.Health.Max, 2f, "the shot never reached the player");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - 1), "a shot deals 1 damage");
        }

        [UnityTest]
        public IEnumerator TurnsToFaceThePlayer()
        {
            world.CreateGround(-20f, 20f);
            world.CreatePlayer(new Vector2(-5f, 0.02f)).Health.Invincible = true;
            Shooter shooter = world.CreateShooter(new Vector2(0f, 0.02f), world.CreateProjectileTemplate());

            yield return WaitSeconds(0.1f);
            Assert.That(shooter.Facing, Is.EqualTo(-1), "should face the player on its left");
        }

        [UnityTest]
        public IEnumerator AWallBetween_BlocksItsView()
        {
            world.CreateGround(-20f, 20f);
            world.CreateBlock(new Vector2(3f, 3f), new Vector2(0.5f, 6f));
            world.CreatePlayer(new Vector2(6f, 0.02f));
            Shooter shooter = world.CreateShooter(new Vector2(0f, 0.02f), world.CreateProjectileTemplate());

            for (int i = 0; i < Steps(0.5f); i++)
            {
                yield return new WaitForFixedUpdate();
                Assert.That(shooter.CurrentPhase, Is.EqualTo(Shooter.Phase.Idle), "it can't see through the wall");
            }
        }

        [UnityTest]
        public IEnumerator AShot_BreaksOnAWall()
        {
            world.CreateBlock(new Vector2(3f, 1f), new Vector2(0.5f, 4f));
            Projectile shot = Launch(new Vector2(0f, 1f), new Vector2(6f, 0f));

            yield return WaitSeconds(1f);
            Assert.That(shot == null, Is.True, "the shot should be gone after reaching the wall");
        }

        [UnityTest]
        public IEnumerator ThePlayersAttack_DestroysAShot_AndTheyAreUnhurt()
        {
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            Projectile shot = Launch(new Vector2(1.2f, 1f), Vector2.zero); // hanging in front of the player

            player.Combat.PressAttack();
            yield return WaitSeconds(world.Attack.TotalDuration + 0.05f);

            Assert.That(shot == null, Is.True, "a swing should destroy the shot");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "and it never hurt the player");
        }

        [UnityTest]
        public IEnumerator AReflectedShot_FliesBack_AndHitsTheShooter()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = world.CreatePlayer(new Vector2(6f, 0.02f));
            player.Health.Invincible = true;
            Shooter shooter = world.CreateShooter(new Vector2(0f, 0.02f), world.CreateProjectileTemplate());
            var shooterHealth = shooter.GetComponent<Health>();
            Projectile fired = null;
            shooter.Fired += shot => fired = shot;

            yield return WaitUntil(() => fired != null, 2f, "never fired");
            yield return WaitSeconds(0.2f);
            fired.Reflect(1 << world.EnemyLayer, player.GameObject); // what a perfect parry will do
            yield return WaitUntil(() => shooterHealth.Current < shooterHealth.Max, 2f, "the reflected shot never hit the shooter");
            yield return null; // Destroy takes effect at the end of the frame

            Assert.That(fired == null, Is.True, "the shot is used up");
        }

        /// <summary>A shot launched by hand toward the Player layer, breaking on Ground.</summary>
        Projectile Launch(Vector2 position, Vector2 velocity)
        {
            Projectile shot = Object.Instantiate(world.CreateProjectileTemplate(), position, Quaternion.identity);
            world.Track(shot.gameObject);
            shot.gameObject.SetActive(true);
            shot.Launch(velocity, null, 1 << world.PlayerLayer, 1 << world.GroundLayer);
            return shot;
        }
    }
}
