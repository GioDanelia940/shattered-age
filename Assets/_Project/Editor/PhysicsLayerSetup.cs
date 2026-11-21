using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace ShatteredAge.EditorTools
{
    /// <summary>
    /// The 2D physics collision matrix, written as code so it is easy to read and review.
    /// It controls which layers physically collide and send trigger events. Physics queries
    /// (OverlapBox, Raycast, Cast) ignore it and use their own layer masks.
    /// </summary>
    public static class PhysicsLayerSetup
    {
        static readonly string[] BuiltIn = { "Default", "TransparentFX", "Ignore Raycast", "Water", "UI" };

        // Each of our layers and what it collides with. Must agree both ways (checked below).
        static readonly (string layer, string[] collidesWith)[] Rules =
        {
            ("Ground",         BuiltIn.Concat(new[] { "Ground", "OneWayPlatform", "Player", "Enemy" }).ToArray()),
            ("OneWayPlatform", BuiltIn.Concat(new[] { "Ground", "OneWayPlatform", "Player", "Enemy" }).ToArray()),
            // The player passes through enemies; contact damage is a query, not a collision.
            ("Player",         new[] { "Default", "Ground", "OneWayPlatform", "EnemyHitbox", "Hazard", "Interactable", "RoomBounds" }),
            // Enemies pass through each other and the player.
            ("Enemy",          new[] { "Default", "Ground", "OneWayPlatform", "PlayerHitbox" }),
            ("PlayerHitbox",   new[] { "Enemy" }),
            ("EnemyHitbox",    new[] { "Player" }),
            ("Hazard",         new[] { "Player" }),
            ("Interactable",   new[] { "Player" }),
            ("RoomBounds",     new[] { "Player" }),
        };

        [MenuItem("Tools/Shattered Age/Apply Physics Layer Rules")]
        public static void Apply()
        {
            var allowed = new Dictionary<int, HashSet<int>>();
            foreach (var (layer, others) in Rules)
                allowed[Layer(layer)] = new HashSet<int>(others.Select(Layer));

            foreach (var a in allowed)
            foreach (var b in allowed)
                if (a.Value.Contains(b.Key) != b.Value.Contains(a.Key))
                    throw new InvalidOperationException(
                        $"Physics rules disagree about {LayerMask.LayerToName(a.Key)} vs {LayerMask.LayerToName(b.Key)}.");

            foreach (var rule in allowed)
                for (int other = 0; other < 32; other++)
                    Physics2D.IgnoreLayerCollision(rule.Key, other, !rule.Value.Contains(other));

            foreach (UnityEngine.Object settings in AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/Physics2DSettings.asset"))
                EditorUtility.SetDirty(settings);
            AssetDatabase.SaveAssets();
            Debug.Log($"[PhysicsLayerSetup] Applied collision rules for {allowed.Count} layers.");
        }

        static int Layer(string name)
        {
            int layer = LayerMask.NameToLayer(name);
            if (layer < 0) throw new InvalidOperationException($"Layer '{name}' is missing from Tags and Layers.");
            return layer;
        }
    }
}
