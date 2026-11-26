using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Lets you press Play in any room scene: if the first scene loaded is a room and the Core scene isn't
    /// loaded, Core is loaded on top of it. The RoomLoader then starts the player in that room.
    /// </summary>
    public static class CoreSceneBootstrap
    {
        public const string CoreSceneName = "Core";

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
        static void LoadCoreUnderARoom()
        {
            if (Room.FindIn(SceneManager.GetActiveScene()) == null) return; // Core, the sandbox, the test runner
            if (SceneManager.GetSceneByName(CoreSceneName).isLoaded) return;
            if (!Application.CanStreamedLevelBeLoaded(CoreSceneName))
            {
                Debug.LogWarning("This room needs the Core scene, which isn't in the build list. Run Tools > Shattered Age > Rebuild Testing Ground.");
                return;
            }
            SceneManager.LoadScene(CoreSceneName, LoadSceneMode.Additive);
        }
    }
}
