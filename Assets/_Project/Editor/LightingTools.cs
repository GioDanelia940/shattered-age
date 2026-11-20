using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace ShatteredAge.EditorTools
{
    public static class LightingTools
    {
        /// <summary>
        /// URP 2D lights only light the sorting layers listed in their "Target Sorting Layers".
        /// New sorting layers are not added automatically, so sprites on them render black.
        /// Run this after adding a sorting layer.
        /// </summary>
        [MenuItem("Tools/Shattered Age/Make 2D Lights Affect All Sorting Layers")]
        public static void ApplyLightsToAllSortingLayers()
        {
            int[] allLayerIds = SortingLayer.layers.Select(l => l.id).ToArray();
            int changed = 0;
            foreach (Light2D light in Object.FindObjectsByType<Light2D>(FindObjectsInactive.Include))
            {
                var so = new SerializedObject(light);
                SerializedProperty layers = so.FindProperty("m_ApplyToSortingLayers");
                layers.arraySize = allLayerIds.Length;
                for (int i = 0; i < allLayerIds.Length; i++)
                    layers.GetArrayElementAtIndex(i).intValue = allLayerIds[i];
                if (so.ApplyModifiedProperties())
                {
                    changed++;
                    EditorSceneManager.MarkSceneDirty(light.gameObject.scene);
                }
            }
            Debug.Log($"[LightingTools] Updated {changed} 2D light(s) to target {allLayerIds.Length} sorting layers.");
        }
    }
}
