using Snan.Core;
using Snan.Haptics;
using Snan.Interaction;
using Snan.Platform;
using Snan.Water;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
#if SNAN_XR && !UNITY_WEBGL
using UnityEngine.XR.Interaction.Toolkit.UI;
#endif

namespace Snan.Player
{
    /// <summary>
    /// Ensures exactly one player rig (<c>FlatPlayer</c> or <c>XRRig</c>) is active at runtime
    /// based on <see cref="PlatformInfo.IsXRActive"/> and <see cref="ISettingsService.PlayModePreference"/>.
    /// Synchronizes active camera references (<see cref="SubmersionDetector"/>, <see cref="UnderwaterEffect"/>,
    /// <see cref="LensDroplets"/>, <see cref="InteractionProbe"/>, <see cref="WadingController"/>,
    /// <see cref="AudioListener"/>, UI input modules, and <c>CanvasModeSwitcher</c> via <see cref="ActiveRigChanged"/>)
    /// and falls back cleanly to <c>FlatPlayer</c> when no XR headset is connected.
    /// </summary>
    [DefaultExecutionOrder(-350)]
    public sealed class PlatformRigSwitcher : MonoBehaviour, IRigSwitcherService
    {
        [Header("Rigs")]
        [SerializeField] private GameObject flatRigRoot;
        [SerializeField] private GameObject xrRigRoot;

        [Header("Flat References (Optional Auto-Resolved)")]
        [SerializeField] private FlatPlayerController flatController;
        [SerializeField] private Camera flatCamera;
        [SerializeField] private Transform flatHead;
        [SerializeField] private AudioListener flatAudioListener;
        [SerializeField] private SubmersionDetector flatSubmersion;
        [SerializeField] private UnderwaterEffect flatUnderwater;
        [SerializeField] private LensDroplets flatDroplets;
        [SerializeField] private WadingController flatWading;
        [SerializeField] private InteractionProbe flatProbe;

        [Header("XR References (Optional Auto-Resolved)")]
#if SNAN_XR && !UNITY_WEBGL
        [SerializeField] private XRRigController xrController;
#endif
        [SerializeField] private Camera xrCamera;
        [SerializeField] private Transform xrHead;
        [SerializeField] private AudioListener xrAudioListener;
        [SerializeField] private SubmersionDetector xrSubmersion;
        [SerializeField] private UnderwaterEffect xrUnderwater;
        [SerializeField] private LensDroplets xrDroplets;
        [SerializeField] private WadingController xrWading;
        [SerializeField] private InteractionProbe xrProbe;

        [Header("Shared / External Optional Overrides")]
        [SerializeField] private SubmersionDetector sharedSubmersion;
        [SerializeField] private UnderwaterEffect sharedUnderwater;
        [SerializeField] private LensDroplets sharedDroplets;
        [SerializeField] private WadingController sharedWading;
        [SerializeField] private InteractionProbe sharedProbe;

        private bool _isXrRigActive;
        private bool _hasAppliedOnce;

        /// <summary>Gets the active <see cref="PlatformRigSwitcher"/> instance in the scene, if any.</summary>
        public static PlatformRigSwitcher Instance { get; private set; }

        /// <inheritdoc />
        public bool IsXRRigActive => _isXrRigActive;

        /// <inheritdoc />
        public GameObject ActiveRig => _isXrRigActive ? xrRigRoot : flatRigRoot;

        /// <inheritdoc />
        public Camera ActiveCamera => _isXrRigActive ? xrCamera : flatCamera;

        /// <inheritdoc />
        public Transform ActiveHeadTransform =>
            _isXrRigActive
                ? (xrHead != null ? xrHead : (xrCamera != null ? xrCamera.transform : null))
                : (flatHead != null ? flatHead : (flatCamera != null ? flatCamera.transform : null));

        private void Awake()
        {
            Instance = this;
            Services.Register<IRigSwitcherService>(this);
            ResolveReferences();
            EvaluateAndApply(force: true);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
        }

