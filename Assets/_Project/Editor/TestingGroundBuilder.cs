using System;
using System.Collections.Generic;
using System.IO;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.DebugTools;
using ShatteredAge.Player;
using ShatteredAge.UI;
using ShatteredAge.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using Object = UnityEngine.Object;

namespace ShatteredAge.EditorTools
{
    /// <summary>
    /// Generates the testing ground (D12): the Core scene, and graybox hub and wing rooms in Scenes/Rooms/TestingGround/.
    /// Puts Core first in the build list, then the rooms. Scenes are rebuilt on every run; assets that exist are kept.
    /// </summary>
    public static class TestingGroundBuilder
    {
        const string Root = "Assets/_Project";
        public const string CoreScenePath = Root + "/Scenes/Core.unity";
        const string RoomsFolder = Root + "/Scenes/Rooms/TestingGround";
        const string ChannelPath = Root + "/Settings/Events/RoomTransitions.asset";

        public const string Hub = "TestingGround_Hub";
        public const string MovementWing = "TestingGround_Movement";
        public const string CombatWing = "TestingGround_Combat";
        public const string EnemiesWing = "TestingGround_Enemies";
        public const string WorldWing = "TestingGround_World";

        const float RoomHeight = 16f; // floor top at y = 0, ceiling from 15 to 16
        const float WingWidth = 40f;

        static readonly Color DoorColor = new Color(0.17f, 0.14f, 0.13f);
        static readonly Color DummyColor = new Color(0.82f, 0.72f, 0.45f);

        [MenuItem("Tools/Shattered Age/Rebuild Testing Ground")]
        public static void Build()
        {
            SandboxBuilder.SharedAssets shared = SandboxBuilder.EnsureSharedAssets();
            RoomTransitionChannel channel = EnsureChannel();
            AddMissingPlayerRoomParts(channel);

            var scenes = new List<string> { CoreScenePath };
            scenes.Add(BuildRoom(Hub, 60f, shared, channel, BuildHub));
            scenes.Add(BuildRoom(MovementWing, WingWidth, shared, channel, BuildMovementWing));
            scenes.Add(BuildRoom(CombatWing, WingWidth, shared, channel, BuildCombatWing));
            scenes.Add(BuildRoom(EnemiesWing, WingWidth, shared, channel, BuildEnemiesWing));
            scenes.Add(BuildRoom(WorldWing, WingWidth, shared, channel, BuildWorldWing));
            BuildCoreScene(shared.Player, channel); // last, so the editor ends with Core open, ready to play

            BuildList.PutFirst(scenes);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TestingGroundBuilder] Built {CoreScenePath} and {scenes.Count - 1} rooms in {RoomsFolder}.");
        }

        // ---------- Rooms ----------
        // Each room spans x = 0..width. The hub sits in the middle: combat wing to its left, enemies wing to its
        // right (open edges), movement and world wings behind its doors.

        static void BuildHub(RoomBuild r)
        {
            r.Shell(leftOpen: true, rightOpen: true);
            r.Exit(Side.Left, new RoomTransitionRequest(CombatWing, "from-hub"));
            r.Exit(Side.Right, new RoomTransitionRequest(EnemiesWing, "from-hub"));
            r.Door(20f, new RoomTransitionRequest(MovementWing, "from-hub"));
            r.Door(40f, new RoomTransitionRequest(WorldWing, "from-hub"));

            r.Spawn("start", 30f, isDefault: true);
            r.Spawn("from-combat", 3f);
            r.Spawn("from-enemies", r.Width - 3f);
            r.Spawn("from-movement", 20f);
            r.Spawn("from-world", 40f);

            r.Block("Ledge_Left", 8f, 13f, 2f, 2.5f, SandboxBuilder.PlatformColor);
            r.Block("Ledge_Right", 47f, 52f, 2f, 2.5f, SandboxBuilder.PlatformColor);
        }

        static void BuildMovementWing(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false);
            r.Door(4f, new RoomTransitionRequest(Hub, "from-movement"));
            r.Spawn("from-hub", 4f, isDefault: true);

