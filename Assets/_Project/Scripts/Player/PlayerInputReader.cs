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
        PlayerInteractor interactor;
        PlayerHealing healing;
        PlayerDash dash;
        InputActionMap map;
        InputAction move;
        InputAction jump;
        InputAction attack;
        InputAction interact;
        InputAction heal;
        InputAction dashAction;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out combat);
            TryGetComponent(out interactor);
            TryGetComponent(out healing);
            TryGetComponent(out dash);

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
            interact = map.FindAction("Interact", throwIfNotFound: false);
            heal = map.FindAction("Heal", throwIfNotFound: false);
            dashAction = map.FindAction("Dash", throwIfNotFound: false);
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
            if (interactor != null && interact != null && interact.WasPressedThisFrame()) interactor.PressInteract();
            if (healing != null && heal != null && heal.WasPressedThisFrame()) healing.PressHeal();
            if (dash != null && dashAction != null && dashAction.WasPressedThisFrame()) dash.PressDash();
        }
    }
}
