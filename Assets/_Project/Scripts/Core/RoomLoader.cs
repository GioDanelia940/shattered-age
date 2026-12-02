using System;
using System.Collections;
using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Moves the player between rooms (D6). On a request from <see cref="RoomTransitionChannel"/> (or <see cref="Go"/>)
    /// it freezes the player, fades out, swaps the room scene (unless it's the same room), puts the player on the spawn
    /// point, keeps the camera inside the new room and fades back in. Lives in the Core scene. It doesn't start the game
    /// by itself: <see cref="GameFlow"/> does, from the title (D25); only a room scene already open when Play is pressed
    /// is entered at once (development). <see cref="LeaveRoom"/> unloads the room for the title.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoomLoader : MonoBehaviour
    {
        [SerializeField] RoomTransitionChannel transitions;
        [Tooltip("The player's body: frozen during a transition, then placed on the spawn point.")]
        [SerializeField] Rigidbody2D player;
        [Tooltip("Optional. The camera following the player; it snaps to the player after a transition.")]
        [SerializeField] CinemachineCamera playerCamera;
        [Tooltip("Optional. Keeps the camera inside the current room's bounds.")]
        [SerializeField] CinemachineConfiner2D confiner;
        [Tooltip("Optional. The fade between rooms.")]
        [SerializeField] ScreenFader fader;
        [Tooltip("Seconds to fade to black before swapping rooms.")]
        [SerializeField, Min(0f)] float fadeOutSeconds = 0.2f;
        [Tooltip("Seconds to fade back in after the player is placed.")]
        [SerializeField, Min(0f)] float fadeInSeconds = 0.25f;

        /// <summary>Raised once the player stands in a room (after loading, before the fade-in).</summary>
        public event Action<Room> RoomEntered;

        public Room CurrentRoom { get; private set; }
        public bool IsTransitioning { get; private set; }

        /// <summary>Where room scenes come from. Tests replace it with scenes built in code.</summary>
        public IRoomSceneSource SceneSource { get; set; } = new BuildRoomSceneSource();

        /// <summary>Set up from code (tests).</summary>
        public void Configure(RoomTransitionChannel channel, Rigidbody2D playerBody)
        {
            if (isActiveAndEnabled && transitions != null) transitions.Raised -= OnRequested;
            transitions = channel;
            player = playerBody;
            if (isActiveAndEnabled && transitions != null) transitions.Raised += OnRequested;
        }

        void OnEnable()
        {
            if (transitions != null) transitions.Raised += OnRequested;
            else Debug.LogError($"{name}: RoomLoader has no RoomTransitionChannel.", this);
        }

        void OnDisable()
        {
            if (transitions != null) transitions.Raised -= OnRequested;
        }

        void Start()
        {
            if (player == null) return;

            // Pressing Play in a room scene: that room is already open, so start in it.
            Room open = FindOpenRoom();
            if (open != null) Enter(open, open.DefaultSpawn);
        }

        void OnRequested(RoomTransitionRequest request) => Go(request);

        /// <summary>Takes the player to <paramref name="request"/>'s room and spawn point (ignored mid-transition).</summary>
        public void Go(RoomTransitionRequest request)
        {
            if (IsTransitioning || !request.IsValid || player == null) return;
            StartCoroutine(Transition(request, fadeOut: true));
        }

        /// <summary>
        /// Leaves the room without entering another (back to the title, D25): fades out, unloads it, and clears the
        /// fade, since what comes next (the title) covers the screen.
        /// </summary>
        public IEnumerator LeaveRoom()
        {
            while (IsTransitioning) yield return null;
            IsTransitioning = true;
            RigidbodyConstraints2D constraints = player != null ? player.constraints : RigidbodyConstraints2D.None;
            if (player != null)
            {
                player.linearVelocity = Vector2.zero;
                player.constraints = RigidbodyConstraints2D.FreezeAll;
            }
            if (fader != null) yield return fader.FadeTo(1f, fadeOutSeconds);
            if (CurrentRoom != null)
            {
                Scene old = CurrentRoom.gameObject.scene;
                CurrentRoom = null;
                yield return SceneSource.Unload(old);
            }
            if (player != null) player.constraints = constraints;
            if (fader != null) fader.Alpha = 0f;
            IsTransitioning = false;
        }

        IEnumerator Transition(RoomTransitionRequest request, bool fadeOut)
        {
            IsTransitioning = true;
            RigidbodyConstraints2D constraints = player.constraints;
            player.linearVelocity = Vector2.zero;
            player.constraints = RigidbodyConstraints2D.FreezeAll;

            if (fader != null)
            {
                if (fadeOut) yield return fader.FadeTo(1f, fadeOutSeconds);
                else fader.Alpha = 1f;
            }

            bool sameRoom = CurrentRoom != null && CurrentRoom.Id == request.Room;
            Room target = sameRoom && !request.Reload ? CurrentRoom : null;
            string spawnId = request.Spawn;
            if (target == null)
            {
                string previous = CurrentRoom != null ? CurrentRoom.Id : null;
                yield return SwapTo(request.Room, room => target = room);
                if (target == null && previous != null)
                {
                    Debug.LogError($"{name}: couldn't load room '{request.Room}'; going back to '{previous}'.", this);
                    spawnId = null;
                    yield return SwapTo(previous, room => target = room);
                }
            }

            player.constraints = constraints;
            if (target != null) Enter(target, target.FindSpawn(spawnId));

            if (fader != null) yield return fader.FadeTo(0f, fadeInSeconds);
            IsTransitioning = false;
        }

        IEnumerator SwapTo(string roomName, Action<Room> done)
        {
            if (CurrentRoom != null)
            {
                Scene old = CurrentRoom.gameObject.scene;
                CurrentRoom = null;
                yield return SceneSource.Unload(old);
            }

            Scene loaded = default;
            yield return SceneSource.Load(roomName, scene => loaded = scene);
            Room room = Room.FindIn(loaded);
            if (room != null)
            {
                SceneManager.SetActiveScene(loaded); // new objects (drops, effects) and lighting belong to the room
            }
            else if (loaded.IsValid() && loaded.isLoaded)
            {
                Debug.LogError($"{name}: scene '{roomName}' has no Room at its root.", this);
                yield return SceneSource.Unload(loaded);
            }
            done(room);
        }

        void Enter(Room room, RoomSpawnPoint spawn)
        {
            Vector2 feet = spawn != null ? (Vector2)spawn.transform.position : (Vector2)room.transform.position;
            Vector3 delta = feet - player.position;
            player.position = feet;
            player.transform.position = feet;
            player.linearVelocity = Vector2.zero;

            if (confiner != null)
            {
                confiner.BoundingShape2D = room.Bounds;
                confiner.InvalidateBoundingShapeCache();
            }
            if (playerCamera != null)
            {
                // The camera may follow a child of the player (the look target), so warp whatever it follows.
                playerCamera.OnTargetObjectWarped(playerCamera.Follow != null ? playerCamera.Follow : player.transform, delta);
                playerCamera.PreviousStateIsValid = false; // snap instead of sliding across the room
            }

            CurrentRoom = room;
            if (GameSession.Current != null) GameSession.Current.NotifyRoomEntered(room.Id);
            RoomEntered?.Invoke(room);
        }

        /// <summary>A room scene that's loaded, if any (one open when Play was pressed, in development).</summary>
        public static Room FindOpenRoom()
        {
            for (int i = 0; i < SceneManager.sceneCount; i++)
            {
                Room room = Room.FindIn(SceneManager.GetSceneAt(i));
                if (room != null) return room;
            }
            return null;
        }
    }
}
