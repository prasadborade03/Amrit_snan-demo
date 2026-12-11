using Snan.Core;
using Snan.Input;
using UnityEngine;
using UnityEngine.InputSystem;

namespace Snan.Player
{
    /// <summary>
    /// Flat-screen first-person <see cref="CharacterController"/> locomotion and camera look controller.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    [RequireComponent(typeof(CharacterController))]
    public sealed class FlatPlayerController : MonoBehaviour
    {
        [Header("References")]
        [SerializeField] private Transform cameraRoot;
        [SerializeField] private Camera playerCamera;
        [SerializeField] private HeadBob headBob;

        [Header("Locomotion")]
        [SerializeField] private float walkSpeed = 1.4f;
        [SerializeField] private float sprintSpeed = 2.2f;
        [SerializeField] private float crouchSpeed = 1.0f;
        [SerializeField] private float acceleration = 12.0f;
        [SerializeField] private float gravity = -19.62f;
        [SerializeField] private float groundedStickForce = -2.0f;

        [Header("Dimensions")]
        [SerializeField] private float standingControllerHeight = 1.8f;
        [SerializeField] private float crouchControllerHeight = 1.2f;
        [SerializeField] private float standingEyeHeight = 1.65f;
        [SerializeField] private float crouchEyeHeight = 1.1f;
        [SerializeField] private float crouchTransitionSpeed = 10.0f;
        [SerializeField] private float stepOffset = 0.48f;

        [Header("Look")]
        [SerializeField] private float mouseLookMultiplier = 0.12f;
        [SerializeField] private float gamepadLookDegreesPerSecond = 120.0f;
        [SerializeField] private float minPitch = -80.0f;
        [SerializeField] private float maxPitch = 80.0f;

        [Header("Cursor & Sandbox")]
        [SerializeField] private bool lockCursorOnStart = true;

        private CharacterController _controller;
        private IInputRouter _inputRouter;
        private InputRouter _concreteInputRouter;
        private ISettingsService _settings;

        private Vector3 _horizontalVelocity;
        private float _verticalVelocity;
        private float _currentEyeHeight;
        private float _pitch;
        private float _yaw;
        private bool _isPaused;
        private bool _inGameplayState = true;
        private bool _headBobEnabled = true;
        private float _stairCameraOffset;
        private bool _reduceMotion;
        private float _mouseSensitivity = 1.0f;
        private bool _invertY;
        private float _baseFov = 75.0f;
        private float _fovOffset;
        private bool _cameraHeightOverrideActive;
        private float _cameraLocalYOverride;

        /// <summary>
        /// Gets the camera pivot transform (used by interaction probing and Phase 5 dip sequences).
        /// </summary>
        public Transform CameraRoot => cameraRoot;
        public bool KeepCursorVisible { get; set; }

        /// <summary>
        /// Gets the active flat-screen <see cref="Camera"/>.
        /// </summary>
        public Camera PlayerCamera => playerCamera;

        /// <summary>
        /// Gets the player's standing eye height relative to transform origin.
        /// </summary>
        public float StandingEyeHeight => standingEyeHeight;

        /// <summary>
        /// Gets the player's current eye height (accounting for crouch) relative to transform origin.
        /// </summary>
        public float CurrentEyeHeight => _currentEyeHeight > 0.01f ? _currentEyeHeight : standingEyeHeight;

        /// <summary>
        /// Gets or sets an external speed multiplier (e.g., wading slowdown from Phase 5 <c>WadingController</c>).
        /// </summary>
        public float ExternalSpeedMultiplier { get; set; } = 1.0f;

        /// <summary>
        /// Gets or sets whether locomotion should be temporarily locked (e.g., during a sacred dip sequence).
        /// </summary>
        public bool ExternalLocomotionLocked { get; set; }

        /// <summary>
        /// Overrides the camera root's local Y height and FOV offset cleanly (used by <see cref="DipSequence"/>).
        /// </summary>
        /// <param name="active"><c>true</c> to apply override; <c>false</c> to return control to player crouch/bob.</param>
        /// <param name="localEyeY">Target local Y height of <see cref="CameraRoot"/>.</param>
        /// <param name="fovDelta">FOV offset in degrees (e.g. -3 during dip).</param>
        public void SetCameraHeightOverride(bool active, float localEyeY, float fovDelta = 0f)
        {
            _cameraHeightOverrideActive = active;
            _cameraLocalYOverride = localEyeY;
            _fovOffset = active ? fovDelta : 0f;

            if (cameraRoot != null && active)
            {
                Vector3 lp = cameraRoot.localPosition;
                cameraRoot.localPosition = new Vector3(0f, localEyeY, lp.z);
            }

            if (playerCamera != null)
            {
                playerCamera.fieldOfView = Mathf.Clamp(_baseFov + _fovOffset, 50f, 110f);
            }
        }

