namespace ShatteredAge.Core
{
    /// <summary>
    /// The player's unlockable abilities (docs/design/abilities.md). Unlocks live in <see cref="GameSession"/>.
    /// Saves will store them by name, so add new values at the end and never renumber.
    /// </summary>
    public enum AbilityId
    {
        Dash,
        WallJump,
        DoubleJump,
        DownSlam,
        Sprint,
    }
}