        private void OnDestroy()
        {
            if (Instance == this)
            {
                Instance = null;
            }

            if (Services.TryGet(out IRigSwitcherService registered) && ReferenceEquals(registered, this))
            {
                Services.Unregister<IRigSwitcherService>();
            }
        }

        /// <summary>
        /// Assigns flat and XR rig roots programmatically from scene setup scripts or tests.
        /// </summary>
        public void Configure(GameObject flatRig, GameObject xrRig)
        {
            flatRigRoot = flatRig;
            xrRigRoot = xrRig;
            ResolveReferences();
        }

        /// <summary>
        /// Evaluates current XR device state and <see cref="ISettingsService.PlayModePreference"/> and activates the matching rig.
        /// </summary>
        public void EvaluateAndApply(bool force = false)
        {
            PlayModePreference pref = Services.TryGet(out ISettingsService settings)
                ? settings.PlayModePreference
                : PlayModePreference.Flat;

            bool useXr = ResolveUseXRRig(PlatformInfo.IsXRActive, pref, PlatformInfo.IsAndroid);
            if (useXr && xrRigRoot == null)
            {
                useXr = false;
            }
            else if (!useXr && flatRigRoot == null && xrRigRoot != null && PlatformInfo.IsXRActive)
            {
                useXr = true;
            }

            ApplyRigSelection(useXr, force);
        }

        /// <summary>
        /// Explicitly applies either the XR rig (<paramref name="useXr"/> = <c>true</c>) or FlatPlayer (<c>false</c>).
        /// Exposed publicly for deterministic EditMode/PlayMode testing.
        /// </summary>
        public void ApplyRigSelection(bool useXr, bool force = false)
        {
            ResolveReferences();

#if !(SNAN_XR && !UNITY_WEBGL)
            useXr = false;
#endif
            if (useXr && xrRigRoot == null)
            {
                useXr = false;
            }

            if (_hasAppliedOnce && _isXrRigActive == useXr && !force)
            {
                return;
            }

            _hasAppliedOnce = true;
            _isXrRigActive = useXr;

            // Preserve world pose when switching between active rigs at runtime.
            Vector3? preservedPos = null;
            Quaternion? preservedRot = null;
            if (!useXr && xrRigRoot != null && xrRigRoot.activeSelf && flatRigRoot != null)
            {
                preservedPos = xrRigRoot.transform.position;
                preservedRot = xrRigRoot.transform.rotation;
            }
            else if (useXr && flatRigRoot != null && flatRigRoot.activeSelf && xrRigRoot != null)
            {
                preservedPos = flatRigRoot.transform.position;
                preservedRot = flatRigRoot.transform.rotation;
            }

            if (flatRigRoot != null)
            {
                flatRigRoot.SetActive(!useXr);
            }

            if (xrRigRoot != null)
            {
                xrRigRoot.SetActive(useXr);
            }

            if (preservedPos.HasValue && ActiveRig != null)
            {
                CharacterController cc = ActiveRig.GetComponent<CharacterController>();
                if (cc != null) cc.enabled = false;
                ActiveRig.transform.SetPositionAndRotation(preservedPos.Value, preservedRot.Value);
                if (cc != null) cc.enabled = true;
            }

            SyncAudioListeners(useXr);
            SyncCameraAndWaterStack(useXr);
            SyncHaptics(useXr);
            SyncEventSystemModule(useXr);

            EventBus.Publish(new ActiveRigChanged(_isXrRigActive, ActiveRig, ActiveCamera));
        }

        /// <summary>
        /// Pure decision function returning whether the XR rig should be active.
        /// Never returns <c>true</c> unless an XR device is active.
        /// </summary>
        public static bool ResolveUseXRRig(bool isXrDeviceActive, PlayModePreference preference, bool isAndroid = false)
        {
            if (!isXrDeviceActive)
            {
                return false;
            }

            if (isAndroid)
            {
                return true;
            }

            return preference == PlayModePreference.VR;
        }