            // Placeholder course until the abilities get their own rooms: steps 2.5 apart, then two ledges.
            r.Block("Step_1_Top2", 10f, 14f, 1.5f, 2f, SandboxBuilder.PlatformColor);
            r.Block("Step_2_Top4.5", 16f, 20f, 4f, 4.5f, SandboxBuilder.PlatformColor);
            r.Block("Step_3_Top7", 22f, 26f, 6.5f, 7f, SandboxBuilder.PlatformColor);
            r.Block("Ledge_Top1.5", 30f, 33f, 0f, 1.5f, SandboxBuilder.PlatformColor);
            r.Block("Ledge_Top3", 35f, 38f, 0f, 3f, SandboxBuilder.PlatformColor);
        }

        static void BuildCombatWing(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: true);
            r.Exit(Side.Right, new RoomTransitionRequest(Hub, "from-combat"));
            r.Spawn("from-hub", r.Width - 3f, isDefault: true);

            r.Dummy("Dummy_Floor_1", new Vector2(12f, 0f), new Vector2(1f, 2f));
            r.Dummy("Dummy_Floor_2", new Vector2(18f, 0f), new Vector2(1f, 2f));
            r.Dummy("Dummy_High", new Vector2(26f, 2.2f), new Vector2(1f, 1f)); // in reach of the up attack
        }

        static void BuildEnemiesWing(RoomBuild r)
        {
            r.Shell(leftOpen: true, rightOpen: false);
            r.Exit(Side.Left, new RoomTransitionRequest(Hub, "from-enemies"));
            r.Spawn("from-hub", 3f, isDefault: true);

            r.Block("Platform", 20f, 26f, 2.5f, 3f, SandboxBuilder.PlatformColor);
            r.Enemy("Crawler_Floor_1", new Vector2(16f, 0.02f));
            r.Enemy("Crawler_Floor_2", new Vector2(31f, 0.02f));
            r.Enemy("Crawler_Platform", new Vector2(23f, 3.02f));
        }

        static void BuildWorldWing(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false);
            r.Door(4f, new RoomTransitionRequest(Hub, "from-world"));
            r.Spawn("from-hub", 4f, isDefault: true);

            // Empty until hazards, platforms and secrets arrive (phases 2 and 5).
            r.Block("Platform_Low", 12f, 17f, 2f, 2.5f, SandboxBuilder.PlatformColor);
            r.Block("Platform_High", 22f, 27f, 4.5f, 5f, SandboxBuilder.PlatformColor);
        }

        static string BuildRoom(string name, float width, SandboxBuilder.SharedAssets shared,
            RoomTransitionChannel channel, Action<RoomBuild> content)
        {
            string path = $"{RoomsFolder}/{name}.unity";
            Scene scene = OpenFreshScene(path, keepCamera: false, keepLight: true);
            channel = EnsureChannel(); // see BuildCoreScene

            var root = new GameObject("Room") { layer = LayerMask.NameToLayer("RoomBounds") };
            var room = root.AddComponent<Room>();
            var bounds = root.AddComponent<BoxCollider2D>();
            bounds.isTrigger = true;
            bounds.offset = new Vector2(width * 0.5f, (RoomHeight - 2f) * 0.5f); // y from -2 to RoomHeight
            bounds.size = new Vector2(width, RoomHeight + 2f);
            room.Bounds = bounds;

            var build = new RoomBuild(room, width, shared, channel);
            content(build);
            room.DefaultSpawn = build.DefaultSpawn;

            EditorSceneManager.SaveScene(scene);
            return path;
        }

        // ---------- Core scene ----------

        static void BuildCoreScene(GameObject playerPrefab, RoomTransitionChannel channel)
        {
            Scene scene = OpenFreshScene(CoreScenePath, keepCamera: true, keepLight: false);
            // Opening a scene unloads assets nothing references, which leaves earlier references stale.
            // SerializedObject stores a stale reference as null, so reload the assets after opening.
            channel = EnsureChannel();
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxBuilder.PlayerPrefabPath);

            Camera cam = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out cam)) break;
            if (cam == null) throw new InvalidOperationException("The scene template has no camera.");
            cam.orthographic = true;
            cam.orthographicSize = 7f;
            cam.backgroundColor = SandboxBuilder.BackgroundColor;
            cam.transform.position = new Vector3(0f, 1.5f, -10f);
            if (!cam.TryGetComponent<CinemachineBrain>(out _)) cam.gameObject.AddComponent<CinemachineBrain>();

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = Vector3.zero;
            var health = player.GetComponent<Health>();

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
            var confiner = cmObject.AddComponent<CinemachineConfiner2D>();

            var game = new GameObject("Game");
            var session = game.AddComponent<GameSession>();
            var sessionSo = new SerializedObject(session);
            sessionSo.FindProperty("defaultRespawn.room").stringValue = Hub;
            sessionSo.FindProperty("defaultRespawn.spawn").stringValue = "start";
            sessionSo.ApplyModifiedPropertiesWithoutUndo();

            var fader = game.AddComponent<ScreenFader>();
            var loader = game.AddComponent<RoomLoader>();
            var loaderSo = new SerializedObject(loader);
            loaderSo.FindProperty("transitions").objectReferenceValue = channel;
            loaderSo.FindProperty("player").objectReferenceValue = player.GetComponent<Rigidbody2D>();
            loaderSo.FindProperty("playerCamera").objectReferenceValue = cmCamera;
            loaderSo.FindProperty("confiner").objectReferenceValue = confiner;
            loaderSo.FindProperty("fader").objectReferenceValue = fader;
            loaderSo.FindProperty("startRoom.room").stringValue = Hub;
            loaderSo.FindProperty("startRoom.spawn").stringValue = "start";
            loaderSo.ApplyModifiedPropertiesWithoutUndo();

            var hud = new GameObject("DebugHud").AddComponent<DebugHud>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("playerHealth").objectReferenceValue = health;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            var menu = new GameObject("DebugMenu").AddComponent<DebugMenu>();
            var menuSo = new SerializedObject(menu);
            menuSo.FindProperty("transitions").objectReferenceValue = channel;
            menuSo.FindProperty("playerHealth").objectReferenceValue = health;
            menuSo.ApplyModifiedPropertiesWithoutUndo();

            EditorSceneManager.SaveScene(scene);
        }

        // ---------- Assets ----------

        static RoomTransitionChannel EnsureChannel()
        {
            var channel = AssetDatabase.LoadAssetAtPath<RoomTransitionChannel>(ChannelPath);
            if (channel != null) return channel;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(ChannelPath));
            channel = ScriptableObject.CreateInstance<RoomTransitionChannel>();
            AssetDatabase.CreateAsset(channel, ChannelPath);
            return channel;
        }

        /// <summary>Adds the interactor and the room respawn hook to the Player prefab if missing.</summary>
        static void AddMissingPlayerRoomParts(RoomTransitionChannel channel)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out PlayerInteractor _))
                    root.AddComponent<PlayerInteractor>().InteractableLayers = LayerMask.GetMask("Interactable");

                if (root.TryGetComponent(out PlayerDamageResponse response) && response.RoomTransitions == null)
                    response.RoomTransitions = channel;

                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Opens the scene (copying the URP 2D template if it doesn't exist) and removes everything but what to keep.</summary>
        static Scene OpenFreshScene(string path, bool keepCamera, bool keepLight)
        {
            if (!File.Exists(path))
            {
                SandboxBuilder.EnsureFolder(Path.GetDirectoryName(path));
                if (!AssetDatabase.CopyAsset(SandboxBuilder.SceneTemplatePath, path))
                    throw new InvalidOperationException("Could not copy " + SandboxBuilder.SceneTemplatePath);
            }

            Scene scene = EditorSceneManager.OpenScene(path, OpenSceneMode.Single);
            foreach (GameObject root in scene.GetRootGameObjects())
            {
                bool keep = (keepCamera && root.TryGetComponent(out Camera _)) || (keepLight && root.TryGetComponent(out Light2D _));
                if (!keep) Object.DestroyImmediate(root);
            }
            if (keepLight) LightingTools.ApplyLightsToAllSortingLayers();
            return scene;
        }

        // ---------- Room building helpers ----------

        enum Side { Left, Right }

        /// <summary>Adds geometry, spawn points, exits, doors and actors to one room.</summary>
        sealed class RoomBuild
        {
            const float ExitOpening = 4f; // height of an open edge, enough for the 1.9-unit player

            public readonly float Width;
            public RoomSpawnPoint DefaultSpawn { get; private set; }

            readonly Room room;
            readonly Transform level;
            readonly Transform actors;
            readonly SandboxBuilder.SharedAssets shared;
            readonly RoomTransitionChannel channel;
            readonly int ground;

            public RoomBuild(Room room, float width, SandboxBuilder.SharedAssets shared, RoomTransitionChannel channel)
            {
                this.room = room;
                Width = width;
                this.shared = shared;
                this.channel = channel;
                ground = LayerMask.NameToLayer("Ground");
                level = new GameObject("Level").transform;
                actors = new GameObject("Actors").transform;
            }

            public void Block(string name, float xMin, float xMax, float yMin, float yMax, Color color) =>
                SandboxBuilder.Block(level, name, xMin, xMax, yMin, yMax, ground, shared.Square, color);

            /// <summary>Floor, ceiling and side walls. An open side has a gap at floor level for an exit.</summary>
            public void Shell(bool leftOpen, bool rightOpen)
            {
                Color c = SandboxBuilder.GroundColor;
                Block("Floor", 0f, Width, -2f, 0f, c);
                Block("Ceiling", 0f, Width, RoomHeight - 1f, RoomHeight, c);
                Block("Wall_Left", 0f, 1f, leftOpen ? ExitOpening : 0f, RoomHeight - 1f, c);
                Block("Wall_Right", Width - 1f, Width, rightOpen ? ExitOpening : 0f, RoomHeight - 1f, c);

                // Invisible stoppers past an open edge, so the player can't walk off the room's end.
                if (leftOpen) Stopper("Stopper_Left", -1f);
                if (rightOpen) Stopper("Stopper_Right", Width);
            }

            void Stopper(string name, float xMin)
            {
                var go = new GameObject(name) { layer = ground };
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3(xMin + 0.5f, ExitOpening * 0.5f, 0f);
                go.AddComponent<BoxCollider2D>().size = new Vector2(1f, ExitOpening);
            }

            public void Exit(Side side, RoomTransitionRequest to)
            {
                float x = side == Side.Left ? 0.25f : Width - 0.25f;
                var go = new GameObject("Exit_" + side + "_to_" + to.Room);
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3(x, ExitOpening * 0.5f, 0f);
                go.AddComponent<RoomExit>().Configure(channel, to, new Vector2(0.5f, ExitOpening), LayerMask.GetMask("Player"));
            }

            public void Door(float x, RoomTransitionRequest to)
            {
                var go = new GameObject("Door_to_" + to.Room) { layer = LayerMask.NameToLayer("Interactable") };
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3(x, 0f, 0f);
                var trigger = go.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(2f, 3f);
                trigger.offset = new Vector2(0f, 1.5f);
                go.AddComponent<Door>().Configure(channel, to);

                var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(go.transform, false);
                sprite.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                sprite.transform.localScale = new Vector3(2f, 3f, 1f);
                sprite.sprite = shared.Square;
                sprite.color = DoorColor;
                sprite.sortingLayerName = "Midground";
                sprite.sortingOrder = -1;
            }

            public void Spawn(string id, float x, bool isDefault = false)
            {
                var go = new GameObject("Spawn_" + id);
                go.transform.SetParent(room.transform, false);
                go.transform.position = new Vector3(x, 0.02f, 0f);
                var spawn = go.AddComponent<RoomSpawnPoint>();
                spawn.Id = id;
                if (isDefault) DefaultSpawn = spawn;
            }

            public void Enemy(string name, Vector2 feet) => SandboxBuilder.PlaceEnemy(shared.Crawler, actors, name, feet);

            /// <summary>A static target with plenty of health for practising attacks. Feet at <paramref name="feet"/>.</summary>
            public void Dummy(string name, Vector2 feet, Vector2 size)
            {
                var go = new GameObject(name) { layer = LayerMask.NameToLayer("Enemy") };
                go.transform.SetParent(actors, false);
                go.transform.position = feet;
                var box = go.AddComponent<BoxCollider2D>();
                box.size = size;
                box.offset = new Vector2(0f, size.y * 0.5f);
                go.AddComponent<Health>().Configure(99, 0f);

                var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(go.transform, false);
                sprite.transform.localPosition = new Vector3(0f, size.y * 0.5f, 0f);
                sprite.transform.localScale = new Vector3(size.x, size.y, 1f);
                sprite.sprite = shared.Square;
                sprite.color = DummyColor;
                sprite.sortingLayerName = "Characters";
                go.AddComponent<HitFlash>();
            }
        }
    }
}
