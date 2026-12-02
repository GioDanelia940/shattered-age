using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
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
        const string SprintSettingsPath = Root + "/Settings/Player/PlayerSprintSettings.asset";
        const string SlideSettingsPath = Root + "/Settings/Player/PlayerSlideSettings.asset";
        const string SlamSettingsPath = Root + "/Settings/Player/PlayerDownSlamSettings.asset";
        const string GuardSettingsPath = Root + "/Settings/Player/PlayerGuardSettings.asset";
        const string ChargerPrefabPath = Root + "/Prefabs/Enemies/Charger.prefab";
        const string ShooterPrefabPath = Root + "/Prefabs/Enemies/Shooter.prefab";
        const string ArmouredPrefabPath = Root + "/Prefabs/Enemies/Armoured.prefab";
        const string FlyerPrefabPath = Root + "/Prefabs/Enemies/Flyer.prefab";
        const string HuskPrefabPath = Root + "/Prefabs/Enemies/Husk.prefab";
        const string HeroArtFolder = Root + "/Art/Characters/Hero";
        const string HeroManifestPath = HeroArtFolder + "/Hero.clips.json";
        const string HeroIdleFramePath = HeroArtFolder + "/HandDrawn/Human/idle/idle_00.png";
        const string CharactersFolder = Root + "/Art/Characters";
        // The Burnished Husk (tools/art/husk.json): his frames, his clips and controller.
        const string HuskArtFolder = CharactersFolder + "/Husk";
        const string HuskManifestPath = HuskArtFolder + "/Husk.clips.json";
        const string HuskIdleFramePath = HuskArtFolder + "/HandDrawn/Cream/idle/idle_00.png";
        const string HuskControllerPath = HuskArtFolder + "/Animations/Husk.controller";
        const string HuskHitShapesPath = HuskArtFolder + "/Husk.hitshapes.json";
        const string HeroHitShapesPath = CharactersFolder + "/Hero/Hero.hitshapes.json";
        const string HeroHurtboxesPath = CharactersFolder + "/Hero/Hero.hurtboxes.json";
        const string HuskHurtboxesPath = HuskArtFolder + "/Husk.hurtboxes.json";
        const string HuskShardSheetPath = HuskArtFolder + "/HandDrawn/Cream/shards/shards.png";
        const string HuskShardMaterialPath = HuskArtFolder + "/HandDrawn/Cream/shards/HuskShards.mat";
        const string DialoguePath = Root + "/Settings/Events/Dialogue.asset";
        const string DialogueUxmlPath = Root + "/UI/DialogueBox/DialogueBox.uxml";
        const string InteractPromptUxmlPath = Root + "/UI/InteractPrompt/InteractPrompt.uxml";
        const string MovementSettingsPath = Root + "/Settings/Player/PlayerMovementSettings.asset";
        static readonly string[] NpcNames = { "Blacksmith", "Alchemist", "Merchant", "Veteran" };

        /// <summary>Native resolution and pixels per unit (D17): 15 units of view height at 48 px per unit.</summary>
        /// <summary>
        /// How many units of the world the player camera shows top to bottom (D20). At 10, Ren (2 units, drawn about
        /// 222 px tall) shows at about her drawn size on a 1080p screen. Tune it live on the CM Player Camera's Lens
        /// (Orthographic Size is half of it), then change it here.
        /// </summary>
        public const float ViewHeight = 10f;
        const string EnemyShotPrefabPath = Root + "/Prefabs/Combat/EnemyShot.prefab";
        const string WeaponsFolder = Root + "/Settings/Player/Weapons";
        const string RestMenuRequestedPath = Root + "/Settings/Events/RestMenuRequested.asset";
        const string MenuOpenPath = Root + "/Settings/Events/MenuOpen.asset";
        const string WeaponChosenPath = Root + "/Settings/Events/WeaponChosen.asset";
        // D25: the title, the save slots and the pause menu
        const string TitleRequestedPath = Root + "/Settings/Events/TitleRequested.asset";
        const string SaveSlotsPath = Root + "/Settings/Events/SaveSlotRequests.asset";
        const string QuitToTitlePath = Root + "/Settings/Events/QuitToTitle.asset";
        const string PauseRequestedPath = Root + "/Settings/Events/PauseRequested.asset";
        const string TitleMenuUxmlPath = Root + "/UI/TitleMenu/TitleMenu.uxml";
        const string PauseMenuUxmlPath = Root + "/UI/PauseMenu/PauseMenu.uxml";
        const string GameHudUxmlPath = Root + "/UI/GameHud/GameHud.uxml";
        const string ThemePath = Root + "/UI/Theme/ShatteredAgeTheme.tss";
        const string PanelSettingsPath = Root + "/UI/PanelSettings.asset";
        const string RestMenuUxmlPath = Root + "/UI/RestMenu/RestMenu.uxml";

        public const string Hub = "TestingGround_Hub";
        /// <summary>A plain stage: only her on flat ground, for looking at her clips (the user, 2026-11-29).</summary>
        public const string Stage = "TestingGround_Stage";
        public const string MovementWing = "TestingGround_Movement";
        public const string CombatWing = "TestingGround_Combat";
        /// <summary>Left of the training yard: its scenery, with nothing in it but a Burnished Husk.</summary>
        public const string HuskRoom = "TestingGround_Husk";
        /// <summary>Where the game starts, and where she comes back before resting anywhere: the demo starts in the training yard (the user, 2026-11-30).</summary>
        const string StartRoom = CombatWing;
        public const string EnemiesWing = "TestingGround_Enemies";
        public const string WorldWing = "TestingGround_World";
        public const string DashRoom = "TestingGround_Dash";
        public const string WallJumpRoom = "TestingGround_WallJump";
        public const string DoubleJumpRoom = "TestingGround_DoubleJump";
        public const string DownSlamRoom = "TestingGround_DownSlam";
        public const string SlopesRoom = "TestingGround_Slopes";
        /// <summary>The hub city's first room (HUB_W01), grayboxed from the user's blueprint (docs/design/hub.md).</summary>
        public const string WesternEntrance = "HubCity_WesternEntrance";

        const float RoomHeight = 16f; // default: floor top at y = 0, ceiling from 15 to 16

        /// <summary>A room's name as players see it, for the prompt on doors that lead there.</summary>
        static string RoomLabel(string room) => room switch
        {
            Hub => "Hub",
            Stage => "Stage",
            MovementWing => "Movement wing",
            CombatWing => "Combat wing",
            HuskRoom => "Husk yard",
            EnemiesWing => "Enemies wing",
            WorldWing => "World wing",
            DashRoom => "Dash trial",
            WallJumpRoom => "Wall jump trial",
            DoubleJumpRoom => "Double jump trial",
            DownSlamRoom => "Down slam trial",
            SlopesRoom => "Slopes",
            WesternEntrance => "Western Entrance",
            _ => room,
        };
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
        static readonly Color HuskColor = new Color(0.86f, 0.8f, 0.68f); // his cream, for the block shown before his art is built
        static readonly Color EnemyShotColor = new Color(1f, 0.45f, 0.2f);
        static readonly Color WeaponColor = new Color(0.85f, 0.88f, 0.94f);
        // The hub's far view (Valley_Far.png): its top and bottom rows, carried on past its edges.
        static readonly Color SkyTopColor = new Color32(110, 82, 85, 255);
        static readonly Color SkyBottomColor = new Color32(14, 13, 9, 255);
        static readonly Color WeaponRackColor = new Color(0.3f, 0.22f, 0.16f);

        [MenuItem("Tools/Shattered Age/Rebuild Testing Ground")]
        public static void Build()
        {
            SandboxBuilder.SharedAssets shared = SandboxBuilder.EnsureSharedAssets();
            RoomTransitionChannel channel = EnsureChannel();
            AddMissingPlayerRoomParts(channel, EnsureRestedChannel(), EnsureHealingSettings(), EnsureDashSettings(), EnsureSlamSettings(),
                EnsureGuardSettings(), shared.Square);
            EnsureSprintSettings(); // kept for when sprint comes back or is archived
            RemovePlayerSprint();
            AddMissingPlayerLook();
            AddMissingPlayerNoise();
            AddMissingPlayerHurtbox();
            SetPlayerHitShapes();
            SetPlayerClipHurtbox();
            AddMissingPlayerSlide(EnsureSlideSettings());
            EnsureAsset<EventChannel>(RestMenuRequestedPath);
            EnsureAsset<WeaponChannel>(WeaponChosenPath);
            AddMissingPlayerWeapons(EnsureWeapons(), EnsureAsset<BoolEventChannel>(MenuOpenPath), EnsureAsset<EventChannel>(PauseRequestedPath));
            AddMissingPlayerArt();
            EnsureMovementOneWayFloors();
            EnsureAsset<DialogueChannel>(DialoguePath);
            foreach (string npc in NpcNames)
                CharacterAnimationBuilder.Build($"{CharactersFolder}/{npc}/{npc}.clips.json", $"{CharactersFolder}/{npc}/Animations", npc);
            if (File.Exists(DummyManifestPath))
                CharacterAnimationBuilder.Build(DummyManifestPath, DummyArtFolder + "/Animations", "TrainingDummy");
            if (File.Exists(HuskManifestPath))
                CharacterAnimationBuilder.Build(HuskManifestPath, HuskArtFolder + "/Animations", "Husk");
            AddMissingEnemyRoomParts();
            EnsureChargerPrefab(shared.Square);
            EnsureShooterPrefab(shared.Square, EnsureEnemyShotPrefab(shared.Square));
            EnsureAttacksHitShots();
            EnsureArmouredPrefab(shared.Square);
            EnsureFlyerPrefab(shared.Square);
            EnsureHuskPrefab(shared.Square);
            AddMissingEnemyPosture(shared.Crawler);

            var scenes = new List<string> { CoreScenePath };
            scenes.Add(BuildRoom(Stage, 160f, shared, channel, BuildStage));
            scenes.Add(BuildRoom(Hub, 100f, shared, channel, BuildHub, depth: HubDepth));
            scenes.Add(BuildRoom(MovementWing, WingWidth, shared, channel, BuildMovementWing));
            scenes.Add(BuildRoom(CombatWing, WingWidth, shared, channel, BuildCombatWing));
            scenes.Add(BuildRoom(HuskRoom, WingWidth, shared, channel, BuildHuskRoom));
            scenes.Add(BuildRoom(EnemiesWing, WingWidth, shared, channel, BuildEnemiesWing));
            scenes.Add(BuildRoom(WorldWing, WingWidth, shared, channel, BuildWorldWing));
            scenes.Add(BuildRoom(DashRoom, 52f, shared, channel, BuildDashRoom));
            scenes.Add(BuildRoom(WallJumpRoom, 34f, shared, channel, BuildWallJumpRoom, height: 30f));
            scenes.Add(BuildRoom(DoubleJumpRoom, 40f, shared, channel, BuildDoubleJumpRoom));
            scenes.Add(BuildRoom(DownSlamRoom, 36f, shared, channel, BuildDownSlamRoom));
            scenes.Add(BuildRoom(SlopesRoom, 72f, shared, channel, BuildSlopesRoom));
            scenes.Add(BuildRoom(WesternEntrance, 64f, shared, channel, BuildWesternEntrance, height: 18f));
            BuildCoreScene(shared.Player, channel); // last, so the editor ends with Core open, ready to play

            BuildList.PutFirst(scenes);
            AssetDatabase.SaveAssets();
            Debug.Log($"[TestingGroundBuilder] Built {CoreScenePath} and {scenes.Count - 1} rooms in {RoomsFolder}.");
        }

        // ---------- Rooms ----------
        // Each room spans x = 0..width. The hub sits in the middle: combat wing to its left, enemies wing to its
        // right (open edges), movement and world wings behind its doors.

        /// <summary>How far below the street the hub's room (and camera) reaches: just under the cellar floors.</summary>
        const float HubDepth = 5f;
        const string HubArtFolder = Root + "/Art/Environment/Hub";
        const string StreetTopPath = HubArtFolder + "/Street/Street_Top.png";
        const string StreetFillPath = HubArtFolder + "/Street/Street_Fill.png";
        const string WoodTopPath = HubArtFolder + "/Street/Wood_Top.png";
        const string CratePath = HubArtFolder + "/Props/Crate.png";
        const string RubblePath = HubArtFolder + "/Props/Rubble.png";
        /// <summary>The cobble strip along the street's top: one row of its tiles, as tall as their art (its top is the surface).</summary>
        static float StreetTop => SpriteHeight(StreetTopPath, 0.5f);

        // The combat wing as a training yard among ruins (the user's concept, drawn by PixelLab: tools/art/yard_scenery.json).
        const string YardArtFolder = Root + "/Art/Environment/TrainingYard";
        const string WesternEntranceArt = Root + "/Art/Environment/HubCity/WesternEntrance";
        const string DummyArtFolder = CharactersFolder + "/TrainingDummy";
        const string DummyManifestPath = DummyArtFolder + "/TrainingDummy.clips.json";
        static readonly Color YardSkyTop = new Color32(51, 47, 74, 255);     // the far view's top rows, carried on above it
        static readonly Color YardSkyBottom = new Color32(129, 112, 142, 255); // its misty bottom rows
        static readonly Color YardEarth = new Color32(19, 12, 20, 255);      // the ground art's darkest bottom colour
        // Haze over everything behind the play plane, so she and what she fights stand out (the user picked it from a
        // comparison, 2026-12-01; an outline on her looked horrible): a pale violet at 10% (25% washed the yard out).
        static readonly Color YardHaze = new Color32(150, 142, 175, 26);
        static readonly Color WalkwayEarth = new Color32(60, 56, 72, 255);   // the Western Entrance walkway's bottom rows

        // Midground sorting orders: the scenery behind her sits below HazeOrder; the play plane (the ground she walks
        // on, hazards on it) above it, so the haze lies between them. Characters are on their own layer, above all.
        const int HazeOrder = 3;
        const int PlayPlaneOrder = 5;

        /// <summary>
        /// How far her sprite sits into the floor: physics rests her a hair above it and her soles end a row above the
        /// frame's bottom, so without this she hovers over the floor's top line (the user, 2026-12-01).
        /// </summary>
        const float HeroFeetSink = 0.03f;

        // The hanging target's sack, measured from its art: its bottom sits 38 px above the frame's base, and its
        // centre 31 px right of the frame's centre.
        static float SackBottom => 38f / PixelArtImporter.PixelsPerUnit;
        static float SackOffsetX => 31f / PixelArtImporter.PixelsPerUnit;

        static float SpriteWidth(string path, float fallback)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            return sprite != null ? sprite.bounds.size.x : fallback;
        }

        static float SpriteHeight(string path, float fallback)
        {
            Sprite sprite = AssetDatabase.LoadAssetAtPath<Sprite>(path);
            return sprite != null ? sprite.bounds.size.y : fallback;
        }

        // The hub's buildings, measured from their art (tools/art/hub_scenery.json); see BuildingArt.
        static readonly BuildingArt SmithyArt = new BuildingArt
        {
            Name = "Smithy", Width = 512, Height = 447, BodyLeft = 92, BodyRight = 445,
            Floors = new[] { (92, 445, 298) }, // the upper floor; the attic floor above is too low to stand in, so it's only drawn
            Solids = new[]
            {
                (92, 445, 88, 112),   // the ceiling: the roof's underside
                (88, 100, 112, 298),  // the upper floor's walls
                (433, 445, 112, 298),
            },
            Steps = new[] { StepArt.Crate(280) },
            Cellar = new CellarArt { Left = 68, HatchLeft = 290, HatchRight = 360, Step = (312, 358, 104) }, // the crate drawn in the cellar
        };

        static readonly BuildingArt AlchemistArt = new BuildingArt
        {
            Name = "Alchemist", Width = 494, Height = 424, BodyLeft = 88, BodyRight = 432,
            Floors = new[] { (245, 420, 276) }, // the open room under the gable; the rooms left of it are walled off
            Solids = new[]
            {
                (88, 245, 276, 290),  // the ground floor's ceiling under the walled-off rooms
                (232, 432, 96, 112),  // the gable room's ceiling, above its tie beam (only drawn)
                (232, 245, 112, 276), // the gable room's walls
                (420, 432, 112, 276),
            },
            Steps = new[] { StepArt.Crate(395) },
            Cellar = new CellarArt { Left = 60, HatchLeft = 150, HatchRight = 230, Step = (160, 204, 112), DrawCrate = true },
        };

        static readonly BuildingArt MerchantArt = new BuildingArt
        {
            Name = "Merchant", Width = 512, Height = 466, BodyLeft = 115, BodyRight = 458,
            Floors = new[] { (118, 455, 296) },
            Solids = new[]
            {
                (118, 455, 164, 176), // the ceiling: the attic floor, too low to stand under
                (112, 124, 176, 296), // the upper floor's walls
                (440, 458, 176, 296),
            },
            Steps = new[] { StepArt.Crate(170) },
        };

        // The tower's front is its lower part; its top (Tower_Top) stays solid above it.
        static readonly BuildingArt TowerArt = new BuildingArt
        {
            Name = "Tower", Width = 384, Height = 512, BodyLeft = 150, BodyRight = 380,
            Floors = new[] { (176, 300, 308), (190, 330, 176), (192, 300, 112) }, // three broken floors
            // A pile of fallen blocks, the step up to the first floor: stand on its top block (its top face, in perspective).
            Steps = new[] { new StepArt { Sprite = RubblePath, Column = 245, TopRow = 6, Left = 32, Right = 72 } },
            Solids = new[]
            {
                (160, 190, 0, 308),   // the walls, from the first floor up: the ground floor is open on both sides, so
                (300, 330, 0, 308),   // there's headroom to jump onto the stair from anywhere
                (190, 300, -12, 0),   // the ceiling under the top that stays
            },
        };

        /// <summary>
        /// The hub, a small settlement (docs/design/hub.md), drawn from art (tools/art/hub_scenery.json): the smithy and
        /// the alchemist's house (each with a cellar), a shrine square with the rest point, the merchant's house and a
        /// ruined tower with the veteran, in front of a far view of the ruins. Walk into a building and its front
        /// fades. The exits and doors to the testing wings stay.
        /// </summary>
        static void BuildHub(RoomBuild r)
        {
            // Where each building's image starts (its left edge).
            const float smithy = 8f, alchemist = 22f, merchant = 61f, tower = 82f;
            (float, float)[] cellars = { SmithyArt.CellarGap(smithy), AlchemistArt.CellarGap(alchemist) };
            r.DrawShell = false; // the street art draws the floor; the hub's edges and ceiling are invisible
            r.Shell(leftOpen: true, rightOpen: true, cellars);
            r.Exit(Side.Left, new RoomTransitionRequest(CombatWing, "from-hub"));
            r.Exit(Side.Right, new RoomTransitionRequest(EnemiesWing, "from-hub"));
            string door = HubArtFolder + "/Props/WingDoor.png";
            r.Door(5f, new RoomTransitionRequest(MovementWing, "from-hub"), door);
            r.Door(40f, new RoomTransitionRequest(WorldWing, "from-hub"), door);

            r.Spawn("start", 50f, isDefault: true);
            r.RestPoint(50f, "start", art: HubArtFolder + "/Props/Shrine.png");
            r.Spawn("from-combat", 3f);
            r.Spawn("from-enemies", r.Width - 3f);
            r.Spawn("from-movement", 5f);
            r.Spawn("from-world", 40f);

            r.Street(HubDepth, cellars);
            r.Backdrop(HubArtFolder + "/Background/Valley_Far.png"); // a calm valley: the hub is the safe place

            r.ArtBuilding(SmithyArt, smithy);
            r.ArtBuilding(AlchemistArt, alchemist);
            r.ArtBuilding(MerchantArt, merchant);
            r.ArtBuilding(TowerArt, tower);

            r.Npc("Blacksmith", "Harl, the smith", SmithyArt.X(smithy, 372), 0f, flip: true, new[] // at his anvil
            {
                "Bring me iron and coin, and I'll put an edge on whatever you carry.",
                "That blade has seen use. Come back when you have something worth reforging.",
            });
            r.Npc("Alchemist", "Wenna, the alchemist", AlchemistArt.X(alchemist, 345), 0f, flip: true, new[] // at her cauldron
            {
                "Mind the vials. Most of them only glow when they're upset.",
                "Your flasks could hold more. Find me what I need and I'll show you how.",
            });
            r.Npc("Merchant", "Oddo, the merchant", MerchantArt.X(merchant, 300), 0f, flip: true, new[] // behind his counter
            {
                "A traveller! Everything on my back is for sale. Except the back.",
                "Keys, maps, curiosities. Coin first, questions after.",
            });
            r.Npc("Veteran", "Old Sevrin", TowerArt.X(tower, 90), 0f, flip: true, new[] // slumped by the tower, outside, clear of its front
            {
                "Another one come to fight the ruins? Sit, then. Or don't.",
                "I knew a hundred ways to swing a sword. Much good it did any of us.",
            });
        }

        /// <summary>
        /// A walk-in building drawn from art (docs/design/hub.md). Its numbers are pixels of its front image, measured
        /// from the art: columns from the image's left edge and rows from its top, as an image editor shows them. The
        /// image's bottom edge stands on the street. Its interior image (same size) shows behind the front, which
        /// fades while the player is inside the body.
        /// </summary>
        sealed class BuildingArt
        {
            /// <summary>Folder and file prefix: <c>&lt;Name&gt;/&lt;Name&gt;_Front.png</c>, <c>_Interior.png</c>, and optionally <c>_Top.png</c> (stays solid above the front) and <c>_Cellar.png</c>.</summary>
            public string Name;
            public int Width, Height;
            /// <summary>The walk-in part, from wall to wall: being inside it (or within a unit of it) fades the front.</summary>
            public int BodyLeft, BodyRight;
            /// <summary>Jump-through floors: left, right and the row of their top.</summary>
            public (int left, int right, int row)[] Floors = { };
            /// <summary>Walls and ceilings: left, right, top row and bottom row.</summary>
            public (int left, int right, int top, int bottom)[] Solids = { };
            /// <summary>Props on the ground floor to climb on: the step up to a floor out of a jump's reach.</summary>
            public StepArt[] Steps = { };
            /// <summary>The basement, or null.</summary>
            public CellarArt Cellar;

            public float X(float left, float column) => left + column / PixelArtImporter.PixelsPerUnit;
            public float Y(float row) => (Height - row) / PixelArtImporter.PixelsPerUnit;

            /// <summary>The hole in the street floor that opens into the cellar, between its inner walls.</summary>
            public (float, float) CellarGap(float left) =>
                (X(left, Cellar.Left + CellarArt.InnerLeft), X(left, Cellar.Left + CellarArt.InnerRight));
        }

        /// <summary>
        /// A prop to climb on, standing on a building's ground floor with its bottom centre at <see cref="Column"/> of
        /// the front. Its top is a jump-through floor where the art's top surface is, in the prop's own pixels: you walk
        /// past it and can stand on it.
        /// </summary>
        sealed class StepArt
        {
            public string Sprite;
            public int Column;
            /// <summary>The row of the surface you stand on, from the prop's top.</summary>
            public int TopRow;
            /// <summary>The surface's span in the prop's columns; Right 0 means the prop's full width.</summary>
            public int Left, Right;

            public static StepArt Crate(int column) => new StepArt { Sprite = CratePath, Column = column };
        }

        /// <summary>
        /// A basement under a building, in pixels of its cellar image. Every cellar image is 400x176 with its inner walls
        /// at columns 40 and 360 and its floor at row 152; its top edge sits just under the street.
        /// </summary>
        sealed class CellarArt
        {
            public const int Width = 400, Height = 176, InnerLeft = 40, InnerRight = 360, FloorRow = 152;
            public const float Top = -0.5f; // the image's top edge, under the street floor

            /// <summary>Where the cellar image's left edge is, in the front image's columns.</summary>
            public int Left;
            /// <summary>The jump-through hatch in the floor above, in cellar columns.</summary>
            public int HatchLeft, HatchRight;
            /// <summary>The way back up to the hatch: a block from the floor, in cellar pixels (left, right, top row).</summary>
            public (int left, int right, int top) Step;
            /// <summary>Draw a crate on the step (when the cellar image doesn't already have one there).</summary>
            public bool DrawCrate;

            public static float FloorY => Top - FloorRow / (float)PixelArtImporter.PixelsPerUnit;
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
        /// <summary>
        /// Flat ground and nothing else, long enough to run into a sprint: the hero's new hand-drawn clips on their own,
        /// away from the legacy pixel art. The other rooms are still there (debug menu).
        /// </summary>
        static void BuildStage(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false);
            r.Spawn("start", 10f, isDefault: true);
        }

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

        /// <summary>
        /// The combat wing, drawn as a training yard among ruins (the user's concept, drawn by PixelLab:
        /// tools/art/yard_scenery.json): flat paved ground, ruins and the red tree standing behind her, misty mountains
        /// and the castle under the moon beyond, and the shrine to rest at.
        /// </summary>
        static void BuildCombatWing(RoomBuild r)
        {
            r.DrawShell = false;
            r.Shell(leftOpen: true, rightOpen: true);
            r.Exit(Side.Left, new RoomTransitionRequest(HuskRoom, "from-yard"));
            r.Exit(Side.Right, new RoomTransitionRequest(Hub, "from-combat"));
            r.Spawn("from-hub", r.Width - 3f, isDefault: true);
            r.Spawn("from-husk", 3f);
            YardScenery(r);
            string art = YardArtFolder + "/";

            // Weapons (docs/design/weapons.md): walk past the rack to take all three, then rest to choose one.
            r.Spawn("rest", 34f);
            r.Spawn("start", 34f); // where the game starts: at the shrine, on the side the dummies face
            r.RestPoint(34f, "rest", art: HubArtFolder + "/Props/Shrine.png");
            if (r.Prop("Weapon_Rack", art + "WeaponRack.png", 29.5f, 0f, "Midground", -1) == null)
                r.Decor("Weapon_Rack", 27.2f, 31.8f, 0.8f, 2.6f, WeaponRackColor);
            r.WeaponPickup(28f, WeaponId.Greatsword);
            r.WeaponPickup(29.5f, WeaponId.TwinDaggers);
            r.WeaponPickup(31f, WeaponId.Spear);
            // Sharpened stakes; the spear's down thrust bounces off them.
            r.Hazard("Spikes_SpearBounce", 20.5f, 23.5f, 0f, 0.5f, YardArtFolder + "/Stakes.png");

            r.Dummy("Dummy_Floor_1", new Vector2(12f, 0f), new Vector2(1f, 2f));
            r.Dummy("Dummy_Floor_2", new Vector2(18f, 0f), new Vector2(1f, 2f));
            r.HangingDummy("Dummy_Hanging", 26f); // a sack on a rope, in reach of the up attack
        }

        /// <summary>
        /// The Husk yard, left of the training yard (the user, 2026-12-02): the yard's scenery with nothing in it but a
        /// Burnished Husk, the first enemy with final art (docs/design/enemies.md), shambling back and forth.
        /// </summary>
        static void BuildHuskRoom(RoomBuild r)
        {
            r.DrawShell = false;
            r.Shell(leftOpen: false, rightOpen: true);
            r.Exit(Side.Right, new RoomTransitionRequest(CombatWing, "from-husk"));
            r.Spawn("from-yard", r.Width - 3f, isDefault: true);
            YardScenery(r);
            r.Husk("Husk_1", new Vector2(16f, 0.02f));
        }

        /// <summary>
        /// The training yard's scenery (tools/art/yard_scenery.json): flat paved ground, its haze, the far view and the
        /// mountains, and the ruins and the red tree behind her. The yard and the Husk yard share it.
        /// </summary>
        static void YardScenery(RoomBuild r)
        {
            string art = YardArtFolder + "/";
            r.GroundStrip("Yard", art + "Ground.png", YardEarth);
            r.Haze(YardHaze);
            // The far view at 1.25x, its top just over the view, so the moon and the castle show; the mountains at 2x,
            // drifting more for depth, their misty feet behind the ground.
            r.Parallax("Backdrop", art + "Backdrop.png", 1.25f, new Vector2(0.95f, 0.5f), SpriteHeight(art + "Backdrop.png", 7f) * 1.25f - 5.3f,
                -100, YardSkyTop, YardSkyBottom);
            r.Parallax("Mountains", art + "Mountains.png", 2f, new Vector2(0.82f, 0.6f), 6f, -90);

            // Ruins behind her on the walking line, the tree towering over the closed end (sizes from the concept).
            const float back = 0f;
            r.Prop("Tree", art + "Tree.png", 3.46f, back, "Midground", -8, scale: 2f); // its trunk hides the room's left edge
            r.Prop("Wall_Left", art + "RuinWall.png", 2.2f, back, "Midground", -6, scale: 1.2f, flip: true);
            r.Prop("Arch", art + "Arch.png", 5.6f, back, "Midground", -5, scale: 1.3f);
            r.Prop("Pillar", art + "Pillar.png", 9.6f, back, "Midground", -5, scale: 1.3f);
            r.Prop("Wall_Middle", art + "RuinWall.png", 14.6f, back, "Midground", -6, scale: 1.2f);
            r.Prop("Wall_Right", art + "RuinWall.png", 37f, back, "Midground", -6, scale: 1.2f, flip: true);
            foreach (float x in new[] { 7.8f, 19.6f, 24.2f, 32.4f })
                r.Prop($"Shrubs_{x:0}", art + "Shrubs.png", x, back, "Midground", -4);
        }

        static void BuildEnemiesWing(RoomBuild r)
        {
            r.Shell(leftOpen: true, rightOpen: false);
            r.Exit(Side.Left, new RoomTransitionRequest(Hub, "from-enemies"));
            r.Spawn("from-hub", 3f, isDefault: true);

            r.Block("Platform", 20f, 26f, 2.5f, 3f, SandboxBuilder.PlatformColor);
            r.Charger("Charger_Floor", new Vector2(9f, 0.02f));
            // Front blocks normal hits: charge, hit from behind or from above. It was in the yard until the demo started
            // there (the user, 2026-11-30: no moving enemy in the yard).
            r.Armoured("Armoured_1", new Vector2(12.5f, 0.02f));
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
        /// Slopes (the user, 2026-12-02): a gentle 20-degree hill; a 30-degree ramp up to a ledge and stairs-steep
        /// 45 degrees down from it; a 60-degree slope, too steep to stand on (jump onto its ledge from the right and walk
        /// off: she slides down); and a 30-degree peak with no flat top. Reached through the debug menu.
        /// </summary>
        static void BuildSlopesRoom(RoomBuild r)
        {
            r.Shell(leftOpen: false, rightOpen: false);
            r.Spawn("start", 4f, isDefault: true);
            Color c = SandboxBuilder.PlatformColor;
            float Rise(float run, float degrees) => run * Mathf.Tan(degrees * Mathf.Deg2Rad);

            float hill = Rise(6f, 20f);
            r.Slope("Hill20_Up", 8f, 0f, 14f, hill, c);
            r.Block("Hill20_Top", 14f, 18f, 0f, hill, c);
            r.Slope("Hill20_Down", 18f, hill, 24f, 0f, c);

            float ramp = Rise(6f, 30f);
            r.Slope("Ramp30_Up", 28f, 0f, 34f, ramp, c);
            r.Block("Ramp30_Top", 34f, 40f, 0f, ramp, c);
            r.Slope("Stairs45_Down", 40f, ramp, 40f + ramp, 0f, c);

            const float steepTop = 2.5f; // a jump reaches it from the floor on the right
            float steepRun = steepTop / Mathf.Tan(60f * Mathf.Deg2Rad);
            r.Slope("TooSteep60", 50f, 0f, 50f + steepRun, steepTop, c);
            r.Block("TooSteep60_Top", 50f + steepRun, 56f, 0f, steepTop, c);

            float peak = Rise(4f, 30f);
            r.Slope("Peak30_Up", 60f, 0f, 64f, peak, c);
            r.Slope("Peak30_Down", 64f, peak, 68f, 0f, c);
        }

        /// <summary>
        /// The hub city's Western Entrance (HUB_W01), from the user's blueprint (2026-12-02, docs/design/hub.md) at the
        /// game's scale (the blueprint's tile is half a unit), drawn by PixelLab in the style of its conversion of the
        /// blueprint (tools/art/w01_scenery.json). The colliders follow the art, measured in its pixels (48 per unit, pivots
        /// at the bottom centre of each crop): one level bridge from wall to wall (the blueprint's raised terrace is dropped:
        /// two heights of the walkway made its arches jump); from the left, the city gate; the market; jump-through stairs
        /// (40 degrees) up to a jump-through landing at 3.54 and a solid flight on to the upper floor at 7.19, the deck of a
        /// viaduct (to the Residences), while the floor carries on under them (to the Central Plaza). Exits aren't wired
        /// yet: the walls are closed.
        /// </summary>
        static void BuildWesternEntrance(RoomBuild r)
        {
            string art = WesternEntranceArt + "/";
            r.DrawShell = false;
            r.Shell(leftOpen: false, rightOpen: false);
            r.Haze(YardHaze);
            r.Parallax("Backdrop", art + "Backdrop.png", 2f, new Vector2(0.95f, 0.7f), 6f, -100,
                new Color32(155, 158, 212, 255), new Color32(144, 137, 179, 255));
            r.Parallax("MidRuins", art + "MidRuins.png", 2f, new Vector2(0.82f, 0.6f), 5.5f, -90);

            // Heights and places, from the art (see tools/art/w01_scenery.json for each crop).
            // The stairs' art, once its kink is straightened (tools/art/w01_scenery.json): tread tops run straight from
            // (52, 254) to (262, 74), 3.75 units up a 4.375 run. Heights are worked down from the viaduct's deck: each
            // flight rises 3.75, so the landing is at 3.44 and the lower flight's foot 0.31 under the walkway's coping.
            const float stairsFoot = 41f;              // where the lower flight's tread line starts, under the floor
            const float run = 210f / 48f, rise = 180f / 48f;
            const float treadFoot = 46f / 48f;         // the art's bottom (row 300) below its tread tops' start (row 254)
            const float upper = 345f / 48f;            // 7.19: the viaduct's deck (row 40) over its piers' feet (row 385)
            const float landing = upper - rise;        // 3.44
            const float foot = landing - rise;         // -0.31
            float stairsTopX = stairsFoot + run;
            float landingEnd = stairsTopX + 248f / 48f; // the slab runs from x 50 to 298 of the landing's art
            float upperX = landingEnd + run;

            // One level bridge from wall to wall: the walkway's coping is the floor.
            // Front to back on the play plane: the walkway, the lower stairs, then the landing and the viaduct.
            r.WalkwayArt("Walkway", art + "Walkway.png", 0f, r.Width, 0f, order: PlayPlaneOrder + 1);

            // The gate.
            r.Spawn("from-outside", 3f, isDefault: true);
            // The gate, to walk through (the user: "second pillar should be behind while you pass through first pillar"):
            // its near half (the left pillar, to the middle of the opening) in front of her, its far half behind her.
            r.Prop("Gate_Front", art + "GateFront.png", 10.5f + 10f / 48f, 0f, "Foreground", -1);
            r.Prop("Gate_Back", art + "GateBack.png", 10.5f + 10f / 48f, 0f, "Midground", PlayPlaneOrder - 1);
            // The gate's top is one board (the user: "make collision only on top 1 flat, no need for middle arc part"),
            // solid, so jumping in the opening doesn't put her inside it and she can stand on it. It follows the lintel's
            // drawn top, which falls from the left capital to the spire: a straight line fitted to it (row = 0.0833 x + 38.7
            // in the gate's art, 4.8 degrees, within 3 px; the cornice overhanging at the far left left out), so she
            // stands on the stone, not above it ("here we stand on air"). x in the gate's crop, y from its top row; the
            // crop's bottom centre, x 155, row 288, is the pivot. The pillars and the opening stay open.
            Vector2 Gate(float x, float row) => new Vector2(10.5f + 10f / 48f + (x - 155f) / 48f, (288f - row) / 48f);
            float LintelTop(float x) => 0.0833f * x + 38.7f;
            r.SolidBoard("Gate_Top", Gate(28f, LintelTop(28f)), Gate(265f, LintelTop(265f)), 27f / 48f);
            r.Prop("Balustrade_1", art + "Balustrade.png", 16.6f, 0f, "Midground", -4);
            r.Prop("Balustrade_2", art + "Balustrade.png", 21.4f, 0f, "Midground", -4);
            r.Prop("Crates_Terrace", art + "Crates2.png", 19f, 0f, "Midground", -3);
            r.Prop("Lantern_Terrace", art + "Lantern.png", 24.3f, 0f, "Midground", -2);
            // Overgrowth on the walkway's edge, its vines hanging over the bridge (row 51 of its art is the edge).
            const float vineDrop = (128f - 51f) / 48f;
            r.Prop("Vines_Gate", art + "VineBush.png", 4.5f, -vineDrop, "Midground", PlayPlaneOrder + 2);
            r.Prop("Vines_Tree", art + "VineBush3.png", 25.5f, -vineDrop, "Midground", PlayPlaneOrder + 2);

            // The market, under the tree.
            // The tree sways in the wind (the user: "can we animate tree?"; PixelLab take A, 8 frames looping at 3 a
            // second: "it should be 2x slower"), and leaves fall from it in an endless stream, down to the walkway.
            SpriteRenderer tree = r.Prop("Tree", art + "TreeSway/Tree_00.png", 29f, 0f, "Midground", -8, scale: 2f);
            if (tree != null)
            {
                var sway = new Sprite[8];
                for (int i = 0; i < sway.Length; i++)
                    sway[i] = AssetDatabase.LoadAssetAtPath<Sprite>($"{art}TreeSway/Tree_{i:00}.png");
                tree.gameObject.AddComponent<SpriteLoop>().Configure(sway, 3f, startAtRandom: true);
            }
            AddFallingLeaves(r.Level, art + "Leaves.png", new Vector2(29f, 5f), new Vector2(8f, 3f));
            r.Prop("Lantern_Market", art + "Lantern.png", 31.2f, 0f, "Midground", -2);
            r.Prop("Market", art + "Market.png", 36.5f, 0f, "Midground", -3);

            // Up to the Residences; the floor carries on under the stairs and the viaduct to the Central Plaza.
            r.Prop("Arcade", art + "Arcade.png", 47.5f, 0f, "Midground", -9, scale: 1.4f);
            r.JumpThroughStairs("Stairs_Lower", stairsFoot - foot * run / rise, 0f, stairsTopX, landing, Color.clear, art: false);
            // The stairs, the landing and the viaduct stand behind the walkway's coping, so it runs on unbroken in front of
            // their feet (drawn in front, the stairs' base covered it).
            r.Prop("Stairs", art + "Stairs.png", stairsFoot + 118.5f / 48f, foot - treadFoot, "Midground", PlayPlaneOrder);
            r.OneWayFloor("Stairs_Landing", r.Level, stairsTopX, landingEnd, landing, null);
            r.Prop("Landing", art + "Landing.png", stairsTopX + 130f / 48f, landing - 174f / 48f, "Midground", PlayPlaneOrder - 1);
            // Jump-through, so she can drop off it anywhere (the user: "at any point you should be able to drop down"); the
            // landing ends at its foot, so it's the only way on and she takes it.
            r.JumpThroughStairs("Stairs_Upper", landingEnd, landing, upperX, upper, Color.clear, art: false);
            r.Prop("StairsUpper", art + "StairsUpper.png", landingEnd + 118.5f / 48f, landing - treadFoot, "Midground", PlayPlaneOrder + 1);
            // The viaduct: its deck's left end (x 33 of its art) a little under the stairs' top, its piers on the floor.
            float deckLeft = upperX - 0.1f;
            r.Prop("Viaduct", art + "Viaduct.png", deckLeft + (198f - 6f) / 48f, 0f, "Midground", PlayPlaneOrder - 1);
            r.OneWayFloor("Upper_Floor", r.Level, upperX, r.Width - 1f, upper, null); // the deck: jump-through, to drop off too
            r.Prop("Banner_Viaduct", art + "Banner.png", deckLeft + (150f - 33f) / 48f, upper - 70f / 48f - 199f / 48f, "Midground", -1);
            r.Prop("Lantern_Upper", art + "Lantern.png", deckLeft + 4.4f, upper, "Midground", PlayPlaneOrder); // on the deck, before its balustrade
            r.Prop("Crates_Floor", art + "Crates.png", 52.3f, 0f, "Midground", -3);
            r.Prop("Vines_Stairs", art + "VineBush2.png", 47.5f, -vineDrop, "Midground", PlayPlaneOrder + 2);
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
            RoomTransitionChannel channel, Action<RoomBuild> content, float height = RoomHeight, float depth = 2f)
        {
            string path = $"{RoomsFolder}/{name}.unity";
            Scene scene = OpenFreshScene(path, keepCamera: false, keepLight: true);
            channel = EnsureChannel(); // see BuildCoreScene
            shared = ReloadShared();

            var root = new GameObject("Room") { layer = LayerMask.NameToLayer("RoomBounds") };
            var room = root.AddComponent<Room>();
            var bounds = root.AddComponent<BoxCollider2D>();
            bounds.isTrigger = true;
            bounds.offset = new Vector2(width * 0.5f, (height - depth) * 0.5f); // y from -depth to height
            bounds.size = new Vector2(width, height + depth);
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
            var dialogue = EnsureAsset<DialogueChannel>(DialoguePath);
            var dialogueUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(DialogueUxmlPath);
            var promptUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(InteractPromptUxmlPath);
            PanelSettings panelSettings = EnsurePanelSettings();
            var restMenuUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(RestMenuUxmlPath);
            var titleRequested = EnsureAsset<EventChannel>(TitleRequestedPath);
            var saveSlots = EnsureAsset<SaveSlotChannel>(SaveSlotsPath);
            var quitToTitle = EnsureAsset<EventChannel>(QuitToTitlePath);
            var pauseRequested = EnsureAsset<EventChannel>(PauseRequestedPath);
            var titleUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(TitleMenuUxmlPath);
            var pauseUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(PauseMenuUxmlPath);
            var hudUxml = AssetDatabase.LoadAssetAtPath<VisualTreeAsset>(GameHudUxmlPath);
            playerPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SandboxBuilder.PlayerPrefabPath);
            var square = AssetDatabase.LoadAssetAtPath<Sprite>(SandboxBuilder.SquareSpritePath);

            Camera cam = null;
            foreach (GameObject root in scene.GetRootGameObjects())
                if (root.TryGetComponent(out cam)) break;
            if (cam == null) throw new InvalidOperationException("The scene template has no camera.");
            cam.orthographic = true;
            float orthoSize = ViewHeight * 0.5f; // D20: the screen's own resolution, 10 units of view height
            cam.orthographicSize = orthoSize;
            cam.backgroundColor = SandboxBuilder.BackgroundColor;
            cam.transform.position = new Vector3(0f, 1.5f, -10f);
            if (!cam.TryGetComponent<CinemachineBrain>(out _)) cam.gameObject.AddComponent<CinemachineBrain>();

            // D20 replaces D17's pixel-perfect output: the camera renders at the screen's resolution, so Ren's art
            // keeps its detail. The kept template camera may still carry the old component.
            if (cam.TryGetComponent(out PixelPerfectCamera pixelPerfect)) Object.DestroyImmediate(pixelPerfect);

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
            // Crouching and looking up pan the camera from where the confiner put it (added after the confiner).
            var pan = cmObject.AddComponent<CameraPan>();
            pan.Confiner = confiner;
            pan.Source = player.GetComponent<PlayerLook>();

            var game = new GameObject("Game");
            var session = game.AddComponent<GameSession>();
            var sessionSo = new SerializedObject(session);
            sessionSo.FindProperty("defaultRespawn.room").stringValue = StartRoom;
            sessionSo.FindProperty("defaultRespawn.spawn").stringValue = "start";
            sessionSo.FindProperty("rested").objectReferenceValue = rested;
            // While testing, every ability is unlocked (the user, 2026-11-30); the final game turns this off.
            sessionSo.FindProperty("startWithAllAbilities").boolValue = true;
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
            loaderSo.ApplyModifiedPropertiesWithoutUndo();

            // D25: the game opens on the title; a save slot starts or continues a campaign (the session's start room is
            // where a new one begins).
            var flow = game.AddComponent<GameFlow>();
            flow.Configure(session, loader, titleRequested, saveSlots, quitToTitle);
            EditorUtility.SetDirty(flow);

            var debugHud = new GameObject("DebugHud").AddComponent<DebugHud>();
            var debugHudSo = new SerializedObject(debugHud);
            debugHudSo.FindProperty("menuOpen").objectReferenceValue = menuOpen;
            debugHudSo.ApplyModifiedPropertiesWithoutUndo();

            // The HUD (D25): portrait, health, guard, heals and currency, under every menu.
            var hudObject = new GameObject("GameHud");
            var hudDocument = hudObject.AddComponent<UIDocument>();
            hudDocument.panelSettings = panelSettings;
            hudDocument.visualTreeAsset = hudUxml;
            hudDocument.sortingOrder = -10;
            var hud = hudObject.AddComponent<GameHud>();
            var hudSo = new SerializedObject(hud);
            hudSo.FindProperty("document").objectReferenceValue = hudDocument;
            hudSo.FindProperty("playerHealth").objectReferenceValue = health;
            hudSo.FindProperty("playerHealing").objectReferenceValue = player.GetComponent<PlayerHealing>();
            hudSo.FindProperty("playerGuard").objectReferenceValue = player.GetComponent<PlayerGuard>();
            hudSo.FindProperty("menuOpen").objectReferenceValue = menuOpen;
            hudSo.ApplyModifiedPropertiesWithoutUndo();

            // The title menu (D25): Start, then the three save slots; above everything.
            var titleObject = new GameObject("TitleMenu");
            var titleDocument = titleObject.AddComponent<UIDocument>();
            titleDocument.panelSettings = panelSettings;
            titleDocument.visualTreeAsset = titleUxml;
            titleDocument.sortingOrder = 20;
            var titleMenu = titleObject.AddComponent<TitleMenu>();
            var titleSo = new SerializedObject(titleMenu);
            titleSo.FindProperty("document").objectReferenceValue = titleDocument;
            titleSo.FindProperty("titleRequested").objectReferenceValue = titleRequested;
            titleSo.FindProperty("menuOpen").objectReferenceValue = menuOpen;
            titleSo.FindProperty("slotRequests").objectReferenceValue = saveSlots;
            titleSo.ApplyModifiedPropertiesWithoutUndo();

            // The pause menu (D25): Resume, Quit to title, Quit game.
            var pauseMenuObject = new GameObject("PauseMenu");
            var pauseDocument = pauseMenuObject.AddComponent<UIDocument>();
            pauseDocument.panelSettings = panelSettings;
            pauseDocument.visualTreeAsset = pauseUxml;
            pauseDocument.sortingOrder = 10;
            var pauseMenu = pauseMenuObject.AddComponent<PauseMenu>();
            var pauseMenuSo = new SerializedObject(pauseMenu);
            pauseMenuSo.FindProperty("document").objectReferenceValue = pauseDocument;
            pauseMenuSo.FindProperty("pauseRequested").objectReferenceValue = pauseRequested;
            pauseMenuSo.FindProperty("menuOpen").objectReferenceValue = menuOpen;
            pauseMenuSo.FindProperty("quitToTitle").objectReferenceValue = quitToTitle;
            pauseMenuSo.ApplyModifiedPropertiesWithoutUndo();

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
            // NPC dialogue (docs/design/hub.md): a box at the bottom of the screen.
            var dialogueObject = new GameObject("DialogueBox");
            var dialogueDocument = dialogueObject.AddComponent<UIDocument>();
            dialogueDocument.panelSettings = panelSettings;
            dialogueDocument.visualTreeAsset = dialogueUxml;
            var dialogueBox = dialogueObject.AddComponent<DialogueBox>();
            var dialogueSo = new SerializedObject(dialogueBox);
            dialogueSo.FindProperty("document").objectReferenceValue = dialogueDocument;
            dialogueSo.FindProperty("dialogue").objectReferenceValue = dialogue;
            dialogueSo.ApplyModifiedPropertiesWithoutUndo();
            // The prompt above whatever the player can use (a door, an NPC, the shrine): "E  Rest".
            var promptObject = new GameObject("InteractPrompt");
            var promptDocument = promptObject.AddComponent<UIDocument>();
            promptDocument.panelSettings = panelSettings;
            promptDocument.visualTreeAsset = promptUxml;
            var prompt = promptObject.AddComponent<InteractPrompt>();
            var promptSo = new SerializedObject(prompt);
            promptSo.FindProperty("document").objectReferenceValue = promptDocument;
            promptSo.FindProperty("interactor").objectReferenceValue = player.GetComponent<PlayerInteractor>();
            promptSo.FindProperty("input").objectReferenceValue = player.GetComponent<PlayerInputReader>();
            promptSo.FindProperty("menuOpen").objectReferenceValue = menuOpen;
            promptSo.ApplyModifiedPropertiesWithoutUndo();

            var menuReader = restMenuObject.AddComponent<MenuInputReader>();
            var menuReaderSo = new SerializedObject(menuReader);
            SerializedProperty menus = menuReaderSo.FindProperty("menus");
            MonoBehaviour[] driven = { titleMenu, pauseMenu, restMenu };
            menus.arraySize = driven.Length;
            for (int i = 0; i < driven.Length; i++) menus.GetArrayElementAtIndex(i).objectReferenceValue = driven[i];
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
            // Hitboxes over the game view, switched on in the menu (the user, 2026-12-02)
            var overlay = menu.gameObject.AddComponent<HitboxOverlay>();
            overlay.Configure(
                LayerMask.GetMask("Player", "PlayerHitbox", "Enemy", "EnemyHitbox", "Hazard"),
                LayerMask.GetMask("Player", "PlayerHitbox"),
                LayerMask.GetMask("EnemyHitbox", "Hazard"));
            // The world's collision too, from the menu's Show World Collision (the user, 2026-12-02)
            overlay.ConfigureWorld(
                LayerMask.GetMask("Ground", "OneWayPlatform", "Interactable"),
                LayerMask.GetMask("OneWayPlatform"),
                LayerMask.GetMask("Interactable"));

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
                if (id == WeaponId.Sword)
                {
                    weapons.Add(Upgraded(SandboxBuilder.EnsureCombatSettings()));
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
                weapons.Add(Upgraded(weapon));
            }
            return weapons;
        }

        /// <summary>
        /// Gives each enemy prefab a Posture (docs/design/combat.md) if it has none: 2 for the Crawler, Shooter and
        /// Flyer, 3 for the Charger, 6 for the Armoured. A perfect block deals 3, so the small ones break in one.
        /// </summary>
        static void AddMissingEnemyPosture(GameObject crawler)
        {
            var postures = new (string path, float max)[]
            {
                (AssetDatabase.GetAssetPath(crawler), 2f), (ShooterPrefabPath, 2f), (FlyerPrefabPath, 2f),
                (ChargerPrefabPath, 3f), (ArmouredPrefabPath, 6f), (HuskPrefabPath, 2f),
            };
            foreach ((string path, float max) in postures)
            {
                if (string.IsNullOrEmpty(path) || AssetDatabase.LoadAssetAtPath<GameObject>(path) == null) continue;
                GameObject root = PrefabUtility.LoadPrefabContents(path);
                try
                {
                    if (root.GetComponent<Posture>() != null) continue;
                    root.AddComponent<Posture>().Configure(max);
                    PrefabUtility.SaveAsPrefabAsset(root, path);
                }
                finally
                {
                    PrefabUtility.UnloadPrefabContents(root);
                }
            }
        }

        /// <summary>Brings a weapon asset up to the current presets once (WeaponPresets.Upgrade), keeping later tuning.</summary>
        static WeaponDefinition Upgraded(WeaponDefinition weapon)
        {
            if (WeaponPresets.Upgrade(weapon))
            {
                EditorUtility.SetDirty(weapon);
                Debug.Log($"[TestingGroundBuilder] Upgraded {weapon.name} to weapon presets v{WeaponPresets.CurrentVersion}.");
            }
            return weapon;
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
                heroSprite.localPosition = new Vector3(0f, -HeroFeetSink, 0f);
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

                // With drawn swings, the graybox swing box and charge glow go (PlayerCombat still toggles them, hidden).
                bool drawnSwings = controller.layers[0].stateMachine.states.Any(s => s.state.name == PlayerAnimator.DefaultWeaponPrefix + "_forward");
                foreach (string placeholder in new[] { "SlashVisual", "ChargeGlow" })
                {
                    Transform part = root.transform.Find(placeholder);
                    if (part != null) part.gameObject.SetActive(!drawnSwings);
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

        /// <summary>Jump-through floors (docs/design/world-elements.md): the movement settings treat OneWayPlatform as one-way.</summary>
        static void EnsureMovementOneWayFloors()
        {
            var movement = AssetDatabase.LoadAssetAtPath<PlayerMovementSettings>(MovementSettingsPath);
            if (movement == null) return;
            int oneWay = LayerMask.GetMask("OneWayPlatform");
            if ((movement.oneWayLayers.value & oneWay) != 0 && (movement.groundLayers.value & oneWay) != 0) return;
            movement.oneWayLayers |= oneWay;
            movement.groundLayers |= oneWay;
            EditorUtility.SetDirty(movement);
        }

        static void AddMissingPlayerWeapons(List<WeaponDefinition> weapons, BoolEventChannel menuOpen, EventChannel pauseRequested)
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
                if (root.TryGetComponent(out PlayerInputReader reader))
                {
                    if (reader.MenuOpenChannel == null) reader.MenuOpenChannel = menuOpen;
                    reader.PauseChannel = pauseRequested; // Pause opens the pause menu (D25)
                }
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

        static PlayerSprintSettings EnsureSprintSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerSprintSettings>(SprintSettingsPath);
            if (settings != null) return settings;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(SprintSettingsPath));
            settings = ScriptableObject.CreateInstance<PlayerSprintSettings>();
            AssetDatabase.CreateAsset(settings, SprintSettingsPath);
            return settings;
        }

        static PlayerSlideSettings EnsureSlideSettings()
        {
            var settings = AssetDatabase.LoadAssetAtPath<PlayerSlideSettings>(SlideSettingsPath);
            if (settings != null) return settings;
            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(SlideSettingsPath));
            settings = ScriptableObject.CreateInstance<PlayerSlideSettings>();
            AssetDatabase.CreateAsset(settings, SlideSettingsPath);
            return settings;
        }

        /// <summary>Adds the slide to the Player prefab if missing.</summary>
        static void AddMissingPlayerSlide(PlayerSlideSettings settings)
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out PlayerSlide slide)) slide = root.AddComponent<PlayerSlide>();
                if (slide.Settings == null) slide.Settings = settings;
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Points her attacks at the hit areas cut from her clips (D23; tools/art/hit_shapes.py tools/art/hero.json).</summary>
        static void SetPlayerHitShapes()
        {
            var shapes = AssetDatabase.LoadAssetAtPath<TextAsset>(HeroHitShapesPath);
            if (shapes == null) Debug.LogWarning("No " + HeroHitShapesPath + ": her attacks use their boxes. Run tools/art/hit_shapes.py tools/art/hero.json");
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out PlayerCombat combat) || combat.HitShapes == shapes) return;
                combat.HitShapes = shapes;
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Her hurtbox takes a shape per animation (D24; tools/art/hurtboxes.py tools/art/hero.json): lower when she
        /// crouches, forward when she runs. The clip comes from her sprite (Visual/Sprite).
        /// </summary>
        static void SetPlayerClipHurtbox()
        {
            var shapes = AssetDatabase.LoadAssetAtPath<TextAsset>(HeroHurtboxesPath);
            if (shapes == null) Debug.LogWarning("No " + HeroHurtboxesPath + ": her hurtbox keeps one shape. Run tools/art/hurtboxes.py tools/art/hero.json");
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                Transform sprite = root.transform.Find("Visual/Sprite");
                if (sprite == null || !root.TryGetComponent(out PlayerHurtbox hurtbox)) return;
                if (!root.TryGetComponent(out ClipHurtbox clips)) clips = root.AddComponent<ClipHurtbox>();
                clips.Configure(shapes, sprite.GetComponent<SpriteRenderer>(), hurtbox.Collider);
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Gives the Player prefab her narrow hurtbox, her movement capsule on PlayerBody (D22), if missing.</summary>
        static void AddMissingPlayerHurtbox()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (SandboxBuilder.AddPlayerHurtbox(root)) PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Adds the player's noise (enemies hear her run, not walk) to the Player prefab if missing.</summary>
        static void AddMissingPlayerNoise()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (root.TryGetComponent(out PlayerNoise _)) return;
                root.AddComponent<PlayerNoise>();
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>Adds crouch and look up to the Player prefab if missing (the camera's CameraPan reads it).</summary>
        static void AddMissingPlayerLook()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (!root.TryGetComponent(out PlayerLook _)) root.AddComponent<PlayerLook>();
                Transform oldTarget = root.transform.Find("CameraTarget"); // the first version moved a follow target
                if (oldTarget != null) UnityEngine.Object.DestroyImmediate(oldTarget.gameObject);
                PrefabUtility.SaveAsPrefabAsset(root, SandboxBuilder.PlayerPrefabPath);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }

        /// <summary>
        /// Sprint is off (the user, 2026-12-02: "deactivate sprint all together, we might archive that feature"): takes
        /// PlayerSprint off the Player prefab, so running never turns into a sprint. Its code, settings and tests stay
        /// until the user decides whether to archive it.
        /// </summary>
        static void RemovePlayerSprint()
        {
            GameObject root = PrefabUtility.LoadPrefabContents(SandboxBuilder.PlayerPrefabPath);
            try
            {
                if (root.TryGetComponent(out PlayerSprint sprint)) UnityEngine.Object.DestroyImmediate(sprint, true);
                if (root.TryGetComponent(out PlayerAbilities abilities)) abilities.SetWithoutSession(AbilityId.Sprint, false);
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

                if (!root.TryGetComponent(out PlayerGuard guard)) guard = root.AddComponent<PlayerGuard>();
                if (guard.Settings == null) guard.Settings = guardSettings;
                // Her guard is drawn now (the sword_guard clips, 2026-11-30), so the placeholder shield bar goes.
                Transform shieldBar = root.transform.Find("Visual/GuardVisual");
                if (shieldBar != null)
                {
                    var guardSo = new SerializedObject(guard);
                    guardSo.FindProperty("guardVisual").objectReferenceValue = null;
                    guardSo.ApplyModifiedPropertiesWithoutUndo();
                    UnityEngine.Object.DestroyImmediate(shieldBar.gameObject);
                }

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

        /// <summary>
        /// The Burnished Husk (docs/design/enemies.md), the first enemy with final art. His behaviour is still to be
        /// agreed; for now he's a Crawler at a shamble: he walks at the speed his walk is drawn at, stands a moment at
        /// each wall or ledge before turning, and hurts on contact. 3 hits, worth 10. Animated by WalkerAnimator from
        /// tools/art/husk.json (a cream block until it's built). Kept if it exists; delete it to regenerate.
        /// </summary>
        static void EnsureHuskPrefab(Sprite square)
        {
            var existing = AssetDatabase.LoadAssetAtPath<GameObject>(HuskPrefabPath);
            // His hurtbox is his newest part (not Senses: MeleeAttacker requires that, so Unity adds it to an old prefab)
            if (existing != null && existing.GetComponent<ClipHurtbox>() != null) return;
            if (existing != null) AssetDatabase.DeleteAsset(HuskPrefabPath); // from before his shaped hurtbox: build him again

            // D22: his body (walls, floors) on EnemyBody; his hurtbox, below, on Enemy, which is what Ren's attacks find
            var root = new GameObject("Husk") { layer = LayerMask.NameToLayer("EnemyBody") };
            var body = root.AddComponent<Rigidbody2D>();
            body.gravityScale = 4f;
            body.freezeRotation = true;
            body.interpolation = RigidbodyInterpolation2D.Interpolate;
            var box = root.AddComponent<BoxCollider2D>();
            box.size = new Vector2(0.8f, 1.9f); // his hunched walk is about 1.95 tall, his idle 2.1
            box.offset = new Vector2(0f, 0.95f); // pivot at the feet
            // No friction, as on the player: friction would take speed off every step, and his feet would slide on the floor.
            box.sharedMaterial = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(Root + "/Settings/Physics/NoFriction.physicsMaterial2D");
            root.AddComponent<Health>().Configure(3, 0f);

            var visual = new GameObject("Visual").transform;
            visual.SetParent(root.transform, false);
            var sprite = new GameObject("Sprite").AddComponent<SpriteRenderer>();
            sprite.transform.SetParent(visual, false);
            sprite.sortingLayerName = "Characters";
            sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>(HuskIdleFramePath);
            Animator animator = null;
            if (sprite.sprite != null)
            {
                sprite.transform.localPosition = new Vector3(0f, -HeroFeetSink, 0f); // into the floor, as Ren's are
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(HuskControllerPath);
                if (controller != null)
                {
                    animator = sprite.gameObject.AddComponent<Animator>();
                    animator.runtimeAnimatorController = controller;
                }
            }
            else
            {
                sprite.sprite = square;
                sprite.color = HuskColor;
                sprite.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                sprite.transform.localScale = new Vector3(0.8f, 1.9f, 1f);
            }

            // His hurtbox (the user, 2026-12-02: no hit where nothing is drawn): his torso, legs and head, not the rags
            // trailing behind him; measured on his idle and walk frames at 105.2 px per unit (about 0.2 behind his
            // feet to 0.27 in front, hunched forward as he walks). Under the visual, so it turns with him.
            var hurtboxObject = new GameObject("Hurtbox") { layer = LayerMask.NameToLayer("Enemy") };
            hurtboxObject.transform.SetParent(visual, false);
            var hurtbox = hurtboxObject.AddComponent<BoxCollider2D>();
            hurtbox.size = new Vector2(0.46f, 1.95f);
            hurtbox.offset = new Vector2(0.04f, 0.975f);
            // a trigger: its shape moves with his animation (D24) and his layer meets the ground; it mustn't push on walls
            hurtbox.isTrigger = true;

            var walker = root.AddComponent<PatrolWalker>();
            walker.GroundLayers = LayerMask.GetMask("Ground", "OneWayPlatform");
            // His walk's planted foot slides back 8.5 px a frame: at 12 fps (tools/art/husk.json) and 105.2 px per unit,
            // 0.97 units/s, half Ren's walk (the user, 2026-12-02: 15 fps and 1.2 units/s was "way too smooth and fast"
            // for an enemy, "like older flash games"; 8 fps and 0.65 was "too skippy between frames"). Change both
            // together, or his feet slide.
            walker.MoveSpeed = 0.97f;
            walker.TurnPauseSeconds = 1.5f;
            // A hit shoves him back about 0.4 units, feet on the floor (the user, 2026-12-02: the Crawler's knockback,
            // a hop 1.8 units back, was "really goofy" on a porcelain figure). 3 units/s, slowing at 12 units/s². He's
            // stunned as long as his hurt clip plays: 8 frames at 12 fps (tools/art/husk.json).
            walker.ConfigureHitReaction(new Vector2(3f, 0f), 8f / 12f, 12f);

            // What he notices (the user, 2026-12-02: "area of detection and hear"): sight 6 units ahead, hearing 6 units
            // all round (running, dashing and landing carry; slow walking is silent), touch 0.6 from his middle.
            root.AddComponent<Senses>().Configure(LayerMask.GetMask("Player"), LayerMask.GetMask("Ground"));
            var walkerSo = new SerializedObject(walker);
            walkerSo.FindProperty("visual").objectReferenceValue = visual;
            walkerSo.FindProperty("startDirection").intValue = -1;
            walkerSo.ApplyModifiedPropertiesWithoutUndo();

            // His attacks (the user, 2026-12-02): mindless, "randomly hostile", so he picks one at random and now and
            // then swings at nothing. Timings are his clips' ticks at 12 fps (tools/art/husk.json): change both together.
            const float tick = 1f / 12f;
            const float chase = 1.45f; // his walk played 1.5x (18 fps): there's no run art yet, so he chases at a hurried shamble
            var attacker = root.AddComponent<MeleeAttacker>();
            attacker.Configure(chase,
                new MeleeAttacker.Attack
                {
                    // The running grab: mid-chase he throws both arms out and pitches forward after them.
                    name = "seize", minReach = 2.2f, maxReach = 3.6f, onlyWhileChasing = true,
                    windupSeconds = 5 * tick, activeSeconds = 6 * tick, recoverySeconds = 6 * tick,
                    windupMoveSpeed = chase, activeMoveSpeed = 4f, // 2 units of lunge, cut short where the grab lands
                    damage = 2, hitOffset = new Vector2(1f, 1.2f), hitSize = new Vector2(1.2f, 0.9f),
                },
                new MeleeAttacker.Attack
                {
                    // The backhand: arm drawn back, one swing across at chest height.
                    name = "slash", minReach = 0f, maxReach = 1.3f,
                    windupSeconds = 6 * tick, activeSeconds = 3 * tick, recoverySeconds = 5 * tick,
                    damage = 1, hitOffset = new Vector2(0.8f, 1.25f), hitSize = new Vector2(1.2f, 0.9f),
                },
                new MeleeAttacker.Attack
                {
                    // The stumble: he trips forward, an arm flung out in a wild arc, and is slow to right himself. His
                    // body lurches 0.6 units forward in it, so not from point-blank (he'd fall into her): from a step off.
                    name = "swipe", minReach = 0.7f, maxReach = 1.6f,
                    windupSeconds = 5 * tick, activeSeconds = 3 * tick, recoverySeconds = 8 * tick,
                    damage = 1, hitOffset = new Vector2(0.9f, 1.2f), hitSize = new Vector2(1.4f, 1f),
                });
            attacker.SetRestSeconds(0.6f, 1.4f);
            // his attacks hit with the areas cut from their frames (D23; tools/art/hit_shapes.py tools/art/husk.json)
            attacker.HitShapes = AssetDatabase.LoadAssetAtPath<TextAsset>(HuskHitShapesPath);
            attacker.AimlessChancePerSecond = 0.08f; // a swing at nothing every 12 s or so
            var attackerSo = new SerializedObject(attacker);
            // He stands 1.2 units from her centre (her near edge 0.8 away): in reach of both close attacks, so standing
            // still in front of him she gets either at random.
            attackerSo.FindProperty("stopDistance").floatValue = 1.2f;
            attackerSo.ApplyModifiedPropertiesWithoutUndo();
            root.AddComponent<WalkerAnimator>().Configure(animator);

            var contact = root.AddComponent<ContactDamage>();
            contact.TargetLayers = LayerMask.GetMask("Player");
            var contactSo = new SerializedObject(contact);
            contactSo.FindProperty("area").objectReferenceValue = hurtbox; // touching him, not the air round him, hurts
            contactSo.ApplyModifiedPropertiesWithoutUndo();
            // D24: a shape per animation (tools/art/hurtboxes.py tools/art/husk.json): forward as he lunges, back as he flinches
            if (animator != null)
                root.AddComponent<ClipHurtbox>().Configure(AssetDatabase.LoadAssetAtPath<TextAsset>(HuskHurtboxesPath), sprite, hurtbox);

            root.AddComponent<HitFlash>();
            // Porcelain: hits jolt his sprite and break shards off him; he shatters when he dies (the user, 2026-12-02).
            root.AddComponent<HitShake>().Configure(sprite.transform);
            root.AddComponent<ShardBurst>().Configure(AddHuskShards(root.transform));
            root.AddComponent<CurrencyReward>().Amount = 10;
            root.AddComponent<PersistentId>();
            root.AddComponent<StayDefeatedUntilRest>();

            SandboxBuilder.EnsureFolder(Path.GetDirectoryName(HuskPrefabPath));
            PrefabUtility.SaveAsPrefabAsset(root, HuskPrefabPath);
            Object.DestroyImmediate(root);
        }

        /// <summary>
        /// The Husk's shards: a particle system (emission off; <see cref="ShardBurst"/> emits) drawing pieces of
        /// porcelain cut from his own art (tools/art/husk_shards.py, a 4x2 sheet), lit like sprites, falling,
        /// bouncing off the ground and fading. A child of his root, not of the mirrored visual.
        /// </summary>
        /// <summary>
        /// Leaves falling from a tree in an endless stream (the user, 2026-12-02: "it seems that it's endless stream of
        /// falling leaves"): a particle system that starts inside the canopy (<paramref name="canopy"/>, its centre and
        /// size in room units), drifts and flutters down, and passes behind the walkway's coping, which hides it from there
        /// on. Prewarmed, so the stream is already falling when the room loads; scaled time, so a pause stops it. Its
        /// sheet (<paramref name="sheetPath"/>) holds a row of 8 tumbling frames per leaf in 32 px cells: each particle takes
        /// a leaf at random and tumbles through its row; the quad itself never rotates, so the pixels stay crisp.
        /// </summary>
        static void AddFallingLeaves(Transform parent, string sheetPath, Vector2 canopy, Vector2 size)
        {
            var go = new GameObject("FallingLeaves");
            go.transform.SetParent(parent, false);
            go.transform.position = canopy;
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.loop = true;
            main.prewarm = true;
            main.duration = 8f;
            main.startLifetime = 16f;                      // long enough to reach the walkway from anywhere in the canopy
            main.startSpeed = 0f;
            main.startSize = new ParticleSystem.MinMaxCurve(0.36f, 0.5f); // a 32 px cell: the leaf about a third of a unit
            main.gravityModifier = 0f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 48;

            var emission = ps.emission;
            emission.rateOverTime = 1.4f;
            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Box;
            shape.scale = new Vector3(size.x, size.y, 0f);

            var fall = ps.velocityOverLifetime;
            fall.enabled = true;
            fall.space = ParticleSystemSimulationSpace.World;
            fall.x = new ParticleSystem.MinMaxCurve(-0.1f, 0.35f); // drifting a little with the wind
            fall.y = new ParticleSystem.MinMaxCurve(-0.85f, -0.55f);
            fall.z = new ParticleSystem.MinMaxCurve(0f, 0f);
            var flutter = ps.noise;
            flutter.enabled = true;
            flutter.strength = 0.35f;
            flutter.frequency = 0.4f;
            flutter.scrollSpeed = 0.3f;
            var appear = ps.colorOverLifetime; // fade in, so a leaf doesn't pop into being
            appear.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.03f), new GradientAlphaKey(1f, 1f) });
            appear.color = gradient;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 8;
            sheet.numTilesY = 2;
            sheet.animation = ParticleSystemAnimationType.SingleRow;
            sheet.rowMode = ParticleSystemAnimationRowMode.Random; // each leaf picks one of the two
            sheet.timeMode = ParticleSystemAnimationTimeMode.FPS;
            sheet.fps = 6f;                                          // a tumble in about 1.3 s
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 7.99f);

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = EnsureSheetMaterial(sheetPath, Path.ChangeExtension(sheetPath, ".mat"));
            renderer.sortingLayerName = "Midground";
            // In front of the tree, the market and its props (the user: "it should be at front"), behind the walkway.
            renderer.sortingOrder = -1;
            renderer.flip = new Vector3(0.5f, 0f, 0f);              // half of them mirrored
            ps.Play();
        }

        /// <summary>A lit sprite material showing the sheet at <paramref name="texturePath"/>, for a particle system's leaves.</summary>
        static Material EnsureSheetMaterial(string texturePath, string materialPath)
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(texturePath);
            if (texture == null) Debug.LogError("Missing " + texturePath + ": run tools/art/build_scenery.py");
            var material = AssetDatabase.LoadAssetAtPath<Material>(materialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"));
                AssetDatabase.CreateAsset(material, materialPath);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
        }

        static ParticleSystem AddHuskShards(Transform parent)
        {
            var go = new GameObject("Shards");
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

            var main = ps.main;
            main.playOnAwake = false;
            main.loop = false;
            main.duration = 1f;
            main.startLifetime = new ParticleSystem.MinMaxCurve(1.3f, 1.9f);
            main.startSpeed = 0f; // ShardBurst gives each its velocity
            main.startSize = new ParticleSystem.MinMaxCurve(0.26f, 0.46f); // 1.1 to 2 times his own scale (0.23 a cell)
            main.gravityModifier = 2.2f;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            main.maxParticles = 150;

            var emission = ps.emission;
            emission.enabled = false;
            var shape = ps.shape;
            shape.enabled = false;

            var fade = ps.colorOverLifetime;
            fade.enabled = true;
            var gradient = new Gradient();
            gradient.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.7f), new GradientAlphaKey(0f, 1f) });
            fade.color = gradient;

            var collision = ps.collision;
            collision.enabled = true;
            collision.type = ParticleSystemCollisionType.World;
            collision.mode = ParticleSystemCollisionMode.Collision2D;
            collision.collidesWith = LayerMask.GetMask("Ground", "OneWayPlatform");
            collision.bounce = 0.3f;
            collision.dampen = 0.45f;
            collision.radiusScale = 0.4f;
            collision.quality = ParticleSystemCollisionQuality.High;

            var sheet = ps.textureSheetAnimation;
            sheet.enabled = true;
            sheet.mode = ParticleSystemAnimationMode.Grid;
            sheet.numTilesX = 4;
            sheet.numTilesY = 2;
            sheet.animation = ParticleSystemAnimationType.WholeSheet;
            sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0f); // each keeps its piece
            sheet.startFrame = new ParticleSystem.MinMaxCurve(0f, 7.99f); // a random piece of the 8
            sheet.cycleCount = 1;

            var renderer = go.GetComponent<ParticleSystemRenderer>();
            renderer.renderMode = ParticleSystemRenderMode.Billboard;
            renderer.sharedMaterial = EnsureHuskShardMaterial();
            renderer.sortingLayerName = "Effects";
            return ps;
        }

        /// <summary>The shards' material: the sprites' 2D lit shader, so the room's lights tint them as they do him.</summary>
        static Material EnsureHuskShardMaterial()
        {
            var texture = AssetDatabase.LoadAssetAtPath<Texture2D>(HuskShardSheetPath);
            if (texture == null) Debug.LogError("Missing " + HuskShardSheetPath + ": run tools/art/husk_shards.py");
            var material = AssetDatabase.LoadAssetAtPath<Material>(HuskShardMaterialPath);
            if (material == null)
            {
                material = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Lit-Default"));
                AssetDatabase.CreateAsset(material, HuskShardMaterialPath);
            }
            material.mainTexture = texture;
            EditorUtility.SetDirty(material);
            return material;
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
            /// A slope whose surface runs straight from (<paramref name="x0"/>, <paramref name="y0"/>) to
            /// (<paramref name="x1"/>, <paramref name="y1"/>), left to right, solid below it down to a unit under its
            /// lower end (stand it on a floor or a block). Graybox art: a wedge.
            /// </summary>
            public void Slope(string name, float x0, float y0, float x1, float y1, Color color, bool art = true)
            {
                float low = Mathf.Min(y0, y1);
                var go = new GameObject(name) { layer = ground };
                go.transform.SetParent(level, false);
                go.AddComponent<PolygonCollider2D>().points = new[]
                {
                    new Vector2(x0, y0), new Vector2(x1, y1), new Vector2(x1, low - 1f), new Vector2(x0, low - 1f),
                };

                if (!art) return; // the room's art draws it
                var wedge = new GameObject("Art");
                wedge.transform.SetParent(go.transform, false);
                bool rising = y1 > y0;
                wedge.transform.localPosition = new Vector3(rising ? x0 : x1, low, 0f);
                wedge.transform.localScale = new Vector3(rising ? x1 - x0 : x0 - x1, Mathf.Abs(y1 - y0), 1f);
                var sr = wedge.AddComponent<SpriteRenderer>();
                sr.sprite = SandboxBuilder.EnsureWedgeSprite();
                sr.color = color;
                sr.sortingLayerName = "Midground";
            }

            /// <summary>
            /// A solid board on the Ground layer whose top runs straight from <paramref name="from"/> to <paramref name="to"/>
            /// (it may slope), <paramref name="thickness"/> units deep, with no sprite: the art draws it.
            /// </summary>
            public void SolidBoard(string name, Vector2 from, Vector2 to, float thickness)
            {
                var go = new GameObject(name) { layer = ground };
                go.transform.SetParent(level, false);
                var down = new Vector2(0f, thickness);
                go.AddComponent<PolygonCollider2D>().points = new[] { from, to, to - down, from - down };
            }

            /// <summary>The room's level root, for helpers that take a parent.</summary>
            public Transform Level => level;

            /// <summary>
            /// A walkway drawn by tiling <paramref name="path"/> (its top edge is the floor) from <paramref name="xMin"/> to
            /// <paramref name="xMax"/> with its top at <paramref name="top"/>, on the play plane; with <paramref name="earth"/>,
            /// a panel of its bottom colour fills the room below it. Art only: the colliders are separate.
            /// </summary>
            public void WalkwayArt(string name, string path, float xMin, float xMax, float top, bool earth = true, int order = PlayPlaneOrder)
            {
                float bottom = top - SpriteHeight(path, 1.75f);
                TiledArt(name, level, path, xMin, xMax, bottom, top, "Midground", order);
                if (earth) Panel(name + "_Earth", level, xMin, xMax, bottom - 12f, bottom, WalkwayEarth, "Midground", order - 1);
            }

            /// <summary>
            /// Jump-through stairs (OneWayPlatform layer): a one-way edge from (<paramref name="x0"/>, <paramref name="y0"/>)
            /// to (<paramref name="x1"/>, <paramref name="y1"/>). For stairs whose foot a floor carries on past: she keeps
            /// to the floor and jumps onto them (docs/design/world-elements.md). Where stairs are the only way, use a solid
            /// <see cref="Slope"/>. Graybox art: a plank along the surface.
            /// </summary>
            public void JumpThroughStairs(string name, float x0, float y0, float x1, float y1, Color color, bool art = true)
            {
                var go = new GameObject(name) { layer = LayerMask.NameToLayer("OneWayPlatform") };
                go.transform.SetParent(level, false);
                var from = new Vector2(x0, y0);
                var to = new Vector2(x1, y1);
                var edge = go.AddComponent<EdgeCollider2D>();
                edge.points = new[] { from, to };
                edge.usedByEffector = true;
                var effector = go.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.surfaceArc = 160f;
                effector.useColliderMask = false; // the layer matrix decides who it holds up (D22), as for jump-through floors
                effector.useSideFriction = false;
                effector.useSideBounce = false;
                if (!art) return; // the room's art draws it

                Vector2 along = to - from;
                Vector2 normal = new Vector2(-along.y, along.x).normalized;
                var plank = new GameObject("Art").AddComponent<SpriteRenderer>();
                plank.transform.SetParent(go.transform, false);
                plank.transform.position = (from + to) * 0.5f - normal * 0.2f;
                plank.transform.rotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(along.y, along.x) * Mathf.Rad2Deg);
                plank.sprite = shared.Square;
                plank.drawMode = SpriteDrawMode.Tiled;
                plank.size = new Vector2(along.magnitude, 0.4f);
                plank.color = color;
                plank.sortingLayerName = "Midground";
            }

            /// <summary>A jump-through floor with graybox art (a thin plank under its top).</summary>
            public void JumpThroughFloor(string name, float xMin, float xMax, float top, Color color)
            {
                OneWayFloor(name, level, xMin, xMax, top, null);
                Panel(name + "_Art", level, xMin, xMax, top - 0.4f, top, color, "Midground");
            }

            /// <summary>A solid block with no sprite, on the Ground layer: the art draws it.</summary>
            public void Solid(Transform parent, string name, float xMin, float xMax, float yMin, float yMax)
            {
                var go = new GameObject(name) { layer = ground };
                go.transform.SetParent(parent != null ? parent : level, false);
                go.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);
                go.AddComponent<BoxCollider2D>().size = new Vector2(xMax - xMin, yMax - yMin);
            }

            /// <summary>False: Shell's floor, walls and ceiling are colliders only (a room drawn from art).</summary>
            public bool DrawShell { get; set; } = true;

            void ShellBlock(string name, float xMin, float xMax, float yMin, float yMax)
            {
                if (DrawShell) Block(name, xMin, xMax, yMin, yMax, SandboxBuilder.GroundColor);
                else Solid(level, name, xMin, xMax, yMin, yMax);
            }

            /// <summary>
            /// Floor, ceiling and side walls. An open side has a gap at floor level for an exit.
            /// <paramref name="floorGaps"/> are (left, right) holes in the floor, in increasing order.
            /// </summary>
            public void Shell(bool leftOpen, bool rightOpen, params (float left, float right)[] floorGaps)
            {
                float floorStart = 0f;
                int part = 1;
                foreach ((float left, float right) in floorGaps)
                {
                    ShellBlock("Floor_" + part++, floorStart, left, -2f, 0f);
                    floorStart = right;
                }
                ShellBlock(floorGaps.Length == 0 ? "Floor" : "Floor_" + part, floorStart, Width, -2f, 0f);
                ShellBlock("Ceiling", 0f, Width, Height - 1f, Height);
                ShellBlock("Wall_Left", 0f, 1f, leftOpen ? ExitOpening : 0f, Height - 1f);
                ShellBlock("Wall_Right", Width - 1f, Width, rightOpen ? ExitOpening : 0f, Height - 1f);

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

            /// <summary>A door at <paramref name="x"/>: a graybox block, or the sprite at <paramref name="art"/> standing on the floor.</summary>
            public void Door(float x, RoomTransitionRequest to, string art = null)
            {
                var go = new GameObject("Door_to_" + to.Room) { layer = LayerMask.NameToLayer("Interactable") };
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3(x, 0f, 0f);
                var trigger = go.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(2f, 3f);
                trigger.offset = new Vector2(0f, 1.5f);
                go.AddComponent<Door>().Configure(channel, to, RoomLabel(to.Room));

                if (ArtSprite("Visual", go.transform, art, Vector2.zero, "Midground", -1) != null) return;
                var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(go.transform, false);
                sprite.transform.localPosition = new Vector3(0f, 1.5f, 0f);
                sprite.transform.localScale = new Vector3(2f, 3f, 1f);
                sprite.sprite = shared.Square;
                sprite.color = DoorColor;
                sprite.sortingLayerName = "Midground";
                sprite.sortingOrder = -1;
            }

            /// <summary>
            /// A sprite from <paramref name="path"/> under <paramref name="parent"/> at <paramref name="localPosition"/>
            /// (art pivots at its bottom centre), or null when the path is null or the sprite isn't there.
            /// </summary>
            public SpriteRenderer ArtSprite(string name, Transform parent, string path, Vector2 localPosition, string sortingLayer, int order)
            {
                Sprite art = path != null ? AssetDatabase.LoadAssetAtPath<Sprite>(path) : null;
                if (art == null)
                {
                    if (path != null) Debug.LogWarning($"[TestingGroundBuilder] No sprite at {path}; run tools/art/build_scenery.py.");
                    return null;
                }
                var sprite = new GameObject(name).AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(parent, false);
                sprite.transform.localPosition = localPosition;
                sprite.sprite = art;
                sprite.sortingLayerName = sortingLayer;
                sprite.sortingOrder = order;
                return sprite;
            }

            /// <summary>A sprite tiled over a rectangle, with no collider.</summary>
            public SpriteRenderer TiledArt(string name, Transform parent, string path, float xMin, float xMax, float yMin, float yMax,
                string sortingLayer, int order)
            {
                Sprite art = AssetDatabase.LoadAssetAtPath<Sprite>(path);
                if (art == null)
                {
                    Debug.LogWarning($"[TestingGroundBuilder] No sprite at {path}; run tools/art/build_scenery.py.");
                    return Panel(name, parent, xMin, xMax, yMin, yMax, SandboxBuilder.GroundColor, sortingLayer, order);
                }
                var sprite = new GameObject(name).AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(parent, false);
                // Art pivots at its bottom centre, and a tiled sprite grows around its pivot.
                sprite.transform.position = new Vector3((xMin + xMax) * 0.5f, yMin, 0f);
                sprite.sprite = art;
                sprite.drawMode = SpriteDrawMode.Tiled;
                sprite.size = new Vector2(xMax - xMin, yMax - yMin);
                sprite.sortingLayerName = sortingLayer;
                sprite.sortingOrder = order;
                return sprite;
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

            /// <summary>
            /// A rest point standing on <paramref name="floor"/> at the spawn point <paramref name="spawnId"/> (create the
            /// spawn first): a graybox pillar, or the sprite at <paramref name="art"/>.
            /// </summary>
            public void RestPoint(float x, string spawnId, float floor = 0f, string art = null)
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

                if (ArtSprite("Visual", go.transform, art, Vector2.zero, "Midground", -1) != null) return;
                var sprite = new GameObject("Visual").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(go.transform, false);
                sprite.transform.localPosition = new Vector3(0f, 1.25f, 0f);
                sprite.transform.localScale = new Vector3(0.8f, 2.5f, 1f);
                sprite.sprite = shared.Square;
                sprite.color = RestPointColor;
                sprite.sortingLayerName = "Midground";
                sprite.sortingOrder = -1;
            }

            /// <summary>
            /// Spikes: a trigger on the Hazard layer that hurts the player and sends them back to safe ground. Drawn with
            /// the sprite at <paramref name="art"/> standing on its bottom edge, or as a red graybox.
            /// </summary>
            public void Hazard(string name, float xMin, float xMax, float yMin, float yMax, string art = null)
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

                if (art != null && ArtSprite("Visual", go.transform, art, new Vector2(0f, -size.y * 0.5f), "Midground", PlayPlaneOrder + 1) != null) return;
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

            /// <summary>
            /// The street drawn from art across the room: earth from <paramref name="depth"/> up to a strip of cobbles
            /// on top, which leaves out the <paramref name="cellars"/> (Shell's floor gaps): their buildings draw the floor
            /// over them.
            /// </summary>
            public void Street(float depth, params (float left, float right)[] cellars) =>
                Ground("Street", depth, StreetTopPath, StreetFillPath, cellars);

            /// <summary>
            /// Ground drawn from art across the room: <paramref name="fillPath"/> from <paramref name="depth"/> up to a
            /// strip of <paramref name="topPath"/> whose top edge is y = 0. The <paramref name="gaps"/> (Shell's floor
            /// gaps) get no top strip.
            /// </summary>
            public void Ground(string name, float depth, string topPath, string fillPath, params (float left, float right)[] gaps)
            {
                float top = SpriteHeight(topPath, 0.5f);
                var root = new GameObject(name).transform;
                root.SetParent(level, false);
                TiledArt("Fill", root, fillPath, 0f, Width, -depth, -top, "Midground", 0);
                float start = 0f;
                int part = 0;
                foreach ((float left, float right) in gaps)
                {
                    TiledArt("Top_" + part++, root, topPath, start, left, -top, 0f, "Midground", 2);
                    start = right;
                }
                TiledArt("Top_" + part, root, topPath, start, Width, -top, 0f, "Midground", 2);
            }

            /// <summary>
            /// A sprite with no collider standing at (<paramref name="x"/>, <paramref name="y"/>), its bottom centre there,
            /// shown <paramref name="scale"/> times its size and mirrored when <paramref name="flip"/>; null when the art is missing.
            /// </summary>
            public SpriteRenderer Prop(string name, string path, float x, float y, string sortingLayer = "Midground", int order = -1,
                float scale = 1f, bool flip = false)
            {
                SpriteRenderer sprite = ArtSprite(name, level, path, new Vector2(x, y), sortingLayer, order);
                if (sprite == null) return null;
                sprite.transform.localScale = new Vector3(scale, scale, 1f);
                sprite.flipX = flip;
                return sprite;
            }

            /// <summary>
            /// The far view behind the room, at the back of the Background sorting layer: the art at
            /// <paramref name="path"/> shown at twice its size. It drifts slightly against the camera sideways and rises
            /// half as far as the camera does (<see cref="ParallaxLayer"/>), so it stays behind the town when the camera
            /// climbs. Its top and bottom colours carry on past its edges. Its bottom edge is 4.17 under the camera's
            /// centre: with the camera low over the street, the view shows the art from its sky down to the horizon, and
            /// the street hides the rest.
            /// </summary>
            public void Backdrop(string path) =>
                Parallax("Backdrop", path, 2f, new Vector2(0.95f, 0.5f), 4.17f, -100, SkyTopColor, SkyBottomColor);

            /// <summary>
            /// A layer of the view beyond the room, on the Background sorting layer at <paramref name="order"/> and
            /// centred on the room: the art at <paramref name="path"/> shown <paramref name="scale"/> times its size, its
            /// bottom edge <paramref name="belowCamera"/> under the camera's centre when the camera sits low over the
            /// floor. It follows the camera by <paramref name="follow"/> (<see cref="ParallaxLayer"/>): the closer to 1,
            /// the farther away it looks. With colours given, they carry on past its top and bottom edges (for a far view,
            /// which must still fill the sky when the camera climbs).
            /// </summary>
            public SpriteRenderer Parallax(string name, string path, float scale, Vector2 follow, float belowCamera, int order,
                Color? above = null, Color? below = null)
            {
                var go = new GameObject(name);
                go.transform.SetParent(level, false);
                go.transform.position = new Vector3(Width * 0.5f, 2.5f, 0f); // where the camera sits over the floor
                go.AddComponent<ParallaxLayer>().Configure(follow, scale / PixelArtImporter.PixelsPerUnit);
                SpriteRenderer image = ArtSprite("Image", go.transform, path, new Vector2(0f, -belowCamera), "Background", order);
                if (image == null) return null;
                image.transform.localScale = new Vector3(scale, scale, 1f);
                Vector2 size = image.sprite.bounds.size * scale;
                if (above is Color topColor)
                {
                    SpriteRenderer panel = Panel("Above", go.transform, 0f, size.x, 0f, 8f, topColor, "Background", order - 1);
                    panel.transform.localPosition = new Vector3(0f, size.y - belowCamera + 4f, 0f);
                }
                if (below is Color bottomColor)
                {
                    SpriteRenderer panel = Panel("Below", go.transform, 0f, size.x, 0f, 8f, bottomColor, "Background", order - 1);
                    panel.transform.localPosition = new Vector3(0f, -belowCamera - 4f, 0f);
                }
                return image;
            }

            /// <summary>
            /// The ground across the room from the art at <paramref name="path"/>, in flat side view (floors are never
            /// drawn in perspective; the user, 2026-11-30) and repeated sideways: its straight top edge is the walking
            /// line (y = 0). Under it, <paramref name="earth"/> down past the room's bottom.
            /// </summary>
            public void GroundStrip(string name, string path, Color earth)
            {
                var root = new GameObject(name).transform;
                root.SetParent(level, false);
                float bottom = -SpriteHeight(path, 2.5f);
                TiledArt("Ground", root, path, 0f, Width, bottom, 0f, "Midground", PlayPlaneOrder);
                Panel("Earth", root, 0f, Width, bottom - 12f, bottom, earth, "Midground", PlayPlaneOrder - 1);
            }

            /// <summary>
            /// A sheet of <paramref name="color"/> (its alpha the strength) over the whole room between the scenery behind
            /// the play plane and the play plane itself: the far view, parallax layers and props behind her recede, while
            /// the ground, hazards and characters stay as drawn.
            /// </summary>
            public void Haze(Color color)
            {
                const float margin = 20f; // past the room's edges, wherever the camera and parallax layers reach
                Panel("Haze", level, -margin, Width + margin, -margin, Height + margin, color, "Midground", HazeOrder);
            }

            /// <summary>A sprite with no collider on <paramref name="sortingLayer"/>.</summary>
            public SpriteRenderer Panel(string name, Transform parent, float xMin, float xMax, float yMin, float yMax, Color color,
                string sortingLayer, int order = 0)
            {
                var sprite = new GameObject(name).AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(parent, false);
                sprite.transform.position = new Vector3((xMin + xMax) * 0.5f, (yMin + yMax) * 0.5f, 0f);
                sprite.transform.localScale = new Vector3(xMax - xMin, yMax - yMin, 1f);
                sprite.sprite = shared.Square;
                sprite.color = color;
                sprite.sortingLayerName = sortingLayer;
                sprite.sortingOrder = order;
                return sprite;
            }

            /// <summary>
            /// A jump-through floor (OneWayPlatform layer): stood on from above, jumped up through, dropped through with
            /// Down + Jump. One row of the sprite at <paramref name="art"/> is tiled along its top (the art's top edge is the
            /// surface); with none, the art behind it draws it.
            /// </summary>
            public void OneWayFloor(string name, Transform parent, float xMin, float xMax, float top, string art)
            {
                var size = new Vector2(xMax - xMin, 0.5f);
                var go = new GameObject(name) { layer = LayerMask.NameToLayer("OneWayPlatform") };
                go.transform.SetParent(parent, false);
                go.transform.position = new Vector3((xMin + xMax) * 0.5f, top - 0.25f, 0f);
                var box = go.AddComponent<BoxCollider2D>();
                box.size = size;
                box.usedByEffector = true;
                var effector = go.AddComponent<PlatformEffector2D>();
                effector.useOneWay = true;
                effector.surfaceArc = 160f;
                // The layer matrix decides who it holds up (D22): its own mask, if used, would hold up her hurtbox too, and that
                // would keep her on it after her body drops through.
                effector.useColliderMask = false;
                effector.useSideFriction = false;
                effector.useSideBounce = false;
                if (art != null) TiledArt(name + "_Art", go.transform, art, xMin, xMax, top - SpriteHeight(art, 0.5f), top, "Midground", 2);
            }

            /// <summary>
            /// A walk-in building drawn from art (<see cref="BuildingArt"/>), its image's left edge at <paramref name="left"/>:
            /// the front, which fades while the player is in the body; the interior behind it; the top above it, which
            /// stays; its jump-through floors, walls, ceilings and crate steps; and its cellar.
            /// </summary>
            public void ArtBuilding(BuildingArt art, float left)
            {
                var root = new GameObject(art.Name).transform;
                root.SetParent(level, false);
                root.position = new Vector3(left, 0f, 0f);
                string files = $"{HubArtFolder}/{art.Name}/{art.Name}";
                var centre = new Vector2(art.Width * 0.5f / PixelArtImporter.PixelsPerUnit, 0f);
                var front = new List<SpriteRenderer>();
                SpriteRenderer frontSprite = ArtSprite("Front", root, files + "_Front.png", centre, "Foreground", 0);
                if (frontSprite != null) front.Add(frontSprite);
                ArtSprite("Interior", root, files + "_Interior.png", centre, "Background", 0);
                if (AssetDatabase.LoadAssetAtPath<Sprite>(files + "_Top.png") != null)
                    ArtSprite("Top", root, files + "_Top.png", centre + new Vector2(0f, art.Y(0)), "Foreground", 0);

                int part = 0;
                foreach ((int l, int r, int row) in art.Floors)
                    OneWayFloor("Floor_" + part++, root, art.X(left, l), art.X(left, r), art.Y(row), null);
                part = 0;
                foreach ((int l, int r, int top, int bottom) in art.Solids)
                    Solid(root, "Solid_" + part++, art.X(left, l), art.X(left, r), art.Y(bottom), art.Y(top));
                foreach (StepArt step in art.Steps)
                    Step(root, step, art.X(left, step.Column), 0f);

                float bottomY = 0f;
                if (art.Cellar != null)
                {
                    bottomY = CellarArt.FloorY - 0.5f;
                    front.Add(Cellar(art, left, root, files + "_Cellar.png"));
                }

                // The front starts fading a unit before the walls, so it's gone by the time the player is inside.
                const float approach = 1f;
                float xMin = art.X(left, art.BodyLeft) - approach, xMax = art.X(left, art.BodyRight) + approach, topY = art.Y(0);
                var cutaway = root.gameObject.AddComponent<BuildingCutaway>();
                cutaway.Configure(new Vector2((xMin + xMax) * 0.5f - left, (bottomY + topY) * 0.5f), new Vector2(xMax - xMin, topY - bottomY),
                    LayerMask.GetMask("Player"), front);
            }

            /// <summary>
            /// A building's cellar (<see cref="CellarArt"/>): its image under the street, the floor over it with the
            /// hatch, its walls and floor, and the step back up. Returns the earth drawn over it from outside, which
            /// fades with the building's front.
            /// </summary>
            SpriteRenderer Cellar(BuildingArt art, float left, Transform root, string path)
            {
                CellarArt cellar = art.Cellar;
                float X(int column) => art.X(left, cellar.Left + column);
                float Y(int row) => CellarArt.Top - row / (float)PixelArtImporter.PixelsPerUnit;
                float imageLeft = X(0), imageRight = X(CellarArt.Width), bottom = Y(CellarArt.Height), floor = CellarArt.FloorY;
                ArtSprite("Cellar", root, path, new Vector2((imageLeft + imageRight) * 0.5f - left, bottom), "Midground", 1);

                // The floor above it: cobbles, with a wooden hatch.
                float gapLeft = X(CellarArt.InnerLeft), gapRight = X(CellarArt.InnerRight);
                float hatchLeft = X(cellar.HatchLeft), hatchRight = X(cellar.HatchRight);
                if (hatchLeft > gapLeft)
                {
                    Solid(root, "Floor_OverCellar_Left", gapLeft, hatchLeft, -0.5f, 0f);
                    TiledArt("Cobbles_OverCellar_Left", root, StreetTopPath, gapLeft, hatchLeft, -StreetTop, 0f, "Midground", 2);
                }
                if (hatchRight < gapRight)
                {
                    Solid(root, "Floor_OverCellar_Right", hatchRight, gapRight, -0.5f, 0f);
                    TiledArt("Cobbles_OverCellar_Right", root, StreetTopPath, hatchRight, gapRight, -StreetTop, 0f, "Midground", 2);
                }
                OneWayFloor("Hatch", root, hatchLeft, hatchRight, 0f, WoodTopPath);

                // Its walls and floor, and the step back up to the hatch.
                Solid(root, "Cellar_Wall_Left", imageLeft, gapLeft, floor, -0.5f);
                Solid(root, "Cellar_Wall_Right", gapRight, imageRight, floor, -0.5f);
                Solid(root, "Cellar_Floor", imageLeft, imageRight, floor - 0.5f, floor);
                (int stepLeft, int stepRight, int stepTop) = cellar.Step;
                Solid(root, "Cellar_Step", X(stepLeft), X(stepRight), floor, Y(stepTop));
                if (cellar.DrawCrate)
                    ArtSprite("Cellar_Crate", root, CratePath, new Vector2((X(stepLeft) + X(stepRight)) * 0.5f - left, floor), "Midground", 3);

                // From outside it's earth like the rest of the ground.
                return TiledArt("Earth_OverCellar", root, StreetFillPath, imageLeft, imageRight, bottom, -StreetTop, "Foreground", 0);
            }

            /// <summary>
            /// A prop to climb on (<see cref="StepArt"/>) standing at (<paramref name="x"/>, <paramref name="floor"/>). Its
            /// top surface is a jump-through floor, so the player walks past it but can stand on it: a solid crate in a
            /// doorway, hidden by the front until it fades, felt like an invisible wall.
            /// </summary>
            public void Step(Transform parent, StepArt step, float x, float floor)
            {
                Sprite art = AssetDatabase.LoadAssetAtPath<Sprite>(step.Sprite);
                if (art == null)
                {
                    Debug.LogWarning($"[TestingGroundBuilder] No sprite at {step.Sprite}; run tools/art/build_scenery.py.");
                    return;
                }
                const float ppu = PixelArtImporter.PixelsPerUnit;
                float width = art.rect.width, height = art.rect.height, artLeft = x - width * 0.5f / ppu;
                float right = step.Right > 0 ? step.Right : width;
                OneWayFloor("Step", parent, artLeft + step.Left / ppu, artLeft + right / ppu, floor + (height - step.TopRow) / ppu, null);
                ArtSprite("Step_Art", parent, step.Sprite, new Vector2(x, floor) - (Vector2)parent.position, "Midground", 3);
            }

            /// <summary>
            /// A townsperson (docs/design/hub.md) standing at <paramref name="x"/>, <paramref name="floor"/>: an Interact
            /// trigger with an <see cref="Npc"/> that greets on the dialogue channel, and their animated sprite (the
            /// <c>Art/Characters/&lt;art&gt;/</c> controller, idle state) facing left when <paramref name="flip"/>.
            /// </summary>
            public void Npc(string art, string displayName, float x, float floor, bool flip, string[] lines)
            {
                var go = new GameObject("Npc_" + art) { layer = LayerMask.NameToLayer("Interactable") };
                go.transform.SetParent(actors, false);
                go.transform.position = new Vector3(x, floor, 0f);
                var trigger = go.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(2f, 2.5f);
                trigger.offset = new Vector2(0f, 1.25f);
                go.AddComponent<global::ShatteredAge.World.Npc>().Configure(displayName, lines,
                    AssetDatabase.LoadAssetAtPath<DialogueChannel>(DialoguePath));

                var sprite = new GameObject("Sprite").AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(go.transform, false);
                sprite.sortingLayerName = "Characters";
                sprite.flipX = flip;
                sprite.sprite = AssetDatabase.LoadAssetAtPath<Sprite>($"{CharactersFolder}/{art}/Frames/idle/idle_00.png");
                var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>($"{CharactersFolder}/{art}/Animations/{art}.controller");
                if (controller != null) sprite.gameObject.AddComponent<Animator>().runtimeAnimatorController = controller;
                if (sprite.sprite == null)
                {
                    // No art yet: a placeholder block the size of a person.
                    sprite.sprite = shared.Square;
                    sprite.color = new Color(0.7f, 0.62f, 0.5f);
                    sprite.transform.localPosition = new Vector3(0f, 0.95f, 0f);
                    sprite.transform.localScale = new Vector3(0.8f, 1.9f, 1f);
                }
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

            /// <summary>A Burnished Husk with a stable id.</summary>
            public void Husk(string name, Vector2 feet) =>
                Place(AssetDatabase.LoadAssetAtPath<GameObject>(HuskPrefabPath), name, feet);

            void Place(GameObject prefab, string name, Vector2 feet)
            {
                GameObject enemy = SandboxBuilder.PlaceEnemy(prefab, actors, name, feet);
                if (!enemy.TryGetComponent(out PersistentId id)) return;
                var so = new SerializedObject(id); // records a proper prefab-instance override
                so.FindProperty("id").stringValue = roomName + "/" + name;
                so.ApplyModifiedPropertiesWithoutUndo();
            }

            /// <summary>
            /// A <see cref="TrainingDummy"/> for trying moves: it never dies, tallies each round of hits (shown above it
            /// in development builds), and switches mode on Interact (idle, strike, shoot, guard). Feet at
            /// <paramref name="feet"/>; <paramref name="facing"/> 1 is right.
            /// </summary>
            public void Dummy(string name, Vector2 feet, Vector2 size, int facing = 1)
            {
                GameObject go = DummyBody(name, feet, size);
                var visual = new GameObject("Visual").transform;
                visual.SetParent(go.transform, false);

                // The animated practice post (tools/art/dummy.json), or a graybox block with a strike box.
                GameObject strike = null;
                Animator animator = null;
                SpriteRenderer art = ArtSprite("Sprite", visual, DummyArtFolder + "/Frames/idle/idle_00.png", Vector2.zero, "Characters", 0);
                if (art != null)
                {
                    var controller = AssetDatabase.LoadAssetAtPath<AnimatorController>(DummyArtFolder + "/Animations/TrainingDummy.controller");
                    if (controller != null)
                    {
                        animator = art.gameObject.AddComponent<Animator>();
                        animator.runtimeAnimatorController = controller;
                    }
                }
                else
                {
                    Square(visual, "Body", new Vector2(0f, size.y * 0.5f), size, DummyColor, "Characters", 0);
                    // A dark band on the side it faces, so its facing reads (it matters in Guard mode).
                    Square(visual, "Face", new Vector2(size.x * 0.3f, size.y * 0.75f), new Vector2(size.x * 0.3f, 0.15f),
                        new Color(0.25f, 0.18f, 0.1f), "Characters", 1);
                    // The strike box, mirrored with the visual: it matches TrainingDummy's default strike offset and size.
                    strike = Square(visual, "Strike", new Vector2(1.1f, 1f), new Vector2(1.6f, 1.6f),
                        new Color(1f, 0.3f, 0.2f, 0.35f), "Effects", 0);
                    strike.SetActive(false);
                }

                // A warning sign in front of its head while it winds up, where the strike and the shots come from (not
                // above it: the interact prompt shows there).
                var telegraphAt = new Vector2(size.x * 0.5f + 0.3f, size.y * 0.8f);
                SpriteRenderer sign = ArtSprite("Telegraph", visual, YardArtFolder + "/Alert.png", telegraphAt, "Effects", 0);
                GameObject telegraph = sign != null
                    ? sign.gameObject
                    : Square(visual, "Telegraph", telegraphAt, new Vector2(0.25f, 0.55f), TelegraphColor, "Effects", 0);
                telegraph.SetActive(false);

                go.AddComponent<HitFlash>();
                go.AddComponent<Posture>().Configure(6f);
                var shot = AssetDatabase.LoadAssetAtPath<GameObject>(EnemyShotPrefabPath);
                var shooter = go.AddComponent<Shooter>();
                shooter.Configure(LayerMask.GetMask("Player"), LayerMask.GetMask("Ground"),
                    shot != null ? shot.GetComponent<Projectile>() : null, telegraph);
                var dummy = go.AddComponent<TrainingDummy>();
                var dummySo = new SerializedObject(dummy);
                dummySo.FindProperty("facing").intValue = facing >= 0 ? 1 : -1;
                dummySo.ApplyModifiedPropertiesWithoutUndo();
                dummy.Configure(LayerMask.GetMask("Player"), shooter, telegraph, strike, visual);

                var modeSwitch = new GameObject("ModeSwitch") { layer = LayerMask.NameToLayer("Interactable") };
                modeSwitch.transform.SetParent(go.transform, false);
                var trigger = modeSwitch.AddComponent<BoxCollider2D>();
                trigger.isTrigger = true;
                trigger.size = new Vector2(size.x + 3f, Mathf.Max(size.y, 2f)); // wide: landed swings push her back
                trigger.offset = new Vector2(0f, trigger.size.y * 0.5f);
                modeSwitch.AddComponent<TrainingDummySwitch>().Configure(dummy);

                if (animator != null) go.AddComponent<TrainingDummyAnimator>().Configure(animator);
                go.AddComponent<TrainingDummyReadout>().Configure(AssetDatabase.LoadAssetAtPath<BoolEventChannel>(MenuOpenPath));
            }

            /// <summary>
            /// A sack hanging from a wooden frame standing at <paramref name="x"/>: a training dummy that only takes hits
            /// (no modes), its body the sack. The frame and rope are scenery.
            /// </summary>
            public void HangingDummy(string name, float x)
            {
                Prop(name + "_Frame", YardArtFolder + "/TargetFrame.png", x, 0f, "Midground", -2);
                string sackPath = YardArtFolder + "/TargetSack.png";
                var size = new Vector2(SpriteWidth(sackPath, 1f), SpriteHeight(sackPath, 1.6f));
                GameObject go = DummyBody(name, new Vector2(x + SackOffsetX, SackBottom), size);
                var visual = new GameObject("Visual").transform;
                visual.SetParent(go.transform, false);
                if (ArtSprite("Sprite", visual, sackPath, Vector2.zero, "Characters", 0) == null)
                    Square(visual, "Body", new Vector2(0f, size.y * 0.5f), size, DummyColor, "Characters", 0);
                go.AddComponent<HitFlash>();
                go.AddComponent<Posture>().Configure(6f);
                go.AddComponent<TrainingDummy>().Configure(LayerMask.GetMask("Player"), visualRoot: visual);
                go.AddComponent<TrainingDummyReadout>().Configure(AssetDatabase.LoadAssetAtPath<BoolEventChannel>(MenuOpenPath));
            }

            /// <summary>A training dummy's body: a kinematic Enemy-layer box with feet at <paramref name="feet"/> and plenty of health.</summary>
            GameObject DummyBody(string name, Vector2 feet, Vector2 size)
            {
                var go = new GameObject(name) { layer = LayerMask.NameToLayer("Enemy") };
                go.transform.SetParent(actors, false);
                go.transform.position = feet;
                go.AddComponent<Rigidbody2D>().bodyType = RigidbodyType2D.Kinematic;
                var box = go.AddComponent<BoxCollider2D>();
                box.size = size;
                box.offset = new Vector2(0f, size.y * 0.5f);
                go.AddComponent<Health>().Configure(9999, 0f);
                return go;
            }

            GameObject Square(Transform parent, string name, Vector2 centre, Vector2 size, Color color, string layer, int order)
            {
                var sprite = new GameObject(name).AddComponent<SpriteRenderer>();
                sprite.transform.SetParent(parent, false);
                sprite.transform.localPosition = centre;
                sprite.transform.localScale = new Vector3(size.x, size.y, 1f);
                sprite.sprite = shared.Square;
                sprite.color = color;
                sprite.sortingLayerName = layer;
                sprite.sortingOrder = order;
                return sprite.gameObject;
            }
        }
    }
}
