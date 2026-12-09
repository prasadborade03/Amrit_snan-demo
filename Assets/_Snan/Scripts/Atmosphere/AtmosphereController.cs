using Snan.Core;
using UnityEngine;
using UnityEngine.Rendering;

namespace Snan.Atmosphere
{
    /// <summary>
    /// Drives Brahma Muhurat dawn lighting, ambient color, exponential fog, skybox exposure,
    /// and directional light rotation along <see cref="DawnProgress"/> (0..1) with zero Update GC allocations.
    /// Respects <c>UnderwaterEffect</c> by never overwriting underwater fog while submerged and restoring
    /// the current dawn fog cleanly upon emergence.
    /// </summary>
    [DefaultExecutionOrder(50)]
    public sealed class AtmosphereController : MonoBehaviour, IAtmosphereService
    {
        private static readonly int ExposureId = Shader.PropertyToID("_Exposure");
        private static readonly int ShallowColorId = Shader.PropertyToID("_ShallowColor");
        private static readonly int DeepColorId = Shader.PropertyToID("_DeepColor");

        [Header("Profile & Scene Links")]
        [SerializeField] private AtmosphereProfile profile;
        [SerializeField] private AtmosphereAnchor sunAnchor;
        [SerializeField] private Light directionalLight;
        [SerializeField] private Material skyboxMaterial;
        [SerializeField] private Renderer waterRenderer;
        [SerializeField] private bool driveFog = true;

        private float _dawnProgress;
        private float _startProgress;
        private float _targetProgress;
        private float _transitionDuration;
        private float _transitionElapsed;
        private bool _isTransitioning;

        private bool _isSubmerged;
        private bool _pendingFogRestoreOnEmerge;
        private bool _isRegistered;
        private MaterialPropertyBlock _waterMpb;
        private Color _baseShallowColor = new Color(0.184f, 0.435f, 0.451f, 0.72f);
        private Color _baseDeepColor = new Color(0.067f, 0.235f, 0.278f, 0.90f);
        private bool _capturedBaseWaterColors;

        /// <inheritdoc />
        public float DawnProgress => _dawnProgress;

        /// <summary>Gets the assigned <see cref="AtmosphereProfile"/>.</summary>
        public AtmosphereProfile Profile => profile;

        /// <summary>Gets whether the controller currently treats the camera as underwater.</summary>
        public bool IsSubmerged => _isSubmerged;

