#if SNAN_XR && !UNITY_WEBGL
using Snan.Core;
using Unity.XR.CoreUtils;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;

namespace Snan.Player
{
    /// <summary>
    /// Manages the 6DoF XR Origin rig (<see cref="XROrigin"/>, <c>CameraOffset</c>, <c>MainCamera</c>,
    /// Left/Right hand interactors and <see cref="HapticImpulsePlayer"/>s), XRI 3.7.0 locomotion providers
    /// (<see cref="ContinuousMoveProvider"/>, <see cref="SnapTurnProvider"/> 30 deg, <see cref="ContinuousTurnProvider"/>,
    /// <see cref="TeleportationProvider"/>), <see cref="VrComfortVignette"/>, seated offset, and dominant hand.
    /// Zero Update heap allocations.
    /// </summary>
    public sealed class XRRigController : MonoBehaviour
    {
        /// <summary>Default snap-turn increment in degrees.</summary>
        public const float DefaultSnapTurnDegrees = 30.0f;
        /// <summary>Default seated mode camera vertical offset in meters.</summary>
        public const float DefaultSeatedOffsetMeters = 0.45f;

        [Header("XR Rig Hierarchy")]
        [SerializeField] private XROrigin xrOrigin;
        [SerializeField] private Transform cameraOffset;
        [SerializeField] private Camera xrCamera;
        [SerializeField] private Transform leftHandTransform;
        [SerializeField] private Transform rightHandTransform;

        [Header("Locomotion Providers")]
        [SerializeField] private LocomotionMediator locomotionMediator;
        [SerializeField] private ContinuousMoveProvider continuousMoveProvider;
        [SerializeField] private SnapTurnProvider snapTurnProvider;
        [SerializeField] private ContinuousTurnProvider continuousTurnProvider;
        [SerializeField] private TeleportationProvider teleportationProvider;

        [Header("Interactors & Haptics")]
        [SerializeField] private XRBaseInputInteractor leftPrimaryInteractor;
        [SerializeField] private XRBaseInputInteractor rightPrimaryInteractor;
        [SerializeField] private XRRayInteractor leftTeleportInteractor;
        [SerializeField] private XRRayInteractor rightTeleportInteractor;
        [SerializeField] private HapticImpulsePlayer leftHapticPlayer;
        [SerializeField] private HapticImpulsePlayer rightHapticPlayer;

        [Header("Comfort & Tuning")]
        [SerializeField] private VrComfortVignette comfortVignette;
        [SerializeField] private float baseMoveSpeed = 1.5f;
        [SerializeField] private float smoothTurnSpeed = 90.0f;
        [SerializeField] private float snapTurnDegrees = DefaultSnapTurnDegrees;
        [SerializeField] private float seatedFloorOffsetMeters = DefaultSeatedOffsetMeters;
        [SerializeField] private bool handRelativeMove = false;

        private bool _isPaused;
        private bool _inGameplayState = true;
        private bool _cameraHeightOverrideActive;
        private float _cameraOffsetOverrideY;
        private float _baseCameraOffsetY;
        private float _externalSpeedMultiplier = 1.0f;
        private bool _externalLocomotionLocked;

        private LocomotionMode _activeLocomotion = LocomotionMode.Smooth;
        private TurnStyle _activeTurnStyle = TurnStyle.Snap;
        private DominantHand _activeDominantHand = DominantHand.Right;
        private bool _activeSeatedMode;

        /// <summary>Gets the underlying <see cref="XROrigin"/>.</summary>
        public XROrigin Origin => xrOrigin;

        /// <summary>Gets the <c>CameraOffset</c> transform under <see cref="XROrigin"/>.</summary>
        public Transform CameraOffsetTransform => cameraOffset;

        /// <summary>Gets the XR head <see cref="Camera"/>.</summary>
        public Camera XRCamera => xrCamera;

        /// <summary>Gets the left hand controller transform.</summary>
        public Transform LeftHandTransform => leftHandTransform;

        /// <summary>Gets the right hand controller transform.</summary>
        public Transform RightHandTransform => rightHandTransform;

        /// <summary>Gets the left hand <see cref="HapticImpulsePlayer"/>.</summary>
        public HapticImpulsePlayer LeftHapticPlayer => leftHapticPlayer;

