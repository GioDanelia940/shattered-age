using Unity.Cinemachine;
using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Moves the player camera by an <see cref="ICameraPan"/>'s offset, after the room confiner has placed it, then
    /// keeps it inside the room. So a pan starts from where the camera really is: at a room's floor, looking up still
    /// shows more above, instead of the pan being used up by the floor limit. The followed character stays on screen,
    /// and rooms are boxes, so the clamp uses the confiner's bounding shape's box.
    /// </summary>
    [AddComponentMenu("Shattered Age/Camera Pan")]
    [DisallowMultipleComponent]
    public sealed class CameraPan : CinemachineExtension
    {
        [Tooltip("What asks for the pan (the player's PlayerLook): a component that implements ICameraPan.")]
        [SerializeField] MonoBehaviour source;
        [Tooltip("The confiner whose room bounds the pan stays inside.")]
        [SerializeField] CinemachineConfiner2D confiner;
        [Tooltip("The followed character stays at least this far inside the screen's top and bottom edges, units.")]
        [SerializeField, Min(0f)] float keepInView = 1f;
        [Tooltip("Height of the followed character above its pivot (the feet), units.")]
        [SerializeField, Min(0f)] float targetHeight = 2f;

        public MonoBehaviour Source
        {
            get => source;
            set => source = value;
        }

        public CinemachineConfiner2D Confiner
        {
            get => confiner;
            set => confiner = value;
        }

        protected override void PostPipelineStageCallback(CinemachineVirtualCameraBase vcam, CinemachineCore.Stage stage,
            ref CameraState state, float deltaTime)
        {
            // Noise comes after Body (where the confiner works) and Aim, so this sees the confined position.
            if (stage != CinemachineCore.Stage.Noise || source is not ICameraPan pan) return;
            Vector2 offset = pan.CameraPan;
            if (offset == Vector2.zero) return;

            Vector3 from = state.GetFinalPosition();
            Vector3 to = from + (Vector3)offset;
            float half = state.Lens.OrthographicSize;
            if (vcam.Follow != null)
            {
                // Never pan her off the screen: at a room's floor the camera already frames her low.
                float feet = vcam.Follow.position.y;
                float highest = feet - keepInView + half;               // her feet stay above the bottom edge
                float lowest = feet + targetHeight + keepInView - half; // her head stays below the top edge
                if (offset.y > 0f) to.y = Mathf.Max(from.y, Mathf.Min(to.y, highest));
                if (offset.y < 0f) to.y = Mathf.Min(from.y, Mathf.Max(to.y, lowest));
            }
            Collider2D shape = confiner != null ? confiner.BoundingShape2D : null;
            if (shape != null)
            {
                Bounds room = shape.bounds;
                float halfHeight = state.Lens.OrthographicSize;
                float halfWidth = halfHeight * state.Lens.Aspect;
                to.x = room.size.x > 2f * halfWidth ? Mathf.Clamp(to.x, room.min.x + halfWidth, room.max.x - halfWidth) : from.x;
                to.y = room.size.y > 2f * halfHeight ? Mathf.Clamp(to.y, room.min.y + halfHeight, room.max.y - halfHeight) : from.y;
            }
            state.PositionCorrection += to - from;
        }
    }
}
