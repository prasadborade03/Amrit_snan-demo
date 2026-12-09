using Snan.Core;
using Snan.Platform;
using UnityEngine;
using UnityEngine.UI;
#if SNAN_XR && !UNITY_WEBGL
using UnityEngine.XR.Interaction.Toolkit.UI;
#endif

namespace Snan.UI
{
    /// <summary>
    /// Switches a <see cref="Canvas"/> between flat Screen Space Overlay (1920x1080, match 0.5)
    /// and XR World Space (1.6 m distance, scale 0.001, <c>TrackedDeviceGraphicRaycaster</c>) with optional lazy-follow HUD.
    /// Zero heap allocations in <see cref="LateUpdate"/>.
    /// </summary>
    [RequireComponent(typeof(Canvas))]
    public sealed class CanvasModeSwitcher : MonoBehaviour
    {
        [Header("XR World-Space Layout")]
        [SerializeField] private float worldDistanceMeters = 1.6f;
        [SerializeField] private float worldScale = 0.001f;
        [SerializeField] private Vector2 worldCanvasSize = new Vector2(2000f, 1200f);
        [SerializeField] private bool lazyFollowHud;
        [SerializeField] private float lazyFollowDelaySeconds = 0.5f;
        [SerializeField] private Transform headTransformOverride;

        private Canvas _canvas;
        private CanvasScaler _scaler;
        private GraphicRaycaster _graphicRaycaster;
        private FadeCanvas _fadeCanvas;
        private bool _isXrMode;
        private Transform _cachedHead;

        /// <summary><c>true</c> when currently configured for World Space XR display.</summary>
        public bool IsXrMode => _isXrMode;

        /// <summary>Gets or sets whether lazy-follow tracking in XR mode is active.</summary>
        public bool LazyFollowHud
        {
            get => lazyFollowHud;
            set => lazyFollowHud = value;
        }