        /// <summary>Gets the right hand <see cref="HapticImpulsePlayer"/>.</summary>
        public HapticImpulsePlayer RightHapticPlayer => rightHapticPlayer;

        /// <summary>Gets the primary interactor for the active dominant hand.</summary>
        public XRBaseInputInteractor DominantPrimaryInteractor =>
            _activeDominantHand == DominantHand.Left ? leftPrimaryInteractor : rightPrimaryInteractor;

        /// <summary>Gets the primary interactor for the non-dominant hand.</summary>
        public XRBaseInputInteractor SecondaryPrimaryInteractor =>
            _activeDominantHand == DominantHand.Left ? rightPrimaryInteractor : leftPrimaryInteractor;

        /// <summary>Gets the comfort vignette component attached to the XR camera.</summary>
        public VrComfortVignette ComfortVignette => comfortVignette;

        /// <summary>Gets the currently applied locomotion mode.</summary>
        public LocomotionMode ActiveLocomotion => _activeLocomotion;

        /// <summary>Gets the currently applied turn style.</summary>
        public TurnStyle ActiveTurnStyle => _activeTurnStyle;

        /// <summary>Gets the currently applied dominant hand.</summary>
        public DominantHand ActiveDominantHand => _activeDominantHand;

        /// <summary>Gets whether seated height offset is active.</summary>
        public bool IsSeatedMode => _activeSeatedMode;

        /// <summary>Gets the non-dipping baseline local Y offset for <c>CameraOffset</c>.</summary>
        public float BaseCameraOffsetY => _baseCameraOffsetY;

        /// <summary>Gets or sets an external locomotion speed multiplier (driven by <see cref="WadingController"/>).</summary>
        public float ExternalSpeedMultiplier
        {
            get => _externalSpeedMultiplier;
            set
            {
                _externalSpeedMultiplier = Mathf.Clamp(value, 0.1f, 2.0f);
                RefreshProviderActiveStates();
            }
        }

        /// <summary>Gets or sets whether XR locomotion is temporarily locked (e.g., during <see cref="AssistedDip"/>).</summary>
        public bool ExternalLocomotionLocked
        {
            get => _externalLocomotionLocked;
            set
            {
                _externalLocomotionLocked = value;
                RefreshProviderActiveStates();
            }
        }

        /// <summary>Gets or sets whether continuous movement uses hand-relative forward instead of head-relative forward.</summary>
        public bool HandRelativeMove
        {
            get => handRelativeMove;
            set
            {
                handRelativeMove = value;
                ApplyForwardSource();
            }
        }

        private void Awake()
        {
            AutoResolveReferences();
            if (comfortVignette != null)
            {
                comfortVignette.SetTrackedOrigin(transform);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
            EventBus.Subscribe<ExperienceStateChanged>(OnExperienceStateChanged);

            if (snapTurnProvider != null)
            {
                snapTurnProvider.locomotionStarted += OnSnapTurnStarted;
            }

            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                _isPaused = sm.IsPaused;
                _inGameplayState = IsGameplayState(sm.Current);
            }

            ApplySettings();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
            EventBus.Unsubscribe<ExperienceStateChanged>(OnExperienceStateChanged);

            if (snapTurnProvider != null)
            {
                snapTurnProvider.locomotionStarted -= OnSnapTurnStarted;
            }
        }

        private void Start()
        {
            ApplySeatedHeight();
        }

        private void LateUpdate()
        {
            if (_cameraHeightOverrideActive || _activeSeatedMode)
            {
                ApplyCameraOffsetHeight();
            }
        }

        /// <summary>
        /// Assigns core rig references from editor prefab/scene builders.
        /// </summary>
        public void Configure(
            XROrigin origin,
            Transform camOffset,
            Camera cam,
            Transform leftHand,
            Transform rightHand,
            LocomotionMediator mediator,
            ContinuousMoveProvider moveProvider,
            SnapTurnProvider snapProvider,
            ContinuousTurnProvider turnProvider,
            TeleportationProvider teleportProvider,
            XRBaseInputInteractor leftPrimary,
            XRBaseInputInteractor rightPrimary,
            XRRayInteractor leftTeleport,
            XRRayInteractor rightTeleport,
            HapticImpulsePlayer leftHaptic,
            HapticImpulsePlayer rightHaptic,
            VrComfortVignette vignette)
        {
            xrOrigin = origin;
            cameraOffset = camOffset;
            xrCamera = cam;
            leftHandTransform = leftHand;
            rightHandTransform = rightHand;
            locomotionMediator = mediator;
            continuousMoveProvider = moveProvider;
            snapTurnProvider = snapProvider;
            continuousTurnProvider = turnProvider;
            teleportationProvider = teleportProvider;
            leftPrimaryInteractor = leftPrimary;
            rightPrimaryInteractor = rightPrimary;
            leftTeleportInteractor = leftTeleport;
            rightTeleportInteractor = rightTeleport;
            leftHapticPlayer = leftHaptic;
            rightHapticPlayer = rightHaptic;
            comfortVignette = vignette;
        }

