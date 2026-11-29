using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>What kind of hit this is, for targets that care (armour).</summary>
    [System.Flags]
    public enum HitTags
    {
        None = 0,
        /// <summary>A heavy hit: the charged attack, the slam. Breaks armour and barriers.</summary>
        Heavy = 1,
        /// <summary>Comes down from above: the down attack, the slam.</summary>
        FromAbove = 2,
        /// <summary>A shot (<see cref="Projectile"/>), fired or reflected. Its source is whoever fired or reflected it.</summary>
        Shot = 4,
    }

    /// <summary>One hit: how much damage, where it came from, who dealt it, whether it's a hazard, and its tags.</summary>
    public readonly struct DamageInfo
    {
        public readonly int Amount;
        public readonly Vector2 SourcePosition;
        public readonly GameObject Source;

        /// <summary>A hazard hit (spikes, pits): instead of knockback, the player goes back to the last safe ground.</summary>
        public readonly bool ReturnsToSafeGround;

        public readonly HitTags Tags;

        public DamageInfo(int amount, Vector2 sourcePosition, GameObject source = null, bool returnsToSafeGround = false,
            HitTags tags = HitTags.None)
        {
            Amount = amount;
            SourcePosition = sourcePosition;
            Source = source;
            ReturnsToSafeGround = returnsToSafeGround;
            Tags = tags;
        }

        public bool Has(HitTags tag) => (Tags & tag) == tag;

        /// <summary>The same hit with a different amount (blocking, vulnerability).</summary>
        public DamageInfo WithAmount(int amount) => new DamageInfo(amount, SourcePosition, Source, ReturnsToSafeGround, Tags);

        /// <summary>-1 or +1: the horizontal direction pointing from the source toward <paramref name="targetPosition"/>.</summary>
        public float HorizontalDirectionFrom(Vector2 targetPosition, float fallback = 1f)
        {
            float dx = targetPosition.x - SourcePosition.x;
            return Mathf.Abs(dx) > 0.01f ? Mathf.Sign(dx) : fallback;
        }
    }
}
