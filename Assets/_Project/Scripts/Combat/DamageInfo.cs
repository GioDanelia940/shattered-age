using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>One hit: how much damage, where it came from, and who dealt it.</summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly Vector2 SourcePosition;
        public readonly GameObject Source;

        public DamageInfo(int amount, Vector2 sourcePosition, GameObject source = null)
        {
            Amount = amount;
            SourcePosition = sourcePosition;
            Source = source;
        }

        /// <summary>-1 or +1: the horizontal direction pointing from the source toward <paramref name="targetPosition"/>.</summary>
        public float HorizontalDirectionFrom(Vector2 targetPosition, float fallback = 1f)
        {
            float dx = targetPosition.x - SourcePosition.x;
            return Mathf.Abs(dx) > 0.01f ? Mathf.Sign(dx) : fallback;
        }
    }
}
