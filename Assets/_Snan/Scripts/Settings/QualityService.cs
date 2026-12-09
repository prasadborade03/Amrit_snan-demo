using Snan.Core;
using Snan.Platform;
using UnityEngine;

namespace Snan.Settings
{
    /// <summary>
    /// Samples startup frame time over 2 seconds on WebGL to auto-select a quality preset
    /// respecting the 30 FPS WebGL floor while honoring explicit user overrides.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class QualityService : MonoBehaviour, IBootstrapModule
    {
        private const float SampleDurationSeconds = 2.0f;
        private const float WebGlFpsFloor = 30.0f;
        private const float WebGlHighFpsThreshold = 52.0f;

        [SerializeField] private bool forceSampleOutsideWebGlForTesting;

        private bool _isSampling;
        private float _elapsed;
        private int _frameCount;

        /// <inheritdoc />
        public int InitOrder => 40;

        /// <summary>Gets whether the startup frame-time probe has completed.</summary>
        public bool HasCompletedAutoSample { get; private set; }

        /// <inheritdoc />
        public void Initialize()
        {
            Services.Register(this);

            if (!Services.TryGet(out ISettingsService settings))
            {
                return;
            }

            if (settings.HasQualityOverride)
            {
                HasCompletedAutoSample = true;
                return;
            }

            if (PlatformInfo.IsWebGL || forceSampleOutsideWebGlForTesting)
            {
                _isSampling = true;
                _elapsed = 0f;
                _frameCount = 0;
            }
            else
            {
                HasCompletedAutoSample = true;
            }
        }

        private void OnDestroy()
        {
            if (Services.TryGet(out QualityService current) && ReferenceEquals(current, this))
            {
                Services.Unregister<QualityService>();
            }
        }

        private void Update()
        {
            if (!_isSampling)
            {
                return;
            }

            float dt = Time.unscaledDeltaTime;
            if (dt <= 0f || dt > 0.25f)
            {
                // Skip huge initial frame spikes (e.g. shader compilation / tab switch)
                return;
            }

            _elapsed += dt;
            _frameCount++;

            if (_elapsed < SampleDurationSeconds)
            {
                return;
            }

            _isSampling = false;
            HasCompletedAutoSample = true;

            float avgFps = _frameCount / Mathf.Max(0.001f, _elapsed);
            ApplyAutoPresetFromFps(avgFps);
        }

        /// <summary>
        /// Sets and persists an explicit user quality preset override, cancelling any pending auto-sample.
        /// </summary>
        /// <param name="preset">Selected quality preset.</param>
        public void SetUserQualityPreset(QualityPreset preset)
        {
            _isSampling = false;
            HasCompletedAutoSample = true;

            if (!Services.TryGet(out ISettingsService settings))
            {
                return;
            }

            settings.HasQualityOverride = true;
            settings.QualityPreset = preset;
            settings.RenderScale = GetRecommendedRenderScale(preset);
            settings.Save();
        }

        private static void ApplyAutoPresetFromFps(float averageFps)
        {
            if (!Services.TryGet(out ISettingsService settings) || settings.HasQualityOverride)
            {
                return;
            }

            QualityPreset target;
            if (averageFps < WebGlFpsFloor)
            {
                target = QualityPreset.Low;
            }
            else if (averageFps >= WebGlHighFpsThreshold)
            {
                target = QualityPreset.High;
            }
            else
            {
                target = QualityPreset.Medium;
            }

            settings.QualityPreset = target;
            settings.RenderScale = GetRecommendedRenderScale(target);
            Debug.Log("[SnanQuality] Auto-sampled " + averageFps.ToString("F1") + " FPS -> Preset=" + target + ", RenderScale=" + settings.RenderScale.ToString("F2"));
        }

        private static float GetRecommendedRenderScale(QualityPreset preset)
        {
            switch (preset)
            {
                case QualityPreset.Low:
                    return 0.75f;
                case QualityPreset.High:
                    return 1.0f;
                default:
                    return 0.9f;
            }
        }
    }
}
