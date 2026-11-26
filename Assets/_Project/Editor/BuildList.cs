using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;

namespace ShatteredAge.EditorTools
{
    /// <summary>Edits the scene build list without dropping scenes that other builders added.</summary>
    internal static class BuildList
    {
        /// <summary>Appends the scene if it isn't in the list yet.</summary>
        public static void Add(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = EditorBuildSettings.scenes.ToList();
            if (scenes.Any(s => s.path == scenePath)) return;
            scenes.Add(Entry(scenePath));
            Write(scenes);
        }

        /// <summary>Puts these scenes first, in this order (index 0 is where the game starts), and keeps the others after them.</summary>
        public static void PutFirst(IReadOnlyList<string> scenePaths)
        {
            var scenes = new List<EditorBuildSettingsScene>(scenePaths.Select(Entry));
            scenes.AddRange(EditorBuildSettings.scenes.Where(s => !scenePaths.Contains(s.path)));
            Write(scenes);
        }

        static EditorBuildSettingsScene Entry(string path) =>
            new EditorBuildSettingsScene(new UnityEngine.GUID(AssetDatabase.AssetPathToGUID(path)), true);

        static void Write(List<EditorBuildSettingsScene> scenes)
        {
            EditorBuildSettings.scenes = Array.Empty<EditorBuildSettingsScene>(); // force a write even if only a GUID differs
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
