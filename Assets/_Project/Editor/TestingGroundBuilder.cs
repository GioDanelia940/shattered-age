using System;
using System.Collections.Generic;
using System.IO;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.DebugTools;
using ShatteredAge.Enemies;
using ShatteredAge.Player;
using ShatteredAge.UI;
using ShatteredAge.World;
using Unity.Cinemachine;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.UIElements;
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
        const string SlamSettingsPath = Root + "/Settings/Player/PlayerDownSlamSettings.asset";
        const string GuardSettingsPath = Root + "/Settings/Player/PlayerGuardSettings.asset";
        const string RangedSettingsPath = Root + "/Settings/Player/PlayerRangedSettings.asset";
        const string PlayerShotPrefabPath = Root + "/Prefabs/Combat/PlayerShot.prefab";
        const string ChargerPrefabPath = Root + "/Prefabs/Enemies/Charger.prefab";
        const string ShooterPrefabPath = Root + "/Prefabs/Enemies/Shooter.prefab";
        const string ArmouredPrefabPath = Root + "/Prefabs/Enemies/Armoured.prefab";
        const string FlyerPrefabPath = Root + "/Prefabs/Enemies/Flyer.prefab";
        const string HeroArtFolder = Root + "/Art/Characters/Hero";
        const string HeroManifestPath = HeroArtFolder + "/Hero.clips.json";
        const string HeroIdleFramePath = HeroArtFolder + "/Frames/idle/idle_00.png";

        /// <summary>Native resolution and pixels per unit (D17): 15 units of view height at 48 px per unit.</summary>
        const int NativeWidth = 1280;
        const int NativeHeight = 720;
        const string EnemyShotPrefabPath = Root + "/Prefabs/Combat/EnemyShot.prefab";
        const string WeaponsFolder = Root + "/Settings/Player/Weapons";
        const string RestMenuRequestedPath = Root + "/Settings/Events/RestMenuRequested.asset";
        const string MenuOpenPath = Root + "/Settings/Events/MenuOpen.asset";
        const string WeaponChosenPath = Root + "/Settings/Events/WeaponChosen.asset";
        const string ThemePath = Root + "/UI/Theme/ShatteredAgeTheme.tss";
        const string PanelSettingsPath = Root + "/UI/PanelSettings.asset";
        const string RestMenuUxmlPath = Root + "/UI/RestMenu/RestMenu.uxml";

        public const string Hub = "TestingGround_Hub";
        public const string MovementWing = "TestingGround_Movement";
        public const string CombatWing = "TestingGround_Combat";
        public const string EnemiesWing = "TestingGround_Enemies";
        public const string WorldWing = "TestingGround_World";
        public const string DashRoom = "TestingGround_Dash";
        public const string WallJumpRoom = "TestingGround_WallJump";
        public const string DoubleJumpRoom = "TestingGround_DoubleJump";
        public const string DownSlamRoom = "TestingGround_DownSlam";

        const float RoomHeight = 16f; // default: floor top at y = 0, ceiling from 15 to 16
        const float WingWidth = 40f;

        static readonly Color DoorColor = new Color(0.17f, 0.14f, 0.13f);
        static readonly Color DummyColor = new Color(0.82f, 0.72f, 0.45f);
        static readonly Color RestPointColor = new Color(0.55f, 0.8f, 0.9f);
        static readonly Color HazardColor = new Color(0.62f, 0.12f, 0.2f);
        static readonly Color CurrencyColor = new Color(1f, 0.82f, 0.25f);
        static readonly Color PickupColor = new Color(0.45f, 1f, 0.85f);
        static readonly Color WeakFloorColor = new Color(0.58f, 0.5f, 0.4f);
        static readonly Color MovingPlatformColor = new Color(0.5f, 0.68f, 0.8f);
        static readonly Color PlatformPathColor = new Color(0.2f, 0.23f, 0.3f);
        static readonly Color CrumblingColor = new Color(0.76f, 0.63f, 0.46f);
        static readonly Color CrackColor = new Color(0.42f, 0.33f, 0.24f);
        static readonly Color ChargerColor = new Color(0.62f, 0.36f, 0.86f);
        static readonly Color TelegraphColor = new Color(1f, 0.9f, 0.2f);
        static readonly Color ShooterColor = new Color(0.3f, 0.72f, 0.5f);
        static readonly Color ArmouredColor = new Color(0.45f, 0.5f, 0.6f);
        static readonly Color ArmourPlateColor = new Color(0.25f, 0.28f, 0.34f);
        static readonly Color FlyerColor = new Color(0.92f, 0.42f, 0.72f);
        static readonly Color FlyerWingColor = new Color(0.62f, 0.24f, 0.5f);
        static readonly Color EnemyShotColor = new Color(1f, 0.45f, 0.2f);
        static readonly Color PlayerShotColor = new Color(0.45f, 0.95f, 1f);
        static readonly Color WeaponColor = new Color(0.85f, 0.88f, 0.94f);
        static readonly Color WeaponRackColor = new Color(0.3f, 0.22f, 0.16f);

        [MenuItem("Tools/Shattered Age/Rebuild Testing Ground")]
        public static void Build()
        {
            SandboxBuilder.SharedAssets shared = SandboxBuilder.EnsureSharedAssets();
            RoomTransitionChannel channel = EnsureChannel();
            AddMissingPlayerRoomParts(channel, EnsureRestedChannel(), EnsureHealingSettings(), EnsureDashSettings(), EnsureSlamSettings(),
                EnsureGuardSettings(), shared.Square);
            AddMissingPlayerRanged(EnsureRangedSettings(), EnsurePlayerShotPrefab(shared.Square));
            EnsureAsset<EventChannel>(RestMenuRequestedPath);
            EnsureAsset<WeaponChannel>(WeaponChosenPath);
            AddMissingPlayerWeapons(EnsureWeapons(), EnsureAsset<BoolEventChannel>(MenuOpenPath));
            AddMissingPlayerArt();
            AddMissingEnemyRoomParts();
            EnsureChargerPrefab(shared.Square);
            EnsureShooterPrefab(shared.Square, EnsureEnemyShotPrefab(shared.Square));
            EnsureAttacksHitShots();
            EnsureArmouredPrefab(shared.Square);
            EnsureFlyerPrefab(shared.Square);

            var scenes = new List<string> { CoreScenePath };
            scenes.Add(BuildRoom(Hub, 60f, shared, channel, BuildHub));
            scenes.Add(BuildRoom(MovementWing, WingWidth, shared, channel, BuildMovementWing));
            scenes.Add(BuildRoom(CombatWing, WingWidth, shared, channel, BuildCombatWing));
            scenes.Add(BuildRoom(EnemiesWing, WingWidth, shared, channel, BuildEnemiesWing));
            scenes.Add(BuildRoom(WorldWing, WingWidth, shared, channel, BuildWorldWing));
            scenes.Add(BuildRoom(DashRoom, 52f, shared, channel, BuildDashRoom));
            scenes.Add(BuildRoom(WallJumpRoom, 34f, shared, channel, BuildWallJumpRoom, height: 30f));
            scenes.Add(BuildRoom(DoubleJumpRoom, 40f, shared, channel, BuildDoubleJumpRoom));
            scenes.Add(BuildRoom(DownSlamRoom, 36f, shared, channel, BuildDownSlamRoom));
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
            r.Door(16f, new RoomTransitionRequest(WallJumpRoom, "from-movement"));
            r.Spawn("from-walljump", 16f);
            r.Door(22f, new RoomTransitionRequest(DoubleJumpRoom, "from-movement"));
            r.Spawn("from-doublejump", 22f);
            r.Door(28f, new RoomTransitionRequest(DownSlamRoom, "from-movement"));
            r.Spawn("from-downslam", 28f);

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

            // Weapons (docs/design/weapons.md): walk past the rack to take all three, then rest to choose one.
            r.Spawn("rest", 34f);
            r.RestPoint(34f, "rest");
            r.Decor("Weapon_Rack", 27.2f, 31.8f, 0.8f, 2.6f, WeaponRackColor);
            r.WeaponPickup(28f, WeaponId.Greatsword);
            r.WeaponPickup(29.5f, WeaponId.TwinDaggers);
            r.WeaponPickup(31f, WeaponId.Spear);
            r.Hazard("Spikes_SpearBounce", 20.5f, 23.5f, 0f, 0.5f); // the spear's down thrust bounces off them

            r.Dummy("Dummy_Floor_1", new Vector2(12f, 0f), new Vector2(1f, 2f));
            r.Dummy("Dummy_Floor_2", new Vector2(18f, 0f), new Vector2(1f, 2f));
            r.Dummy("Dummy_High", new Vector2(26f, 2.2f), new Vector2(1f, 1f)); // in reach of the up attack
            r.Armoured("Armoured_1", new Vector2(6f, 0.02f)); // front blocks normal hits: charge, hit from behind or from above
        }

        static void BuildEnemiesWing(RoomBuild r)
        {
            r.Shell(leftOpen: true, rightOpen: false);
            r.Exit(Side.Left, new RoomTransitionRequest(Hub, "from-enemies"));
            r.Spawn("from-hub", 3f, isDefault: true);

            r.Block("Platform", 20f, 26f, 2.5f, 3f, SandboxBuilder.PlatformColor);
            r.Charger("Charger_Floor", new Vector2(9f, 0.02f));
            r.Enemy("Crawler_Floor_1", new Vector2(16f, 0.02f));
            r.Enemy("Crawler_Floor_2", new Vector2(31f, 0.02f));
            r.Enemy("Crawler_Platform", new Vector2(23f, 3.02f));
            r.Shooter("Shooter_FarEnd", new Vector2(36.5f, 0.02f));
            r.Flyer("Flyer_OverPlatform", new Vector2(27f, 7f)); // hovers above the platform; jump from it to hit it
        }

        /// <summary>
        /// Wall jump: a shaft 3 units wide and about 24 tall, entered through a gap at the bottom of its left wall.
        /// Zigzagging up it is the fast way to the top ledge, which has a rest point. The room's own left wall is a
        /// single-wall climb (slower, steer back after each kick) to a ledge at 18. Dropping back down the shaft
        /// leads to the door, so nothing can trap the player.
        /// </summary>
        static void BuildWallJumpRoom(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false);
            r.Door(4f, new RoomTransitionRequest(MovementWing, "from-walljump"));
            r.Spawn("from-movement", 4f, isDefault: true);
            r.Pickup(8f, AbilityId.WallJump);

            r.Block("Ledge_SingleWallClimb", 1f, 5f, 18f, 18.5f, SandboxBuilder.PlatformColor);
            r.Block("Shaft_LeftWall", 13f, 14f, 3f, 27f, SandboxBuilder.PlatformColor); // gap below it is the way in
            r.Block("Upper_Block", 17f, 33f, 0f, 24f, SandboxBuilder.GroundColor);     // its left face is the shaft's right wall
            r.Spawn("top", 28f, 24f);
            r.RestPoint(28f, "top", 24f);
        }

        /// <summary>
        /// Double jump: a step 5 units tall (one jump reaches about 3, two about 6), then a platform at 9 that only a
        /// double jump from the step reaches. The way back is over the same step.
        /// </summary>
        static void BuildDoubleJumpRoom(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false);
            r.Door(4f, new RoomTransitionRequest(MovementWing, "from-doublejump"));
            r.Spawn("from-movement", 4f, isDefault: true);
            r.Pickup(8f, AbilityId.DoubleJump);

            r.Block("Step_Top5", 14f, 24f, 0f, 5f, SandboxBuilder.GroundColor);
            r.Block("Platform_Top9", 30f, 35f, 8.5f, 9f, SandboxBuilder.PlatformColor);
        }

        /// <summary>
        /// Down slam: steps up to a deck (top 5) over a closed chamber. Part of the deck is a weak floor that only the
        /// slam breaks (it stays broken). Inside the chamber is a Crawler, and a step under the hole is the way back up.
        /// </summary>
        static void BuildDownSlamRoom(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false);
            r.Door(4f, new RoomTransitionRequest(MovementWing, "from-downslam"));
            r.Spawn("from-movement", 4f, isDefault: true);
            r.Pickup(8f, AbilityId.DownSlam);

            r.Block("Step_Top2.5", 12f, 15f, 0f, 2.5f, SandboxBuilder.PlatformColor);
            r.Block("Chamber_LeftWall", 18f, 19f, 0f, 4.5f, SandboxBuilder.GroundColor);
            r.Block("Deck_Left", 18f, 23f, 4.5f, 5f, SandboxBuilder.GroundColor);
            r.WeakFloor("Deck_Weak", 23f, 29f, 4.5f, 5f);
            r.Block("Deck_Right", 29f, 35f, 4.5f, 5f, SandboxBuilder.GroundColor);
            r.Block("Chamber_StepUnderHole", 25f, 27f, 0f, 2.5f, SandboxBuilder.PlatformColor);
            r.Enemy("Crawler_Chamber", new Vector2(32f, 0.02f));
        }

        /// <summary>
        /// World elements: a rest point, hazards, and platforms (docs/design/world-elements.md). Crumbling stepping
        /// stones climb over the floor spikes to a ledge. An 8-unit pit (wider than a jump) is crossed on a moving
        /// platform. At the far end a lift rises out of a spiked shaft to a high ledge; nothing can stand under it.
        /// Secrets come later.
        /// </summary>
        static void BuildWorldWing(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false, (22f, 30f), (36.5f, 39f));
            r.Door(4f, new RoomTransitionRequest(Hub, "from-world"));
            r.Spawn("from-hub", 4f, isDefault: true);
            r.Spawn("rest", 9f);
            r.RestPoint(9f, "rest");

            // Hazards send the player back to the last safe ground (never a platform that moves or crumbles).
            r.Hazard("Spikes_Floor", 15f, 18f, 0f, 0.5f);
            r.CrumblingPlatform("Crumble_1", 11f, 13.5f, 2f, 2.5f);
            r.CrumblingPlatform("Crumble_2", 15f, 17.5f, 4f, 4.5f);
            r.Block("Ledge_After_Crumble", 19.5f, 22f, 6f, 6.5f, SandboxBuilder.PlatformColor);

            r.Pit(22f, 30f);
            r.MovingPlatform("Ferry", 22.05f, 24.55f, -0.5f, 0f, new Vector2(5.4f, 0f)); // flush with the floor, edge to edge
            r.Block("Platform_Past_Pit", 32f, 36f, 2f, 2.5f, SandboxBuilder.PlatformColor);

            r.Pit(36.5f, 39f);
            r.MovingPlatform("Lift", 36.55f, 38.95f, -0.5f, 0f, new Vector2(0f, 7.5f));
            r.Block("Ledge_Lift_Top", 31f, 36f, 7f, 7.5f, SandboxBuilder.PlatformColor); // clear of the shaft, so a rider can't catch on it
        }

        static string BuildRoom(string name, float width, SandboxBuilder.SharedAssets shared,
            RoomTransitionChannel channel, Action<RoomBuild> content, float height = RoomHeight)
        {
            string path = $"{RoomsFolder}/{name}.unity";
            Scene scene = OpenFreshScene(path, keepCamera: false, keepLight: true);
            channel = EnsureChannel(); // see BuildCoreScene
            shared = ReloadShared();

            var root = new GameObject("Room") { layer = LayerMask.NameToLayer("RoomBounds") };
            var room = root.AddComponent<Room>();
            var bounds = root.AddComponent<BoxCollider2D>();
            bounds.isTrigger = true;
            bounds.offset = new Vector2(width * 0.5f, (height - 2f) * 0.5f); // y from -2 to height
            bounds.size = new Vector2(width, height + 2f);
            room.Bounds = bounds;

            var build = new RoomBuild(name, room, width, height, shared, channel);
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
            var menuOpen = EnsureAsset<BoolEventChannel>(MenuOpenPath);
            var restMenuRequested = EnsureAsset<EventChannel>(RestMenuRequestedPath);
            var weaponChosen = EnsureAsset<WeaponChannel>(WeaponChosenPath);
            PanelSettings panelSettings = EnsurePanelSettings();
            var restMenuUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(RestMenuUxmlPath);
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxBuilder.PlayerPrefabPath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(SandboxBuilder.SquareSpritePath);

            Camera cam = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out cam)) break;
            if (cam == null) throw new InvalidOperationException("The scene template has no camera.");
            cam.orthographic = true;
            float orthoSize = NativeHeight / (2f * PixelArtImporter.PixelsPerUnit); // 7.5: 15 units of view height (D17)
            cam.orthographicSize = orthoSize;
            cam.backgroundColor = SandboxBuilder.BackgroundColor;
            cam.transform.position = new Vector3(0f, 1.5f, -10f);
            if (!cam.TryGetComponent<CinemachineBrain>(out _)) cam.gameObject.AddComponent<CinemachineBrain>();

            // Pixel-perfect output (D17): render at 1280x720, scale up by whole pixels, and smooth only the last
            // step to sizes that aren't a whole multiple (1080p), with URP's RetroAA filter (its default).
            if (!cam.TryGetComponent(out PixelPerfectCamera pixelPerfect)) pixelPerfect = cam.gameObject.AddComponent<PixelPerfectCamera>();
            pixelPerfect.assetsPPU = PixelArtImporter.PixelsPerUnit;
            pixelPerfect.refResolutionX = NativeWidth;
            pixelPerfect.refResolutionY = NativeHeight;
            pixelPerfect.gridSnapping = PixelPerfectCamera.GridSnapping.UpscaleRenderTexture;
            pixelPerfect.cropFrame = PixelPerfectCamera.CropFrame.StretchFill;

            var player = (GameObject)PrefabUtility.InstantiatePrefab(playerPrefab, scene);
            player.transform.position = Vector3.zero;
            var health = player.GetComponent<Health>();

            var cmObject = new GameObject("CM Player Camera");
            cmObject.transform.position = new Vector3(0f, 1.5f, -10f);
            var cmCamera = cmObject.AddComponent<CinemachineCamera>();
            cmCamera.Follow = player.transform;
            LensSettings lens = LensSettings.Default;
            lens.OrthographicSize = orthoSize;
            cmCamera.Lens = lens;
            var composer = cmObject.AddComponent<CinemachinePositionComposer>();
            composer.CameraDistance = 10f;
            composer.TargetOffset = new Vector3(0f, 1.5f, 0f);
            composer.Damping = new Vector3(0.5f, 0.35f, 0f);
            var confiner = cmObject.AddComponent<CinemachineConfiner2D>();
            cmObject.AddComponent<CinemachinePixelPerfect>();

            var game = new GameObject("Game");
            var session = game.AddComponent<GameSession>();
            var sessionSo = new SerializedObject(session);
            sessionSo.FindProperty("defaultRespawn.room").stringValue = Hub;
            sessionSo.FindProperty("defaultRespawn.spawn").stringValue = "start";
            sessionSo.FindProperty("rested").objectReferenceValue = rested;
            sessionSo.FindProperty("weaponChosen").objectReferenceValue = weaponChosen;
            sessionSo.ApplyModifiedPropertiesWithoutUndo();
            var pause = game.AddComponent<MenuPause>();
            var pauseSo = new SerializedObject(pause);
            pauseSo.FindProperty("menuOpen").objectReferenceValue = menuOpen;
            pauseSo.ApplyModifiedPropertiesWithoutUndo();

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
            hudSo.FindProperty("playerRanged").objectReferenceValue = player.GetComponent<PlayerRanged>();
            hudSo.FindProperty("playerWeapons").objectReferenceValue = player.GetComponent<PlayerWeapons>();
            hudSo.FindProperty("menuOpen").objectReferenceValue = menuOpen;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // The rest menu (D14): a UI Toolkit document, and the reader for the UI action map.
            var restMenuObject = new GameObject("RestMenu");
            var document = restMenuObject.AddComponent<UIDocument>();
            document.panelSettings = panelSettings;
            document.visualTreeAsset = restMenuUxml;
            var restMenu = restMenuObject.AddComponent<RestMenu>();
            var restMenuSo = new SerializedObject(restMenu);
            restMenuSo.FindProperty("document").objectReferenceValue = document;
            restMenuSo.FindProperty("openRequested").objectReferenceValue = restMenuRequested;
            restMenuSo.FindProperty("menuOpen").objectReferenceValue = menuOpen;
            restMenuSo.FindProperty("weaponChosen").objectReferenceValue = weaponChosen;
            restMenuSo.FindProperty("playerWeapons").objectReferenceValue = player.GetComponent<PlayerWeapons>();
            restMenuSo.ApplyModifiedPropertiesWithoutUndo();
            var menuReader = restMenuObject.AddComponent<MenuInputReader>();
            var menuReaderSo = new SerializedObject(menuReader);
            menuReaderSo.FindProperty("restMenu").objectReferenceValue = restMenu;
            menuReaderSo.ApplyModifiedPropertiesWithoutUndo();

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

        /// <summary>Loads the asset at <paramref name="path"/>, creating it if missing.</summary>
        static T EnsureAsset<T>(string path) where T : ScriptableObject
        {
            var asset = AssetDatabase.LoadAssetAtPath<T>(path);
            if (asset != null) return asset;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(path));
            asset = ScriptableObject.CreateInstance<T>();
            AssetDatabase.CreateAsset(asset, path);
            return asset;
        }

        /// <summary>
        /// One asset per weapon, in <see cref="WeaponId"/> order (D13), created from <see cref="WeaponPresets"/> if
        /// missing and kept (tuned) otherwise. The sword and shield is the sandbox's combat asset.
        /// </summary>
        static List<WeaponDefinition> EnsureWeapons()
        {
            var weapons = new List<WeaponDefinition>();
            foreach (WeaponId id in Enum.GetValues(typeof(WeaponId)))
            {
                if (id == WeaponId.SwordAndShield)
                {
                    weapons.Add(SandboxBuilder.EnsureCombatSettings());
                    continue;
                }
                string path = $"{WeaponsFolder}/{id}.asset";
                var weapon = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(path);
                if (weapon == null)
                {
                    SandboxBuilder.EnsureFolder(WeaponsFolder);
                    weapon = WeaponPresets.Create(id, SandboxBuilder.WeaponTargetLayers, SandboxBuilder.WeaponBounceLayers);
                    AssetDatabase.CreateAsset(weapon, path);
                }
                weapons.Add(weapon);
            }
            return weapons;
        }

        /// <summary>Gives the Player prefab its weapon catalog, and the menu channel for its input reader.</summary>
        /// <summary>
        /// Gives the Player prefab the hero's art (D16): her animation clips and controller from the frames that
        /// tools/art/build_character_frames.py wrote, a Sprite with an Animator under the visual, and PlayerAnimator to
        /// pick the clip. The placeholder capsule and eye are switched off, and HitFlash flashes the hero sprite.
        /// Skipped if the frames haven't been built.
        /// </summary>
        static void AddMissingPlayerArt()
        {
            AnimatorController controller = CharacterAnimationBuilder.Build(HeroManifestPath, HeroArtFolder + "/Animations", "Hero");
            if (controller == null) return;
            var idle = AssetDatabase.LoadAssetAtPath<Sprite>(HeroIdleFramePath);

            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                Transform visual = root.transform.Find("Visual");
                Transform heroSprite = visual.Find("Sprite");
                if (heroSprite == null)
                {
                    heroSprite = new GameObject("Sprite").transform;
                    heroSprite.SetParent(visual, false);
                }
                if (!heroSprite.TryGetComponent(out SpriteRenderer renderer)) renderer = heroSprite.gameObject.AddComponent<SpriteRenderer>();
                renderer.sprite = idle;
                renderer.sortingLayerName = "Characters";
                if (!heroSprite.TryGetComponent(out Animator animator)) animator = heroSprite.gameObject.AddComponent<Animator>();
                animator.runtimeAnimatorController = controller;

                foreach (string placeholder in new[] { "Body", "FacingMarker" })
                {
                    Transform part = visual.Find(placeholder);
                    if (part != null) part.gameObject.SetActive(false);
                }

                if (root.TryGetComponent(out HitFlash flash))
                {
                    var flashSo = new SerializedObject(flash);
                    SerializedProperty renderers = flashSo.FindProperty("renderers");
                    renderers.arraySize = 1;
                    renderers.GetArrayElementAtIndex(0).objectReferenceValue = renderer;
                    flashSo.ApplyModifiedPropertiesWithoutUndo();
                }

                if (!root.TryGetComponent(out PlayerAnimator view)) view = root.AddComponent<PlayerAnimator>();
                view.Animator = animator;
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static void AddMissingPlayerWeapons(List<WeaponDefinition> weapons, BoolEventChannel menuOpen)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out PlayerWeapons playerWeapons)) playerWeapons = root.AddComponent<PlayerWeapons>();
                var so = new SerializedObject(playerWeapons);
                SerializedProperty catalog = so.FindProperty("catalog");
                catalog.arraySize = weapons.Count;
                for (int i = 0; i < weapons.Count; i++)
                    catalog.GetArrayElementAtIndex(i).objectReferenceValue = weapons[i];
                so.ApplyModifiedPropertiesWithoutUndo();
                if (root.TryGetComponent(out PlayerInputReader reader) && reader.MenuOpenChannel == null)
                    reader.MenuOpenChannel = menuOpen;
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>The one PanelSettings for menus (D14): our theme, scaled from 1920x1080. Kept if it exists.</summary>
        static PanelSettings EnsurePanelSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PanelSettings>(PanelSettingsPath);
            if (settings != null) return settings;
            var theme = AssetDatabase.LoadAssetAtPath<ThemeStyleSheet>(ThemePath);
            if (theme == null) throw new InvalidOperationException("Missing UI theme at " + ThemePath);
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(PanelSettingsPath));
            settings = ScriptableObject.CreateInstance<PanelSettings>();
            settings.themeStyleSheet = theme;
            settings.scaleMode = PanelScaleMode.ScaleWithScreenSize;
            settings.referenceResolution = new Vector2Int(1920, 1080);
            settings.screenMatchMode = PanelScreenMatchMode.MatchWidthOrHeight;
            AssetDatabase.CreateAsset(settings, PanelSettingsPath);
            return settings;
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

        static PlayerRangedSettings EnsureRangedSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerRangedSettings>(RangedSettingsPath);
            if (settings != null) return settings;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(RangedSettingsPath));
            settings = ScriptableObject.CreateInstance<PlayerRangedSettings>();
            settings.targetLayers = LayerMask.GetMask("Enemy");
            settings.blockingLayers = LayerMask.GetMask("Ground");
            AssetDatabase.CreateAsset(settings, RangedSettingsPath);
            return settings;
        }

        /// <summary>The player's shot: a trigger on PlayerHitbox, 0.75 s lifetime (about 12 units at 16 units/s). Kept if it exists.</summary>
        static Projectile EnsurePlayerShotPrefab(Sprite square)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(PlayerShotPrefabPath);
            if (existing != null) return existing.GetComponent<Projectile>();

            var root = new GameObject("PlayerShot") { layer = LayerMask.NameToLayer("PlayerHitbox") };
            root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var circle = root.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.25f;
            root.AddComponent<Health>().Configure(1, 0f);
            root.AddComponent<Projectile>().Configure(1, 0.75f);
            var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(root.transform, false);
            sprite.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            sprite.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
            sprite.sprite = square;
            sprite.color = PlayerShotColor;
            sprite.sortingLayerName = "Effects";

            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(PlayerShotPrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, PlayerShotPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Projectile>();
        }

        /// <summary>Adds the ranged attack to the Player prefab if missing.</summary>
        static void AddMissingPlayerRanged(PlayerRangedSettings settings, Projectile shot)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out PlayerRanged ranged)) ranged = root.AddComponent<PlayerRanged>();
                if (ranged.Settings == null) ranged.Settings = settings;
                if (ranged.ShotPrefab == null) ranged.ShotPrefab = shot;
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        static PlayerGuardSettings EnsureGuardSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerGuardSettings>(GuardSettingsPath);
            if (settings != null) return settings;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(GuardSettingsPath));
            settings = ScriptableObject.CreateInstance<PlayerGuardSettings>();
            AssetDatabase.CreateAsset(settings, GuardSettingsPath);
            return settings;
        }

        static PlayerDownSlamSettings EnsureSlamSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerDownSlamSettings>(SlamSettingsPath);
            if (settings != null) return settings;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(SlamSettingsPath));
            settings = ScriptableObject.CreateInstance<PlayerDownSlamSettings>();
            settings.targetLayers = LayerMask.GetMask("Enemy", "Ground"); // Ground for weak floors
            AssetDatabase.CreateAsset(settings, SlamSettingsPath);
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
            PlayerDashSettings dashSettings, PlayerDownSlamSettings slamSettings, PlayerGuardSettings guardSettings, Sprite square)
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

                if (!root.TryGetComponent(out PlayerDownSlam slam)) slam = root.AddComponent<PlayerDownSlam>();
                if (slam.Settings == null) slam.Settings = slamSettings;

                if (!root.TryGetComponent(out PlayerGuard guard))
                {
                    guard = root.AddComponent<PlayerGuard>();
                    // A shield bar in front of the player (under Visual, so it mirrors with facing).
                    var shield = new GameObject("GuardVisual").AddComponent<SpriteRenderer>();
                    shield.transform.SetParent(root.transform.Find("Visual"), false);
                    shield.transform.localPosition = new Vector3(0.55f, 1f, 0f);
                    shield.transform.localScale = new Vector3(0.15f, 1.5f, 1f);
                    shield.sprite = square;
                    shield.sortingLayerName = "Effects";
                    shield.enabled = false;
                    var guardSo = new SerializedObject(guard);
                    guardSo.FindProperty("guardVisual").objectReferenceValue = shield;
                    guardSo.ApplyModifiedPropertiesWithoutUndo();
                }
                if (guard.Settings == null) guard.Settings = guardSettings;

                // A glow behind the player while charging the heavy attack.
                if (root.TryGetComponent(out PlayerCombat combat))
                {
                    var combatSo = new SerializedObject(combat);
                    SerializedProperty glowProperty = combatSo.FindProperty("chargeVisual");
                    if (glowProperty.objectReferenceValue == null)
                    {
                        var glow = new GameObject("ChargeGlow").AddComponent<SpriteRenderer>();
                        glow.transform.SetParent(root.transform, false);
                        glow.transform.localPosition = new Vector3(0f, 1f, 0f);
                        glow.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
                        glow.sprite = square;
                        glow.color = new Color(1f, 0.85f, 0.35f, 0.3f);
                        glow.sortingLayerName = "Characters";
                        glow.sortingOrder = -1;
                        glow.enabled = false;
                        glowProperty.objectReferenceValue = glow;
                        combatSo.ApplyModifiedPropertiesWithoutUndo();
                    }
                }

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

        /// <summary>
        /// The Charger (docs/design/enemies.md): a walker with a telegraphed lunge. Placeholder art: a purple body and a
        /// yellow marker over its head during the windup. Kept if it exists; delete it to regenerate.
        /// </summary>
        static GameObject EnsureChargerPrefab(Sprite square)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(ChargerPrefabPath);
            if (existing != null) return existing;

            var root = new GameObject("Charger") { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 4f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.4f, 1f);
            box.offset = new Vector2(0f, 0.5f); // pivot at the feet
            root.AddComponent<Health>().Configure(4, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var bodySprite = new GameObject("Body").AddComponent<SpriteRenderer>();
            bodySprite.transform.SetParent(visual, false);
            bodySprite.transform.localPosition = new Vector3(0f, 0.5f, 0f);
            bodySprite.transform.localScale = new Vector3(1.4f, 1f, 1f);
            bodySprite.sprite = square;
            bodySprite.color = ChargerColor;
            bodySprite.sortingLayerName = "Characters";
            var eye = new GameObject("FacingMarker").AddComponent<SpriteRenderer>();
            eye.transform.SetParent(visual, false);
            eye.transform.localPosition = new Vector3(0.5f, 0.72f, 0f);
            eye.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
            eye.sprite = square;
            eye.color = new Color(0.12f, 0.1f, 0.1f);
            eye.sortingLayerName = "Characters";
            eye.sortingOrder = 1;

            var telegraph = new GameObject("Telegraph").AddComponent<SpriteRenderer>();
            telegraph.transform.SetParent(root.transform, false);
            telegraph.transform.localPosition = new Vector3(0f, 1.6f, 0f);
            telegraph.transform.localScale = new Vector3(0.25f, 0.55f, 1f);
            telegraph.sprite = square;
            telegraph.color = TelegraphColor;
            telegraph.sortingLayerName = "Effects";
            telegraph.gameObject.SetActive(false);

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
            root.AddComponent<Lunger>().Configure(LayerMask.GetMask("Player"), LayerMask.GetMask("Ground"), telegraph.gameObject);
            root.AddComponent<CurrencyReward>().Amount = 20;
            root.AddComponent<PersistentId>();
            root.AddComponent<StayDefeatedUntilRest>();

            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(ChargerPrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, ChargerPrefabPath);
            Object.DestroyImmediate(root);
            return prefab;
        }

        /// <summary>
        /// The Flyer (docs/design/enemies.md): hovers above the player and dives. Placeholder art: a pink body with
        /// darker wings, and a yellow marker over it during the windup. The pivot is its centre: it has no feet. Kept
        /// if it exists; delete it to regenerate.
        /// </summary>
        static void EnsureFlyerPrefab(Sprite square)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(FlyerPrefabPath) != null) return;

            var root = new GameObject("Flyer") { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 0f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.1f, 0.8f);
            root.AddComponent<Health>().Configure(2, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var bodySprite = new GameObject("Body").AddComponent<SpriteRenderer>();
            bodySprite.transform.SetParent(visual, false);
            bodySprite.transform.localScale = new Vector3(1.1f, 0.8f, 1f);
            bodySprite.sprite = square;
            bodySprite.color = FlyerColor;
            bodySprite.sortingLayerName = "Characters";
            foreach (float side in new[] { -1f, 1f })
            {
                var wing = new GameObject(side < 0f ? "Wing_Back" : "Wing_Front").AddComponent<SpriteRenderer>();
                wing.transform.SetParent(visual, false);
                wing.transform.localPosition = new Vector3(side * 0.5f, 0.45f, 0f);
                wing.transform.localRotation = Quaternion.Euler(0f, 0f, side * -30f);
                wing.transform.localScale = new Vector3(0.7f, 0.22f, 1f);
                wing.sprite = square;
                wing.color = FlyerWingColor;
                wing.sortingLayerName = "Characters";
                wing.sortingOrder = -1;
            }
            var eye = new GameObject("FacingMarker").AddComponent<SpriteRenderer>();
            eye.transform.SetParent(visual, false);
            eye.transform.localPosition = new Vector3(0.36f, 0.1f, 0f);
            eye.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
            eye.sprite = square;
            eye.color = new Color(0.12f, 0.1f, 0.1f);
            eye.sortingLayerName = "Characters";
            eye.sortingOrder = 1;

            var telegraph = new GameObject("Telegraph").AddComponent<SpriteRenderer>();
            telegraph.transform.SetParent(root.transform, false);
            telegraph.transform.localPosition = new Vector3(0f, 1.05f, 0f);
            telegraph.transform.localScale = new Vector3(0.25f, 0.55f, 1f);
            telegraph.sprite = square;
            telegraph.color = TelegraphColor;
            telegraph.sortingLayerName = "Effects";
            telegraph.gameObject.SetActive(false);

            var contact = root.AddComponent<ContactDamage>();
            contact.TargetLayers = LayerMask.GetMask("Player");
            var contactSo = new SerializedObject(contact);
            contactSo.FindProperty("area").objectReferenceValue = box;
            contactSo.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<HitFlash>();
            root.AddComponent<Diver>().Configure(LayerMask.GetMask("Player"), LayerMask.GetMask("Ground"), telegraph.gameObject, visual);
            root.AddComponent<CurrencyReward>().Amount = 15;
            root.AddComponent<PersistentId>();
            root.AddComponent<StayDefeatedUntilRest>();

            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(FlyerPrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, FlyerPrefabPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>The enemies' shot: a trigger on EnemyHitbox with 1 HP (an attack destroys it). Kept if it exists.</summary>
        static Projectile EnsureEnemyShotPrefab(Sprite square)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyShotPrefabPath);
            if (existing != null) return existing.GetComponent<Projectile>();

            var root = new GameObject("EnemyShot") { layer = LayerMask.NameToLayer("EnemyHitbox") };
            root.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
            var circle = root.AddComponent<CircleCollider2D>();
            circle.isTrigger = true;
            circle.radius = 0.25f;
            root.AddComponent<Health>().Configure(1, 0f);
            root.AddComponent<Projectile>();
            var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(root.transform, false);
            sprite.transform.localRotation = Quaternion.Euler(0f, 0f, 45f);
            sprite.transform.localScale = new Vector3(0.4f, 0.4f, 1f);
            sprite.sprite = square;
            sprite.color = EnemyShotColor;
            sprite.sortingLayerName = "Effects";

            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(EnemyShotPrefabPath));
            GameObject prefab = PrefabUtility.SaveAsPrefabAsset(root, EnemyShotPrefabPath);
            Object.DestroyImmediate(root);
            return prefab.GetComponent<Projectile>();
        }

        /// <summary>
        /// The Shooter (docs/design/enemies.md): stands its ground and fires at the player. Placeholder art: a tall green
        /// body and a yellow marker during the windup. Kept if it exists; delete it to regenerate.
        /// </summary>
        static void EnsureShooterPrefab(Sprite square, Projectile shot)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ShooterPrefabPath) != null) return;

            var root = new GameObject("Shooter") { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 4f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1f, 1.6f);
            box.offset = new Vector2(0f, 0.8f);
            root.AddComponent<Health>().Configure(3, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var bodySprite = new GameObject("Body").AddComponent<SpriteRenderer>();
            bodySprite.transform.SetParent(visual, false);
            bodySprite.transform.localPosition = new Vector3(0f, 0.8f, 0f);
            bodySprite.transform.localScale = new Vector3(1f, 1.6f, 1f);
            bodySprite.sprite = square;
            bodySprite.color = ShooterColor;
            bodySprite.sortingLayerName = "Characters";
            var eye = new GameObject("FacingMarker").AddComponent<SpriteRenderer>();
            eye.transform.SetParent(visual, false);
            eye.transform.localPosition = new Vector3(0.3f, 1.3f, 0f);
            eye.transform.localScale = new Vector3(0.14f, 0.14f, 1f);
            eye.sprite = square;
            eye.color = new Color(0.12f, 0.1f, 0.1f);
            eye.sortingLayerName = "Characters";
            eye.sortingOrder = 1;

            var telegraph = new GameObject("Telegraph").AddComponent<SpriteRenderer>();
            telegraph.transform.SetParent(root.transform, false);
            telegraph.transform.localPosition = new Vector3(0f, 2.15f, 0f);
            telegraph.transform.localScale = new Vector3(0.25f, 0.55f, 1f);
            telegraph.sprite = square;
            telegraph.color = TelegraphColor;
            telegraph.sortingLayerName = "Effects";
            telegraph.gameObject.SetActive(false);

            var contact = root.AddComponent<ContactDamage>();
            contact.TargetLayers = LayerMask.GetMask("Player");
            var contactSo = new SerializedObject(contact);
            contactSo.FindProperty("area").objectReferenceValue = box;
            contactSo.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<HitFlash>();
            root.AddComponent<Shooter>().Configure(LayerMask.GetMask("Player"), LayerMask.GetMask("Ground"), shot, telegraph.gameObject, visual);
            root.AddComponent<CurrencyReward>().Amount = 15;
            root.AddComponent<PersistentId>();
            root.AddComponent<StayDefeatedUntilRest>();

            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(ShooterPrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, ShooterPrefabPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>
        /// The Armoured enemy (docs/design/enemies.md): a slow walker whose front stops normal hits. Placeholder art: a
        /// slate body with a darker plate on its front. Kept if it exists; delete it to regenerate.
        /// </summary>
        static void EnsureArmouredPrefab(Sprite square)
        {
            if (AssetDatabase.LoadAssetAtPath<GameObject>(ArmouredPrefabPath) != null) return;

            var root = new GameObject("Armoured") { layer = LayerMask.NameToLayer("Enemy") };
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 4f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(1.4f, 1.4f);
            box.offset = new Vector2(0f, 0.7f);
            root.AddComponent<Health>().Configure(5, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var bodySprite = new GameObject("Body").AddComponent<SpriteRenderer>();
            bodySprite.transform.SetParent(visual, false);
            bodySprite.transform.localPosition = new Vector3(0f, 0.7f, 0f);
            bodySprite.transform.localScale = new Vector3(1.4f, 1.4f, 1f);
            bodySprite.sprite = square;
            bodySprite.color = ArmouredColor;
            bodySprite.sortingLayerName = "Characters";
            var plate = new GameObject("FrontPlate").AddComponent<SpriteRenderer>();
            plate.transform.SetParent(visual, false);
            plate.transform.localPosition = new Vector3(0.62f, 0.75f, 0f);
            plate.transform.localScale = new Vector3(0.3f, 1.5f, 1f);
            plate.sprite = square;
            plate.color = ArmourPlateColor;
            plate.sortingLayerName = "Characters";
            plate.sortingOrder = 1;

            var walker = root.AddComponent<PatrolWalker>();
            walker.GroundLayers = LayerMask.GetMask("Ground", "OneWayPlatform");
            walker.MoveSpeed = 1.5f;
            var walkerSo = new SerializedObject(walker);
            walkerSo.FindProperty("visual").objectReferenceValue = visual;
            walkerSo.ApplyModifiedPropertiesWithoutUndo();

            var contact = root.AddComponent<ContactDamage>();
            contact.TargetLayers = LayerMask.GetMask("Player");
            var contactSo = new SerializedObject(contact);
            contactSo.FindProperty("area").objectReferenceValue = box;
            contactSo.ApplyModifiedPropertiesWithoutUndo();

            root.AddComponent<HitFlash>();
            root.AddComponent<ArmouredFront>();
            root.AddComponent<CurrencyReward>().Amount = 25;
            root.AddComponent<PersistentId>();
            root.AddComponent<StayDefeatedUntilRest>();

            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(ArmouredPrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, ArmouredPrefabPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>The player's swing also hits shots (EnemyHitbox), so it can destroy them.</summary>
        static void EnsureAttacksHitShots()
        {
            var combat = AssetDatabase.LoadAssetAtPath<WeaponDefinition>(SandboxBuilder.CombatSettingsPath);
            int shots = LayerMask.GetMask("EnemyHitbox");
            if (combat == null || (combat.targetLayers.value & shots) != 0) return;
            combat.targetLayers |= shots;
            EditorUtility.SetDirty(combat);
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
            public readonly float Height;
            public RoomSpawnPoint DefaultSpawn { get; private set; }

            readonly string roomName;
            readonly Dictionary<string, RoomSpawnPoint> spawns = new Dictionary<string, RoomSpawnPoint>();
            readonly Room room;
            readonly Transform level;
            readonly Transform actors;
            readonly SandboxBuilder.SharedAssets shared;
            readonly RoomTransitionChannel channel;
            readonly int ground;

            public RoomBuild(string roomName, Room room, float width, float height, SandboxBuilder.SharedAssets shared,
                RoomTransitionChannel channel)
            {
                this.roomName = roomName;
                this.room = room;
                Width = width;
                Height = height;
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
                Block("Ceiling", 0f, Width, Height - 1f, Height, c);
                Block("Wall_Left", 0f, 1f, leftOpen ? ExitOpening : 0f, Height - 1f, c);
                Block("Wall_Right", Width - 1f, Width, rightOpen ? ExitOpening : 0f, Height - 1f, c);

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

            /// <summary>A spawn point with feet at (x, floor), the floor being y = 0 unless given.</summary>
            public void Spawn(string id, float x, float floor = 0f, bool isDefault = false)
            {
                var go = new GameObject("Spawn_" + id);
                go.transform.SetParent(room.transform, false);
                go.transform.position = new Vector3(x, floor + 0.02f, 0f);
                var spawn = go.AddComponent<RoomSpawnPoint>();
                spawn.Id = id;
                spawns[id] = spawn;
                if (isDefault) DefaultSpawn = spawn;
            }

            /// <summary>A rest point standing on <paramref name="floor"/> at the spawn point <paramref name="spawnId"/> (create the spawn first).</summary>
            public void RestPoint(float x, string spawnId, float floor = 0f)
            {
                var go = new GameObject("RestPoint") { layer = LayerMask.NameToLayer("Interactable") };
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3(x, floor, 0f);
                var trigger = go.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(2f, 3f);
                trigger.offset = new Vector2(0f, 1.5f);
                var restPoint = go.AddComponent<RestPoint>();
                restPoint.SpawnPoint = spawns[spawnId];
                restPoint.RestMenuRequested = AssetDatabase.LoadAssetAtPath<EventChannel>(RestMenuRequestedPath);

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

            /// <summary>Scenery with no collider, behind everything (the Background sorting layer).</summary>
            public void Decor(string name, float xMin, float xMax, float yMin, float yMax, Color color)
            {
                var sprite = new GameObject(name).AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(level, false);
                sprite.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);
                sprite.transform.localScale = new Vector3(xMax - xMin, yMax - yMin, 1f);
                sprite.sprite = shared.Square;
                sprite.color = color;
                sprite.sortingLayerName = "Background";
            }

            /// <summary>A weapon on the rack at <paramref name="x"/>: a placeholder blade shaped for the weapon.</summary>
            public void WeaponPickup(float x, WeaponId weapon)
            {
                var go = new GameObject("Weapon_" + weapon);
                go.transform.SetParent(actors, false);
                go.transform.position = new Vector3(x, 0f, 0f);
                Vector2 blade = weapon == WeaponId.Greatsword ? new Vector2(0.32f, 1.7f)
                    : weapon == WeaponId.Spear ? new Vector2(0.12f, 2.2f)
                    : new Vector2(0.16f, 0.8f);
                var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(go.transform, false);
                sprite.transform.localPosition = new Vector3(0f, 1.6f, 0f);
                sprite.transform.localRotation = Quaternion.Euler(0f, 0f, weapon == WeaponId.TwinDaggers ? 35f : 12f);
                sprite.transform.localScale = new Vector3(blade.x, blade.y, 1f);
                sprite.sprite = shared.Square;
                sprite.color = WeaponColor;
                sprite.sortingLayerName = "Effects";
                go.AddComponent<global::ShatteredAge.World.WeaponPickup>().Configure(weapon, sprite, LayerMask.GetMask("Player"));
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

            /// <summary>
            /// A floor block that the down slam breaks: Ground layer, 1 HP, and remembered as broken for good
            /// (id "&lt;room&gt;/&lt;name&gt;").
            /// </summary>
            public void WeakFloor(string name, float xMin, float xMax, float yMin, float yMax)
            {
                var size = new Vector2(xMax - xMin, yMax - yMin);
                var go = new GameObject(name) { layer = ground };
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);
                go.AddComponent<BoxCollider2D>().size = size;
                var sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = shared.Square;
                sprite.drawMode = SpriteDrawMode.Tiled;
                sprite.size = size;
                sprite.color = WeakFloorColor;
                sprite.sortingLayerName = "Midground";
                go.AddComponent<Health>().Configure(1, 0f);
                go.AddComponent<PersistentId>().Id = roomName + "/" + name;
                go.AddComponent<StayDefeatedUntilRest>().Permanent = true;
                go.AddComponent<global::ShatteredAge.World.WeakFloor>();
            }

            /// <summary>
            /// A solid platform (Ground layer) that shuttles forever by <paramref name="travel"/> from where it's built,
            /// with a faint line showing its path.
            /// </summary>
            public void MovingPlatform(string name, float xMin, float xMax, float yMin, float yMax, Vector2 travel)
            {
                var size = new Vector2(xMax - xMin, yMax - yMin);
                var centre = new Vector2((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f);
                var go = new GameObject(name) { layer = ground };
                go.transform.SetParent(level, false);
                go.transform.position = centre;
                var body = go.AddComponent<Rigidbody2D>();
                body.bodyType = RigidbodyType2D.Kinematic;
                body.interpolation = RigidbodyInterpolation2D.Interpolate;
                go.AddComponent<BoxCollider2D>().size = size;
                var sprite = go.AddComponent<SpriteRenderer>();
                sprite.sprite = shared.Square;
                sprite.drawMode = SpriteDrawMode.Tiled;
                sprite.size = size;
                sprite.color = MovingPlatformColor;
                sprite.sortingLayerName = "Midground";
                var platform = go.AddComponent<global::ShatteredAge.World.MovingPlatform>();
                platform.Configure(travel, 3f, 0.5f);

                var path = new GameObject(name + "_Path").AddComponent<SpriteRenderer>();
                path.transform.SetParent(level, false);
                path.transform.position = centre + travel * 0.5f;
                path.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(travel.y, travel.x) * Mathf.Rad2Deg);
                path.transform.localScale = new Vector3(travel.magnitude, 0.08f, 1f);
                path.sprite = shared.Square;
                path.color = PlatformPathColor;
                path.sortingLayerName = "Background";
            }

            /// <summary>A solid platform (Ground layer) that falls away after half a second of standing on it, and comes back.</summary>
            public void CrumblingPlatform(string name, float xMin, float xMax, float yMin, float yMax)
            {
                var size = new Vector2(xMax - xMin, yMax - yMin);
                var go = new GameObject(name) { layer = ground };
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);
                go.AddComponent<BoxCollider2D>().size = size;

                var visual = new GameObject("Visual").transform;
                visual.SetParent(go.transform, false);
                var sprite = new GameObject("Body").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(visual, false);
                sprite.sprite = shared.Square;
                sprite.drawMode = SpriteDrawMode.Tiled;
                sprite.size = size;
                sprite.color = CrumblingColor;
                sprite.sortingLayerName = "Midground";
                // Placeholder cracks: a few dark slashes across it.
                for (int i = 0; i < 3; i++)
                {
                    var crack = new GameObject("Crack_" + i).AddComponent<SpriteRenderer>();
                    crack.transform.SetParent(visual, false);
                    crack.transform.localPosition = new Vector3((i - 1) * size.x * 0.3f, 0f, 0f);
                    crack.transform.localRotation = Quaternion.Euler(0f, 0f, i % 2 == 0 ? 25f : -25f);
                    crack.transform.localScale = new Vector3(0.08f, size.y * 0.8f, 1f);
                    crack.sprite = shared.Square;
                    crack.color = CrackColor;
                    crack.sortingLayerName = "Midground";
                    crack.sortingOrder = 1;
                }
                go.AddComponent<global::ShatteredAge.World.CrumblingPlatform>().Configure(LayerMask.GetMask("Player"), visual);
            }

            /// <summary>A Crawler with a stable id ("&lt;room&gt;/&lt;name&gt;") so it stays defeated until the player rests.</summary>
            public void Enemy(string name, Vector2 feet) => Place(shared.Crawler, name, feet);

            /// <summary>A Flyer with a stable id, centred on <paramref name="centre"/> (it has no feet).</summary>
            public void Flyer(string name, Vector2 centre) =>
                Place(AssetDatabase.LoadAssetAtPath<GameObject>(FlyerPrefabPath), name, centre);

            /// <summary>An Armoured walker with a stable id.</summary>
            public void Armoured(string name, Vector2 feet) =>
                Place(AssetDatabase.LoadAssetAtPath<GameObject>(ArmouredPrefabPath), name, feet);

            /// <summary>A Shooter with a stable id.</summary>
            public void Shooter(string name, Vector2 feet) =>
                Place(AssetDatabase.LoadAssetAtPath<GameObject>(ShooterPrefabPath), name, feet);

            /// <summary>A Charger with a stable id.</summary>
            public void Charger(string name, Vector2 feet) =>
                Place(AssetDatabase.LoadAssetAtPath<GameObject>(ChargerPrefabPath), name, feet);

            void Place(GameObject prefab, string name, Vector2 feet)
            {
                GameObject enemy = SandboxBuilder.PlaceEnemy(prefab, actors, name, feet);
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
