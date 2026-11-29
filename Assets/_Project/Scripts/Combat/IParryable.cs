using UnityEngine;

namespace ShatteredAge.Combat
{
    /// <summary>
    /// Something that can be staggered: it's stunned for <c>stunSeconds</c> (cancelling its attack). Its
    /// <see cref="Posture"/> calls this when it breaks; a perfect block calls it directly on attackers that have no
    /// posture. Shots don't need this: they fly back instead.
    /// </summary>
    public interface IParryable
    {
        void OnParried(GameObject by, float stunSeconds);
    }
}
