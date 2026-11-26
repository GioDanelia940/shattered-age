using System;
using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShatteredAge.Core
{
    /// <summary>How the RoomLoader gets room scenes. Tests swap in scenes built in code (D11).</summary>
    public interface IRoomSceneSource
    {
        /// <summary>Loads the room's scene additively, then calls <paramref name="loaded"/> with it (an invalid scene on failure).</summary>
        IEnumerator Load(string room, Action<Scene> loaded);

        IEnumerator Unload(Scene scene);
    }

    /// <summary>Loads room scenes by name from the build list (File > Build Profiles).</summary>
    public sealed class BuildRoomSceneSource : IRoomSceneSource
    {
        public IEnumerator Load(string room, Action<Scene> loaded)
        {
            if (!Application.CanStreamedLevelBeLoaded(room))
            {
                Debug.LogError($"Room scene '{room}' isn't in the build list.");
                loaded(default);
                yield break;
            }
            yield return SceneManager.LoadSceneAsync(room, LoadSceneMode.Additive);
            loaded(SceneManager.GetSceneByName(room));
        }

        public IEnumerator Unload(Scene scene)
        {
            if (!scene.IsValid() || !scene.isLoaded) yield break;
            AsyncOperation unloading = SceneManager.UnloadSceneAsync(scene);
            if (unloading != null) yield return unloading;
        }
    }
}
