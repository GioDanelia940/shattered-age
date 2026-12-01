using System;
using System.Collections.Generic;
using System.IO;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShatteredAge.DebugTools
{
    /// <summary>
    /// Development-only menu drawn with IMGUI: jump to any room, refill health, toggle invincibility, show hitboxes and
    /// enemies' senses (its <see cref="HitboxOverlay"/>, on the same object). Click "Debug" at the top right. Switched
    /// off in release builds (D12).
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class DebugMenu : MonoBehaviour
    {
        [SerializeField] RoomTransitionChannel transitions;
        [SerializeField] Health playerHealth;
        [Tooltip("Scenes in the build list whose path contains this are listed as rooms.")]
        [SerializeField] string roomsFolder = "/Scenes/Rooms/";

        readonly List<string> rooms = new List<string>();
        HitboxOverlay overlay;
        bool open;
        Vector2 scroll;

        void Awake()
        {
            if (!Debug.isDebugBuild)
            {
                enabled = false;
                return;
            }
            TryGetComponent(out overlay);
            for (int i = 0; i < SceneManager.sceneCountInBuildSettings; i++)
            {
                string path = SceneUtility.GetScenePathByBuildIndex(i);
                if (path.Contains(roomsFolder)) rooms.Add(Path.GetFileNameWithoutExtension(path));
            }
        }

        void OnGUI()
        {
            const float width = 280f;
            GUILayout.BeginArea(new Rect(Screen.width - width - 16f, 16f, width, Screen.height - 32f));
            if (GUILayout.Button(open ? "Close debug menu" : "Debug")) open = !open;
            if (open) DrawMenu();
            GUILayout.EndArea();
        }

        void DrawMenu()
        {
            GUILayout.BeginVertical(GUI.skin.box);
            if (overlay != null)
            {
                overlay.ShowHitboxes = GUILayout.Toggle(overlay.ShowHitboxes, " Show hitboxes");
                overlay.ShowSenses = GUILayout.Toggle(overlay.ShowSenses, " Show enemy senses");
            }
            if (playerHealth != null)
            {
                if (GUILayout.Button("Refill health") && !playerHealth.IsDead) playerHealth.ResetToFull();
                playerHealth.Invincible = GUILayout.Toggle(playerHealth.Invincible, " Invincible");
            }
            GameSession session = GameSession.Current;
            if (session != null)
            {
                if (GUILayout.Button("+100 currency")) session.AddCurrency(100);
                if (playerHealth != null && playerHealth.TryGetComponent(out ShatteredAge.Player.PlayerRanged ranged) && GUILayout.Button("Fill shot meter"))
                    ranged.AddMeter(1f);
                GUILayout.Label("Weapons (own / equip)");
                foreach (WeaponId weapon in Enum.GetValues(typeof(WeaponId)))
                {
                    GUILayout.BeginHorizontal();
                    bool owned = session.HasWeapon(weapon);
                    bool own = GUILayout.Toggle(owned, " " + weapon);
                    if (own != owned)
                    {
                        if (own) session.UnlockWeapon(weapon);
                        else session.RemoveWeapon(weapon);
                    }
                    GUI.enabled = owned && session.EquippedWeapon != weapon;
                    if (GUILayout.Button(session.EquippedWeapon == weapon ? "equipped" : "equip", GUILayout.Width(80f))) session.EquipWeapon(weapon);
                    GUI.enabled = true;
                    GUILayout.EndHorizontal();
                }
                GUILayout.Label("Abilities");
                foreach (AbilityId ability in Enum.GetValues(typeof(AbilityId)))
                {
                    bool has = session.HasAbility(ability);
                    if (GUILayout.Toggle(has, " " + ability) == has) continue;
                    if (has) session.RemoveAbility(ability);
                    else session.UnlockAbility(ability);
                }
            }

            GUILayout.Label("Go to room");
            scroll = GUILayout.BeginScrollView(scroll);
            foreach (string room in rooms)
            {
                if (GUILayout.Button(room) && transitions != null)
                    transitions.Raise(new RoomTransitionRequest(room, string.Empty));
            }
            GUILayout.EndScrollView();
            GUILayout.EndVertical();
        }
    }
}
