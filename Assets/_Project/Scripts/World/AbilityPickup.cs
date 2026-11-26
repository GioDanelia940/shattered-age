using System;
using ShatteredAge.Core;
using UnityEngine;

namespace ShatteredAge.World
{
    /// <summary>
    /// Unlocks an ability in the <see cref="GameSession"/> when the player walks into it. Hidden while the player
    /// already has the ability, so it reappears if the debug menu takes the ability away.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class AbilityPickup : MonoBehaviour
    {
        [SerializeField] AbilityId ability;
        [Tooltip("Shown while the ability can still be picked up.")]
        [SerializeField] Renderer visual;
        [Tooltip("Pickup area in units; its bottom sits at this object's position.")]
        [SerializeField] Vector2 size = new Vector2(1f, 2f);
        [Tooltip("Layers that count as the player.")]
        [SerializeField] LayerMask playerLayers;

        /// <summary>Raised when the player picks it up, for effects and sound.</summary>
        public event Action PickedUp;

        public AbilityId Ability => ability;

        /// <summary>Set up from code (tests, builders).</summary>
        public void Configure(AbilityId unlocks, Renderer shownVisual, LayerMask players)
        {
            ability = unlocks;
            visual = shownVisual;
            playerLayers = players;
        }

        void FixedUpdate()
        {
            GameSession session = GameSession.Current;
            bool available = session != null && !session.HasAbility(ability);
            if (visual != null) visual.enabled = available;
            if (!available) return;

            Vector2 centre = (Vector2)transform.position + Vector2.up * (size.y * 0.5f);
            if (Physics2D.OverlapBox(centre, size, 0f, playerLayers) == null) return;
            session.UnlockAbility(ability);
            PickedUp?.Invoke();
        }
    }
}
