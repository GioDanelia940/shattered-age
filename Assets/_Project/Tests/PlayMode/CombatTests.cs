using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Enemies;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// Health, player attacks, contact damage, the patrolling enemy and respawning.
    /// Everything is built in code with default settings, so tuning the game's assets never breaks these.
    /// </summary>
    public class CombatTests
    {
        readonly List<Object> spawned = new List<Object>();
        PlayerMovementSettings movement;
        PlayerCombatSettings attack;
        int groundLayer, playerLayer, enemyLayer;

        sealed class TestPlayer
        {
            public PlayerController2D Controller;
            public PlayerCombat Combat;
            public Health Health;
            public Rigidbody2D Body;
        }

        [SetUp]
        public void SetUp()
        {
            groundLayer = LayerMask.NameToLayer("Ground");
            playerLayer = LayerMask.NameToLayer("Player");
            enemyLayer = LayerMask.NameToLayer("Enemy");
            Assert.That(groundLayer >= 0 && playerLayer >= 0 && enemyLayer >= 0, "Ground/Player/Enemy layers missing.");

            movement = Track(ScriptableObject.CreateInstance<PlayerMovementSettings>());
            movement.groundLayers = 1 << groundLayer;
            attack = Track(ScriptableObject.CreateInstance<PlayerCombatSettings>());
            attack.targetLayers = 1 << enemyLayer;
        }

        [TearDown]
        public void TearDown()
        {
            foreach (Object o in spawned)
                if (o != null) Object.Destroy(o);
            spawned.Clear();
        }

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
        public IEnumerator HoldingDown_AttacksDown_OnlyInTheAir()
        {
            CreateGround(-20f, 20f);
            TestPlayer player = CreatePlayer(new Vector2(0f, 0.02f));
            yield return WaitUntilGrounded(player.Controller);

            player.Controller.MoveInput = Vector2.down;
            player.Combat.PressAttack();
            yield return new WaitForFixedUpdate();
            Assert.That(player.Combat.CurrentDirection, Is.EqualTo(AttackDirection.Forward), "on the ground it is a normal attack");
            yield return WaitSeconds(attack.TotalDuration + 0.05f);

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

            CreateWalker(new Vector2(0.9f, 0.02f)); // overlaps the player's right side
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

        T Track<T>(T obj) where T : Object
        {
            spawned.Add(obj);
            return obj;
        }

        void CreateBlock(Vector2 center, Vector2 size)
        {
            var go = Track(new GameObject("TestBlock") { layer = groundLayer });
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = size;
        }

        void CreateGround(float left, float right, float top = 0f) =>
            CreateBlock(new Vector2((left + right) * 0.5f, top - 0.5f), new Vector2(right - left, 1f));

        Health CreateTarget(Vector2 center)
        {
            var go = Track(new GameObject("TestTarget") { layer = enemyLayer });
            go.transform.position = center;
            go.AddComponent<BoxCollider2D>().size = Vector2.one;
            var health = go.AddComponent<Health>();
            health.Configure(10, 0f);
            return health;
        }

        TestPlayer CreatePlayer(Vector2 feet)
        {
            var go = Track(new GameObject("TestPlayer") { layer = playerLayer });
            go.SetActive(false); // so Awake runs after everything is assigned
            go.transform.position = feet;
            var collider = go.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.8f, 1.9f);
            collider.offset = new Vector2(0f, 0.95f);
            var health = go.AddComponent<Health>();
            health.Configure(5, 1f);
            var controller = go.AddComponent<PlayerController2D>();
            controller.Settings = movement;
            var combat = go.AddComponent<PlayerCombat>();
            combat.Settings = attack;
            go.AddComponent<PlayerDamageResponse>();
            go.SetActive(true);

            return new TestPlayer
            {
                Controller = controller,
                Combat = combat,
                Health = health,
                Body = go.GetComponent<Rigidbody2D>(),
            };
        }

        PatrolWalker CreateWalker(Vector2 feet)
        {
            var go = Track(new GameObject("TestWalker") { layer = enemyLayer });
            go.SetActive(false);
            go.transform.position = feet;
            go.AddComponent<Rigidbody2D>().gravityScale = 4f;
            var box = go.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, 0.8f);
            box.offset = new Vector2(0f, 0.4f);
            go.AddComponent<Health>().Configure(3, 0f);
            var walker = go.AddComponent<PatrolWalker>();
            walker.GroundLayers = 1 << groundLayer;
            go.AddComponent<ContactDamage>().TargetLayers = 1 << playerLayer;
            go.SetActive(true);
            return walker;
        }

        static IEnumerator WaitUntilGrounded(PlayerController2D controller)
        {
            for (int guard = Steps(1f); guard > 0 && !controller.IsGrounded; guard--)
                yield return new WaitForFixedUpdate();
            Assert.That(controller.IsGrounded, Is.True, "player never touched the ground");
        }

        static IEnumerator WaitSeconds(float seconds)
        {
            for (int i = 0; i < Steps(seconds); i++)
                yield return new WaitForFixedUpdate();
        }

        static int Steps(float seconds) => Mathf.CeilToInt(seconds / Time.fixedDeltaTime);
    }
}
