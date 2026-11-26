using UnityEngine;

namespace ShatteredAge.Core
{
    /// <summary>
    /// A stable id for an object whose state the game remembers across room loads, such as a defeated enemy (D8).
    /// Ids must be unique across the whole game. Generated rooms use "&lt;room&gt;/&lt;object name&gt;".
    /// Without an id, the object simply isn't remembered.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class PersistentId : MonoBehaviour
    {
        [SerializeField] string id;

        public string Id
        {
            get => id;
            set => id = value;
        }

        public bool IsSet => !string.IsNullOrEmpty(id);
    }
}
