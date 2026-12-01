namespace ShatteredAge.Core
{
    /// <summary>
    /// Something enemies can hear: how far its noise carries right now, in units (0: silent). The player's
    /// PlayerNoise implements it (running footsteps, a dash, a landing; walking is silent). Enemies find it on the
    /// collider their physics query on the player layers returned, so they never reference Player types.
    /// </summary>
    public interface INoiseSource
    {
        float NoiseRadius { get; }
    }
}