        private void Awake()
        {
            _controller = GetComponent<CharacterController>();
            _controller.stepOffset = Mathf.Min(stepOffset, standingControllerHeight * 0.9f);
            _controller.slopeLimit = 45.0f;
            _controller.radius = 0.32f;
            _controller.height = standingControllerHeight;
            _controller.center = new Vector3(0f, standingControllerHeight * 0.5f, 0f);

            if (cameraRoot == null)
            {
                Camera childCam = GetComponentInChildren<Camera>();
                if (childCam != null)
                {
                    playerCamera = childCam;
                    cameraRoot = childCam.transform;
                }
            }
            else if (playerCamera == null)
            {
                playerCamera = cameraRoot.GetComponentInChildren<Camera>();
            }

            if (headBob == null)
            {
                headBob = GetComponent<HeadBob>();
            }

            _currentEyeHeight = standingEyeHeight;
            _yaw = transform.eulerAngles.y;
            if (cameraRoot != null)
            {
                float initialPitch = cameraRoot.localEulerAngles.x;
                if (initialPitch > 180f)
                {
                    initialPitch -= 360f;
                }

                _pitch = Mathf.Clamp(initialPitch, minPitch, maxPitch);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Subscribe<ExperienceStateChanged>(OnExperienceStateChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Unsubscribe<ExperienceStateChanged>(OnExperienceStateChanged);
        }

        private void Start()
        {
            RefreshServices();
            ApplySettings();

            if (Services.TryGet(out ExperienceStateMachine stateMachine))
            {
                _isPaused = stateMachine.IsPaused;
                _inGameplayState = IsGameplayState(stateMachine.Current);
            }

            if (lockCursorOnStart && !KeepCursorVisible && _inGameplayState && !_isPaused && _inputRouter != null)
            {
                _inputRouter.SetGameplayInputEnabled(true);
                _inputRouter.SetCursorLockRequested(true);
            }
        }

        private void Update()
        {
            if (_inputRouter == null)
            {
                Services.TryGet(out _inputRouter);
                _concreteInputRouter = _inputRouter as InputRouter;
            }

            if (_inputRouter == null)
            {
                return;
            }

            if (!KeepCursorVisible && Keyboard.current != null && Keyboard.current.tabKey.wasPressedThisFrame && _inGameplayState)
            {
                bool shouldLock = !_inputRouter.IsGameplayCursorLocked;
                if (shouldLock && _isPaused && Services.TryGet(out ExperienceStateMachine sm))
                {
                    sm.Resume();
                }

                _inputRouter.SetGameplayInputEnabled(true);
                _inputRouter.SetCursorLockRequested(shouldLock);
            }

            if (!_inGameplayState || _isPaused)
            {
                return;
            }

            float dt = Time.deltaTime;
            if (dt <= 0f)
            {
                return;
            }

            UpdateLook(dt);
            UpdateLocomotion(dt);
        }

        /// <summary>
        /// Assigns camera references cleanly from setup scripts or prefabs.
        /// </summary>
        /// <param name="root">Camera pivot transform.</param>
        /// <param name="cam">Player camera component.</param>
        public void SetCameraReferences(Transform root, Camera cam)
        {
            cameraRoot = root;
            playerCamera = cam;
        }

        private void UpdateLook(float dt)
        {
            Vector2 look = _inputRouter.Look;
            if (look.sqrMagnitude <= 0.000001f)
            {
                return;
            }

            bool fromPointer = _concreteInputRouter != null
                ? _concreteInputRouter.IsLookFromPointer
                : _inputRouter.CurrentScheme == InputScheme.KeyboardMouse;

            bool lookWithMouse = KeepCursorVisible
                ? Mouse.current != null && Mouse.current.rightButton.isPressed
                : _inputRouter.IsGameplayCursorLocked;
            if (fromPointer && !lookWithMouse)
            {
                return;
            }

            float yawDelta;
            float pitchDelta;

            if (fromPointer)
            {
                float scale = mouseLookMultiplier * _mouseSensitivity;
                yawDelta = look.x * scale;
                pitchDelta = look.y * scale;
            }
            else
            {
                float scale = gamepadLookDegreesPerSecond * _mouseSensitivity * dt;
                yawDelta = look.x * scale;
                pitchDelta = look.y * scale;
            }

            if (_invertY)
            {
                pitchDelta = -pitchDelta;
            }

            _yaw += yawDelta;
            _pitch = Mathf.Clamp(_pitch - pitchDelta, minPitch, maxPitch);

            transform.rotation = Quaternion.Euler(0f, _yaw, 0f);
            if (cameraRoot != null)
            {
                cameraRoot.localRotation = Quaternion.Euler(_pitch, 0f, 0f);
            }
        }

        private void UpdateLocomotion(float dt)
        {
            bool crouching = !ExternalLocomotionLocked && _inputRouter.CrouchHeld;
            bool sprinting = !ExternalLocomotionLocked && _inputRouter.SprintHeld && !crouching;

            float targetControllerHeight = crouching ? crouchControllerHeight : standingControllerHeight;
            if (!Mathf.Approximately(_controller.height, targetControllerHeight))
            {
                _controller.height = Mathf.MoveTowards(_controller.height, targetControllerHeight, crouchTransitionSpeed * dt);
                _controller.center = new Vector3(0f, _controller.height * 0.5f, 0f);
            }

            float targetEyeHeight = crouching ? crouchEyeHeight : standingEyeHeight;
            _currentEyeHeight = Mathf.MoveTowards(_currentEyeHeight, targetEyeHeight, crouchTransitionSpeed * dt);

            Vector2 moveInput = ExternalLocomotionLocked ? Vector2.zero : _inputRouter.Move;
            if (moveInput.sqrMagnitude > 1f)
            {
                moveInput.Normalize();
            }

            float baseSpeed = crouching ? crouchSpeed : (sprinting ? sprintSpeed : walkSpeed);
            float maxSpeed = baseSpeed * Mathf.Max(0.1f, ExternalSpeedMultiplier);

            Vector3 desiredHorizontal = (transform.right * moveInput.x + transform.forward * moveInput.y) * maxSpeed;
            float lerpFactor = 1f - Mathf.Exp(-acceleration * dt);
            _horizontalVelocity = Vector3.Lerp(_horizontalVelocity, desiredHorizontal, lerpFactor);

            if (_controller.isGrounded && _verticalVelocity < 0f)
            {
                _verticalVelocity = groundedStickForce;
            }
            else
            {
                _verticalVelocity += gravity * dt;
            }

            Vector3 motion = _horizontalVelocity;
            motion.y = _verticalVelocity;
            Vector3 beforeMove = transform.position;
            bool wasGrounded = _controller.isGrounded;
            _controller.Move(motion * dt);
            Vector3 displacement = transform.position - beforeMove;

            if (cameraRoot != null)
            {
                if (_cameraHeightOverrideActive)
                {
                    _stairCameraOffset = 0f;
                    cameraRoot.localPosition = new Vector3(0f, _cameraLocalYOverride, 0f);
                }
                else
                {
                    Vector3 bobOffset = Vector3.zero;
                    if (headBob != null)
                    {
                        float planarDistance = new Vector2(displacement.x, displacement.z).magnitude;
                        float speedNorm = planarDistance / Mathf.Max(0.01f, dt * walkSpeed);
                        bool allowBob = _headBobEnabled && !_reduceMotion;
                        bobOffset = headBob.EvaluateOffset(speedNorm, _controller.isGrounded, allowBob, dt);
                    }

                    if (_reduceMotion || !_controller.isGrounded)
                        _stairCameraOffset = 0f;
                    else
                    {
                        if (wasGrounded)
                            _stairCameraOffset = Mathf.Clamp(_stairCameraOffset - displacement.y, -0.38f, 0.38f);
                        _stairCameraOffset *= Mathf.Exp(-13f * dt);
                    }
                    cameraRoot.localPosition = new Vector3(bobOffset.x, _currentEyeHeight + bobOffset.y + _stairCameraOffset, 0f);
                }
            }
        }

        private void RefreshServices()
        {
            Services.TryGet(out _inputRouter);
            _concreteInputRouter = _inputRouter as InputRouter;
            Services.TryGet(out _settings);
        }

        private void ApplySettings()
        {
            if (_settings == null && !Services.TryGet(out _settings))
            {
                return;
            }

            _mouseSensitivity = Mathf.Max(0.1f, _settings.MouseSensitivity);
            _invertY = _settings.InvertY;
            _headBobEnabled = _settings.HeadBob;
            _reduceMotion = _settings.ReduceMotion;
            _baseFov = Mathf.Clamp(_settings.Fov, 60f, 100f);

            if (playerCamera != null)
            {
                playerCamera.fieldOfView = Mathf.Clamp(_baseFov + _fovOffset, 50f, 110f);
            }
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            ApplySettings();
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
            if (_isPaused)
            {
                _horizontalVelocity = Vector3.zero;
                if (headBob != null)
                {
                    headBob.ResetBob();
                }
            }
        }

        private void OnExperienceStateChanged(ExperienceStateChanged evt)
        {
            _inGameplayState = IsGameplayState(evt.State);
            if (!_inGameplayState)
            {
                _horizontalVelocity = Vector3.zero;
                if (headBob != null)
                {
                    headBob.ResetBob();
                }
            }
        }

        private static bool IsGameplayState(ExperienceState state)
        {
            return state == ExperienceState.Intro ||
                   state == ExperienceState.FreeRoam ||
                   state == ExperienceState.Ritual;
        }
    }
}