        private void ResolveReferences()
        {
            if (flatRigRoot != null)
            {
                if (flatController == null) flatController = flatRigRoot.GetComponent<FlatPlayerController>();
                if (flatCamera == null) flatCamera = flatRigRoot.GetComponentInChildren<Camera>(true);
                if (flatHead == null)
                {
                    flatHead = flatController != null && flatController.CameraRoot != null
                        ? flatController.CameraRoot
                        : (flatCamera != null ? flatCamera.transform : flatRigRoot.transform);
                }
                if (flatAudioListener == null && flatCamera != null) flatAudioListener = flatCamera.GetComponent<AudioListener>();
                if (flatSubmersion == null) flatSubmersion = flatRigRoot.GetComponentInChildren<SubmersionDetector>(true);
                if (flatUnderwater == null) flatUnderwater = flatRigRoot.GetComponentInChildren<UnderwaterEffect>(true);
                if (flatDroplets == null) flatDroplets = flatRigRoot.GetComponentInChildren<LensDroplets>(true);
                if (flatWading == null) flatWading = flatRigRoot.GetComponent<WadingController>();
                if (flatProbe == null) flatProbe = flatRigRoot.GetComponent<InteractionProbe>();
            }

            if (xrRigRoot != null)
            {
#if SNAN_XR && !UNITY_WEBGL
                if (xrController == null) xrController = xrRigRoot.GetComponent<XRRigController>();
                if (xrCamera == null && xrController != null) xrCamera = xrController.XRCamera;
#endif
                if (xrCamera == null) xrCamera = xrRigRoot.GetComponentInChildren<Camera>(true);
                if (xrHead == null) xrHead = xrCamera != null ? xrCamera.transform : xrRigRoot.transform;
                if (xrAudioListener == null && xrCamera != null) xrAudioListener = xrCamera.GetComponent<AudioListener>();
                if (xrSubmersion == null) xrSubmersion = xrRigRoot.GetComponentInChildren<SubmersionDetector>(true);
                if (xrUnderwater == null) xrUnderwater = xrRigRoot.GetComponentInChildren<UnderwaterEffect>(true);
                if (xrDroplets == null) xrDroplets = xrRigRoot.GetComponentInChildren<LensDroplets>(true);
                if (xrWading == null) xrWading = xrRigRoot.GetComponent<WadingController>();
                if (xrProbe == null) xrProbe = xrRigRoot.GetComponent<InteractionProbe>();
            }
        }

        private void SyncAudioListeners(bool useXr)
        {
            if (flatAudioListener != null)
            {
                flatAudioListener.enabled = !useXr;
            }

            if (xrAudioListener != null)
            {
                xrAudioListener.enabled = useXr;
            }
        }

