using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// Shows where the player's dropped currency waits (<see cref="GameSession.Dropped"/>) while the player is in
    /// that room, and gives it back when the player walks into it. Lives in the Core scene, so it survives room loads.
    /// It doesn't collect while the RoomLoader is moving the player, or when the player arrives already inside it.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class CurrencyMarker : MonoBehaviour
    {
        [Tooltip("Shown only while there's dropped currency in the current room.")]
        [SerializeField] Renderer visual;
        [Tooltip("Pickup area in units; its bottom sits at the marker's position (the feet of where the player stood).")]
        [SerializeField] Vector2 size = new Vector2(1f, 2f);
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;
        [Tooltip("Optional. While it's moving the player between places, nothing is collected.")]
        [SerializeField] RoomLoader roomLoader;

        bool playerInside;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(Renderer shownVisual, LayerMask players, RoomLoader loader)
        {
            visual = shownVisual;
            playerLayers = players;
            roomLoader = loader;
        }

        void FixedUpdate()
        {
            GameSession session = GameSession.Current;
            bool shown = session != null && session.Dropped.Exists && session.Dropped.Room == session.CurrentRoom;
            if (visual != null) visual.enabled = shown;
            if (!shown)
            {
                playerInside = false;
                return;
            }

            transform.position = session.Dropped.Position;
            Vector2 centre = session.Dropped.Position + Vector2.up * (size.y * 0.5f);
            bool inside = Physics2D.OverlapBox(centre, size, 0f, playerLayers) != null;
            bool moving = roomLoader != null && roomLoader.IsTransitioning;
            if (inside && !playerInside && !moving) session.RecoverDroppedCurrency();
            playerInside = inside;
        }
    }
}
