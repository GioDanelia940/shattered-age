using System.Collections.Generic;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// A walk-in building (docs/design/hub.md): while the player is inside its area, its front fades away to show the
    /// floors inside, and fades back when they leave. The front is any number of sprites drawn over the interior. It
    /// finds the player with a physics query on the player layers (D4).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class BuildingCutaway : MonoBehaviour
    {
        [Tooltip("The building's inside, in units from this object: the player counts as inside while overlapping it.")]
        [SerializeField] Vector2 interiorOffset;
        [SerializeField] Vector2 interiorSize = new Vector2(10f, 9f);
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;
        [Tooltip("The front: sprites that fade out while the player is inside.")]
        [SerializeField] List<SpriteRenderer> front = new List<SpriteRenderer>();
        [Tooltip("Seconds to fade fully out or back in.")]
        [SerializeField, Min(0.01f)] float fadeSeconds = 0.25f;
        [Tooltip("How visible the front stays while the player is inside (0 = gone).")]
        [SerializeField, Range(0f, 1f)] float insideAlpha;

        public bool PlayerInside { get; private set; }

        /// <summary>The front's current visibility, 1 = solid.</summary>
        public float FrontAlpha { get; private set; } = 1f;

        readonly List<Color> baseColors = new List<Color>();

        /// <summary>Set up from code (tests, builders). Call before it's enabled.</summary>
        public void Configure(Vector2 offset, Vector2 size, LayerMask players, IEnumerable<SpriteRenderer> frontSprites)
        {
            interiorOffset = offset;
            interiorSize = size;
            playerLayers = players;
            front = new List<SpriteRenderer>(frontSprites);
            CacheColors();
        }

        void Awake() => CacheColors();

        void CacheColors()
        {
            baseColors.Clear();
            foreach (SpriteRenderer r in front) baseColors.Add(r != null ? r.color : Color.white);
        }

        void FixedUpdate()
        {
            Vector2 centre = (Vector2)transform.position + interiorOffset;
            PlayerInside = Physics2D.OverlapBox(centre, interiorSize, 0f, playerLayers) != null;
        }

        void Update()
        {
            float target = PlayerInside ? insideAlpha : 1f;
            if (Mathf.Approximately(FrontAlpha, target)) return;
            FrontAlpha = Mathf.MoveTowards(FrontAlpha, target, Time.deltaTime / fadeSeconds);
            for (int i = 0; i < front.Count; i++)
            {
                if (front[i] == null) continue;
                Color c = baseColors[i];
                c.a *= FrontAlpha;
                front[i].color = c;
            }
        }

        void OnDrawGizmosSelected()
        {
            Gizmos.color = new Color(0.4f, 0.8f, 1f, 0.6f);
            Gizmos.DrawWireCube((Vector2)transform.position + interiorOffset, interiorSize);
        }
    }
}
