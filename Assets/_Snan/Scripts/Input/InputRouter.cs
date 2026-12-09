using System;
using System.Collections.Generic;
using Snan.Core;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.XR;

namespace Snan.Input
{
    /// <summary>
    /// Centralized Input System router exposing device-agnostic gameplay actions,
    /// automatic scheme detection, zero-allocation cached glyph lookup, and WebGL pointer-lock/focus rules.
    /// </summary>
    [DefaultExecutionOrder(-400)]
    public sealed class InputRouter : MonoBehaviour, IInputRouter, IBootstrapModule
    {
        private const string PlayerMapName = "Player";
        private const string UiMapName = "UI";
        private static readonly string[] SchemeGroupNames = { "KeyboardMouse", "Gamepad", "XR" };

        [SerializeField] private InputActionAsset inputActions;
        [SerializeField] private bool enableGameplayOnAwake = false;

        private InputActionMap _playerMap;
        private InputActionMap _uiMap;

        private InputAction _moveAction;
        private InputAction _lookAction;
        private InputAction _sprintAction;
        private InputAction _crouchAction;
        private InputAction _interactAction;
        private InputAction _dipAction;
        private InputAction _pauseAction;
        private InputAction _toggleMantraAction;
        private InputAction _skipAction;

        private readonly Dictionary<string, string>[] _glyphsByScheme =
        {
            new Dictionary<string, string>(16, StringComparer.Ordinal),
            new Dictionary<string, string>(16, StringComparer.Ordinal),
            new Dictionary<string, string>(16, StringComparer.Ordinal)
        };

        private readonly Dictionary<InputAction, string[]> _glyphsByAction = new Dictionary<InputAction, string[]>(16);

        private bool _initialized;
        private bool _gameplayInputEnabled;
        private bool _cursorLockRequested;
        private bool _wasCursorActuallyLocked;
        private bool _mutedByFocusLoss;
        private bool _hasLookedFromPointer;

        /// <inheritdoc />
        public int InitOrder => 30;

        /// <inheritdoc />
        public Vector2 Move { get; private set; }

        /// <inheritdoc />
        public Vector2 Look { get; private set; }

        /// <inheritdoc />
        public bool SprintHeld { get; private set; }

        /// <inheritdoc />
        public bool CrouchHeld { get; private set; }

        /// <inheritdoc />
        public bool InteractPressed { get; private set; }

        /// <inheritdoc />
        public bool InteractHeld { get; private set; }

        /// <inheritdoc />
        public bool InteractReleased { get; private set; }

        /// <inheritdoc />
        public float InteractHeldTime { get; private set; }

        /// <inheritdoc />
        public bool DipPressed { get; private set; }

        /// <inheritdoc />
        public bool PausePressed { get; private set; }

        /// <inheritdoc />
        public bool ToggleMantraPressed { get; private set; }

        /// <inheritdoc />
        public bool SkipPressed { get; private set; }

        /// <inheritdoc />
        public InputScheme CurrentScheme { get; private set; } = InputScheme.KeyboardMouse;

        /// <inheritdoc />
        public bool IsGameplayCursorLocked => _cursorLockRequested && Cursor.lockState == CursorLockMode.Locked;

        /// <summary>
        /// <c>true</c> if the most recent non-zero <see cref="Look"/> input came from a pointer/mouse device.
        /// </summary>
        public bool IsLookFromPointer => _hasLookedFromPointer;

        /// <summary>
        /// Gets the underlying <see cref="InputActionAsset"/> assigned to this router.
        /// </summary>
        public InputActionAsset InputActions => inputActions;

        private void Awake()
        {
            if (IsDuplicateBootstrapObject())
            {
                return;
            }

            Initialize();
        }

        private void OnEnable()
        {
            if (IsDuplicateBootstrapObject())
            {
                return;
            }

            InputSystem.onActionChange += OnActionChange;
            if (_uiMap != null)
            {
                _uiMap.Enable();
            }

            if (_playerMap != null && _gameplayInputEnabled)
            {
                _playerMap.Enable();
            }
        }

        private void OnDisable()
        {
            InputSystem.onActionChange -= OnActionChange;
            if (_playerMap != null)
            {
                _playerMap.Disable();
            }

            if (_uiMap != null)
            {
                _uiMap.Disable();
            }
        }

