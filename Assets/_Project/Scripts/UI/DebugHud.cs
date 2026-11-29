using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Player;
using UnityEngine;

namespace ShatteredAge.UI
{
    /// <summary>
    /// Placeholder HUD drawn with IMGUI: health, heal charges, currency (and any dropped currency), the current room
    /// and a controls hint. Read only. Hidden while a menu is open: IMGUI draws over UI Toolkit. Replace with real UI later.
    /// </summary>
    public sealed class DebugHud : MonoBehaviour
    {
        [SerializeField] Health playerHealth;
        [SerializeField] PlayerHealing playerHealing;
        [SerializeField] PlayerRanged playerRanged;
        [SerializeField] PlayerWeapons playerWeapons;
        [SerializeField] PlayerGuard playerGuard;
        [SerializeField] bool showControls = true;
        [Tooltip("Raised with true when a menu opens and false when it closes (D14). The HUD hides meanwhile.")]
        [SerializeField] BoolEventChannel menuOpen;

        GUIStyle big;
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
            if (menuShowing) return;
            big ??= new GUIStyle(GUI.skin.label) { fontSize = 28, fontStyle = FontStyle.Bold };
            small ??= new GUIStyle(GUI.skin.label) { fontSize = 16 };

            if (playerHealth != null)
            {
                string hp = playerHealth.IsDead ? "DEAD" : $"HP {playerHealth.Current} / {playerHealth.Max}";
                if (playerHealing != null)
                    hp += $"    Heals {playerHealing.Charges} / {playerHealing.MaxCharges}" + (playerHealing.IsHealing ? "  (healing...)" : "");
                if (playerRanged != null)
                    hp += $"    Shots {playerRanged.ShotsAvailable} / {playerRanged.ShotsMax}";
                if (playerWeapons != null && playerWeapons.Equipped != null)
                    hp += $"    Weapon: {playerWeapons.Equipped.displayName}";
                if (playerGuard != null)
                    hp += playerGuard.IsGuardBroken ? "    GUARD BROKEN" : $"    Guard {playerGuard.GuardMeter:0}/{playerGuard.GuardMax:0}";
                GUI.Label(new Rect(24, 16, 900, 40), hp, big);
            }

            float y = 56f;
            GameSession session = GameSession.Current;
            if (session != null)
            {
                string line = $"Currency {session.Currency}";
                if (session.Dropped.Exists) line += $"   (dropped {session.Dropped.Amount} in {session.Dropped.Room})";
                if (session.CurrentRoom.Length > 0) line += "   Room: " + session.CurrentRoom;
                GUI.Label(new Rect(24, y, 1000, 24), line, small);
                y += 24f;

                string abilities = string.Empty;
                foreach (AbilityId ability in System.Enum.GetValues(typeof(AbilityId)))
                    if (session.HasAbility(ability)) abilities += (abilities.Length > 0 ? ", " : "") + ability;
                GUI.Label(new Rect(24, y, 1000, 24), "Abilities: " + (abilities.Length > 0 ? abilities : "none"), small);
                y += 24f;
            }

            if (showControls)
            {
                // Two lines: one line ran off the 1280-wide screen and hid Interact.
                GUI.Label(new Rect(24, y, 1200, 24),
                    "Move: A/D or arrows (Ctrl walks)   Look: W/S standing (S running slides)   Jump: K or Space (Down + Jump drops through floors)   Interact: E   Heal: Q", small);
                GUI.Label(new Rect(24, y + 24f, 1200, 24),
                    "Attack: J (hold W/S to aim; hold J to charge)   Dash: Shift (+Down in the air: slam)   Parry: L (hold to block)   Shoot: I",
                    small);
            }
        }
    }
}
