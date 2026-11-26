using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>One hit: how much damage, where it came from, who dealt it, and whether it's a hazard.</summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly Vector2 SourcePosition;
        public readonly GameObject Source;

        /// <summary>A hazard hit (spikes, pits): instead of knockback, the player goes back to the last safe ground.</summary>
        public readonly bool ReturnsToSafeGround;

        public DamageInfo(int amount, Vector2 sourcePosition, GameObject source = null, bool returnsToSafeGround = false)
        {
            Amount = amount;
            SourcePosition = sourcePosition;
            Source = source;
            ReturnsToSafeGround = returnsToSafeGround;
        }

        /// <summary>-1 or +1: the horizontal direction pointing from the source toward <paramref name="targetPosition"/>.</summary>
        public float HorizontalDirectionFrom(Vector2 targetPosition, float fallback = 1f)
        {
            float dx = targetPosition.x - SourcePosition.x;
            return Mathf.Abs(dx) > 0.01f ? Mathf.Sign(dx) : fallback;
        }
    }
}
