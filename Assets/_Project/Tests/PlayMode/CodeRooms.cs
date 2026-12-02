using System;
using System.Collections;
using System.Collections.Generic;
using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShatteredAge.Tests
{
    /// <summary>
    /// Rooms built in code: each is a runtime scene with a Room (bounds), a floor from x = -10 to 40 and spawn points.
    /// A room that wasn't defined fails to load, like a scene missing from the build list.
    /// </summary>
    internal sealed class CodeRooms : IRoomSceneSource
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
