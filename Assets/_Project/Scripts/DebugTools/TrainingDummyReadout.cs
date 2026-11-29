using System.Text;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Enemies;
using UnityEngine;

namespace ShatteredAge.DebugTools
{
    /// <summary>
    /// Draws a <see cref="TrainingDummy"/>'s numbers above it with IMGUI (development builds only): its mode, the last
    /// hit (damage and kind), the current round's total and damage per second, and in Strike mode what became of its
    /// last strike. A placeholder, like the debug HUD. Hidden while a menu is open.
    /// </summary>
    [RequireComponent(typeof(TrainingDummy))]
    [DisallowMultipleComponent]
    public sealed class TrainingDummyReadout : MonoBehaviour
    {
        [Tooltip("Units above the top of its collider. Clears the strike's warning marker.")]
        [SerializeField, Min(0f)] float heightAbove = 1f;
        [Tooltip("Raised with true when a menu opens and false when it closes (D14). The readout hides meanwhile.")]
        [SerializeField] BoolEventChannel menuOpen;

        TrainingDummy dummy;
        Posture posture;
        Collider2D body;
        GUIStyle style;
        GUIStyle shadow;
        bool menuShowing;
        readonly StringBuilder text = new StringBuilder();

        public void Configure(BoolEventChannel menuChannel) => menuOpen = menuChannel;

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            dummy = GetComponent<TrainingDummy>();
            TryGetComponent(out posture);
            body = GetComponent<Collider2D>();
        }

        void OnEnable()
        {
            if (menuOpen != null) menuOpen.Raised += OnMenu;
        }

        void OnDisable()
        {
            if (menuOpen != null) menuOpen.Raised -= OnMenu;
            menuShowing = false;
        }

        void OnMenu(bool open) => menuShowing = open;

        /// <summary>The lines it draws, for tests and the debug view.</summary>
        public string Describe()
        {
            text.Clear();
            text.Append('[').Append(dummy.CurrentMode).Append(']');
            if (posture != null)
                text.Append(posture.IsBroken ? "  POSTURE BROKEN" : $"  posture {posture.Current:0.#}/{posture.Max:0.#}");
            if (dummy.HasHit)
            {
                TrainingDummy.Hit hit = dummy.LastHit;
                text.Append('\n').Append(hit.Blocked ? "Blocked" : "Hit " + hit.Damage);
                if (hit.Tags.HasFlag(HitTags.Heavy)) text.Append("  heavy");
                if (hit.Tags.HasFlag(HitTags.FromAbove)) text.Append("  from above");
                if (hit.Stunned) text.Append("  stunned");
                if (hit.FromShot) text.Append("  shot");

                text.Append('\n').Append(dummy.RoundDamage).Append(" dmg in ").Append(dummy.RoundHits)
                    .Append(dummy.RoundHits == 1 ? " hit" : " hits");
                float seconds = dummy.RoundSeconds;
                if (seconds > 0.05f)
                    text.Append($" over {seconds:0.0} s ({dummy.RoundDamage / seconds:0.0}/s)");
                if (dummy.RoundOver) text.Append("  (round over)");
            }
            if (dummy.CurrentMode == TrainingDummy.Mode.Strike && dummy.LastStrike != TrainingDummy.StrikeResult.None)
                text.Append("\nIts strike: ").Append(dummy.LastStrike);
            return text.ToString();
        }

        void OnGUI()
        {
            if (menuShowing || dummy == null) return;
            Camera cam = Camera.main;
            if (cam == null) return;

            float top = body != null ? body.bounds.max.y : transform.position.y + 2f;
            Vector3 viewport = cam.WorldToViewportPoint(new Vector3(transform.position.x, top + heightAbove, 0f));
            if (viewport.z < 0f || viewport.x < -0.2f || viewport.x > 1.2f) return;

            style ??= new GUIStyle(GUI.skin.label)
            {
                fontSize = 15,
                alignment = TextAnchor.LowerCenter,
                normal = { textColor = new Color(1f, 0.95f, 0.8f) },
            };
            shadow ??= new GUIStyle(style) { normal = { textColor = new Color(0f, 0f, 0f, 0.85f) } };

            string lines = Describe();
            const float width = 320f, height = 90f;
            float x = viewport.x * Screen.width - width * 0.5f;
            float y = (1f - viewport.y) * Screen.height - height;
            GUI.Label(new Rect(x + 1f, y + 1f, width, height), lines, shadow);
            GUI.Label(new Rect(x, y, width, height), lines, style);
        }
    }
}
