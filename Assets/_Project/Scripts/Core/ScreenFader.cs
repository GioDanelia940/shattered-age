using System.Collections;
using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Full-screen fade used between rooms. Drawn with IMGUI on top of everything; a placeholder until the real UI exists.
    /// Runs on unscaled time so it still works while the game is paused.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class ScreenFader : MonoBehaviour
    {
        [SerializeField] Color color = Color.black;

        /// <summary>0 = clear, 1 = fully covered.</summary>
        public float Alpha { get; set; }

        public IEnumerator FadeTo(float target, float seconds)
        {
            float start = Alpha;
            for (float t = 0f; t < seconds; t += Time.unscaledDeltaTime)
            {
                Alpha = Mathf.Lerp(start, target, t / seconds);
                yield return null;
            }
            Alpha = target;
        }

        void OnGUI()
        {
            if (Alpha <= 0f) return;
            GUI.depth = -1000; // lower depth draws on top
            Color c = color;
            c.a *= Alpha;
            GUI.color = c;
            GUI.DrawTexture(new Rect(0f, 0f, Screen.width, Screen.height), Texture2D.whiteTexture);
            GUI.color = Color.white;
        }
    }
}
