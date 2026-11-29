using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// Placeholder hit feedback: tints sprites when damaged and blinks them while invulnerable.
    /// A tint can't brighten real art past its own colors; swap in a flash shader when final art arrives.
    /// </summary>
    [RequireComponent(typeof(Health))]
    [DisallowMultipleComponent]
    public sealed class HitFlash : MonoBehaviour
    {
        [Tooltip("Sprites to flash. Empty = every SpriteRenderer in children.")]
        [SerializeField] SpriteRenderer[] renderers;
        [SerializeField] Color flashColor = Color.white;
        [SerializeField, Min(0f)] float flashSeconds = 0.08f;
        [Tooltip("Blink while invulnerable (the player's i-frames).")]
        [SerializeField] bool blinkWhileInvulnerable = true;
        [SerializeField, Min(0.01f)] float blinkInterval = 0.08f;
        [SerializeField, Range(0f, 1f)] float blinkAlpha = 0.3f;

        Health health;
        Color[] baseColors;
        float flashUntil = float.NegativeInfinity;
        Color currentFlash;

        void Awake()
        {
            health = GetComponent<Health>();
            if (renderers == null || renderers.Length == 0)
                renderers = GetComponentsInChildren<SpriteRenderer>(true);
            baseColors = new Color[renderers.Length];
            for (int i = 0; i < renderers.Length; i++)
                baseColors[i] = renderers[i].color;
        }

        void OnEnable() => health.Damaged += OnDamaged;

        void OnDisable()
        {
            health.Damaged -= OnDamaged;
            for (int i = 0; i < renderers.Length; i++)
                if (renderers[i] != null) renderers[i].color = baseColors[i];
        }

        void OnDamaged(DamageInfo _) => Flash(flashColor, flashSeconds);

        /// <summary>Tints the sprites <paramref name="color"/> for <paramref name="seconds"/> (cues other than hits, like a full charge).</summary>
        public void Flash(Color color, float seconds)
        {
            currentFlash = color;
            flashUntil = Time.time + Mathf.Max(0f, seconds);
        }

        void LateUpdate()
        {
            bool flashing = Time.time < flashUntil;
            bool dimmed = !flashing && blinkWhileInvulnerable && health.IsInvulnerable && !health.IsDead
                          && Mathf.Repeat(Time.time, blinkInterval * 2f) < blinkInterval;

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] == null) continue;
                Color c = flashing ? currentFlash : baseColors[i];
                if (dimmed) c.a *= blinkAlpha;
                renderers[i].color = c;
            }
        }
    }
}
