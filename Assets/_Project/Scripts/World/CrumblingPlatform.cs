using System;
using System.Collections.Generic;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// A solid platform that gives way under the player (docs/design/world-elements.md). It shakes while the player
    /// stands on it, harder as time runs out, and falls away after <c>shakeSeconds</c> of standing. Stepping off
    /// before then lets it settle and the count starts over, so quick hops never break it. It comes back
    /// <c>returnSeconds</c> after falling, once nobody is in its space. It finds the player only through physics on
    /// the player layers.
    /// </summary>
    [RequireComponent(typeof(BoxCollider2D))]
    [DisallowMultipleComponent]
    public sealed class CrumblingPlatform : MonoBehaviour, IUnstableGround
    {
        [Tooltip("Seconds of standing on it, without stepping off, before it falls.")]
        [SerializeField, Min(0f)] float shakeSeconds = 0.5f;
        [Tooltip("Seconds after falling before it comes back.")]
        [SerializeField, Min(0f)] float returnSeconds = 3f;
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;

        [Header("Look")]
        [Tooltip("Child holding the visuals: shaken while stood on, then dropped and faded when it falls.")]
        [SerializeField] Transform visual;
        [Tooltip("Largest side-to-side shake, just before it falls, in units.")]
        [SerializeField, Min(0f)] float shakeAmplitude = 0.07f;
        [Tooltip("Shakes per second.")]
        [SerializeField, Min(0f)] float shakeFrequency = 20f;
        [Tooltip("How far the visuals drop while fading out, in units.")]
        [SerializeField, Min(0f)] float fallDistance = 1.5f;
        [Tooltip("Seconds the fall-and-fade takes.")]
        [SerializeField, Min(0.01f)] float fallSeconds = 0.35f;

        public event Action Crumbled;
        public event Action Restored;

        public bool IsSolid { get; private set; } = true;

        /// <summary>Seconds the player has stood on it since they last stepped off.</summary>
        public float StandTime { get; private set; }

        public bool IsShaking => IsSolid && StandTime > 0f;
        public float ShakeSeconds => shakeSeconds;
        public float ReturnSeconds => returnSeconds;

        BoxCollider2D box;
        Rect area;
        Vector3 visualRestPosition;
        readonly List<SpriteRenderer> renderers = new List<SpriteRenderer>();
        readonly List<Color> baseColors = new List<Color>();
        float returnTimer;
        float fallTime;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(LayerMask players, Transform visualRoot = null)
        {
            playerLayers = players;
            visual = visualRoot;
            CacheVisual();
        }

        void Awake()
        {
            box = GetComponent<BoxCollider2D>();
            Vector2 centre = transform.TransformPoint(box.offset);
            Vector3 scale = transform.lossyScale;
            Vector2 size = new Vector2(box.size.x * Mathf.Abs(scale.x), box.size.y * Mathf.Abs(scale.y));
            area = new Rect(centre - size * 0.5f, size);
            CacheVisual();
        }

        void CacheVisual()
        {
            renderers.Clear();
            baseColors.Clear();
            if (visual == null) return;
            visualRestPosition = visual.localPosition;
            visual.GetComponentsInChildren(true, renderers);
            foreach (SpriteRenderer r in renderers) baseColors.Add(r.color);
        }

        void OnDisable()
        {
            if (!IsSolid) Restore();
            StandTime = 0f;
            ShowAt(0f, 1f);
        }

        void FixedUpdate()
        {
            float dt = Time.fixedDeltaTime;
            if (IsSolid)
            {
                if (PlayerOnTop())
                {
                    StandTime += dt;
                    if (StandTime >= shakeSeconds - dt * 0.5f) Crumble();
                }
                else
                {
                    StandTime = 0f; // stepped off in time: it settles
                }
                return;
            }

            fallTime += dt;
            returnTimer -= dt;
            if (returnTimer <= dt * 0.5f && !PlayerInside()) Restore();
        }

        void Update()
        {
            if (visual == null) return;
            if (IsSolid)
            {
                float progress = shakeSeconds > 0f ? Mathf.Clamp01(StandTime / shakeSeconds) : 0f;
                float x = IsShaking ? Mathf.Sin(Time.time * 2f * Mathf.PI * shakeFrequency) * shakeAmplitude * (0.4f + 0.6f * progress) : 0f;
                ShowAt(x, 1f);
            }
            else
            {
                float t = Mathf.Clamp01(fallTime / fallSeconds);
                visual.localPosition = visualRestPosition + Vector3.down * (fallDistance * t * t);
                SetAlpha(1f - t);
            }
        }

        /// <summary>Falls away now (also used by tests).</summary>
        public void Crumble()
        {
            if (!IsSolid) return;
            IsSolid = false;
            StandTime = 0f;
            box.enabled = false;
            returnTimer = returnSeconds;
            fallTime = 0f;
            Crumbled?.Invoke();
        }

        void Restore()
        {
            IsSolid = true;
            box.enabled = true;
            ShowAt(0f, 1f);
            Restored?.Invoke();
        }

        bool PlayerOnTop()
        {
            var probeCentre = new Vector2(area.center.x, area.yMax + 0.05f);
            var probeSize = new Vector2(Mathf.Max(0.05f, area.width - 0.1f), 0.1f);
            return Physics2D.OverlapBox(probeCentre, probeSize, 0f, playerLayers) != null;
        }

        bool PlayerInside() => Physics2D.OverlapBox(area.center, area.size, 0f, playerLayers) != null;

        void ShowAt(float xOffset, float alpha)
        {
            if (visual == null) return;
            visual.localPosition = visualRestPosition + new Vector3(xOffset, 0f, 0f);
            SetAlpha(alpha);
        }

        void SetAlpha(float alpha)
        {
            for (int i = 0; i < renderers.Count; i++)
            {
                if (renderers[i] == null) continue;
                Color c = baseColors[i];
                c.a *= alpha;
                renderers[i].color = c;
            }
        }
    }
}
