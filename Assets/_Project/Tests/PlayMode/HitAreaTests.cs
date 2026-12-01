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
    /// Where things can be hit and where attacks hit (the user, 2026-12-02: no hit where nothing is drawn): Ren's narrow
    /// hurtbox apart from her movement body (D22), and attacks that hit with the boxes cut from the frame on screen (D23).
    /// </summary>
    public class HitAreaTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator Hurtbox_IsHerTorso_NotTheAirBesideHer()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);

            // its 1.2-wide body reaches 0.25 from her middle: inside her old 0.8 capsule, outside her 0.38 hurtbox
            PatrolWalker walker = world.CreateWalker(new Vector2(0.85f, 0.02f));
            walker.MoveSpeed = 0f;
            yield return WaitSeconds(0.1f);
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "the air beside her isn't her");

            walker.GetComponent<Rigidbody2D>().position = new Vector2(0.7f, 0.02f); // now it touches her torso
            yield return WaitSeconds(0.1f);
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max - 1));
        }

        [UnityTest]
        public IEnumerator Hurtbox_DropsWithHerBody_WhileSliding()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            CapsuleCollider2D hurtbox = player.GameObject.GetComponent<PlayerHurtbox>().Collider;
            float standing = hurtbox.size.y;

            player.Controller.SetLowBody(true, 0.95f); // half her body's 1.9
            yield return new WaitForFixedUpdate();
            Assert.That(hurtbox.size.y, Is.EqualTo(standing * 0.5f).Within(0.01f));
            Assert.That(hurtbox.offset.y - hurtbox.size.y * 0.5f, Is.EqualTo(0f).Within(0.01f), "feet where they were");

            player.Controller.SetLowBody(false);
            yield return new WaitForFixedUpdate();
            Assert.That(hurtbox.size.y, Is.EqualTo(standing).Within(0.001f));
        }

        /// <summary>
        /// Her up attack (sword_up: 0.16 s to its hit, 0.18 s of hit) with cut-out areas at 10 ticks a second: only tick 2
        /// (0.2 to 0.3 s) draws anything, a box 2 to 2.5 in front of her, 1 to 2 up, outside the move's own box.
        /// </summary>
        const string UpAttackShapes = "{\"clips\":[{\"name\":\"sword_up\",\"fps\":10,\"ticks\":[" +
                                      "{\"rects\":[]},{\"rects\":[]},{\"rects\":[{\"x\":2,\"y\":1,\"w\":0.5,\"h\":1}]},{\"rects\":[]}]}]}";

        [UnityTest]
        public IEnumerator PlayerSwing_HitsWhereItsFrameDraws_NotElsewhereInItsOldBox()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            // the sword's up attack (WeaponPresets.SwordGroundUp): the test weapon's own is a placeholder
            world.Attack.groundUp = new ComboHit { name = "up", damage = 1, startup = 0.16f, active = 0.18f, recovery = 0.28f,
                offset = new Vector2(0.2f, 1.8f), size = new Vector2(2.6f, 1.8f), drawnFacingCamera = true };
            player.Combat.HitShapes = new TextAsset(UpAttackShapes);
            Health drawnOver = world.CreateTarget(new Vector2(2.25f, 1.5f));
            Health insideTheOldBox = world.CreateTarget(new Vector2(0.6f, 2f)); // the up attack's box covers it; its frame doesn't

            player.Controller.MoveInput = Vector2.up;
            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsHitboxActive, 1f, "the up attack's hit should come out");
            yield return WaitUntil(() => !player.Combat.IsHitboxActive, 1f, "and end");
            player.Controller.MoveInput = Vector2.zero;

            Assert.That(drawnOver.Current, Is.LessThan(drawnOver.Max), "hit where the frame draws");
            Assert.That(insideTheOldBox.Current, Is.EqualTo(insideTheOldBox.Max), "not hit where it draws nothing");
        }

        [UnityTest]
        public IEnumerator EnemyAttack_WithCutOutAreas_MissesWhereItsFrameDrawsNothing()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(1.2f, p => player = p); // her hurtbox: 1.01 to 1.39
            yield return WaitSeconds(0.4f); // past her landing, which he'd hear

            PatrolWalker walker = world.CreateWalker(new Vector2(0f, 0.02f));
            walker.MoveSpeed = 0f;
            walker.GetComponent<ContactDamage>().enabled = false;
            walker.gameObject.AddComponent<Senses>().Configure(1 << world.PlayerLayer, 1 << world.GroundLayer);
            var attacker = walker.gameObject.AddComponent<MeleeAttacker>();
            // its box (0.1 to 1.7 in front) would reach her; its frames draw only 1.6 to 2.0 in front, during the hit
            attacker.Configure(0f, new MeleeAttacker.Attack
            {
                name = "slash", minReach = 0f, maxReach = 1.6f, windupSeconds = 0.5f, activeSeconds = 0.25f, recoverySeconds = 0.4f,
                damage = 1, hitOffset = new Vector2(0.9f, 1f), hitSize = new Vector2(1.6f, 1.4f),
            });
            attacker.SetRestSeconds(5f, 5f);
            attacker.AimlessChancePerSecond = 0f;
            attacker.HitShapes = new TextAsset("{\"clips\":[{\"name\":\"slash\",\"fps\":10,\"ticks\":[" +
                "{\"rects\":[]},{\"rects\":[]},{\"rects\":[]},{\"rects\":[]},{\"rects\":[]}," +
                "{\"rects\":[{\"x\":1.6,\"y\":0.8,\"w\":0.4,\"h\":0.8}]},{\"rects\":[{\"x\":1.6,\"y\":0.8,\"w\":0.4,\"h\":0.8}]}," +
                "{\"rects\":[{\"x\":1.6,\"y\":0.8,\"w\":0.4,\"h\":0.8}]}]}]}");

            yield return WaitUntil(() => attacker.CurrentPhase == MeleeAttacker.Phase.Active, 1f, "he should swing at her");
            var boxes = new System.Collections.Generic.List<Rect>();
            attacker.GetActiveHitboxes(boxes);
            Assert.That(boxes.Count, Is.EqualTo(1), "the overlay shows the cut-out area");
            Assert.That(boxes[0].xMin, Is.EqualTo(1.6f).Within(0.01f));
            yield return WaitUntil(() => attacker.CurrentPhase == MeleeAttacker.Phase.Recovery, 1f, "the swing should end");
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "its frames never reached her");
        }
    }
}