        private void OnDestroy()
        {
            if (_mutedByFocusLoss)
            {
                _mutedByFocusLoss = false;
                AudioListener.pause = false;
                if (Services.TryGet(out IAudioService audio))
                {
                    audio.SetMuted(false);
                }
            }

            if (Services.TryGet(out IInputRouter registered) && ReferenceEquals(registered, this))
            {
                Services.Unregister<IInputRouter>();
            }
        }

        private bool IsDuplicateBootstrapObject()
        {
            return GameBootstrap.Instance != null && !ReferenceEquals(GameBootstrap.Instance.gameObject, gameObject);
        }

        /// <inheritdoc />
        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            CacheActionsAndGlyphs();
            Services.Register<IInputRouter>(this);

            SetGameplayInputEnabled(enableGameplayOnAwake);
        }

        /// <summary>
        /// Assigns an <see cref="InputActionAsset"/> at runtime or from scene setup tools and rebuilds caches.
        /// </summary>
        /// <param name="asset">The <c>SnanInputActions</c> asset.</param>
        public void SetInputActionAsset(InputActionAsset asset)
        {
            if (asset == null)
            {
                return;
            }

            inputActions = asset;
            CacheActionsAndGlyphs();
            if (enabled)
            {
                _uiMap?.Enable();
                if (_gameplayInputEnabled)
                {
                    _playerMap?.Enable();
                }
            }
        }

        /// <inheritdoc />
        public void SetGameplayInputEnabled(bool enabledState)
        {
            _gameplayInputEnabled = enabledState;
            if (_playerMap == null)
            {
                return;
            }

            if (enabledState)
            {
                _playerMap.Enable();
            }
            else
            {
                _playerMap.Disable();
                ResetGameplayOutputs();
            }
        }

        /// <inheritdoc />
        public void SetCursorLockRequested(bool locked)
        {
            _cursorLockRequested = locked;
            if (locked)
            {
                Cursor.lockState = CursorLockMode.Locked;
                Cursor.visible = false;
                if (Cursor.lockState == CursorLockMode.Locked)
                {
                    _wasCursorActuallyLocked = true;
                }
            }
            else
            {
                _wasCursorActuallyLocked = false;
                Cursor.lockState = CursorLockMode.None;
                Cursor.visible = true;
            }
        }

        /// <inheritdoc />
        public string GetGlyph(string actionName)
        {
            if (string.IsNullOrEmpty(actionName))
            {
                return string.Empty;
            }

            Dictionary<string, string> table = _glyphsByScheme[(int)CurrentScheme];
            return table.TryGetValue(actionName, out string glyph) ? glyph : actionName;
        }

        /// <summary>
        /// Returns a cached human-readable glyph for an <see cref="InputAction"/> in the active <see cref="CurrentScheme"/>.
        /// </summary>
        /// <param name="action">Target input action.</param>
        /// <returns>Display glyph string.</returns>
        public string GetGlyph(InputAction action)
        {
            if (action == null)
            {
                return string.Empty;
            }

            if (_glyphsByAction.TryGetValue(action, out string[] perScheme))
            {
                return perScheme[(int)CurrentScheme];
            }

            return GetGlyph(action.name);
        }

        private void Update()
        {
            if (!_initialized)
            {
                Initialize();
            }

            PausePressed = _pauseAction != null && _pauseAction.WasPressedThisFrame();

            if (PausePressed)
            {
                TogglePauseFromInput();
            }
            else
            {
                CheckUnexpectedPointerLockLoss();
            }

            if (!_gameplayInputEnabled || _playerMap == null || !_playerMap.enabled)
            {
                ResetGameplayOutputs();
                return;
            }

            Move = _moveAction != null ? _moveAction.ReadValue<Vector2>() : Vector2.zero;

            if (_lookAction != null)
            {
                Vector2 lookVal = _lookAction.ReadValue<Vector2>();
                Look = lookVal;
                if (lookVal.sqrMagnitude > 0.0001f && _lookAction.activeControl != null)
                {
                    _hasLookedFromPointer = _lookAction.activeControl.device is Pointer;
                }
            }
            else
            {
                Look = Vector2.zero;
            }

            SprintHeld = _sprintAction != null && _sprintAction.IsPressed();
            CrouchHeld = _crouchAction != null && _crouchAction.IsPressed();

            bool interactPressed = _interactAction != null && _interactAction.WasPressedThisFrame();
            bool interactHeld = _interactAction != null && _interactAction.IsPressed();
            bool interactReleased = _interactAction != null && _interactAction.WasReleasedThisFrame();

            InteractPressed = interactPressed;
            InteractHeld = interactHeld;
            InteractReleased = interactReleased;

            if (interactPressed)
            {
                InteractHeldTime = 0f;
            }
            else if (interactHeld)
            {
                InteractHeldTime += Time.unscaledDeltaTime;
            }
            else if (interactReleased || !interactHeld)
            {
                InteractHeldTime = 0f;
            }

            DipPressed = _dipAction != null && _dipAction.WasPressedThisFrame();
            ToggleMantraPressed = _toggleMantraAction != null && _toggleMantraAction.WasPressedThisFrame();
            SkipPressed = _skipAction != null && _skipAction.WasPerformedThisFrame();
        }

