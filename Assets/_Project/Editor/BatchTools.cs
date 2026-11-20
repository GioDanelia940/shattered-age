using System;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using Object = UnityEngine.Object;

namespace ShatteredAge.EditorTools
{
    /// <summary>
    /// Entry points for running Unity headless (see tools/unity.sh).
    /// </summary>
    public static class BatchTools
    {
        /// <summary>
        /// Renders a scene to PNG files without opening the editor UI.
        /// Args: -scene &lt;path&gt; -out &lt;file.png&gt; [-width 1920] [-height 1080]
        /// Writes &lt;out&gt; (whole level) and &lt;out&gt;_camera.png (what the main camera sees at start).
        /// </summary>
        public static void CaptureScene()
        {
            string scenePath = Arg("-scene", SandboxBuilder.SandboxScenePath);
            string outPath = Arg("-out", "Logs/batch/scene.png");
            int width = int.Parse(Arg("-width", "1920"));
            int height = int.Parse(Arg("-height", "1080"));

            EditorSceneManager.OpenScene(scenePath, OpenSceneMode.Single);
            Directory.CreateDirectory(Path.GetDirectoryName(Path.GetFullPath(outPath)) ?? ".");

            Camera main = Object.FindAnyObjectByType<Camera>();
            Color background = main != null ? main.backgroundColor : Color.black;

            // Overview: fit every renderer in the scene.
            Bounds bounds = default;
            bool any = false;
            foreach (var r in Object.FindObjectsByType<Renderer>())
            {
                if (!any) { bounds = r.bounds; any = true; }
                else bounds.Encapsulate(r.bounds);
            }
            if (!any) throw new InvalidOperationException("Scene has no renderers to capture.");
            bounds.Expand(2f);

            var overviewGo = new GameObject("__OverviewCamera");
            var overview = overviewGo.AddComponent<Camera>();
            overview.orthographic = true;
            overview.clearFlags = CameraClearFlags.SolidColor;
            overview.backgroundColor = background;
            float aspect = (float)width / height;
            overview.orthographicSize = Mathf.Max(bounds.extents.y, bounds.extents.x / aspect);
            overview.transform.position = new Vector3(bounds.center.x, bounds.center.y, -50f);
            overview.farClipPlane = 200f;
            Render(overview, width, height, outPath);
            Object.DestroyImmediate(overviewGo);

            if (main != null)
                Render(main, width, height, Path.ChangeExtension(outPath, null) + "_camera.png");

            Debug.Log("[BatchTools] Captured " + scenePath + " -> " + outPath);
        }

        static void Render(Camera cam, int width, int height, string path)
        {
            var rt = new RenderTexture(width, height, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB);
            rt.Create();

            var request = new RenderPipeline.StandardRequest { destination = rt };
            if (RenderPipeline.SupportsRenderRequest(cam, request))
            {
                RenderPipeline.SubmitRenderRequest(cam, request);
            }
            else
            {
                cam.targetTexture = rt;
                cam.Render();
                cam.targetTexture = null;
            }

            RenderTexture previous = RenderTexture.active;
            RenderTexture.active = rt;
            var tex = new Texture2D(width, height, TextureFormat.RGB24, false);
            tex.ReadPixels(new Rect(0, 0, width, height), 0, 0);
            tex.Apply();
            RenderTexture.active = previous;

            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
            rt.Release();
            Object.DestroyImmediate(rt);
        }

        static string Arg(string name, string fallback)
        {
            string[] args = Environment.GetCommandLineArgs();
            for (int i = 0; i < args.Length - 1; i++)
                if (string.Equals(args[i], name, StringComparison.OrdinalIgnoreCase))
                    return args[i + 1];
            return fallback;
        }
    }
}
