using UnityEngine;
using UnityEngine.InputSystem;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Reads the "Gameplay" action map and passes it to PlayerController2D.
    /// Disable this component to take control away from the player (cutscenes, menus).
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [Tooltip("Leave empty to use the project-wide actions (Project Settings > Input System Package).")]
        [SerializeField] InputActionAsset actions;
        [SerializeField] string actionMapName = "Gameplay";

        PlayerController2D controller;
        PlayerCombat combat;
        InputActionMap map;
        InputAction move;
        InputAction jump;
        InputAction attack;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out combat);

            InputActionAsset asset = actions != null ? actions : InputSystem.actions;
            if (asset == null)
            {
                Debug.LogError($"{name}: no input actions asset found.", this);
                enabled = false;
                return;
            }

            map = asset.FindActionMap(actionMapName, throwIfNotFound: true);
            move = map.FindAction("Move", throwIfNotFound: true);
            jump = map.FindAction("Jump", throwIfNotFound: true);
            attack = map.FindAction("Attack", throwIfNotFound: false);
        }

        void OnEnable() => map?.Enable();

        void OnDisable()
        {
            map?.Disable();
            if (controller == null) return;
            controller.MoveInput = Vector2.zero;
            controller.JumpHeld = false;
        }

        void Update()
        {
            controller.MoveInput = move.ReadValue<Vector2>();
            controller.JumpHeld = jump.IsPressed();
            if (jump.WasPressedThisFrame()) controller.PressJump();
            if (combat != null && attack != null && attack.WasPressedThisFrame()) combat.PressAttack();
        }
    }
}