        private void OnApplicationFocus(bool hasFocus)
        {
            bool shouldMute = Services.TryGet(out ISettingsService settings)
                ? settings.MuteWhenUnfocused
                : true;

            if (!hasFocus)
            {
                if (shouldMute)
                {
                    _mutedByFocusLoss = true;
                    AudioListener.pause = true;
                    if (Services.TryGet(out IAudioService audio))
                    {
                        audio.SetMuted(true);
                    }
                }
            }
            else if (_mutedByFocusLoss)
            {
                _mutedByFocusLoss = false;
                AudioListener.pause = false;
                if (Services.TryGet(out IAudioService audio))
                {
                    audio.SetMuted(false);
                }
            }
        }

        private void CheckUnexpectedPointerLockLoss()
        {
            if (!_cursorLockRequested)
            {
                return;
            }

            if (Cursor.lockState == CursorLockMode.Locked)
            {
                _wasCursorActuallyLocked = true;
                return;
            }

            if (!_wasCursorActuallyLocked)
            {
                return;
            }

            _cursorLockRequested = false;
            _wasCursorActuallyLocked = false;

            if (Services.TryGet(out ExperienceStateMachine stateMachine))
            {
                if (!stateMachine.IsPaused)
                {
                    stateMachine.Pause();
                }
            }
            else
            {
                EventBus.Publish(new PauseChanged(true));
            }

            if (Services.TryGet(out IUIService ui))
            {
                ui.ShowNotice("ui.click_to_resume");
            }
        }

        private void TogglePauseFromInput()
        {
            if (Services.TryGet(out ExperienceStateMachine stateMachine))
            {
                if (stateMachine.IsPaused)
                {
                    stateMachine.Resume();
                }
                else if (stateMachine.Current == ExperienceState.Intro ||
                         stateMachine.Current == ExperienceState.FreeRoam ||
                         stateMachine.Current == ExperienceState.Ritual)
                {
                    _cursorLockRequested = false;
                    _wasCursorActuallyLocked = false;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                    stateMachine.Pause();
                }
            }
            else
            {
                bool wasLocked = _cursorLockRequested;
                if (wasLocked)
                {
                    SetCursorLockRequested(false);
                }

                EventBus.Publish(new PauseChanged(true));
            }
        }

        private void OnActionChange(object obj, InputActionChange change)
        {
            if (change != InputActionChange.ActionStarted && change != InputActionChange.ActionPerformed)
            {
                return;
            }

            if (!(obj is InputAction action))
            {
                return;
            }

            InputControl control = action.activeControl;
            if (control == null)
            {
                return;
            }

            InputDevice device = control.device;
            if (device is XRController)
            {
                SetCurrentScheme(InputScheme.XR);
            }
            else if (device is Gamepad)
            {
                SetCurrentScheme(InputScheme.Gamepad);
            }
            else if (device is Keyboard || device is Mouse)
            {
                SetCurrentScheme(InputScheme.KeyboardMouse);
            }
        }

        private void SetCurrentScheme(InputScheme nextScheme)
        {
            if (CurrentScheme == nextScheme)
            {
                return;
            }

            CurrentScheme = nextScheme;
            _hasLookedFromPointer = nextScheme == InputScheme.KeyboardMouse;
            EventBus.Publish(new InputSchemeChanged(CurrentScheme));
        }

