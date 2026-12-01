using System.Collections;
using System.Collections.Generic;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The attack boxes the hitbox overlay draws (Combat's <c>IHitboxSource</c>): Ren's swing reports its box only while
    /// its hit is out. The Husk's attack is covered in <see cref="HuskTests"/>.
    /// </summary>
    public class HitboxSourceTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        [UnityTest]
        public IEnumerator PlayerSwing_ReportsItsBox_OnlyWhileItsHitIsOut()
        {
            world.CreateGround(-10f, 10f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            var boxes = new List<Rect>();

            player.Combat.GetActiveHitboxes(boxes);
            Assert.That(boxes, Is.Empty, "not swinging");

            player.Combat.PressAttack();
            yield return WaitUntil(() => player.Combat.IsHitboxActive, 1f, "the swing's hit should come out");
            player.Combat.GetActiveHitboxes(boxes);
            Assert.That(boxes.Count, Is.EqualTo(1));
            Assert.That(boxes[0].center.x, Is.GreaterThan(player.Body.position.x), "in front of her (she faces right)");

            yield return WaitUntil(() => !player.Combat.IsHitboxActive, 1f, "the hit should end");
            boxes.Clear();
            player.Combat.GetActiveHitboxes(boxes);
            Assert.That(boxes, Is.Empty, "gone once the hit is over");
        }
    }
}
