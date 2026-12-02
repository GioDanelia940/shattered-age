using System;
using System.IO;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.Enemies;
using ShatteredAge.Player;
using ShatteredAge.UI;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;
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
        internal const string SquareSpritePath = Root + "/Art/Placeholder/Square.png";
        const string CapsuleSpritePath = Root + "/Art/Placeholder/Capsule.png";
        const string WedgeSpritePath = Root + "/Art/Placeholder/Wedge.png";
        const string NoFrictionPath = Root + "/Settings/Physics/NoFriction.physicsMaterial2D";
        const string MovementSettingsPath = Root + "/Settings/Player/PlayerMovementSettings.asset";
        const string InputActionsPath = Root + "/Input/GameControls.inputactions";
        /// <summary>The starting weapon, the sword and shield (D13). It used to be PlayerCombatSettings.asset.</summary>
        internal const string CombatSettingsPath = Root + "/Settings/Player/Weapons/SwordAndShield.asset";
        const string OldCombatSettingsPath = Root + "/Settings/Player/PlayerCombatSettings.asset";
        internal const string PlayerPrefabPath = Root + "/Prefabs/Player/Player.prefab";
        internal const string CrawlerPrefabPath = Root + "/Prefabs/Enemies/Crawler.prefab";
        public const string SandboxScenePath = Root + "/Scenes/Sandbox/MovementSandbox.unity";
        internal const string SceneTemplatePath = "Assets/Settings/Scenes/URP2DSceneTemplate.unity";

        const int PixelsPerUnit = 128;

        internal static readonly Color GroundColor = new Color(0.34f, 0.36f, 0.42f);
        internal static readonly Color PlatformColor = new Color(0.47f, 0.52f, 0.62f);
        static readonly Color PlayerColor = new Color(0.95f, 0.58f, 0.24f);
        internal static readonly Color BackgroundColor = new Color(0.09f, 0.10f, 0.14f);
        internal static readonly Color EnemyColor = new Color(0.86f, 0.30f, 0.32f);

        [MenuItem("Tools/Shattered Age/Rebuild Movement Sandbox")]
        public static void Build()
        {
            SharedAssets shared = EnsureSharedAssets();
            BuildSandboxScene(shared.Square, shared.Player, shared.Crawler);
            AssetDatabase.SaveAssets();
            Debug.Log("[SandboxBuilder] Movement sandbox built: " + SandboxScenePath);
        }

        /// <summary>The placeholder assets every generated scene uses.</summary>
        internal readonly struct SharedAssets
        {
            public readonly Sprite Square;
            public readonly GameObject Player;
            public readonly GameObject Crawler;

            public SharedAssets(Sprite square, GameObject player, GameObject crawler)
            {
                Square = square;
                Player = player;
                Crawler = crawler;
            }
        }

        /// <summary>Applies the physics layer rules and makes sure the placeholder art, settings and prefabs exist.</summary>
        internal static SharedAssets EnsureSharedAssets()
        {
            PhysicsLayerSetup.Apply();

            Sprite square = EnsureSprite(SquareSpritePath, 128, 128, new Vector2(0.5f, 0.5f), true, DrawSquare);
            Sprite capsule = EnsureSprite(CapsuleSpritePath, 128, 256, new Vector2(0.5f, 0f), false, DrawCapsule);
            PhysicsMaterial2D noFriction = EnsureNoFriction();
            PlayerMovementSettings movement = EnsureMovementSettings();
            WeaponDefinition combat = EnsureCombatSettings();
            var actions = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (actions == null) throw new InvalidOperationException("Missing " + InputActionsPath);

            GameObject playerPrefab = EnsurePlayerPrefab(capsule, square, noFriction, movement, actions);
            AddMissingPlayerCombatParts(square, combat);
            GameObject crawlerPrefab = EnsureCrawlerPrefab(square);
            return new SharedAssets(square, playerPrefab, crawlerPrefab);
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

        /// <summary>
        /// A white right triangle, low on the left and high on the right, 1 x 1 unit with its pivot at the bottom left:
        /// a slope's placeholder art, scaled to the slope's run and rise.
        /// </summary>
        internal static Sprite EnsureWedgeSprite() =>
            EnsureSprite(WedgeSpritePath, 128, 128, Vector2.zero, false, DrawWedge);

        // Solid under the diagonal, with a darker band along it (the surface she walks on).
        static Color32 DrawWedge(int x, int y, int w, int h)
        {
            if (y > x) return new Color32(0, 0, 0, 0);
            byte v = x - y < 4 ? (byte)190 : (byte)255;
            return new Color32(v, v, v, 255);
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

        /// <summary>
        /// Her hurtbox (D22; the user, 2026-12-02: from her chest to her back, not her cape): her movement capsule goes on
        /// PlayerBody, and a narrow capsule child on Player, 0.38 by 1.85 units (measured on her idle, walk and run
        /// frames at 111 px per unit: her chest and back are about 0.17 units either side of her feet), is what can be hit.
        /// Does nothing if she already has one.
        /// </summary>
        internal static bool AddPlayerHurtbox(GameObject root)
        {
            if (root.TryGetComponent(out PlayerHurtbox _)) return false;
            root.layer = LayerMask.NameToLayer("PlayerBody");
            var go = new GameObject("Hurtbox") { layer = LayerMask.NameToLayer("Player") };
            go.transform.SetParent(root.transform, false);
            var capsule = go.AddComponent<CapsuleCollider2D>();
            capsule.direction = CapsuleDirection2D.Vertical;
            capsule.size = new Vector2(0.38f, 1.85f);
            capsule.offset = new Vector2(0f, 0.925f);
            root.AddComponent<PlayerHurtbox>().Configure(capsule);
            return true;
        }

        static GameObject EnsurePlayerPrefab(Sprite capsule, Sprite square, PhysicsMaterial2D noFriction,
            PlayerMovementSettings movement, InputActionAsset actions)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerPrefabPath);
            if (existing != null) return existing;
            EnsureFolder(Path.GetDirectoryName(PlayerPrefabPath));

            var root = new GameObject("Player") { tag = "Player", layer = LayerMask.NameToLayer("PlayerBody") };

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
            AddPlayerHurtbox(root);

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// The sword-and-shield weapon asset. An older PlayerCombatSettings.asset is moved here (same GUID, so every
        /// reference survives) and given the weapon's identity and trait, keeping its tuned attack numbers.
        /// </summary>
        internal static WeaponDefinition EnsureCombatSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(CombatSettingsPath);
            if (settings != null) return settings;
            EnsureFolder(Path.GetDirectoryName(CombatSettingsPath));
            if (AssetDatabase.LoadAssetAtPath<WeaponDefinition>(OldCombatSettingsPath) != null)
            {
                string error = AssetDatabase.MoveAsset(OldCombatSettingsPath, CombatSettingsPath);
                if (!string.IsNullOrEmpty(error)) throw new InvalidOperationException(error);
                settings = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(CombatSettingsPath);
                WeaponPresets.ApplyIdentity(settings, WeaponId.Sword);
                settings.bounceLayers = WeaponBounceLayers;
                EditorUtility.SetDirty(settings);
                return settings;
            }
            settings = WeaponPresets.Create(WeaponId.Sword, WeaponTargetLayers, WeaponBounceLayers);
            AssetDatabase.CreateAsset(settings, CombatSettingsPath);
            return settings;
        }

        /// <summary>What the player's weapons hit: enemies, and shots (so swings destroy them).</summary>
        internal static LayerMask WeaponTargetLayers => LayerMask.GetMask("Enemy", "EnemyHitbox");

        /// <summary>What a bouncing down attack (the spear) bounces off: enemies, shots and spikes.</summary>
        internal static LayerMask WeaponBounceLayers => LayerMask.GetMask("Enemy", "EnemyHitbox", "Hazard");

        /// <summary>Adds health, attack and damage response to the Player prefab if missing. Leaves existing parts alone.</summary>
        static void AddMissingPlayerCombatParts(Sprite square, WeaponDefinition combat)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(PlayerPrefabPath);
            try
            {
                Transform visual = root.transform.Find("Visual");

                if (!root.TryGetComponent(out Health _))
                    root.AddComponent<Health>().Configure(5, 1f);

                if (!root.TryGetComponent(out HitFlash _))
                {
                    var flash = root.AddComponent<HitFlash>();
                    var so = new SerializedObject(flash);
                    SerializedProperty list = so.FindProperty("renderers");
                    SpriteRenderer[] sprites = visual.GetComponentsInChildren<SpriteRenderer>(true);
                    list.arraySize = sprites.Length;
                    for (int i = 0; i < sprites.Length; i++)
                        list.GetArrayElementAtIndex(i).objectReferenceValue = sprites[i];
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                Transform slash = root.transform.Find("SlashVisual");
                if (slash == null)
                {
                    var sr = new GameObject("SlashVisual").AddComponent<SpriteRenderer>();
                    sr.transform.SetParent(root.transform, false);
                    sr.sprite = square;
                    sr.color = new Color(1f, 1f, 1f, 0.35f);
                    sr.sortingLayerName = "Effects";
                    sr.enabled = false;
                    slash = sr.transform;
                }

                if (!root.TryGetComponent(out PlayerCombat _))
                {
                    var attack = root.AddComponent<PlayerCombat>();
                    var so = new SerializedObject(attack);
                    so.FindProperty("settings").objectReferenceValue = combat;
                    so.FindProperty("slashVisual").objectReferenceValue = slash.GetComponent<SpriteRenderer>();
                    so.ApplyModifiedPropertiesWithoutUndo();
                }

                if (!root.TryGetComponent(out PlayerDamageResponse _))
                    root.AddComponent<PlayerDamageResponse>();

                PrefabUtility.SaveAsPrefabAsset(root, PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static GameObject EnsureCrawlerPrefab(Sprite square)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(CrawlerPrefabPath);
            if (existing != null) return existing;
            EnsureFolder(Path.GetDirectoryName(CrawlerPrefabPath));

            var root = new GameObject("Crawler") { layer = LayerMask.NameToLayer("Enemy") };

            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 4f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;

            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.2f, 0.8f);
            box.offset = new Vector2(0f, 0.4f); // pivot at the feet, like the player

            root.AddComponent<Health>().Configure(3, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);

            var bodySprite = new GameObject("Body").AddComponent<SpriteRenderer>();
            bodySprite.transform.SetParent(visual, false);
            bodySprite.transform.localPosition = new Vector3(0f, 0.4f, 0f);
            bodySprite.transform.localScale = new Vector3(1.2f, 0.8f, 1f);
            bodySprite.sprite = square;
            bodySprite.color = EnemyColor;
            bodySprite.sortingLayerName = "Characters";

            var eye = new GameObject("FacingMarker").AddComponent<SpriteRenderer>();
            eye.transform.SetParent(visual, false);
            eye.transform.localPosition = new Vector3(0.4f, 0.55f, 0f);
            eye.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
            eye.sprite = square;
            eye.color = new Color(0.12f, 0.1f, 0.1f);
            eye.sortingLayerName = "Characters";
            eye.sortingOrder = 1;

            var walker = root.AddComponent<PatrolWalker>();
            walker.GroundLayers = LayerMask.GetMask("Ground", "OneWayPlatform");
            var walkerSo = new SerializedObject(walker);
            walkerSo.FindProperty("visual").objectReferenceValue = visual;
            walkerSo.ApplyModifiedPropertiesWithoutUndo();

            var contact = root.AddComponent<ContactDamage>();
            contact.TargetLayers = LayerMask.GetMask("Player");
            var contactSo = new SerializedObject(contact);
            contactSo.FindProperty("area").objectReferenceValue = box;
            contactSo.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<HitFlash>();

            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, CrawlerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        // ---------- Scene ----------

        static void BuildSandboxScene(Sprite square, GameObject playerPrefab, GameObject crawlerPrefab)
        {
            // Reuse the scene file when it exists so its GUID (and anything referencing it) stays stable.
            bool existed = File.Exists(SandboxScenePath);
            if (!existed)
            {
                EnsureFolder(Path.GetDirectoryName(SandboxScenePath));
                if (!AssetDatabase.CopyAsset(SceneTemplatePath, SandboxScenePath))
                    throw new InvalidOperationException("Could not copy " + SceneTemplatePath);
            }

            var scene = EditorSceneManager.OpenScene(SandboxScenePath, OpenSceneMode.Single);
            if (existed)
            {
                // Keep the template's camera and global light; everything else is regenerated below.
                foreach (GameObject root in scene.GetRootGameObjects())
                    if (!root.TryGetComponent(out Camera _) && !root.TryGetComponent(out Light2D _))
                        Object.DestroyImmediate(root);
            }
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

            // Enemies: one on the main floor, one on the top step (ledge turning), one under the low ceiling.
            Transform enemies = new GameObject("Enemies").transform;
            PlaceEnemy(crawlerPrefab, enemies, "Crawler_Floor", new Vector2(14f, 0.02f));
            PlaceEnemy(crawlerPrefab, enemies, "Crawler_TopStep", new Vector2(17f, 7.02f));
            PlaceEnemy(crawlerPrefab, enemies, "Crawler_UnderCeiling", new Vector2(44f, 0.02f));

            var hud = new GameObject("DebugHud").AddComponent<DebugHud>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("playerHealth").objectReferenceValue = player.GetComponent<Health>();
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene);

            BuildList.Add(SandboxScenePath);
        }

        internal static GameObject PlaceEnemy(GameObject prefab, Transform parent, string name, Vector2 feet)
        {
            var enemy = (GameObject)PrefabUtility.InstantiatePrefab(prefab, parent);
            enemy.name = name;
            enemy.transform.position = feet;
            return enemy;
        }

        internal static void Block(Transform parent, string name, float xMin, float xMax, float yMin, float yMax,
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

        internal static void EnsureFolder(string path)
        {
            path = path.Replace('\\', '/');
            if (AssetDatabase.IsValidFolder(path)) return;
            string parent = Path.GetDirectoryName(path)?.Replace('\\', '/');
            if (!string.IsNullOrEmpty(parent)) EnsureFolder(parent);
            AssetDatabase.CreateFolder(parent, Path.GetFileName(path));
        }
    }
}
