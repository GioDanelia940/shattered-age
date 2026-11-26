using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// An attacker that reacts to being parried: it's stunned for <c>stunSeconds</c> (cancelling its attack).
    /// The parrying guard calls every IParryable on the hit's source. Shots don't need this: they fly back instead.
    /// </summary>
    public interface IParryable
    {
        void OnParried(GameObject by, float stunSeconds);
    }
}