        private void Awake()
        {
            _canvas = GetComponent<Canvas>();
            _scaler = GetComponent<CanvasScaler>();
            _graphicRaycaster = GetComponent<GraphicRaycaster>();
            _fadeCanvas = GetComponentInChildren<FadeCanvas>(true);

            bool initialXr = Services.TryGet(out IRigSwitcherService rig)
                ? rig.IsXRRigActive
                : PlatformInfo.IsXRActive;
            Transform initialHead = rig != null ? rig.ActiveHeadTransform : headTransformOverride;
            ApplyMode(initialXr, initialHead);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ActiveRigChanged>(OnActiveRigChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ActiveRigChanged>(OnActiveRigChanged);
        }

        private void Start()
        {
            if (Services.TryGet(out IRigSwitcherService rig))
            {
                ApplyMode(rig.IsXRRigActive, rig.ActiveHeadTransform);
            }
        }

        /// <summary>
        /// Enables or disables lazy-follow HUD motion in XR World Space mode.
        /// </summary>
        public void SetLazyFollow(bool enabledState)
        {
            lazyFollowHud = enabledState;
        }

        /// <summary>
        /// Configures canvas render mode and raycaster for flat-screen or XR display.
        /// </summary>
        /// <param name="isXr"><c>true</c> for World Space XR mode; <c>false</c> for Screen Space Overlay.</param>
        /// <param name="headTransform">Optional XR head camera transform.</param>
        public void ApplyMode(bool isXr, Transform headTransform = null)
        {
            if (_canvas == null) _canvas = GetComponent<Canvas>();
            if (_scaler == null) _scaler = GetComponent<CanvasScaler>();
            if (_graphicRaycaster == null) _graphicRaycaster = GetComponent<GraphicRaycaster>();
            if (_fadeCanvas == null) _fadeCanvas = GetComponentInChildren<FadeCanvas>(true);
            if (headTransform != null) _cachedHead = headTransform;

#if SNAN_XR && !UNITY_WEBGL
            _isXrMode = isXr;
#else
            _isXrMode = false;
#endif

            if (!_isXrMode)
            {
                _canvas.renderMode = RenderMode.ScreenSpaceOverlay;
                _canvas.worldCamera = null;
                if (_scaler != null)
                {
                    _scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
                    _scaler.referenceResolution = new Vector2(1920f, 1080f);
                    _scaler.matchWidthOrHeight = 0.5f;
                }

                if (_graphicRaycaster == null)
                {
                    _graphicRaycaster = gameObject.AddComponent<GraphicRaycaster>();
                }
                _graphicRaycaster.enabled = true;

                if (_fadeCanvas != null)
                {
                    _fadeCanvas.transform.localScale = Vector3.one;
                }

#if SNAN_XR && !UNITY_WEBGL
                TrackedDeviceGraphicRaycaster xrRaycaster = GetComponent<TrackedDeviceGraphicRaycaster>();
                if (xrRaycaster != null)
                {
                    xrRaycaster.enabled = false;
                }
#endif
                return;
            }

#if SNAN_XR && !UNITY_WEBGL
            _canvas.renderMode = RenderMode.WorldSpace;
            Camera worldCam = headTransform != null ? headTransform.GetComponent<Camera>() : null;
            if (worldCam == null && Services.TryGet(out IRigSwitcherService rig))
            {
                worldCam = rig.ActiveCamera;
            }
            if (worldCam == null)
            {
                worldCam = Camera.main;
            }
            _canvas.worldCamera = worldCam;

            RectTransform rt = _canvas.GetComponent<RectTransform>();
            rt.sizeDelta = worldCanvasSize;
            rt.localScale = Vector3.one * worldScale;

            if (_fadeCanvas != null)
            {
                // Expand peripheral coverage in World Space XR so comfort blink-dip fades block full FOV.
                _fadeCanvas.transform.localScale = Vector3.one * 4f;
            }

            if (_graphicRaycaster != null)
            {
                _graphicRaycaster.enabled = false;
            }

            TrackedDeviceGraphicRaycaster xrRay = GetComponent<TrackedDeviceGraphicRaycaster>();
            if (xrRay == null)
            {
                xrRay = gameObject.AddComponent<TrackedDeviceGraphicRaycaster>();
            }
            xrRay.enabled = true;

            SnapInFrontOfHead();
#endif
        }

        /// <summary>
        /// Snaps the world-space canvas 1.6 m in front of the active head camera.
        /// </summary>
        public void SnapInFrontOfHead()
        {
            Transform head = ResolveHead();
            if (head == null || !_isXrMode)
            {
                return;
            }

            Vector3 flatForward = head.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f)
            {
                flatForward = Vector3.forward;
            }
            flatForward.Normalize();

            transform.position = head.position + flatForward * worldDistanceMeters;
            transform.rotation = Quaternion.LookRotation(flatForward, Vector3.up);
        }

        private void LateUpdate()
        {
            if (!_isXrMode || !lazyFollowHud)
            {
                return;
            }

            Transform head = ResolveHead();
            if (head == null)
            {
                return;
            }

            Vector3 flatForward = head.forward;
            flatForward.y = 0f;
            if (flatForward.sqrMagnitude < 0.001f)
            {
                return;
            }
            flatForward.Normalize();

            Vector3 targetPos = head.position + flatForward * worldDistanceMeters;
            Quaternion targetRot = Quaternion.LookRotation(flatForward, Vector3.up);
            float t = 1f - Mathf.Exp(-Time.unscaledDeltaTime / Mathf.Max(0.05f, lazyFollowDelaySeconds));
            transform.position = Vector3.Lerp(transform.position, targetPos, t);
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRot, t);
        }

        private Transform ResolveHead()
        {
            if (headTransformOverride != null) return headTransformOverride;
            if (_cachedHead == null && Services.TryGet(out IRigSwitcherService rig) && rig.ActiveHeadTransform != null)
            {
                _cachedHead = rig.ActiveHeadTransform;
            }
            if (_cachedHead == null && Camera.main != null) _cachedHead = Camera.main.transform;
            return _cachedHead;
        }

        private void OnActiveRigChanged(ActiveRigChanged evt)
        {
            Transform head = evt.ActiveCamera != null ? evt.ActiveCamera.transform : null;
            ApplyMode(evt.IsXRActive, head);
        }
    }
}
