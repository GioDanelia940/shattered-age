namespace ShatteredAge.Core
{
    /// <summary>
    /// Marks ground that moves or can vanish (moving and crumbling platforms). The player never remembers it as
    /// safe ground, so a hazard never sends them back to a spot that may be empty by then.
    /// </summary>
    public interface IUnstableGround
    {
    }
}
