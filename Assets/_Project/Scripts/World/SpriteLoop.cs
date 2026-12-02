using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// Plays a short looping frame animation on its sprite: scenery that moves on its own, like a tree in the wind. Frames
    /// advance on scaled time, so pausing the game stops them; with a random start, neighbouring copies don't move in step.
    /// </summary>
    [RequireComponent(typeof(SpriteRenderer))]
    [DisallowMultipleComponent]
    public sealed class SpriteLoop : MonoBehaviour
    {
        [Tooltip("The frames, played in order and then from the first again.")]
        [SerializeField] Sprite[] frames;
        [Tooltip("Frames per second.")]
        [SerializeField, Min(0.1f)] float framesPerSecond = 6f;
        [Tooltip("Start at a random frame, so copies of the same scenery don't move in step.")]
        [SerializeField] bool randomStart = true;

        SpriteRenderer sprite;
        float time;

        /// <summary>The frame showing now (0 when there are none).</summary>
        public int Frame { get; private set; }

        /// <summary>Set up from code (builders, tests). Call before it's enabled.</summary>
        public void Configure(Sprite[] loopFrames, float fps, bool startAtRandom)
        {
            frames = loopFrames;
            framesPerSecond = Mathf.Max(0.1f, fps);
            randomStart = startAtRandom;
        }

        void Awake()
        {
            sprite = GetComponent<SpriteRenderer>();
            if (randomStart && frames != null && frames.Length > 0)
                time = Random.Range(0, frames.Length) / framesPerSecond;
            Show();
        }

        void Update()
        {
            if (frames == null || frames.Length == 0) return;
            time += Time.deltaTime;
            Show();
        }

        void Show()
        {
            if (frames == null || frames.Length == 0) return;
            Frame = (int)(time * framesPerSecond) % frames.Length;
            if (frames[Frame] != null && sprite.sprite != frames[Frame]) sprite.sprite = frames[Frame];
        }
    }
}
