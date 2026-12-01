using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// Health, player attacks, contact damage, the patrolling enemy and respawning.
    /// Everything is built in code with default settings, so tuning the game's assets never breaks these.
    /// </summary>
    public class CombatTests
    {
        TestWorld world;
        WeaponDefinition attack;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            attack = world.Attack;
        }

        [TearDown]
        public void TearDown() => world.Cleanup();

        // ---------- Health ----------

        [UnityTest]
        public IEnumerator Health_InvulnerabilityBlocksRepeatHits_AndDeathFiresOnce()
        {
            var health = Track(new GameObject("Health")).AddComponent<Health>();
            health.Configure(2, 0.2f);
            int deaths = 0;
            health.Died += () => deaths++;
            var hit = new DamageInfo(1, Vector2.zero);

            Assert.That(health.TryTakeDamage(hit), Is.True);
            Assert.That(health.TryTakeDamage(hit), Is.False, "second hit inside the invulnerability window");
            Assert.That(health.Current, Is.EqualTo(1));

            yield return new WaitForSeconds(0.25f);
            Assert.That(health.TryTakeDamage(hit), Is.True);
            Assert.That(health.IsDead, Is.True);
            Assert.That(health.TryTakeDamage(hit), Is.False, "dead things take no damage");
            Assert.That(deaths, Is.EqualTo(1));

            health.ResetToFull();
            Assert.That(health.Current, Is.EqualTo(2));
        }

        // ---------- Player attack ----------

        [UnityTest]
        public IEnumerator ForwardAttack_HitsTargetInFront_OncePerSwing_NotBehind()
        {
            CreateGround(-20f, 20f);
            TestPlayer player = CreatePlayer(new Vector2(0f, 0.02f));
            yield return WaitUntilGrounded(player.Controller);
            Health front = CreateTarget(new Vector2(1.2f, 1f));
            Health behind = CreateTarget(new Vector2(-1.2f, 1f));

            player.Combat.PressAttack();
            yield return WaitSeconds(attack.TotalDuration + 0.1f);

            Assert.That(front.Current, Is.EqualTo(front.Max - attack.damage), "target in front: hit exactly once");
            Assert.That(behind.Current, Is.EqualTo(behind.Max), "target behind: untouched");
            Assert.That(player.Combat.IsAttacking, Is.False, "attack should have finished");
        }

        [UnityTest]
        public IEnumerator HoldingUp_AttacksUpward()
        {
            CreateGround(-20f, 20f);
            TestPlayer player = CreatePlayer(new Vector2(0f, 0.02f));
            yield return WaitUntilGrounded(player.Controller);
            Health above = CreateTarget(new Vector2(0f, 2.6f));
            Health front = CreateTarget(new Vector2(1.2f, 1f));

            player.Controller.MoveInput = Vector2.up;
            player.Combat.PressAttack();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Combat.CurrentDirection, Is.EqualTo(AttackDirection.Up));
            yield return WaitSeconds(attack.TotalDuration + 0.1f);

            Assert.That(above.Current, Is.EqualTo(above.Max - attack.damage));
            Assert.That(front.Current, Is.EqualTo(front.Max));
        }

        [UnityTest]
        public IEnumerator HoldingDown_IsTheCrouchAttackOnTheGround_AndTheDownAttackInTheAir()
        {
            CreateGround(-20f, 20f);
            TestPlayer player = CreatePlayer(new Vector2(0f, 0.02f));
            yield return WaitUntilGrounded(player.Controller);

            player.Controller.MoveInput = Vector2.down;
            player.Combat.PressAttack();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Combat.CurrentDirection, Is.EqualTo(AttackDirection.Crouch), "on the ground it is the crouch attack");
            yield return WaitSeconds(attack.crouch.Duration + 0.05f);

            player.Controller.JumpHeld = true;
            player.Controller.PressJump();
            yield return WaitSeconds(0.1f);
            player.Combat.PressAttack();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Combat.CurrentDirection, Is.EqualTo(AttackDirection.Down));
        }

        // ---------- Getting hurt ----------

        [UnityTest]
        public IEnumerator TouchingEnemy_HurtsPlayer_AndKnocksThemAway()
        {
            CreateGround(-20f, 20f);
            TestPlayer player = CreatePlayer(new Vector2(0f, 0.02f));
            yield return WaitUntilGrounded(player.Controller);

            CreateWalker(new Vector2(0.7f, 0.02f)); // its 1.2-wide body overlaps the right edge of her hurtbox (0.19)
            yield return new WaitForFixedUpdate();
            yield return new WaitForFixedUpdate();

            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - 1));
            Assert.That(player.Controller.Velocity.x, Is.LessThan(0f), "pushed left, away from the enemy");
            Assert.That(player.Controller.Velocity.y, Is.GreaterThan(0f), "knocked upward");
            Assert.That(player.Health.IsInvulnerable, Is.True);
        }

        [UnityTest]
        public IEnumerator PlayerDeath_RespawnsAtStartWithFullHealth()
        {
            CreateGround(-20f, 20f);
            TestPlayer player = CreatePlayer(new Vector2(0f, 0.02f));
            yield return WaitUntilGrounded(player.Controller);
            player.Controller.MoveInput = Vector2.right;
            yield return WaitSeconds(0.5f);
            player.Controller.MoveInput = Vector2.zero;
            Assert.That(player.Body.position.x, Is.GreaterThan(2f));

            player.Health.TryTakeDamage(new DamageInfo(99, player.Body.position + Vector2.right));
            Assert.That(player.Health.IsDead, Is.True);
            yield return new WaitForSeconds(0.5f);
            Assert.That(player.Controller.enabled, Is.False, "no control while dead");

            yield return new WaitForSeconds(0.8f);
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max));
            Assert.That(player.Body.position.x, Is.EqualTo(0f).Within(0.1f));
            Assert.That(player.Controller.enabled, Is.True);
        }

        // ---------- Patrolling enemy ----------

        [UnityTest]
        public IEnumerator Walker_IsKnockedBack_AndRemovedAfterDying()
        {
            CreateGround(-20f, 20f);
            PatrolWalker walker = CreateWalker(new Vector2(0f, 0.02f)); // walks right
            var health = walker.GetComponent<Health>();
            var body = walker.GetComponent<Rigidbody2D>();
            yield return WaitSeconds(0.1f);

            var hitFromRight = new DamageInfo(1, new Vector2(2f, 0.4f));
            Assert.That(health.TryTakeDamage(hitFromRight), Is.True);
            yield return new WaitForFixedUpdate();
            Assert.That(body.linearVelocity.x, Is.LessThan(0f), "knocked left, away from the hit");

            health.TryTakeDamage(hitFromRight);
            health.TryTakeDamage(hitFromRight);
            Assert.That(health.IsDead, Is.True);
            yield return WaitSeconds(0.5f);
            Assert.That(walker == null, Is.True, "dead enemy should be destroyed");
        }

        [UnityTest]
        public IEnumerator Walker_TurnsAroundAtLedges_AndStaysOnPlatform()
        {
            CreateGround(-3f, 3f);
            PatrolWalker walker = CreateWalker(new Vector2(0f, 0.02f));
            var body = walker.GetComponent<Rigidbody2D>();

            int turns = 0, lastDirection = walker.Direction;
            for (int i = 0; i < Steps(4f); i++)
            {
                yield return new WaitForFixedUpdate();
                if (walker.Direction == lastDirection) continue;
                turns++;
                lastDirection = walker.Direction;
            }

            Assert.That(turns, Is.GreaterThanOrEqualTo(2));
            Assert.That(body.position.y, Is.GreaterThan(-0.5f), "walked off the platform");
        }

        [UnityTest]
        public IEnumerator Walker_TurnsAroundAtWalls()
        {
            CreateGround(-10f, 10f);
            CreateBlock(new Vector2(3f, 1.5f), new Vector2(2f, 3f)); // wall from x = 2 to 4
            PatrolWalker walker = CreateWalker(new Vector2(0f, 0.02f));
            var body = walker.GetComponent<Rigidbody2D>();

            float maxX = float.MinValue;
            bool turned = false;
            for (int i = 0; i < Steps(2f); i++)
            {
                yield return new WaitForFixedUpdate();
                maxX = Mathf.Max(maxX, body.position.x);
                turned |= walker.Direction < 0;
            }

            Assert.That(turned, Is.True);
            Assert.That(maxX, Is.LessThan(1.5f), "should stop at the wall's face (x = 2) minus half its width");
        }

        // ---------- Helpers ----------

        T Track<T>(T obj) where T : Object => world.Track(obj);
        void CreateBlock(Vector2 center, Vector2 size) => world.CreateBlock(center, size);
        void CreateGround(float left, float right, float top = 0f) => world.CreateGround(left, right, top);
        Health CreateTarget(Vector2 center) => world.CreateTarget(center);
        TestPlayer CreatePlayer(Vector2 feet) => world.CreatePlayer(feet);
        PatrolWalker CreateWalker(Vector2 feet) => world.CreateWalker(feet);
    }
}
