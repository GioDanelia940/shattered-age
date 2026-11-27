using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// Stops time while a menu is open (D14): listens to the menu channel and sets <see cref="Time.timeScale"/>.
    /// Lives in the Core scene. Time always runs again when it's disabled.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuPause : MonoBehaviour
    {
        [Tooltip("Raised with true when a menu opens and false when it closes.")]
        [SerializeField] BoolEventChannel menuOpen;

        public bool IsPaused { get; private set; }

        /// <summary>Set up from code (tests). Call before it's enabled.</summary>
        public void Configure(BoolEventChannel channel) => menuOpen = channel;

        void OnEnable()
        {
            if (menuOpen != null) menuOpen.Raised += OnMenu;
        }

        void OnDisable()
        {
            if (menuOpen != null) menuOpen.Raised -= OnMenu;
            OnMenu(false);
        }

        void OnMenu(bool open)
        {
            IsPaused = open;
            Time.timeScale = open ? 0f : 1f;
        }
    }
}