        private void Awake()
        {
            Services.Register<IAtmosphereService>(this);
            _isRegistered = true;

            if (sunAnchor == null)
            {
                sunAnchor = FindAnyObjectByType<AtmosphereAnchor>();
            }

            if (directionalLight == null)
            {
                directionalLight = sunAnchor != null && sunAnchor.DirectionalLight != null
                    ? sunAnchor.DirectionalLight
                    : FindMainDirectionalLight();
            }

            CaptureBaseWaterColorsIfNeeded();
            ApplyProgressImmediate();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SubmergedChanged>(OnSubmergedChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SubmergedChanged>(OnSubmergedChanged);
        }

        private void OnDestroy()
        {
            if (_isRegistered && Services.TryGet(out IAtmosphereService reg) && ReferenceEquals(reg, this))
            {
                Services.Unregister<IAtmosphereService>();
            }
        }

        /// <summary>
        /// Assigns profile, anchor, directional light, skybox, and water renderer programmatically.
        /// </summary>
        public void Configure(
            AtmosphereProfile atmosphereProfile,
            AtmosphereAnchor anchor = null,
            Light dirLight = null,
            Material skyboxMat = null,
            Renderer waterRend = null,
            bool enableFog = true)
        {
            profile = atmosphereProfile;
            if (anchor != null) sunAnchor = anchor;
            if (dirLight != null) directionalLight = dirLight;
            if (skyboxMat != null) skyboxMaterial = skyboxMat;
            if (waterRend != null) waterRenderer = waterRend;
            driveFog = enableFog;

            CaptureBaseWaterColorsIfNeeded();
            ApplyProgressImmediate();
        }

        /// <inheritdoc />
        public void SetProgress(float progress)
        {
            _dawnProgress = Mathf.Clamp01(progress);
            _targetProgress = _dawnProgress;
            _isTransitioning = false;
            ApplyProgressImmediate();
        }

        /// <inheritdoc />
        public void PlayTo(float target, float seconds)
        {
            float clamped = Mathf.Clamp01(target);
            if (seconds <= 0.01f)
            {
                SetProgress(clamped);
                return;
            }

            _startProgress = _dawnProgress;
            _targetProgress = clamped;
            _transitionDuration = seconds;
            _transitionElapsed = 0f;
            _isTransitioning = true;
        }

        private void Update()
        {
            if (_isTransitioning)
            {
                _transitionElapsed += Time.deltaTime;
                float u = Mathf.Clamp01(_transitionElapsed / _transitionDuration);
                float smooth = u * u * (3f - 2f * u);
                _dawnProgress = Mathf.Lerp(_startProgress, _targetProgress, smooth);
                if (u >= 1f)
                {
                    _dawnProgress = _targetProgress;
                    _isTransitioning = false;
                }

                ApplyProgressImmediate();
            }
        }

        private void LateUpdate()
        {
            if (_pendingFogRestoreOnEmerge)
            {
                _pendingFogRestoreOnEmerge = false;
                if (!_isSubmerged)
                {
                    ApplyFogOnly();
                }
            }
        }

        /// <summary>
        /// Updates submerged fog-protection state directly (also synchronized via <see cref="SubmergedChanged"/>).
        /// </summary>
        public void SetSubmergedState(bool submerged)
        {
            _isSubmerged = submerged;
            if (!submerged)
            {
                _pendingFogRestoreOnEmerge = true;
                ApplyFogOnly();
            }
            else
            {
                _pendingFogRestoreOnEmerge = false;
            }
        }

        private void OnSubmergedChanged(SubmergedChanged evt)
        {
            SetSubmergedState(evt.IsSubmerged);
        }

        private void ApplyProgressImmediate()
        {
            if (profile == null)
            {
                return;
            }

            float t = _dawnProgress;

            if (directionalLight != null)
            {
                directionalLight.color = profile.sunColor.Evaluate(t);
                directionalLight.intensity = Mathf.Max(0f, profile.sunIntensity.Evaluate(t));
                if (sunAnchor != null)
                {
                    directionalLight.transform.rotation = sunAnchor.EvaluateSunRotation(t);
                }
            }

            RenderSettings.ambientMode = AmbientMode.Flat;
            RenderSettings.ambientLight = profile.ambientColor.Evaluate(t);

            Material activeSky = skyboxMaterial != null ? skyboxMaterial : RenderSettings.skybox;
            if (activeSky != null && activeSky.HasProperty(ExposureId))
            {
                activeSky.SetFloat(ExposureId, Mathf.Max(0.1f, profile.skyboxExposure.Evaluate(t)));
            }

            if (waterRenderer != null)
            {
                if (_waterMpb == null)
                {
                    _waterMpb = new MaterialPropertyBlock();
                }

                Color tint = profile.waterTint.Evaluate(t);
                waterRenderer.GetPropertyBlock(_waterMpb);
                _waterMpb.SetColor(ShallowColorId, _baseShallowColor * tint);
                _waterMpb.SetColor(DeepColorId, _baseDeepColor * tint);
                waterRenderer.SetPropertyBlock(_waterMpb);
            }

            if (!_isSubmerged)
            {
                ApplyFogOnly();
            }
        }

        private void ApplyFogOnly()
        {
            if (!driveFog || profile == null || _isSubmerged)
            {
                return;
            }

            RenderSettings.fog = true;
            RenderSettings.fogMode = FogMode.Exponential;
            RenderSettings.fogColor = profile.fogColor.Evaluate(_dawnProgress);
            RenderSettings.fogDensity = Mathf.Max(0.0001f, profile.fogDensity.Evaluate(_dawnProgress));
        }

        private void CaptureBaseWaterColorsIfNeeded()
        {
            if (_capturedBaseWaterColors || waterRenderer == null)
            {
                return;
            }

            Material mat = waterRenderer.sharedMaterial;
            if (mat != null)
            {
                if (mat.HasProperty(ShallowColorId)) _baseShallowColor = mat.GetColor(ShallowColorId);
                if (mat.HasProperty(DeepColorId)) _baseDeepColor = mat.GetColor(DeepColorId);
                _capturedBaseWaterColors = true;
            }
        }

        private static Light FindMainDirectionalLight()
        {
            if (RenderSettings.sun != null)
            {
                return RenderSettings.sun;
            }

            Light[] lights = FindObjectsByType<Light>(FindObjectsInactive.Include);
            for (int i = 0; i < lights.Length; i++)
            {
                if (lights[i] != null && lights[i].type == LightType.Directional)
                {
                    return lights[i];
                }
            }

            return null;
        }
    }
}
