using UnityEngine;
using UnityEngine.InputSystem;

namespace ShatteredAge.UI
{
    /// <summary>
    /// The only code that reads the "UI" action map (D14), as PlayerInputReader is for Gameplay (D1). While the rest
    /// menu is open it turns Navigate, Submit and Cancel into the menu's intent. Runs in Update on unscaled time,
    /// because time stops while a menu is open.
    /// </summary>
    [DisallowMultipleComponent]
    public sealed class MenuInputReader : MonoBehaviour
    {
        [Tooltip("Leave empty to use the project-wide actions (Project Settings > Input System Package).")]
        [SerializeField] InputActionAsset actions;
        [SerializeField] string actionMapName = "UI";
        [SerializeField] RestMenu restMenu;
        [Tooltip("Seconds a direction must be held before the selection starts repeating.")]
        [SerializeField, Min(0f)] float repeatDelay = 0.4f;
        [Tooltip("Seconds between repeats while a direction is held.")]
        [SerializeField, Min(0.02f)] float repeatInterval = 0.12f;

        InputActionMap map;
        InputAction navigate;
        InputAction submit;
        InputAction cancel;
        int heldDirection;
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

        void Update()
        {
            if (restMenu == null || !restMenu.IsOpen)
            {
                heldDirection = 0;
                return;
            }
            if (cancel.WasPressedThisFrame())
            {
                restMenu.Close();
                return;
            }
            if (submit.WasPressedThisFrame())
            {
                restMenu.Confirm();
                return;
            }

            float y = navigate.ReadValue<Vector2>().y;
            int direction = y > 0.5f ? -1 : y < -0.5f ? 1 : 0; // up moves to the row above
            if (direction == 0)
            {
                heldDirection = 0;
            }
            else if (direction != heldDirection)
            {
                heldDirection = direction;
                nextRepeat = Time.unscaledTime + repeatDelay;
                restMenu.MoveSelection(direction);
            }
            else if (Time.unscaledTime >= nextRepeat)
            {
                nextRepeat = Time.unscaledTime + repeatInterval;
                restMenu.MoveSelection(direction);
            }
        }
    }
}
