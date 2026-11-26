using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.UI
{
    /// <summary>Placeholder HUD drawn with IMGUI: player health, the current room and a controls hint. Replace with real UI later.</summary>
    public sealed class DebugHud : MonoBehaviour
    {
        [SerializeField] Health playerHealth;
        [SerializeField] bool showControls = true;

        GUIStyle big;
        GUIStyle small;

        void OnGUI()
        {
            big ??= new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 16 };

            if (playerHealth != null)
            {
                string hp = playerHealth.IsDead ? "DEAD" : $"HP {playerHealth.Current} / {playerHealth.Max}";
                GUI.Label(new Rect(24, 16, 400, 40), hp, big);
            }

            float y = 56f;
            GameSession session = GameSession.Current;
            if (session != null && session.CurrentRoom.Length > 0)
            {
                GUI.Label(new Rect(24, y, 600, 24), "Room: " + session.CurrentRoom, small);
                y += 24f;
            }

            if (showControls)
            {
                GUI.Label(new Rect(24, y, 1000, 24),
                    "Move: A/D or arrows   Jump: Space   Attack: J or left click (hold W/S to aim up/down)   Interact: E   Gamepad: stick, A, X, Y",
                    small);
            }
        }
    }
}
