using System;
using System.IO;
using ShatteredAge.Player;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using Object = UnityEngine.Object;

namespace ShatteredAge.EditorTools
{
    /// <summary>
    /// Generates placeholder art, the Player prefab and the movement sandbox scene.
    /// Assets that already exist are left alone so your tuning survives; only the sandbox scene is rebuilt.
    /// </summary>
    public static class SandboxBuilder
    {
        const string Root = "Assets/_Project";
        const string SquareSpritePath = Root + "/Art/Placeholder/Square.png";
        const string CapsuleSpritePath = Root + "/Art/Placeholder/Capsule.png";
        const string NoFrictionPath = Root + "/Settings/Physics/NoFriction.physicsMaterial2D";
        const string MovementSettingsPath = Root + "/Settings/Player/PlayerMovementSettings.asset";
        const string InputActionsPath = Root + "/Input/GameControls.inputactions";
        const string PlayerPrefabPath = Root + "/Prefabs/Player/Player.prefab";
        public const string SandboxScenePath = Root + "/Scenes/Sandbox/MovementSandbox.unity";
        const string SceneTemplatePath = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

        const int PixelsPerUnit = 128;

        static readonly Color GroundColor = new Color(0.34f, 0.36f, 0.42f);
        static readonly Color PlatformColor = new Color(0.47f, 0.52f, 0.62f);
        static readonly Color PlayerColor = new Color(0.95f, 0.58f, 0.24f);
        static readonly Color BackgroundColor = new Color(0.09f, 0.10f, 0.14f);

        [MenuItem("Tools/Shattered Age/Rebuild Movement Sandbox")]
        public static void Build()
        {
            Sprite square = EnsureSprite(SquareSpritePath, 128, 128, new Vector2(0.5f, 0.5f), true, DrawSquare);
            Sprite capsule = EnsureSprite(CapsuleSpritePath, 128, 256, new Vector2(0.5f, 0f), false, DrawCapsule);
            PhysicsMaterial2D noFriction = EnsureNoFriction();
            PlayerMovementSettings movement = EnsureMovementSettings();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null) throw new InvalidOperationException("Missing " + InputActionsPath);

            GameObject playerPrefab = EnsurePlayerPrefab(capsule, square, noFriction, movement, actions);
            BuildSandboxScene(square, playerPrefab);
            AssetDatabase.SaveAssets();
            Debug.Log("[SandboxBuilder] Movement sandbox built: " + SandboxScenePath);
        }

        // ---------- Placeholder art ----------

        delegate Color32 PixelPainter(int x, int y, int w, int h);

