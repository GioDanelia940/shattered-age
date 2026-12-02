using System.Collections;
using NUnit.Framework;
using ShatteredAge.World;
using UnityEngine;
using UnityEngine.TestTools;

namespace ShatteredAge.Tests
{
    /// <summary>Scenery that loops its frames (a tree in the wind): it plays them in order at its speed, and a pause stops it.</summary>
    public class SpriteLoopTests
    {
        TestWorld world;
        Sprite[] frames;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            var texture = world.Track(new Texture2D(4, 4));
            frames = new Sprite[3];
            for (int i = 0; i < frames.Length; i++)
                frames[i] = world.Track(Sprite.Create(texture, new Rect(0, 0, 4, 4), Vector2.zero));
        }

        [TearDown]
        public void TearDown()
        {
            Time.timeScale = 1f;
            world.Cleanup();
        }

        SpriteLoop Create(float fps)
        {
            var go = world.Track(new GameObject("TestLoop"));
            go.SetActive(false);
            var renderer = go.AddComponent<SpriteRenderer>();
            var loop = go.AddComponent<SpriteLoop>();
            loop.Configure(frames, fps, startAtRandom: false);
            go.SetActive(true);
            return loop;
        }

        [UnityTest]
        public IEnumerator ItPlaysTheFramesInOrder_AndLoops()
        {
            SpriteLoop loop = Create(10f);
            SpriteRenderer renderer = loop.GetComponent<SpriteRenderer>();
            Assert.That(renderer.sprite, Is.SameAs(frames[0]), "the first frame at once");

            yield return new WaitUntil(() => loop.Frame == 1);
            Assert.That(renderer.sprite, Is.SameAs(frames[1]));
            yield return new WaitUntil(() => loop.Frame == 2);
            yield return new WaitUntil(() => loop.Frame == 0);
            Assert.That(renderer.sprite, Is.SameAs(frames[0]), "back to the first after the last");
        }

        [UnityTest]
        public IEnumerator APause_StopsIt()
        {
            SpriteLoop loop = Create(20f);
            yield return null;
            Time.timeScale = 0f;
            int frame = loop.Frame;
            yield return new WaitForSecondsRealtime(0.3f);
            Assert.That(loop.Frame, Is.EqualTo(frame), "no frames go by while time is stopped");
        }
    }
}
