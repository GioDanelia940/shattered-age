namespace ShatteredAge.Core
{
    /// <summary>
    /// The player's weapons (docs/design/weapons.md). Which are owned and which is equipped live in
    /// <see cref="GameSession"/>. Saves will store them by name, so add new values at the end and never renumber.
    /// </summary>
    public enum WeaponId
    {
        SwordAndShield,
        Greatsword,
        TwinDaggers,
        Spear,
    }
}