        /// <summary>
        /// Overrides <c>CameraOffset</c> local Y height instantaneously (used by <see cref="AssistedDip"/>; never animated).
        /// </summary>
        public void SetCameraOffsetYOverride(bool active, float localY)
        {
            _cameraHeightOverrideActive = active;
            _cameraOffsetOverrideY = localY;
            ApplyCameraOffsetHeight();
        }

        /// <summary>
        /// Applies locomotion, turn style, seated height, and dominant hand settings immediately.
        /// </summary>
        public void ApplySettings(ISettingsService settingsOverride = null)
        {
            ISettingsService settings = settingsOverride;
            if (settings == null)
            {
                Services.TryGet(out settings);
            }

            if (settings != null)
            {
                _activeLocomotion = settings.Locomotion;
                _activeTurnStyle = settings.TurnStyle;
                _activeDominantHand = settings.DominantHand;
                _activeSeatedMode = settings.SeatedMode;
            }
            else
            {
                _activeLocomotion = LocomotionMode.Smooth;
                _activeTurnStyle = TurnStyle.Snap;
                _activeDominantHand = DominantHand.Right;
                _activeSeatedMode = false;
            }

            ApplyDominantHandBindings();
            ApplyForwardSource();
            ApplySeatedHeight();
            RefreshProviderActiveStates();
        }

        /// <summary>
        /// Sets continuous locomotion forward reference to hand-relative (<c>true</c>) or head-relative (<c>false</c>).
        /// </summary>
        public void SetForwardRelativeToHand(bool useHandForward)
        {
            handRelativeMove = useHandForward;
            ApplyForwardSource();
        }

        private void AutoResolveReferences()
        {
            if (xrOrigin == null) xrOrigin = GetComponent<XROrigin>();
            if (cameraOffset == null && xrOrigin != null && xrOrigin.CameraFloorOffsetObject != null)
            {
                cameraOffset = xrOrigin.CameraFloorOffsetObject.transform;
            }

            if (xrCamera == null && xrOrigin != null) xrCamera = xrOrigin.Camera;
            if (xrCamera == null) xrCamera = GetComponentInChildren<Camera>(true);

            if (locomotionMediator == null) locomotionMediator = GetComponentInChildren<LocomotionMediator>(true);
            if (continuousMoveProvider == null) continuousMoveProvider = GetComponentInChildren<ContinuousMoveProvider>(true);
            if (snapTurnProvider == null) snapTurnProvider = GetComponentInChildren<SnapTurnProvider>(true);
            if (continuousTurnProvider == null) continuousTurnProvider = GetComponentInChildren<ContinuousTurnProvider>(true);
            if (teleportationProvider == null) teleportationProvider = GetComponentInChildren<TeleportationProvider>(true);
            if (comfortVignette == null) comfortVignette = GetComponentInChildren<VrComfortVignette>(true);
        }

        private void ApplyDominantHandBindings()
        {
            bool rightDom = _activeDominantHand == DominantHand.Right;

            if (continuousMoveProvider != null)
            {
                // Non-dominant thumbstick moves; dominant thumbstick turns.
                SetReaderMode(continuousMoveProvider.leftHandMoveInput, rightDom);
                SetReaderMode(continuousMoveProvider.rightHandMoveInput, !rightDom);
            }

            if (snapTurnProvider != null)
            {
                snapTurnProvider.turnAmount = snapTurnDegrees;
                SetReaderMode(snapTurnProvider.leftHandTurnInput, !rightDom);
                SetReaderMode(snapTurnProvider.rightHandTurnInput, rightDom);
            }

            if (continuousTurnProvider != null)
            {
                continuousTurnProvider.turnSpeed = smoothTurnSpeed;
                SetReaderMode(continuousTurnProvider.leftHandTurnInput, !rightDom);
                SetReaderMode(continuousTurnProvider.rightHandTurnInput, rightDom);
            }
        }