        private void CacheActionsAndGlyphs()
        {
            _glyphsByScheme[0].Clear();
            _glyphsByScheme[1].Clear();
            _glyphsByScheme[2].Clear();
            _glyphsByAction.Clear();

            if (inputActions == null)
            {
                SeedFallbackGlyphs();
                return;
            }

            _playerMap = inputActions.FindActionMap(PlayerMapName, false);
            _uiMap = inputActions.FindActionMap(UiMapName, false);

            if (_playerMap == null)
            {
                SeedFallbackGlyphs();
                return;
            }

            _moveAction = _playerMap.FindAction("Move", false);
            _lookAction = _playerMap.FindAction("Look", false);
            _sprintAction = _playerMap.FindAction("Sprint", false);
            _crouchAction = _playerMap.FindAction("Crouch", false);
            _interactAction = _playerMap.FindAction("Interact", false);
            _dipAction = _playerMap.FindAction("Dip", false);
            _pauseAction = _playerMap.FindAction("Pause", false);
            _toggleMantraAction = _playerMap.FindAction("ToggleMantra", false);
            _skipAction = _playerMap.FindAction("Skip", false);

            var actions = _playerMap.actions;
            for (int i = 0; i < actions.Count; i++)
            {
                InputAction action = actions[i];
                string[] schemeLabels = new string[3];
                for (int s = 0; s < 3; s++)
                {
                    string label = ResolveFriendlyGlyph(action, (InputScheme)s);
                    schemeLabels[s] = label;
                    _glyphsByScheme[s][action.name] = label;
                }

                _glyphsByAction[action] = schemeLabels;
            }
        }

        private static string ResolveFriendlyGlyph(InputAction action, InputScheme scheme)
        {
            if (scheme == InputScheme.XR)
            {
                switch (action.name)
                {
                    case "Interact":
                    case "Skip":
                        return "Trigger";
                    case "Dip":
                        return "A";
                    case "ToggleMantra":
                        return "B";
                    case "Pause":
                        return "Menu";
                }
            }
            else if (scheme == InputScheme.Gamepad)
            {
                switch (action.name)
                {
                    case "Interact":
                        return "X";
                    case "Dip":
                        return "Y";
                    case "Crouch":
                        return "B";
                    case "Skip":
                        return "A";
                    case "Pause":
                        return "Start";
                    case "ToggleMantra":
                        return "D-Pad Up";
                    case "Sprint":
                        return "L3";
                }
            }

            string group = SchemeGroupNames[(int)scheme];
            string display = action.GetBindingDisplayString(
                InputBinding.DisplayStringOptions.DontIncludeInteractions |
                InputBinding.DisplayStringOptions.DontUseShortDisplayNames,
                group);

            if (string.IsNullOrEmpty(display))
            {
                display = action.GetBindingDisplayString(InputBinding.DisplayStringOptions.DontIncludeInteractions, group);
            }

            return string.IsNullOrEmpty(display) ? action.name : display;
        }

        private void SeedFallbackGlyphs()
        {
            _glyphsByScheme[0]["Interact"] = "E";
            _glyphsByScheme[0]["Dip"] = "F";
            _glyphsByScheme[0]["Pause"] = "Esc";
            _glyphsByScheme[0]["ToggleMantra"] = "M";
            _glyphsByScheme[0]["Skip"] = "Space";
            _glyphsByScheme[0]["Sprint"] = "Shift";
            _glyphsByScheme[0]["Crouch"] = "C";

            _glyphsByScheme[1]["Interact"] = "X";
            _glyphsByScheme[1]["Dip"] = "Y";
            _glyphsByScheme[1]["Pause"] = "Start";
            _glyphsByScheme[1]["ToggleMantra"] = "D-Pad Up";
            _glyphsByScheme[1]["Skip"] = "A";
            _glyphsByScheme[1]["Sprint"] = "L3";
            _glyphsByScheme[1]["Crouch"] = "B";

            _glyphsByScheme[2]["Interact"] = "Trigger";
            _glyphsByScheme[2]["Dip"] = "A";
            _glyphsByScheme[2]["Pause"] = "Menu";
            _glyphsByScheme[2]["ToggleMantra"] = "B";
            _glyphsByScheme[2]["Skip"] = "Trigger";
        }

        private void ResetGameplayOutputs()
        {
            Move = Vector2.zero;
            Look = Vector2.zero;
            SprintHeld = false;
            CrouchHeld = false;
            InteractPressed = false;
            InteractHeld = false;
            InteractReleased = false;
            InteractHeldTime = 0f;
            DipPressed = false;
            ToggleMantraPressed = false;
            SkipPressed = false;
        }
    }
}