        static Sprite EnsureSprite(string path, int w, int h, Vector2 pivot, bool fullRect, PixelPainter paint)
        {
            if (!File.Exists(path))
            {
                EnsureFolder(Path.GetDirectoryName(path));
                var tex = new Texture2D(w, h, TextureFormat.RGBA32, false);
                var pixels = new Color32[w * h];
                for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y * w + x] = paint(x, y, w, h);
                tex.SetPixels32(pixels);
                tex.Apply();
                File.WriteAllBytes(path, tex.EncodeToPNG());
                Object.DestroyImmediate(tex);
                AssetDatabase.ImportAsset(path);

                var importer = (TextureImporter)AssetImporter.GetAtPath(path);
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spritePixelsPerUnit = PixelsPerUnit;
                importer.mipmapEnabled = false;
                importer.alphaIsTransparency = true;
                importer.textureCompression = TextureImporterCompression.Uncompressed;
                var settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight;
                settings.spriteAlignment = (int)SpriteAlignment.Custom;
                settings.spritePivot = pivot;
                importer.SetTextureSettings(settings);
                importer.SaveAndReimport();
            }
            return AssetDatabase.LoadAssetAtPath<Sprite>(path);
        }

        // White tile with a soft darker border, so tiled blocks show a 1-unit grid.
        static Color32 DrawSquare(int x, int y, int w, int h)
        {
            int edge = Mathf.Min(Mathf.Min(x, w - 1 - x), Mathf.Min(y, h - 1 - y));
            byte v = edge < 3 ? (byte)190 : (byte)255;
            return new Color32(v, v, v, 255);
        }

        // Capsule, 1 x 2 units, anti-aliased, with a darker outline.
        static Color32 DrawCapsule(int x, int y, int w, int h)
        {
            float r = w * 0.5f;
            float px = x + 0.5f, py = y + 0.5f;
            float cy = Mathf.Clamp(py, r, h - r);
            float d = Vector2.Distance(new Vector2(px, py), new Vector2(r, cy));
            float alpha = Mathf.Clamp01(r - d + 0.5f);
            byte v = d > r - 7f ? (byte)170 : (byte)255;
            return new Color32(v, v, v, (byte)(alpha * 255f));
        }

        // ---------- Data assets ----------

        static PhysicsMaterial2D EnsureNoFriction()
        {
            var mat = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(NoFrictionPath);
            if (mat != null) return mat;
            EnsureFolder(Path.GetDirectoryName(NoFrictionPath));
            mat = new PhysicsMaterial2D("NoFriction") { friction = 0f, bounciness = 0f };
            AssetDatabase.CreateAsset(mat, NoFrictionPath);
            return mat;
        }

        static PlayerMovementSettings EnsureMovementSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(MovementSettingsPath);
            if (settings != null) return settings;
            EnsureFolder(Path.GetDirectoryName(MovementSettingsPath));
            settings = ScriptableObject.CreateInstance<PlayerMovementSettings>();
            settings.groundLayers = LayerMask.GetMask("Ground", "OneWayPlatform");
            AssetDatabase.CreateAsset(settings, MovementSettingsPath);
            return settings;
        }

        static GameObject EnsurePlayerPrefab(Sprite capsule, Sprite square, PhysicsMaterial2D noFriction,
            PlayerMovementSettings movement, InputActionAsset actions)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (existing != null) return existing;
            EnsureFolder(Path.GetDirectoryName(PlayerPrefabPath));

            var root = new GameObject("Player") { tag = "Player", layer = LayerMask.NameToLayer("Player") };

            var body = root.AddComponent<Rigidbody2D>();
            body.bodyType = RigidbodyType2D.Dynamic;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            body.collisionDetectionMode = CollisionDetectionMode2D.Continuous;

            var collider = root.AddComponent<CapsuleCollider2D>();
            collider.size = new Vector2(0.8f, 1.9f);
            collider.offset = new Vector2(0f, 0.95f); // pivot sits at the feet
            collider.sharedMaterial = noFriction;

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var bodySprite = new GameObject("Body").AddComponent<SpriteRenderer>();
            bodySprite.transform.SetParent(visual, false);
            bodySprite.transform.localScale = new Vector3(0.85f, 0.95f, 1f);
            bodySprite.sprite = capsule;
            bodySprite.color = PlayerColor;
            bodySprite.sortingLayerName = "Characters";

            // A small "eye" so you can see which way the player faces.
            var eye = new GameObject("FacingMarker").AddComponent<SpriteRenderer>();
            eye.transform.SetParent(visual, false);
            eye.transform.localPosition = new Vector3(0.2f, 1.5f, 0f);
            eye.transform.localScale = new Vector3(0.16f, 0.16f, 1f);
            eye.sprite = square;
            eye.color = new Color(0.12f, 0.1f, 0.1f);
            eye.sortingLayerName = "Characters";
            eye.sortingOrder = 1;

            var controller = root.AddComponent<PlayerController2D>();
            var controllerSo = new SerializedObject(controller);
            controllerSo.FindProperty("settings").objectReferenceValue = movement;
            controllerSo.FindProperty("visual").objectReferenceValue = visual;
            controllerSo.ApplyModifiedPropertiesWithoutUndo();

            var reader = root.AddComponent<PlayerInputReader>();
            var readerSo = new SerializedObject(reader);
            readerSo.FindProperty("actions").objectReferenceValue = actions;
            readerSo.ApplyModifiedPropertiesWithoutUndo();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------- Scene ----------

        static void BuildSandboxScene(Sprite square, GameObject playerPrefab)
        {
            EnsureFolder(Path.GetDirectoryName(SandboxScenePath));
            if (File.Exists(SandboxScenePath)) AssetDatabase.DeleteAsset(SandboxScenePath);
            if (!AssetDatabase.CopyAsset(SceneTemplatePath, SandboxScenePath))
                throw new InvalidOperationException("Could not copy " + SceneTemplatePath);

            var scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            LightingTools.ApplyLightsToAllSortingLayers();

            Camera cam = Object.FindAnyObjectByType<Camera>();
            cam.orthographic = true;
            cam.orthographicSize = 7f; // matches the Cinemachine lens so the Scene/Game view looks the same before Play
            cam.backgroundColor = BackgroundColor;
            cam.transform.position = new Vector3(0f, 1.5f, -10f);
            if (!cam.TryGetComponent<CinemachineBrain>(out _)) cam.gameObject.AddComponent<CinemachineBrain>();

            int ground = LayerMask.NameToLayer("Ground");
            Transform level = new GameObject("Level").transform;

            // Floors with a 4-unit-wide, 2-unit-deep pit between them.
            Block(level, "Floor_Left", -16, 20, -3, 0, ground, square, GroundColor);
            Block(level, "Floor_Right", 24, 54, -3, 0, ground, square, GroundColor);
            Block(level, "Pit_Bottom", 20, 24, -3, -2, ground, square, GroundColor);
            Block(level, "Wall_Left", -18, -16, -3, 16, ground, square, GroundColor);
            Block(level, "Wall_Right", 54, 56, -3, 16, ground, square, GroundColor);

            // Staircase of platforms, each 2.5 units above the last (a full jump is 3.2).
            Block(level, "Step_1_Top2", 3, 7, 1.5f, 2f, ground, square, PlatformColor);
            Block(level, "Step_2_Top4.5", 9, 13, 4f, 4.5f, ground, square, PlatformColor);
            Block(level, "Step_3_Top7", 15, 19, 6.5f, 7f, ground, square, PlatformColor);

            // Ledges to feel jump height: 1.5 is easy, 3 needs an almost full jump.
            Block(level, "Ledge_Top1.5", 28, 31, 0, 1.5f, ground, square, PlatformColor);
            Block(level, "Ledge_Top3", 34, 37, 0, 3f, ground, square, PlatformColor);

            // Low ceiling to test head bumps (2.6 units of clearance, player is 1.9 tall).
            Block(level, "LowCeiling", 41, 48, 2.6f, 3.4f, ground, square, PlatformColor);

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = new Vector3(0f, 0.02f, 0f);

            var cmObject = new GameObject("CM Player Camera");
            cmObject.transform.position = new Vector3(0f, 1.5f, -10f);
            var cmCamera = cmObject.AddComponent<CinemachineCamera>();
            cmCamera.Follow = player.transform;
            LensSettings lens = LensSettings.Default;
            lens.OrthographicSize = 7f;
            cmCamera.Lens = lens;
            var composer = cmObject.AddComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 10f;
            composer.TargetOffset = new Vector3(0f, 1.5f, 0f);
            composer.Damping = new Vector3(0.5f, 0.35f, 0f);

            EditorSceneManager.SaveScene(scene);
            EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(SandboxScenePath, true) };
        }

        static void Block(Transform parent, string name, float xMin, float xMax, float yMin, float yMax,
            int layer, Sprite sprite, Color color)
        {
            var size = new Vector2(xMax - xMin, yMax - yMin);
            var go = new GameObject(name) { layer = layer };
            go.transform.SetParent(parent, false);
            go.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);

            var sr = go.AddComponent<SpriteRenderer>();
            sr.sprite = sprite;
            sr.drawMode = SpriteDrawMode.Tiled;
            sr.size = size;
            sr.color = color;
            sr.sortingLayerName = "Midground";

            go.AddComponent<BoxCollider2D>().size = size;
        }

        // ---------- Helpers ----------

        static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
