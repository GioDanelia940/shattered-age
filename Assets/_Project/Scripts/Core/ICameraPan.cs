using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Something that asks the player camera to look away from where it would be (the heroine crouching or looking
    /// up). Read by <see cref="CameraPan"/>, so the camera needs no reference to the player's code.
    /// </summary>
    public interface ICameraPan
    {
        /// <summary>How far to move the camera from its framed spot, units (y up). Zero when not panning.</summary>
        Vector2 CameraPan { get; }
    }
}
