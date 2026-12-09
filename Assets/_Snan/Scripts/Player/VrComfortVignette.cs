#if SNAN_XR && !UNITY_WEBGL
using Snan.Core;
using UnityEngine;

namespace Snan.Player
{
    /// <summary>
    /// Camera-attached quad/mesh comfort vignette driven by VR movement and turn speed.
    /// Uses a lightweight URP unlit shader + <see cref="MaterialPropertyBlock"/> (zero post-processing,
    /// zero Update heap allocations) and honors <see cref="ISettingsService.MoveVignette"/> and
    /// <see cref="ISettingsService.ReduceMotion"/>.
    /// </summary>
    public sealed class VrComfortVignette : MonoBehaviour
    {
        private static readonly int IntensityId = Shader.PropertyToID("_Intensity");
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [Header("Renderer & Material")]
        [SerializeField] private MeshRenderer vignetteRenderer;
        [SerializeField] private Color vignetteColor = new Color(0.05f, 0.01f, 0.10f, 0.92f);

        [Header("Response Tuning")]
        [SerializeField] private float maxOpacity = 0.88f;
        [SerializeField] private float moveSpeedReference = 1.6f;
        [SerializeField] private float turnSpeedReference = 90.0f;
        [SerializeField] private float fadeInSpeed = 10.0f;
        [SerializeField] private float fadeOutSpeed = 6.0f;
        [SerializeField] private float snapTurnPulseDuration = 0.18f;

        private MaterialPropertyBlock _mpb;
        private float _currentIntensity;
        private float _targetIntensity;
        private float _pulseIntensity;
        private float _pulseHoldRemaining;
        private bool _moveVignetteEnabled = true;
        private bool _reduceMotion;
        private bool _hasManualSample;
        private Transform _trackedOrigin;
        private Vector3 _lastOriginPos;
        private float _lastOriginYaw;
        private bool _hasOriginSample;

        /// <summary>Current normalized vignette intensity in [0, 1].</summary>
        public float CurrentIntensity => _currentIntensity;

        /// <summary>Current target vignette intensity in [0, 1].</summary>
        public float TargetIntensity => _targetIntensity;

        /// <summary>Whether movement comfort vignette is enabled by user settings.</summary>
        public bool IsVignetteEnabled => _moveVignetteEnabled;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (vignetteRenderer == null)
            {
                vignetteRenderer = GetComponent<MeshRenderer>();
            }

            ApplySettings();
            ApplyIntensityImmediate(0f);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            ApplySettings();
            _hasOriginSample = false;
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
            _targetIntensity = 0f;
            _pulseIntensity = 0f;
            _pulseHoldRemaining = 0f;
            _hasManualSample = false;
            _hasOriginSample = false;
            ApplyIntensityImmediate(0f);
        }

        /// <summary>
        /// Assigns the vignette quad renderer and optional tracked origin transform from setup/prefab builders.
        /// </summary>
        public void Configure(MeshRenderer rend, Transform originTransform = null)
        {
            vignetteRenderer = rend;
            _trackedOrigin = originTransform;
            ApplyIntensityImmediate(0f);
        }

        /// <summary>
        /// Assigns the origin transform used to automatically measure locomotion/turn speed when no manual sample is provided.
        /// </summary>
        public void SetTrackedOrigin(Transform originTransform)
        {
            _trackedOrigin = originTransform;
            _hasOriginSample = false;
        }

        /// <summary>
        /// Feeds an explicit locomotion linear speed (m/s) and yaw turn speed (deg/s) for this frame.
        /// </summary>
        public void SetMotionSample(float linearSpeedMetersPerSec, float angularSpeedDegPerSec)
        {
            _hasManualSample = true;
            _targetIntensity = EvaluateTargetIntensity(
                _moveVignetteEnabled,
                _reduceMotion,
                linearSpeedMetersPerSec,
                angularSpeedDegPerSec,
                moveSpeedReference,
                turnSpeedReference,
                maxOpacity);
        }

        /// <summary>
        /// Pulses the vignette briefly (e.g., on snap turn) when comfort vignette is enabled.
        /// </summary>
        public void PulseTurn(float angularImpulseDegPerSec = 90f)
        {
            if (!_moveVignetteEnabled)
            {
                return;
            }

            float pulse = EvaluateTargetIntensity(
                true,
                _reduceMotion,
                0f,
                angularImpulseDegPerSec,
                moveSpeedReference,
                turnSpeedReference,
                maxOpacity);
            _pulseIntensity = Mathf.Max(_pulseIntensity, pulse);
            _pulseHoldRemaining = Mathf.Max(_pulseHoldRemaining, Mathf.Max(0.05f, snapTurnPulseDuration));
            _targetIntensity = Mathf.Max(_targetIntensity, _pulseIntensity);
            if (_reduceMotion)
            {
                ApplyIntensityImmediate(_targetIntensity);
            }
        }

