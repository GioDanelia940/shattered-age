using ShatteredAge.Core;
using UnityEngine;
using UnityEngine.InputSystem;

namespace ShatteredAge.Player
{
    /// <summary>
    /// Reads the "Gameplay" action map and passes it to PlayerController2D and the other player components (D1).
    /// Disable this component to take control away from the player (cutscenes, death). While a menu is open (the
    /// menu channel, D14) the Gameplay map is off and the player's intent is cleared. Pause (Esc, Start) raises the
    /// pause channel, which opens the pause menu (D25).
    /// </summary>
    [RequireComponent(typeof(PlayerController2D))]
    [DisallowMultipleComponent]
    public sealed class PlayerInputReader : MonoBehaviour
    {
        [Tooltip("Leave empty to use the project-wide actions (Project Settings > Input System Package).")]
        [SerializeField] InputActionAsset actions;
        [SerializeField] string actionMapName = "Gameplay";
        [Tooltip("Raised with true when a menu opens and false when it closes (D14).")]
        [SerializeField] BoolEventChannel menuOpen;
        [Tooltip("Raised when Pause is pressed: the pause menu opens (D25).")]
        [SerializeField] EventChannel pauseRequested;

        /// <summary>True while a menu has taken the input.</summary>
        public bool MenuOpen { get; private set; }

        /// <summary>The menu channel (tests, builders). Set it before the component is enabled.</summary>
        public BoolEventChannel MenuOpenChannel
        {
            get => menuOpen;
            set => menuOpen = value;
        }

        /// <summary>The pause channel (tests, builders).</summary>
        public EventChannel PauseChannel
        {
            get => pauseRequested;
            set => pauseRequested = value;
        }

        PlayerController2D controller;
        PlayerCombat combat;
        PlayerInteractor interactor;
        PlayerHealing healing;
        PlayerDash dash;
        PlayerDownSlam slam;
        PlayerAbilities abilities;
        PlayerGuard guard;
        InputActionMap map;
        InputAction move;
        InputAction jump;
        InputAction attack;
        InputAction interact;
        InputAction heal;
        InputAction dashAction;
        InputAction parry;
        InputAction walk;
        InputAction pause;

        void Awake()
        {
            controller = GetComponent<PlayerController2D>();
            TryGetComponent(out combat);
            TryGetComponent(out interactor);
            TryGetComponent(out healing);
            TryGetComponent(out dash);
            TryGetComponent(out slam);
            TryGetComponent(out abilities);
            TryGetComponent(out guard);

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
            parry = map.FindAction("Parry", throwIfNotFound: false);
            walk = map.FindAction("Walk", throwIfNotFound: false);
            pause = map.FindAction("Pause", throwIfNotFound: false);
        }

        /// <summary>The keyboard key bound to Interact, for prompts ("E"); empty if it has none.</summary>
        public string InteractKeyName
        {
            get
            {
                if (interact == null) return "";
                foreach (InputBinding binding in interact.bindings)
                    if (!binding.isComposite && binding.effectivePath.StartsWith("<Keyboard>"))
                        return InputControlPath.ToHumanReadableString(binding.effectivePath, InputControlPath.HumanReadableStringOptions.OmitDevice);
                return "";
            }
        }

        void OnEnable()
        {
            if (!MenuOpen) map?.Enable();
            if (menuOpen != null) menuOpen.Raised += OnMenu;
        }

        void OnMenu(bool open)
        {
            MenuOpen = open;
            if (open)
            {
                map?.Disable();
                ClearIntent();
            }
            else if (isActiveAndEnabled)
            {
                map?.Enable();
            }
        }

        void ClearIntent()
        {
            if (controller == null) return;
            controller.MoveInput = Vector2.zero;
            controller.WalkHeld = false;
            controller.JumpHeld = false;
            if (guard != null) guard.ParryHeld = false;
            if (combat != null) combat.AttackHeld = false;
        }

        /// <summary>Down + Dash in the air is the down slam (when the player has it); otherwise Dash dashes.</summary>
        void PressDashOrSlam()
        {
            bool slamInput = controller.MoveInput.y <= -0.5f && !controller.IsGrounded;
            if (slamInput && slam != null && abilities != null && abilities.Has(ShatteredAge.Core.AbilityId.DownSlam))
                slam.PressSlam();
            else if (dash != null)
                dash.PressDash();
        }

        void OnDisable()
        {
            if (menuOpen != null) menuOpen.Raised -= OnMenu;
            map?.Disable();
            ClearIntent();
        }

        void Update()
        {
            if (MenuOpen) return;
            if (pause != null && pauseRequested != null && pause.WasPressedThisFrame())
            {
                pauseRequested.Raise(); // the pause menu opens and takes the input (the menu channel)
                return;
            }
            controller.MoveInput = move.ReadValue<Vector2>();
            controller.WalkHeld = walk != null && walk.IsPressed();
            controller.JumpHeld = jump.IsPressed();
            if (jump.WasPressedThisFrame()) controller.PressJump();
            if (combat != null && attack != null)
            {
                combat.AttackHeld = attack.IsPressed();
                if (attack.WasPressedThisFrame()) combat.PressAttack();
            }
            if (interactor != null && interact != null && interact.WasPressedThisFrame()) interactor.PressInteract();
            if (healing != null && heal != null && heal.WasPressedThisFrame()) healing.PressHeal();
            if (dashAction != null && dashAction.WasPressedThisFrame()) PressDashOrSlam();
            if (guard != null && parry != null)
            {
                guard.ParryHeld = parry.IsPressed();
                if (parry.WasPressedThisFrame()) guard.PressParry();
            }
        }
    }
}
