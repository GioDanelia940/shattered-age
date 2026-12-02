using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.UI
{
    /// <summary>
    /// Development notes drawn with IMGUI along the bottom of the screen: the current room, any dropped currency, the
    /// unlocked abilities and a controls hint. The real HUD (<see cref="GameHud"/>) shows health, guard, heals and
    /// currency. Only in the editor and development builds. Read only. Hidden while a menu is open: IMGUI draws over
    /// UI Toolkit.
    /// </summary>
    public sealed class DebugHud : MonoBehaviour
    {
        [SerializeField] bool showControls = true;
        [Tooltip("Raised with true when a menu opens and false when it closes (D14). The notes hide meanwhile.")]
        [SerializeField] BoolEventChannel menuOpen;

        GUIStyle small;
        bool menuShowing;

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

        void OnGUI()
        {
            if (menuShowing || !Debug.isDebugBuild) return;
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 16 };
            const float line = 22f;
            float y = Screen.height - 16f - line * (showControls ? 4 : 2);

            GameSession session = GameSession.Current;
            if (session != null)
            {
                string notes = session.CurrentRoom.Length > 0 ? "Room: " + session.CurrentRoom : "No room";
                if (session.Dropped.Exists) notes += $"   (dropped {session.Dropped.Amount} in {session.Dropped.Room})";
                notes += session.ActiveSlot >= 0 ? $"   Slot {session.ActiveSlot + 1}" : "   Development session (not saved)";
                GUI.Label(new Rect(24, y, 1400, line), notes, small);
                y += line;

                string abilities = string.Empty;
                foreach (AbilityId ability in System.Enum.GetValues(typeof(AbilityId)))
                    if (session.HasAbility(ability)) abilities += (abilities.Length > 0 ? ", " : "") + ability;
                GUI.Label(new Rect(24, y, 1400, line), "Abilities: " + (abilities.Length > 0 ? abilities : "none"), small);
                y += line;
            }

            if (showControls)
            {
                // Two lines: one line ran off the 1280-wide screen and hid Interact.
                GUI.Label(new Rect(24, y, 1400, line),
                    "Move: A/D or arrows (Ctrl walks)   Look: W/S standing (S running slides)   Jump: K or Space (Down + Jump drops through floors)   Interact: E   Heal: Q", small);
                GUI.Label(new Rect(24, y + line, 1400, line),
                    "Attack: J (hold W/S to aim; hold J to charge)   Dash: Shift (+Down in the air: slam)   Parry: L (hold to block)   Pause: Esc",
                    small);
            }
        }
    }
}
