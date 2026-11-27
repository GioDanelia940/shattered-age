using System;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// Adds a weapon to the player's arsenal in the <see cref="GameSession"/> when they walk into it (it isn't
    /// equipped; that happens in the rest menu). Hidden while the player owns the weapon, so it reappears if the
    /// debug menu takes the weapon away.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class WeaponPickup : MonoBehaviour
    {
        [SerializeField] WeaponId weapon;
        [Tooltip("Shown while the weapon can still be picked up.")]
        [SerializeField] Renderer visual;
        [Tooltip("Pickup area in units; its bottom sits at this object's position.")]
        [SerializeField] Vector2 size = new Vector2(1f, 2f);
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;

        /// <summary>Raised when the player picks it up, for effects and sound.</summary>
        public event Action PickedUp;

        public WeaponId Weapon => weapon;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(WeaponId gives, Renderer shownVisual, LayerMask players)
        {
            weapon = gives;
            visual = shownVisual;
            playerLayers = players;
        }

        void FixedUpdate()
        {
            GameSession session = GameSession.Current;
            bool available = session != null && !session.HasWeapon(weapon);
            if (visual != null) visual.enabled = available;
            if (!available) return;

            Vector2 centre = (Vector2)transform.position + Vector2.up * (size.y * 0.5f);
            if (Physics2D.OverlapBox(centre, size, 0f, playerLayers) == null) return;
            session.UnlockWeapon(weapon);
            PickedUp?.Invoke();
        }
    }
}
