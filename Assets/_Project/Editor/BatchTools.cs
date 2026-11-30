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
        /// Args: -scene &lt;path&gt; -out &lt;file.png&gt; [-width 1920] [-height 1080] [-views "x,y;x,y"] [-hide "Name,Name"]
        /// Writes &lt;out&gt; (whole level), &lt;out&gt;_camera.png (what the main camera sees at start), and with -views,
        /// &lt;out&gt;_view0.png and on: 1280x720 at the game's scale, centred on each spot.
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

            // Close-ups at the game's native size (D17), e.g. -views "13,2.5;50,2.5": one 1280x720 image per spot, with
            // parallax layers placed for that camera. -hide "Front,Earth_OverCellar" hides renderers with those names
            // (a building's front, to see inside).
            string views = Arg("-views", "");
            if (views.Length > 0)
            {
                foreach (string name in Arg("-hide", "").Split(',', StringSplitOptions.RemoveEmptyEntries))
                    foreach (var r in Object.FindObjectsByType<Renderer>())
                        if (r.gameObject.name == name.Trim()) r.enabled = false;
                var viewGo = new GameObject("__ViewCamera");
                var view = viewGo.AddComponent<Camera>();
                view.orthographic = true;
                view.orthographicSize = TestingGroundBuilder.ViewHeight * 0.5f; // the game's view (D20)
                view.clearFlags = CameraClearFlags.SolidColor;
                view.backgroundColor = background;
                view.farClipPlane = 200f;
                int index = 0;
                foreach (string spot in views.Split(';', StringSplitOptions.RemoveEmptyEntries))
                {
                    string[] xy = spot.Split(',');
                    var at = new Vector3(float.Parse(xy[0], System.Globalization.CultureInfo.InvariantCulture),
                        float.Parse(xy[1], System.Globalization.CultureInfo.InvariantCulture), -50f);
                    view.transform.position = at;
                    foreach (var layer in Object.FindObjectsByType<ShatteredAge.World.ParallaxLayer>()) layer.Place(at);
                    Render(view, 1280, 720, Path.ChangeExtension(outPath, null) + "_view" + index++ + ".png");
                }
                Object.DestroyImmediate(viewGo);
            }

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
