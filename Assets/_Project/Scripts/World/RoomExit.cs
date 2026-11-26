using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// An open edge of a room. When the player steps into the area, it asks for a transition to the destination.
    /// It fires once per entry: the player has to leave the area before it can fire again.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class RoomExit : MonoBehaviour
    {
        [SerializeField] RoomTransitionChannel transitions;
        [SerializeField] RoomTransitionRequest destination;
        [Tooltip("Size of the trigger area in units, centred on this object.")]
        [SerializeField] Vector2 size = new Vector2(1f, 4f);
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;

        bool playerInside;

        public RoomTransitionRequest Destination => destination;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(RoomTransitionChannel channel, RoomTransitionRequest to, Vector2 areaSize, LayerMask players)
        {
            transitions = channel;
            destination = to;
            size = areaSize;
            playerLayers = players;
            playerInside = isActiveAndEnabled && PlayerOverlaps();
        }

        void OnEnable() => playerInside = PlayerOverlaps(); // arriving inside the area doesn't count as entering it

        void FixedUpdate()
        {
            bool inside = PlayerOverlaps();
            if (inside && !playerInside && transitions != null) transitions.Raise(destination);
            playerInside = inside;
        }

        bool PlayerOverlaps() => Physics2D.OverlapBox(transform.position, size, 0f, playerLayers) != null;

        void OnDrawGizmos()
        {
            Gizmos.color = new Color(1f, 0.8f, 0.2f, 0.8f);
            Gizmos.DrawWireCube(transform.position, size);
        }
    }
}
