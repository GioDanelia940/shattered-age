namespace ShatteredAge.UI
{
    /// <summary>
    /// A menu the UI action map drives (D14, D25): <see cref="MenuInputReader"/> sends Navigate, Submit and Cancel to
    /// whichever menu is open. Tests call these directly.
    /// </summary>
    public interface IMenu
    {
        bool IsOpen { get; }

        /// <summary>One step of navigation: <paramref name="dx"/> +1 is right, <paramref name="dy"/> +1 is down.</summary>
        void Navigate(int dx, int dy);

        /// <summary>Submit: use the selected item.</summary>
        void Confirm();

        /// <summary>Cancel: go back a screen, or close.</summary>
        void Back();
    }
}