        /// <summary>
        /// Steps the vignette smoothing deterministically (callable from Update or EditMode tests).
        /// </summary>
        public void Step(float dt)
        {
            if (!_hasManualSample)
            {
                SampleOriginSpeed(dt);
            }
            _hasManualSample = false;

            if (_pulseHoldRemaining > 0f)
            {
                _targetIntensity = Mathf.Max(_targetIntensity, _pulseIntensity);
                if (dt > 0f)
                {
                    _pulseHoldRemaining -= dt;
                    if (_pulseHoldRemaining <= 0f)
                    {
                        _pulseHoldRemaining = 0f;
                        _pulseIntensity = 0f;
                    }
                }
            }

            if (!_moveVignetteEnabled)
            {
                _targetIntensity = 0f;
                _pulseHoldRemaining = 0f;
                _pulseIntensity = 0f;
            }

            float rate = _targetIntensity > _currentIntensity ? fadeInSpeed : fadeOutSpeed;
            if (_reduceMotion)
            {
                // ReduceMotion eliminates gradual vignette ramp-in/out lag for instant steady comfort masking.
                _currentIntensity = _targetIntensity;
            }
            else if (dt > 0f)
            {
                _currentIntensity = Mathf.MoveTowards(_currentIntensity, _targetIntensity, rate * dt);
            }

            ApplyIntensityImmediate(_currentIntensity);
        }

        /// <summary>
        /// Pure computation of target vignette intensity from settings and movement/turn speeds.
        /// </summary>
        public static float EvaluateTargetIntensity(
            bool moveVignetteEnabled,
            bool reduceMotion,
            float linearSpeedMetersPerSec,
            float angularSpeedDegPerSec,
            float moveRef = 1.6f,
            float turnRef = 90.0f,
            float maxAlpha = 0.88f)
        {
            if (!moveVignetteEnabled)
            {
                return 0f;
            }

            float safeMoveRef = Mathf.Max(0.05f, moveRef);
            float safeTurnRef = Mathf.Max(1.0f, turnRef);
            float moveNorm = Mathf.Abs(linearSpeedMetersPerSec) / safeMoveRef;
            float turnNorm = Mathf.Abs(angularSpeedDegPerSec) / safeTurnRef;
            float raw = Mathf.Clamp01(Mathf.Max(moveNorm, turnNorm));
            if (raw <= 0.03f)
            {
                return 0f;
            }

            if (reduceMotion)
            {
                raw = Mathf.Clamp01(raw * 1.15f);
            }

            return raw * Mathf.Clamp01(maxAlpha);
        }

        private void Update()
        {
            Step(Time.unscaledDeltaTime);
        }

        private void SampleOriginSpeed(float dt)
        {
            if (_trackedOrigin == null || dt <= 0.0001f)
            {
                _targetIntensity = 0f;
                return;
            }

            Vector3 pos = _trackedOrigin.position;
            float yaw = _trackedOrigin.eulerAngles.y;

            if (!_hasOriginSample)
            {
                _lastOriginPos = pos;
                _lastOriginYaw = yaw;
                _hasOriginSample = true;
                _targetIntensity = 0f;
                return;
            }

            Vector3 delta = pos - _lastOriginPos;
            delta.y = 0f;
            float linearSpeed = delta.magnitude / dt;
            float angularSpeed = Mathf.Abs(Mathf.DeltaAngle(_lastOriginYaw, yaw)) / dt;

            _lastOriginPos = pos;
            _lastOriginYaw = yaw;

            _targetIntensity = EvaluateTargetIntensity(
                _moveVignetteEnabled,
                _reduceMotion,
                linearSpeed,
                angularSpeed,
                moveSpeedReference,
                turnSpeedReference,
                maxOpacity);
        }

        private void ApplySettings()
        {
            if (Services.TryGet(out ISettingsService settings))
            {
                _moveVignetteEnabled = settings.MoveVignette;
                _reduceMotion = settings.ReduceMotion;
            }
            else
            {
                _moveVignetteEnabled = true;
                _reduceMotion = false;
            }

            if (!_moveVignetteEnabled)
            {
                _targetIntensity = 0f;
                _pulseHoldRemaining = 0f;
                _pulseIntensity = 0f;
                ApplyIntensityImmediate(0f);
            }
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            ApplySettings();
        }

        private void ApplyIntensityImmediate(float intensity)
        {
            _currentIntensity = Mathf.Clamp01(intensity);
            if (vignetteRenderer == null)
            {
                return;
            }

            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            bool visible = _currentIntensity > 0.002f;
            vignetteRenderer.enabled = visible;
            if (visible)
            {
                _mpb.SetColor(ColorId, vignetteColor);
                _mpb.SetFloat(IntensityId, _currentIntensity);
                vignetteRenderer.SetPropertyBlock(_mpb);
            }
        }
    }
}
#endif