        private void SyncCameraAndWaterStack(bool useXr)
        {
            Transform activeHead = ActiveHeadTransform;
            GameObject activeRoot = ActiveRig;

            if (flatSubmersion != null)
            {
                if (flatHead != null) flatSubmersion.SetCameraTransform(flatHead);
                flatSubmersion.enabled = !useXr;
            }

            if (xrSubmersion != null)
            {
                if (xrHead != null) xrSubmersion.SetCameraTransform(xrHead);
                xrSubmersion.enabled = useXr;
            }

            if (flatUnderwater != null) flatUnderwater.enabled = !useXr;
            if (xrUnderwater != null) xrUnderwater.enabled = useXr;
            if (flatDroplets != null) flatDroplets.enabled = !useXr;
            if (xrDroplets != null) xrDroplets.enabled = useXr;
            if (flatWading != null) flatWading.enabled = !useXr;
            if (xrWading != null)
            {
                if (xrHead != null) xrWading.SetHorizontalSampleTransform(xrHead);
                xrWading.enabled = useXr;
            }
            if (flatProbe != null) flatProbe.enabled = !useXr;
            if (xrProbe != null) xrProbe.enabled = useXr;

            if (sharedSubmersion != null && activeHead != null)
            {
                sharedSubmersion.SetCameraTransform(activeHead);
            }

            if (sharedUnderwater != null)
            {
                sharedUnderwater.enabled = true;
            }

            if (sharedDroplets != null)
            {
                sharedDroplets.enabled = true;
            }

            if (sharedWading != null)
            {
                sharedWading.SetHorizontalSampleTransform(useXr ? xrHead : null);
            }

            if (sharedProbe != null && activeHead != null && activeRoot != null)
            {
                sharedProbe.SetReferences(activeHead, activeRoot);
            }

#if SNAN_XR && !UNITY_WEBGL
            if (useXr && xrProbe != null && xrController != null)
            {
                Transform domHand = xrController.ActiveDominantHand == DominantHand.Left
                    ? xrController.LeftHandTransform
                    : xrController.RightHandTransform;
                Transform offHand = xrController.ActiveDominantHand == DominantHand.Left
                    ? xrController.RightHandTransform
                    : xrController.LeftHandTransform;

                xrProbe.SetReferences(xrHead, xrRigRoot);
                xrProbe.SetXrReferences(
                    domHand,
                    offHand,
                    xrController.DominantPrimaryInteractor,
                    xrController.SecondaryPrimaryInteractor);
            }
#endif
        }

        private void SyncHaptics(bool useXr)
        {
#if SNAN_XR && !UNITY_WEBGL
            if (Services.TryGet(out IHapticsService hapticsService) && hapticsService is HapticsService concrete)
            {
                if (useXr && xrController != null)
                {
                    concrete.SetControllers(xrController.LeftHapticPlayer, xrController.RightHapticPlayer);
                }
                else
                {
                    concrete.SetControllers(null, null);
                }
            }
#else
            _ = useXr;
#endif
        }

        private static void SyncEventSystemModule(bool useXr)
        {
            EventSystem es = EventSystem.current;
            if (es == null)
            {
                es = FindAnyObjectByType<EventSystem>();
            }

            if (es == null)
            {
                return;
            }

            InputSystemUIInputModule flatModule = es.GetComponent<InputSystemUIInputModule>();
#if SNAN_XR && !UNITY_WEBGL
            XRUIInputModule xrModule = es.GetComponent<XRUIInputModule>();
            if (useXr)
            {
                if (flatModule != null) flatModule.enabled = false;
                if (xrModule == null) xrModule = es.gameObject.AddComponent<XRUIInputModule>();
                xrModule.enabled = true;
            }
            else
            {
                if (xrModule != null) xrModule.enabled = false;
                if (flatModule != null) flatModule.enabled = true;
            }
#else
            _ = useXr;
            if (flatModule != null) flatModule.enabled = true;
#endif
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (string.Equals(evt.Key, "playModePreference", System.StringComparison.Ordinal) ||
                string.Equals(evt.Key, "all", System.StringComparison.Ordinal))
            {
                EvaluateAndApply();
            }
#if SNAN_XR && !UNITY_WEBGL
            else if (_isXrRigActive && xrProbe != null && xrController != null &&
                     string.Equals(evt.Key, "dominantHand", System.StringComparison.Ordinal))
            {
                Transform domHand = xrController.ActiveDominantHand == DominantHand.Left
                    ? xrController.LeftHandTransform
                    : xrController.RightHandTransform;
                Transform offHand = xrController.ActiveDominantHand == DominantHand.Left
                    ? xrController.RightHandTransform
                    : xrController.LeftHandTransform;

                xrProbe.SetXrReferences(
                    domHand,
                    offHand,
                    xrController.DominantPrimaryInteractor,
                    xrController.SecondaryPrimaryInteractor);
            }
#endif
        }
    }
}
