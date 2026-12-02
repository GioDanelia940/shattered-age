using UnityEngine;
using UnityEngine.InputSystem;

namespace ShatteredAge.UI
{
    /// <summary>
    /// The only code that reads the "UI" action map (D14), as PlayerInputReader is for Gameplay (D1). It turns Navigate,
    /// Submit and Cancel into the intent of whichever of its <c>menus</c> is open (<see cref="IMenu"/>): the title, pause
    /// and rest menus. A menu gets no input in the frame it opens, so the key that opened it (E, Esc) isn't also read as
    /// its Submit or Cancel. Runs in Update on unscaled time, because time stops while a menu is open.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuInputReader : MonoBehaviour
    {
        [Tooltip("Leave empty to use the project-wide actions (Project Settings > Input System Package).")]
        [SerializeField] InputActionAsset actions;
        [SerializeField] string actionMapName = "UI";
        [Tooltip("The menus it drives (each implements IMenu); the first open one gets the input.")]
        [SerializeField] MonoBehaviour[] menus = new MonoBehaviour[0];
        [Tooltip("Seconds a direction must be held before the selection starts repeating.")]
        [SerializeField, Min(0f)] float repeatDelay = 0.4f;
        [Tooltip("Seconds between repeats while a direction is held.")]
        [SerializeField, Min(0.02f)] float repeatInterval = 0.12f;

        InputActionMap map;
        InputAction navigate;
        InputAction submit;
        InputAction cancel;
        IMenu current;
        Vector2Int heldDirection;
        float nextRepeat;

        void Awake()
        {
            InputActionAsset asset = actions != null ? actions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError($"{name}: no input actions asset found.", this);
                enabled = false;
                return;
            }
            map = asset.FindActionMap(actionMapName, throwIfNotFound: true);
            navigate = map.FindAction("Navigate", throwIfNotFound: true);
            submit = map.FindAction("Submit", throwIfNotFound: true);
            cancel = map.FindAction("Cancel", throwIfNotFound: true);
        }

        void OnEnable() => map?.Enable();

        IMenu OpenMenu()
        {
            foreach (MonoBehaviour behaviour in menus)
                if (behaviour is IMenu menu && behaviour.isActiveAndEnabled && menu.IsOpen) return menu;
            return null;
        }

        void Update()
        {
            IMenu open = OpenMenu();
            if (open != current)
            {
                current = open; // opened (or switched) this frame: wait for the next press
                heldDirection = Vector2Int.zero;
                return;
            }
            if (open == null) return;
            if (cancel.WasPressedThisFrame())
            {
                open.Back();
                return;
            }
            if (submit.WasPressedThisFrame())
            {
                open.Confirm();
                return;
            }

            Vector2 v = navigate.ReadValue<Vector2>();
            Vector2Int direction = Vector2Int.zero;
            if (Mathf.Abs(v.x) > Mathf.Abs(v.y)) direction.x = v.x > 0.5f ? 1 : v.x < -0.5f ? -1 : 0;
            else direction.y = v.y > 0.5f ? -1 : v.y < -0.5f ? 1 : 0; // up moves to the row above
            if (direction == Vector2Int.zero)
            {
                heldDirection = Vector2Int.zero;
            }
            else if (direction != heldDirection)
            {
                heldDirection = direction;
                nextRepeat = Time.unscaledTime + repeatDelay;
                open.Navigate(direction.x, direction.y);
            }
            else if (Time.unscaledTime >= nextRepeat)
            {
                nextRepeat = Time.unscaledTime + repeatInterval;
                open.Navigate(direction.x, direction.y);
            }
        }
    }
}