        private void ApplyForwardSource()
        {
            if (continuousMoveProvider == null)
            {
                return;
            }

            if (handRelativeMove)
            {
                Transform moveHand = _activeDominantHand == DominantHand.Right ? leftHandTransform : rightHandTransform;
                continuousMoveProvider.forwardSource = moveHand != null ? moveHand : (xrCamera != null ? xrCamera.transform : transform);
            }
            else
            {
                continuousMoveProvider.forwardSource = xrCamera != null ? xrCamera.transform : transform;
            }
        }

        private void ApplySeatedHeight()
        {
            _baseCameraOffsetY = _activeSeatedMode ? seatedFloorOffsetMeters : 0f;
            if (xrOrigin != null)
            {
                xrOrigin.CameraYOffset = _activeSeatedMode ? (1.1176f + seatedFloorOffsetMeters) : 1.1176f;
            }

            ApplyCameraOffsetHeight();
        }

        private void ApplyCameraOffsetHeight()
        {
            if (cameraOffset == null)
            {
                return;
            }

            float targetY = _cameraHeightOverrideActive ? _cameraOffsetOverrideY : _baseCameraOffsetY;
            Vector3 lp = cameraOffset.localPosition;
            if (!Mathf.Approximately(lp.y, targetY))
            {
                lp.y = targetY;
                cameraOffset.localPosition = lp;
            }
        }

        private void RefreshProviderActiveStates()
        {
            bool canMove = _inGameplayState && !_isPaused && !_externalLocomotionLocked;

            if (continuousMoveProvider != null)
            {
                continuousMoveProvider.moveSpeed = canMove
                    ? Mathf.Max(0.1f, baseMoveSpeed) * _externalSpeedMultiplier
                    : 0f;
                continuousMoveProvider.enabled = canMove && _activeLocomotion == LocomotionMode.Smooth;
            }

            if (teleportationProvider != null)
            {
                teleportationProvider.enabled = canMove && _activeLocomotion == LocomotionMode.Teleport;
            }

            bool teleportEnabled = canMove && _activeLocomotion == LocomotionMode.Teleport;
            if (leftTeleportInteractor != null)
            {
                leftTeleportInteractor.gameObject.SetActive(teleportEnabled && _activeDominantHand == DominantHand.Left);
            }

            if (rightTeleportInteractor != null)
            {
                rightTeleportInteractor.gameObject.SetActive(teleportEnabled && _activeDominantHand == DominantHand.Right);
            }

            if (snapTurnProvider != null)
            {
                snapTurnProvider.turnAmount = snapTurnDegrees;
                snapTurnProvider.enabled = canMove && _activeTurnStyle == TurnStyle.Snap;
            }

            if (continuousTurnProvider != null)
            {
                continuousTurnProvider.turnSpeed = smoothTurnSpeed;
                continuousTurnProvider.enabled = canMove && _activeTurnStyle == TurnStyle.Smooth;
            }
        }

        private static void SetReaderMode(XRInputValueReader<Vector2> reader, bool active)
        {
            if (reader == null)
            {
                return;
            }

            if (active)
            {
                if (reader.inputActionReference != null)
                {
                    reader.inputSourceMode = XRInputValueReader.InputSourceMode.InputActionReference;
                }
                else if (reader.inputAction != null)
                {
                    reader.inputSourceMode = XRInputValueReader.InputSourceMode.InputAction;
                }
            }
            else
            {
                reader.inputSourceMode = XRInputValueReader.InputSourceMode.Unused;
            }
        }

        private void OnSnapTurnStarted(LocomotionProvider provider)
        {
            comfortVignette?.PulseTurn(90f);
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            ApplySettings();
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
            RefreshProviderActiveStates();
        }

        private void OnExperienceStateChanged(ExperienceStateChanged evt)
        {
            _inGameplayState = IsGameplayState(evt.State);
            RefreshProviderActiveStates();
        }

        private static bool IsGameplayState(ExperienceState state)
        {
            return state == ExperienceState.Intro ||
                   state == ExperienceState.FreeRoam ||
                   state == ExperienceState.Ritual;
        }
    }
}
#endif
