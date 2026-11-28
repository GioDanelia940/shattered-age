using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// A background layer that follows the camera by a fraction of its movement (parallax): 0 stays put in the world,
    /// 1 moves with the camera. Where the layer sits when the camera is at its own position is where it was placed.
    /// It runs after the camera has moved for the frame and snaps to the layer's texel grid, so its pixels don't
    /// shimmer (D17).
    /// </summary>
    [DefaultExecutionOrder(1000)] // after CinemachineBrain (default order) has placed the camera in LateUpdate
    [DisallowMultipleComponent]
    public sealed class ParallaxLayer : MonoBehaviour
    {
        [Tooltip("How much of the camera's movement the layer follows, per axis: 0 stays put, 1 moves with the camera.")]
        [SerializeField] Vector2 follow = new Vector2(0.9f, 0.9f);
        [Tooltip("World units per texel of the layer's art, to snap to: 1/48 for art at its own size, 2/48 when it's shown twice as big. 0 doesn't snap.")]
        [SerializeField, Min(0f)] float texel = 1f / 48f;
        [Tooltip("The camera to follow. Empty: the main camera.")]
        [SerializeField] Camera target;

        Vector3 anchor;
        bool anchored;

        public Vector2 Follow => follow;

        /// <summary>Set up from code (builders, tests). Call before it's enabled.</summary>
        public void Configure(Vector2 followAmount, float texelSize, Camera camera = null)
        {
            follow = followAmount;
            texel = Mathf.Max(0f, texelSize);
            target = camera;
        }

        void OnEnable() => Anchor();

        void Anchor()
        {
            if (anchored) return;
            anchor = transform.position;
            anchored = true;
        }

        void LateUpdate()
        {
            Camera cam = target != null ? target : Camera.main;
            if (cam != null) Place(cam.transform.position);
        }

        /// <summary>Moves the layer to where it sits for a camera at <paramref name="cameraPosition"/> (also for renders made outside play).</summary>
        public void Place(Vector3 cameraPosition)
        {
            Anchor();
            Vector3 c = cameraPosition;
            float x = anchor.x + (c.x - anchor.x) * follow.x;
            float y = anchor.y + (c.y - anchor.y) * follow.y;
            if (texel > 0f)
            {
                x = Mathf.Round(x / texel) * texel;
                y = Mathf.Round(y / texel) * texel;
            }
            transform.position = new Vector3(x, y, anchor.z);
        }
    }
}
