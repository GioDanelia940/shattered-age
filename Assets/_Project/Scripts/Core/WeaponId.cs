namespace ShatteredAge.Core
{
    /// <summary>
    /// The player's weapons (docs/design/weapons.md). Which are owned and which is equipped live in
    /// <see cref="GameSession"/>. Saves will store them by name, so add new values at the end and never renumber.
    /// </summary>
    public enum WeaponId
    {
        Sword, // the sword and shield until 2026-11-29
        Greatsword,
        TwinDaggers,
        Spear,
    }
}
