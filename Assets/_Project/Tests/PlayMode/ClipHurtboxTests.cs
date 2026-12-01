using System.Collections;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Player;
using UnityEngine;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;

namespace ShatteredAge.Tests
{
    /// <summary>Hurtboxes shaped by animation (D24, <see cref="ClipHurtbox"/>): a shape per clip, from the sprite on screen.</summary>
    public class ClipHurtboxTests
    {
        TestWorld world;

        [SetUp]
        public void SetUp() => world = new TestWorld();

        [TearDown]
        public void TearDown() => world.Cleanup();

        const string Shapes = "{\"clips\":[" +
                              "{\"clip\":\"run\",\"x\":0.3,\"y\":0,\"w\":0.38,\"h\":1.8}," +
                              "{\"clip\":\"crouch\",\"x\":0.1,\"y\":0,\"w\":0.38,\"h\":1.2}]}";

        Sprite MakeSprite(string name)
        {
            var texture = world.Track(new Texture2D(4, 4));
            var sprite = world.Track(Sprite.Create(texture, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0f), 4f));
            sprite.name = name;
            return sprite;
        }

        [Test]
        public void ClipOf_IsTheFrameNameWithoutItsNumber()
        {
            Assert.That(ClipHurtbox.ClipOf(MakeSprite("run_04")), Is.EqualTo("run"));
            Assert.That(ClipHurtbox.ClipOf(MakeSprite("sword_up_left_06")), Is.EqualTo("sword_up_left"));
            Assert.That(ClipHurtbox.ClipOf(MakeSprite("idle")), Is.Null);
            Assert.That(ClipHurtbox.ClipOf(null), Is.Null);
        }

        [UnityTest]
        public IEnumerator Hurtbox_TakesTheClipsShape_MirroredWithTheSprite_AndAsBuiltForOthers()
        {
            var root = world.Track(new GameObject("Body"));
            root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var hurtbox = new GameObject("Hurtbox").AddComponent<CapsuleCollider2D>();
            hurtbox.transform.SetParent(root.transform, false);
            hurtbox.size = new Vector2(0.38f, 1.85f);
            hurtbox.offset = new Vector2(0f, 0.925f);
            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var renderer = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(visual, false);
            var clips = root.AddComponent<ClipHurtbox>();
            clips.Configure(new TextAsset(Shapes), renderer, hurtbox);

            renderer.sprite = MakeSprite("run_02");
            clips.Refresh();
            Assert.That(clips.CurrentClip, Is.EqualTo("run"));
            Assert.That(hurtbox.offset.x, Is.EqualTo(0.3f).Within(1e-4f), "forward, as she leans into her run");
            Assert.That(hurtbox.size.y, Is.EqualTo(1.8f).Within(1e-4f));

            visual.localScale = new Vector3(-1f, 1f, 1f); // she turns left
            clips.Refresh();
            Assert.That(hurtbox.offset.x, Is.EqualTo(-0.3f).Within(1e-4f), "mirrored with her");

            renderer.sprite = MakeSprite("crouch_01");
            clips.Refresh();
            Assert.That(hurtbox.size.y, Is.EqualTo(1.2f).Within(1e-4f), "low while she crouches");
            Assert.That(hurtbox.offset.y, Is.EqualTo(0.6f).Within(1e-4f), "from her feet");

            renderer.sprite = MakeSprite("wave_00"); // a clip without a shape
            clips.Refresh();
            Assert.That(clips.HasShape, Is.False);
            Assert.That(hurtbox.size.y, Is.EqualTo(1.85f).Within(1e-4f), "as built");
            Assert.That(hurtbox.offset.x, Is.EqualTo(0f).Within(1e-4f));
            yield return null;
        }

        [UnityTest]
        public IEnumerator Crouching_SheIsntHitByWhatPassesOverHerHead()
        {
            world.CreateGround(-20f, 20f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, p => player = p);
            var renderer = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            renderer.transform.SetParent(player.GameObject.transform, false);
            renderer.sprite = MakeSprite("crouch_00");
            player.GameObject.AddComponent<ClipHurtbox>().Configure(new TextAsset(Shapes), renderer,
                player.GameObject.GetComponent<PlayerHurtbox>().Collider);
            yield return new WaitForFixedUpdate();

            world.CreateHazard(-0.5f, 0.5f, 1.4f, 1.8f); // at the height of her standing head
            yield return WaitSeconds(0.1f);
            Assert.That(player.Health.Current, Is.EqualTo(player.Health.Max), "crouched, it passes over her");

            renderer.sprite = MakeSprite("idle_00"); // no shape: standing, as built
            yield return WaitSeconds(0.1f);
            Assert.That(player.Health.Current, Is.LessThan(player.Health.Max), "standing, it hits her head");
        }
    }
}
