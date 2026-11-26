using System;
using System.Collections;
using System.Collections.Generic;
using System.Text.RegularExpressions;
using NUnit.Framework;
using ShatteredAge.Combat;
using ShatteredAge.Core;
using ShatteredAge.World;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using static ShatteredAge.Tests.TestWorld;
using Object = UnityEngine.Object;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// The room system (D6): RoomLoader with rooms built in code as runtime scenes, edge exits, doors,
    /// and respawning through rooms. Nothing here loads the generated testing-ground scenes (D11).
    /// </summary>
    public class RoomTransitionTests
    {
        TestWorld world;
        RoomTransitionChannel channel;
        CodeRooms rooms;

        [SetUp]
        public void SetUp()
        {
            world = new TestWorld();
            channel = world.Track(ScriptableObject.CreateInstance<RoomTransitionChannel>());
            rooms = new CodeRooms(world.GroundLayer);
        }

        [UnityTearDown]
        public IEnumerator TearDown()
        {
            world.Cleanup();
            yield return rooms.UnloadAll();
            yield return null; // let Destroy finish, so the next test's GameSession doesn't meet this one
        }

        // ---------- RoomLoader ----------

        [UnityTest]
        public IEnumerator Request_LoadsTheRoom_AndPutsThePlayerOnTheSpawnPoint()
        {
            rooms.Define("RoomA", ("west", 2f), ("east", 20f));
            Game game = CreateGame();
            int entered = 0;
            game.Loader.RoomEntered += _ => entered++;

            yield return GoTo(game, "RoomA", "east");

            Assert.That(game.Loader.CurrentRoom.Id, Is.EqualTo("RoomA"), "should be in the requested room");
            Assert.That(game.Player.Feet.x, Is.EqualTo(20f).Within(0.05f), "feet should be on the 'east' spawn point");
            Assert.That(game.Player.Feet.y, Is.EqualTo(0f).Within(0.1f), "feet should be on the floor");
            Assert.That(game.Session.CurrentRoom, Is.EqualTo("RoomA"), "the session should know the current room");
            Assert.That(entered, Is.EqualTo(1), "RoomEntered should fire once");
            Assert.That(rooms.Loads, Is.EqualTo(1), "the room should load once");
        }

        [UnityTest]
        public IEnumerator MovingToAnotherRoom_UnloadsThePreviousRoom()
        {
            rooms.Define("RoomA", ("west", 2f));
            rooms.Define("RoomB", ("west", 4f));
            Game game = CreateGame();

            yield return GoTo(game, "RoomA", "west");
            Scene first = game.Loader.CurrentRoom.gameObject.scene;
            yield return GoTo(game, "RoomB", "west");

            Assert.That(first.isLoaded, Is.False, "RoomA's scene should be unloaded");
            Assert.That(game.Loader.CurrentRoom.Id, Is.EqualTo("RoomB"));
            Assert.That(game.Player.Feet.x, Is.EqualTo(4f).Within(0.05f));
        }

        [UnityTest]
        public IEnumerator RequestsDuringATransition_AreIgnored()
        {
            rooms.Define("RoomA", ("west", 2f));
            rooms.Define("RoomB", ("west", 4f));
            Game game = CreateGame();

            channel.Raise(new RoomTransitionRequest("RoomA", "west"));
            channel.Raise(new RoomTransitionRequest("RoomB", "west")); // arrives while RoomA is loading
            yield return WaitUntil(() => !game.Loader.IsTransitioning, 2f, "transition never finished");

            Assert.That(game.Loader.CurrentRoom.Id, Is.EqualTo("RoomA"), "the second request should be ignored");
            Assert.That(rooms.Loads, Is.EqualTo(1), "only one room should load");
        }

        [UnityTest]
        public IEnumerator RequestForTheSameRoom_MovesThePlayerWithoutReloading()
        {
            rooms.Define("RoomA", ("west", 2f), ("east", 20f));
            Game game = CreateGame();

            yield return GoTo(game, "RoomA", "west");
            yield return GoTo(game, "RoomA", "east");

            Assert.That(rooms.Loads, Is.EqualTo(1), "the room shouldn't reload");
            Assert.That(game.Player.Feet.x, Is.EqualTo(20f).Within(0.05f), "should stand on the 'east' spawn point");
        }

        [UnityTest]
        public IEnumerator ReloadRequestForTheSameRoom_LoadsItFresh()
        {
            rooms.Define("RoomA", ("west", 2f), ("east", 20f));
            Game game = CreateGame();
            yield return GoTo(game, "RoomA", "east");
            Room first = game.Loader.CurrentRoom;

            channel.Raise(new RoomTransitionRequest("RoomA", "west").WithReload());
            yield return WaitUntil(() => !game.Loader.IsTransitioning, 2f, "transition never finished");

            Assert.That(rooms.Loads, Is.EqualTo(2), "a reload request should load the room again");
            Assert.That(first == null, Is.True, "the old copy of the room should be gone");
            Assert.That(game.Player.Feet.x, Is.EqualTo(2f).Within(0.05f), "should stand on the 'west' spawn point");
        }

        [UnityTest]
        public IEnumerator UnknownSpawnId_UsesTheRoomsDefaultSpawn()
        {
            rooms.Define("RoomA", ("west", 2f), ("east", 20f));
            Game game = CreateGame();

            yield return GoTo(game, "RoomA", "nowhere");

            Assert.That(game.Player.Feet.x, Is.EqualTo(2f).Within(0.05f), "should fall back to the first spawn point");
        }

        [UnityTest]
        public IEnumerator RoomThatFailsToLoad_SendsThePlayerBackToThePreviousRoom()
        {
            rooms.Define("RoomA", ("west", 2f));
            Game game = CreateGame();
            yield return GoTo(game, "RoomA", "west");

            LogAssert.Expect(LogType.Error, new Regex("couldn't load room 'Missing'"));
            yield return GoTo(game, "Missing", "west");

            Assert.That(game.Loader.CurrentRoom, Is.Not.Null, "the player shouldn't be left without a room");
            Assert.That(game.Loader.CurrentRoom.Id, Is.EqualTo("RoomA"), "should be back in the previous room");
        }

        [UnityTest]
        public IEnumerator Death_WithAGameSession_RespawnsInTheSessionsRespawnRoom()
        {
            rooms.Define("RoomA", ("west", 2f), ("east", 20f));
            Game game = CreateGame(respawn: new RoomTransitionRequest("RoomA", "west"));
            yield return GoTo(game, "RoomA", "east");
            bool respawned = false;
            game.Player.DamageResponse.Respawned += () => respawned = true;

            game.Player.Health.TryTakeDamage(new DamageInfo(99, game.Player.Feet + Vector2.right));
            yield return WaitUntil(() => respawned && !game.Loader.IsTransitioning, 3f, "player never respawned");

            Assert.That(game.Player.Feet.x, Is.EqualTo(2f).Within(0.05f), "should respawn on the session's respawn spawn point");
            Assert.That(game.Player.Health.Current, Is.EqualTo(game.Player.Health.Max), "should respawn with full health");
        }

        // ---------- Exits and doors ----------

        [UnityTest]
        public IEnumerator RoomExit_FiresOnceWhenThePlayerRunsThroughIt()
        {
            world.CreateGround(-5f, 30f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, created => player = created);
            var destination = new RoomTransitionRequest("NextRoom", "from-left");
            CreateExit(new Vector2(5f, 2f), destination);
            var raised = new List<RoomTransitionRequest>();
            channel.Raised += raised.Add;

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Feet.x > 9f, 2f, "player never ran past the exit");

            Assert.That(raised.Count, Is.EqualTo(1), "should fire once while the player is inside, not every step");
            Assert.That(raised[0].Room, Is.EqualTo("NextRoom"));
            Assert.That(raised[0].Spawn, Is.EqualTo("from-left"));
        }

        [UnityTest]
        public IEnumerator RoomExit_IgnoresAPlayerWhoArrivesInsideIt()
        {
            world.CreateGround(-5f, 30f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(5f, created => player = created);
            int raised = 0;
            channel.Raised += _ => raised++;

            CreateExit(new Vector2(5f, 2f), new RoomTransitionRequest("NextRoom", ""));
            yield return WaitSeconds(0.3f);

            Assert.That(raised, Is.EqualTo(0), "a player placed inside the exit (e.g. just arrived) shouldn't trigger it");
        }

        [UnityTest]
        public IEnumerator Door_InteractingNearIt_RaisesItsDestination_ButNotFromAfar()
        {
            world.CreateGround(-5f, 30f);
            TestPlayer player = null;
            yield return world.CreatePlayerOnGround(0f, created => player = created);
            var destination = new RoomTransitionRequest("BehindTheDoor", "inside");
            CreateDoor(new Vector2(6f, 0f), destination);
            var raised = new List<RoomTransitionRequest>();
            channel.Raised += raised.Add;

            player.Interactor.PressInteract();
            yield return WaitSeconds(0.1f);
            Assert.That(raised, Is.Empty, "a door 6 units away shouldn't open");

            player.Controller.MoveInput = Vector2.right;
            yield return WaitUntil(() => player.Feet.x > 5.5f, 2f, "player never reached the door");
            player.Controller.MoveInput = Vector2.zero;
            player.Interactor.PressInteract();
            yield return WaitSeconds(0.1f);

            Assert.That(raised.Count, Is.EqualTo(1), "interacting at the door should use it once");
            Assert.That(raised[0].Room, Is.EqualTo("BehindTheDoor"));
            Assert.That(raised[0].Spawn, Is.EqualTo("inside"));
        }

        // ---------- Helpers ----------

        sealed class Game
        {
            public RoomLoader Loader;
            public GameSession Session;
            public TestPlayer Player;
        }

        /// <summary>A player, a GameSession and a RoomLoader that gets its rooms from <see cref="rooms"/>.</summary>
        Game CreateGame(RoomTransitionRequest respawn = default)
        {
            TestPlayer player = world.CreatePlayer(new Vector2(0f, 0.02f));
            player.DamageResponse.RoomTransitions = channel;

            var go = world.Track(new GameObject("TestGame"));
            go.SetActive(false); // configure before Awake/OnEnable
            var session = go.AddComponent<GameSession>();
            session.Configure(respawn);
            var loader = go.AddComponent<RoomLoader>();
            loader.Configure(channel, player.Body);
            loader.SceneSource = rooms;
            go.SetActive(true);

            return new Game { Loader = loader, Session = session, Player = player };
        }

        IEnumerator GoTo(Game game, string room, string spawn)
        {
            channel.Raise(new RoomTransitionRequest(room, spawn)); // without a fader, a same-room move finishes at once
            yield return WaitUntil(() => !game.Loader.IsTransitioning, 2f, "transition never finished");
        }

        void CreateExit(Vector2 center, RoomTransitionRequest to)
        {
            var go = world.Track(new GameObject("TestExit"));
            go.SetActive(false); // configure before OnEnable checks whether the player is already inside
            go.transform.position = center;
            go.AddComponent<RoomExit>().Configure(channel, to, new Vector2(1f, 4f), 1 << world.PlayerLayer);
            go.SetActive(true);
        }

        void CreateDoor(Vector2 feet, RoomTransitionRequest to)
        {
            var go = world.Track(new GameObject("TestDoor") { layer = world.InteractableLayer });
            go.transform.position = feet;
            var trigger = go.AddComponent<BoxCollider2D>();
            trigger.isTrigger = true;
            trigger.size = new Vector2(2f, 3f);
            trigger.offset = new Vector2(0f, 1.5f);
            go.AddComponent<Door>().Configure(channel, to);
        }

        /// <summary>
        /// Rooms built in code: each is a runtime scene with a Room (bounds), a floor from x = -10 to 40 and spawn points.
        /// A room that wasn't defined fails to load, like a scene missing from the build list.
        /// </summary>
        sealed class CodeRooms : IRoomSceneSource
        {
            readonly int groundLayer;
            readonly Dictionary<string, (string id, float x)[]> definitions = new Dictionary<string, (string id, float x)[]>();
            readonly List<Scene> created = new List<Scene>();

            public int Loads { get; private set; }

            public CodeRooms(int groundLayer) => this.groundLayer = groundLayer;

            public void Define(string room, params (string id, float x)[] spawns) => definitions[room] = spawns;

            public IEnumerator Load(string room, Action<Scene> loaded)
            {
                yield return null; // loading takes at least a frame, like the real thing
                if (!definitions.TryGetValue(room, out (string id, float x)[] spawns))
                {
                    loaded(default);
                    yield break;
                }

                Scene scene = SceneManager.CreateScene(room);
                created.Add(scene);
                Loads++;

                var root = new GameObject("Room");
                var roomComponent = root.AddComponent<Room>();
                var bounds = root.AddComponent<BoxCollider2D>();
                bounds.isTrigger = true;
                bounds.offset = new Vector2(15f, 7f);
                bounds.size = new Vector2(50f, 18f);
                roomComponent.Bounds = bounds;
                foreach ((string id, float x) in spawns)
                {
                    var spawn = new GameObject("Spawn_" + id).AddComponent<RoomSpawnPoint>();
                    spawn.Id = id;
                    spawn.transform.SetParent(root.transform, false);
                    spawn.transform.position = new Vector3(x, 0.02f, 0f);
                }
                SceneManager.MoveGameObjectToScene(root, scene);

                var floor = new GameObject("Floor") { layer = groundLayer };
                floor.transform.position = new Vector3(15f, -0.5f, 0f);
                floor.AddComponent<BoxCollider2D>().size = new Vector2(50f, 1f);
                SceneManager.MoveGameObjectToScene(floor, scene);

                loaded(scene);
            }

            public IEnumerator Unload(Scene scene)
            {
                if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
            }

            public IEnumerator UnloadAll()
            {
                foreach (Scene scene in created)
                    if (scene.IsValid() && scene.isLoaded) yield return SceneManager.UnloadSceneAsync(scene);
                created.Clear();
            }
        }
    }
}
