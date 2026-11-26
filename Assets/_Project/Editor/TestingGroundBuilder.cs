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
        const string RestedChannelPath = Root + "/Settings/Events/Rested.asset";
        const string HealingSettingsPath = Root + "/Settings/Player/PlayerHealingSettings.asset";
        const string DashSettingsPath = Root + "/Settings/Player/PlayerDashSettings.asset";

        public const string Hub = "TestingGround_Hub";
        public const string MovementWing = "TestingGround_Movement";
        public const string CombatWing = "TestingGround_Combat";
        public const string EnemiesWing = "TestingGround_Enemies";
        public const string WorldWing = "TestingGround_World";
        public const string DashRoom = "TestingGround_Dash";

        const float RoomHeight = 16f; // floor top at y = 0, ceiling from 15 to 16
        const float WingWidth = 40f;

        static readonly Color DoorColor = new Color(0.17f, 0.14f, 0.13f);
        static readonly Color DummyColor = new Color(0.82f, 0.72f, 0.45f);
        static readonly Color RestPointColor = new Color(0.55f, 0.8f, 0.9f);
        static readonly Color HazardColor = new Color(0.62f, 0.12f, 0.2f);
        static readonly Color CurrencyColor = new Color(1f, 0.82f, 0.25f);
        static readonly Color PickupColor = new Color(0.45f, 1f, 0.85f);

        [MenuItem("Tools/Shattered Age/Rebuild Testing Ground")]
        public static void Build()
        {
            SandboxBuilder.SharedAssets shared = SandboxBuilder.EnsureSharedAssets();
            RoomTransitionChannel channel = EnsureChannel();
            AddMissingPlayerRoomParts(channel, EnsureRestedChannel(), EnsureHealingSettings(), EnsureDashSettings());
            AddMissingEnemyRoomParts();

            var scenes = new List<string> { CoreScenePath };
            scenes.Add(BuildRoom(Hub, 60f, shared, channel, BuildHub));
            scenes.Add(BuildRoom(MovementWing, WingWidth, shared, channel, BuildMovementWing));
            scenes.Add(BuildRoom(CombatWing, WingWidth, shared, channel, BuildCombatWing));
            scenes.Add(BuildRoom(EnemiesWing, WingWidth, shared, channel, BuildEnemiesWing));
            scenes.Add(BuildRoom(WorldWing, WingWidth, shared, channel, BuildWorldWing));
            scenes.Add(BuildRoom(DashRoom, 52f, shared, channel, BuildDashRoom));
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
            r.RestPoint(30f, "start"); // the default respawn (GameSession) is this spot
            r.Spawn("from-combat", 3f);
            r.Spawn("from-enemies", r.Width - 3f);
            r.Spawn("from-movement", 20f);
            r.Spawn("from-world", 40f);

            r.Block("Ledge_Left", 8f, 13f, 2f, 2.5f, SandboxBuilder.PlatformColor);
            r.Block("Ledge_Right", 47f, 52f, 2f, 2.5f, SandboxBuilder.PlatformColor);
        }

        /// <summary>The ability hub: a door per ability room. Wall jump, double jump and down slam get doors at 16, 22 and 28.</summary>
        static void BuildMovementWing(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false);
            r.Door(4f, new RoomTransitionRequest(Hub, "from-movement"));
            r.Spawn("from-hub", 4f, isDefault: true);

            r.Door(10f, new RoomTransitionRequest(DashRoom, "from-movement"));
            r.Spawn("from-dash", 10f);

            // Ledges for feeling jump height: 1.5 is easy, 3 needs an almost full jump.
            r.Block("Ledge_Top1.5", 31f, 34f, 0f, 1.5f, SandboxBuilder.PlatformColor);
            r.Block("Ledge_Top3", 35f, 38f, 0f, 3f, SandboxBuilder.PlatformColor);
        }

        /// <summary>
        /// Dash: the pickup, then two pits too wide to jump (7 and 8 units; a jump carries about 6) with spikes that
        /// send the player back, then a Crawler to dash through (the dash's invulnerability).
        /// </summary>
        static void BuildDashRoom(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false, (16f, 23f), (29f, 37f));
            r.Door(4f, new RoomTransitionRequest(MovementWing, "from-dash"));
            r.Spawn("from-movement", 4f, isDefault: true);
            r.Pickup(9f, AbilityId.Dash);
            r.Pit(16f, 23f);
            r.Pit(29f, 37f);
            r.Enemy("Crawler_DashThrough", new Vector2(45f, 0.02f));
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
            r.Shell(leftOpen: false, rightOpen: false, (24f, 28f)); // a pit at x = 24..28
            r.Door(4f, new RoomTransitionRequest(Hub, "from-world"));
            r.Spawn("from-hub", 4f, isDefault: true);
            r.Spawn("rest", 9f);
            r.RestPoint(9f, "rest");

            // Hazards send the player back to the last safe ground. Platforms and secrets come in phase 5.
            r.Hazard("Spikes_Floor", 15f, 18f, 0f, 0.5f);
            r.Pit(24f, 28f);
            r.Block("Platform_Past_Pit", 32f, 36f, 2f, 2.5f, SandboxBuilder.PlatformColor);
        }

        static string BuildRoom(string name, float width, SandboxBuilder.SharedAssets shared,
            RoomTransitionChannel channel, Action<RoomBuild> content)
        {
            string path = $"{RoomsFolder}/{name}.unity";
            Scene scene = OpenFreshScene(path, keepCamera: false, keepLight: true);
            channel = EnsureChannel(); // see BuildCoreScene
            shared = ReloadShared();

            var root = new GameObject("Room") { layer = LayerMask.NameToLayer("RoomBounds") };
            var room = root.AddComponent<Room>();
            var bounds = root.AddComponent<BoxCollider2D>();
            bounds.isTrigger = true;
            bounds.offset = new Vector2(width * 0.5f, (RoomHeight - 2f) * 0.5f); // y from -2 to RoomHeight
            bounds.size = new Vector2(width, RoomHeight + 2f);
            room.Bounds = bounds;

            var build = new RoomBuild(name, room, width, shared, channel);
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
            EventChannel rested = EnsureRestedChannel();
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxBuilder.PlayerPrefabPath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(SandboxBuilder.SquareSpritePath);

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
            sessionSo.FindProperty("rested").objectReferenceValue = rested;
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
            hudSo.FindProperty("playerHealing").objectReferenceValue = player.GetComponent<PlayerHealing>();
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // Dropped currency waits here; it lives in Core so it survives room loads.
            var marker = new GameObject("CurrencyMarker");
            var markerSprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
            markerSprite.transform.SetParent(marker.transform, false);
            markerSprite.transform.localPosition = new Vector3(0f, 0.6f, 0f);
            markerSprite.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            markerSprite.transform.localScale = new Vector3(0.55f, 0.55f, 1f);
            markerSprite.sprite = square;
            markerSprite.color = CurrencyColor;
            markerSprite.sortingLayerName = "Effects";
            markerSprite.enabled = false;
            marker.AddComponent<CurrencyMarker>().Configure(markerSprite, LayerMask.GetMask("Player"), loader);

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

        static EventChannel EnsureRestedChannel()
        {
            var rested = AssetDatabase.LoadAssetAtPath<EventChannel>(RestedChannelPath);
            if (rested != null) return rested;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(RestedChannelPath));
            rested = ScriptableObject.CreateInstance<EventChannel>();
            AssetDatabase.CreateAsset(rested, RestedChannelPath);
            return rested;
        }

        static PlayerDashSettings EnsureDashSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerDashSettings>(DashSettingsPath);
            if (settings != null) return settings;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(DashSettingsPath));
            settings = ScriptableObject.CreateInstance<PlayerDashSettings>();
            AssetDatabase.CreateAsset(settings, DashSettingsPath);
            return settings;
        }

        static PlayerHealingSettings EnsureHealingSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerHealingSettings>(HealingSettingsPath);
            if (settings != null) return settings;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(HealingSettingsPath));
            settings = ScriptableObject.CreateInstance<PlayerHealingSettings>();
            AssetDatabase.CreateAsset(settings, HealingSettingsPath);
            return settings;
        }

        /// <summary>The shared assets, loaded fresh (see BuildCoreScene for why).</summary>
        static SandboxBuilder.SharedAssets ReloadShared() => new SandboxBuilder.SharedAssets(
            AssetDatabase.LoadAssetAtPath<Sprite>(SandboxBuilder.SquareSpritePath),
            AssetDatabase.LoadAssetAtPath<GameObject>(SandboxBuilder.PlayerPrefabPath),
            AssetDatabase.LoadAssetAtPath<GameObject>(SandboxBuilder.CrawlerPrefabPath));

        /// <summary>Adds the interactor, healing, safe-ground tracking, abilities, dash and the room respawn hook to the Player prefab if missing.</summary>
        static void AddMissingPlayerRoomParts(RoomTransitionChannel channel, EventChannel rested, PlayerHealingSettings healingSettings,
            PlayerDashSettings dashSettings)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out PlayerInteractor _))
                    root.AddComponent<PlayerInteractor>().InteractableLayers = LayerMask.GetMask("Interactable");

                if (root.TryGetComponent(out PlayerDamageResponse response) && response.RoomTransitions == null)
                    response.RoomTransitions = channel;

                if (!root.TryGetComponent(out PlayerHealing healing)) healing = root.AddComponent<PlayerHealing>();
                if (healing.Settings == null) healing.Settings = healingSettings;
                if (healing.Rested == null) healing.Rested = rested;

                if (!root.TryGetComponent(out PlayerSafeGround _))
                    root.AddComponent<PlayerSafeGround>().HazardLayers = LayerMask.GetMask("Hazard");

                if (!root.TryGetComponent(out PlayerAbilities abilities))
                {
                    // Without a GameSession (the sandbox) every ability is available, so they can be tried there.
                    abilities = root.AddComponent<PlayerAbilities>();
                    foreach (AbilityId ability in Enum.GetValues(typeof(AbilityId))) abilities.SetWithoutSession(ability, true);
                }

                if (!root.TryGetComponent(out PlayerDash dash)) dash = root.AddComponent<PlayerDash>();
                if (dash.Settings == null) dash.Settings = dashSettings;

                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Adds the currency reward and "stay defeated until rest" to the Crawler prefab if missing. Ids are set per placed instance.</summary>
        static void AddMissingEnemyRoomParts()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.CrawlerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out CurrencyReward _)) root.AddComponent<CurrencyReward>();
                if (!root.TryGetComponent(out PersistentId _)) root.AddComponent<PersistentId>();
                if (!root.TryGetComponent(out StayDefeatedUntilRest _)) root.AddComponent<StayDefeatedUntilRest>();
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.CrawlerPrefabPath);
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

            readonly string roomName;
            readonly Dictionary<string, RoomSpawnPoint> spawns = new Dictionary<string, RoomSpawnPoint>();
            readonly Room room;
            readonly Transform level;
            readonly Transform actors;
            readonly SandboxBuilder.SharedAssets shared;
            readonly RoomTransitionChannel channel;
            readonly int ground;

            public RoomBuild(string roomName, Room room, float width, SandboxBuilder.SharedAssets shared, RoomTransitionChannel channel)
            {
                this.roomName = roomName;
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

            /// <summary>
            /// Floor, ceiling and side walls. An open side has a gap at floor level for an exit.
            /// <paramref name="floorGaps"/> are (left, right) holes in the floor, in increasing order.
            /// </summary>
            public void Shell(bool leftOpen, bool rightOpen, params (float left, float right)[] floorGaps)
            {
                Color c = SandboxBuilder.GroundColor;
                float floorStart = 0f;
                int part = 1;
                foreach ((float left, float right) in floorGaps)
                {
                    Block("Floor_" + part++, floorStart, left, -2f, 0f, c);
                    floorStart = right;
                }
                Block(floorGaps.Length == 0 ? "Floor" : "Floor_" + part, floorStart, Width, -2f, 0f, c);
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
                spawns[id] = spawn;
                if (isDefault) DefaultSpawn = spawn;
            }

            /// <summary>A rest point standing at the spawn point <paramref name="spawnId"/> (create the spawn first).</summary>
            public void RestPoint(float x, string spawnId)
            {
                var go = new GameObject("RestPoint") { layer = LayerMask.NameToLayer("Interactable") };
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3(x, 0f, 0f);
                var trigger = go.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(2f, 3f);
                trigger.offset = new Vector2(0f, 1.5f);
                go.AddComponent<RestPoint>().SpawnPoint = spawns[spawnId];

                var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(go.transform, false);
                sprite.transform.localPosition = new Vector3(0f, 1.25f, 0f);
                sprite.transform.localScale = new Vector3(0.8f, 2.5f, 1f);
                sprite.sprite = shared.Square;
                sprite.color = RestPointColor;
                sprite.sortingLayerName = "Midground";
                sprite.sortingOrder = -1;
            }

            /// <summary>Spikes: a trigger on the Hazard layer that hurts the player and sends them back to safe ground.</summary>
            public void Hazard(string name, float xMin, float xMax, float yMin, float yMax)
            {
                var size = new Vector2(xMax - xMin, yMax - yMin);
                var go = new GameObject(name) { layer = LayerMask.NameToLayer("Hazard") };
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);
                var area = go.AddComponent<BoxCollider2D>();
                area.isTrigger = true;
                area.size = size;
                var damage = go.AddComponent<ContactDamage>();
                damage.TargetLayers = LayerMask.GetMask("Player");
                damage.ReturnsToSafeGround = true;

                var sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = shared.Square;
                sprite.drawMode = SpriteDrawMode.Tiled;
                sprite.size = size;
                sprite.color = HazardColor;
                sprite.sortingLayerName = "Midground";
            }

            /// <summary>A pit's bottom with spikes on it, for a floor gap from <paramref name="left"/> to <paramref name="right"/> (see Shell).</summary>
            public void Pit(float left, float right)
            {
                Block($"Pit_Bottom_{left:0}", left, right, -2f, -1.5f, SandboxBuilder.GroundColor);
                Hazard($"Spikes_Pit_{left:0}", left, right, -1.5f, -1f);
            }

            /// <summary>An ability pickup standing on the floor at <paramref name="x"/>.</summary>
            public void Pickup(float x, AbilityId ability)
            {
                var go = new GameObject("Pickup_" + ability);
                go.transform.SetParent(actors, false);
                go.transform.position = new Vector3(x, 0f, 0f);
                var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(go.transform, false);
                sprite.transform.localPosition = new Vector3(0f, 1f, 0f);
                sprite.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                sprite.transform.localScale = new Vector3(0.8f, 0.8f, 1f);
                sprite.sprite = shared.Square;
                sprite.color = PickupColor;
                sprite.sortingLayerName = "Effects";
                go.AddComponent<AbilityPickup>().Configure(ability, sprite, LayerMask.GetMask("Player"));
            }

            /// <summary>A Crawler with a stable id ("&lt;room&gt;/&lt;name&gt;") so it stays defeated until the player rests.</summary>
            public void Enemy(string name, Vector2 feet)
            {
                GameObject enemy = SandboxBuilder.PlaceEnemy(shared.Crawler, actors, name, feet);
                if (!enemy.TryGetComponent(out PersistentId id)) return;
                var so = new SerializedObject(id); // records a proper prefab-instance override
                so.FindProperty("id").stringValue = roomName + "/" + name;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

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
