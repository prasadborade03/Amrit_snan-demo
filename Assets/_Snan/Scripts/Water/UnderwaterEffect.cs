using Snan.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Snan.Water
{
    /// <summary>
    /// Applies underwater teal-green exponential fog, URP Volume (<see cref="ColorAdjustments"/> + <see cref="Vignette"/> only),
    /// bubble particles, and optional below-surface overlay when <see cref="SubmergedChanged"/> is <c>true</c>.
    /// Restores the scene's original <see cref="RenderSettings"/> fog state exactly on exit or disable.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class UnderwaterEffect : MonoBehaviour
    {
        [Header("Fog")]
        [SerializeField] private Color underwaterFogColor = new Color(0.086f, 0.294f, 0.322f, 1f);
        [SerializeField, Range(0.05f, 0.5f)] private float underwaterFogDensity = 0.22f;

        [Header("URP Volume")]
        [SerializeField] private Volume underwaterVolume;
        [SerializeField] private float volumeBlendSpeed = 7.5f;

        [Header("VFX & Overlay")]
        [SerializeField] private ParticleSystem bubblesParticles;
        [SerializeField] private GameObject belowSurfaceQuad;

        private bool _isSubmerged;
        private float _targetWeight;

        private bool _hasSavedFog;
        private bool _origFogEnabled;
        private FogMode _origFogMode;
        private Color _origFogColor;
        private float _origFogDensity;

        private VolumeProfile _runtimeProfile;

        /// <summary>Gets whether the underwater visual state is currently active.</summary>
        public bool IsUnderwaterActive => _isSubmerged;

        /// <summary>Gets the current URP Volume blend weight in [0, 1].</summary>
        public float CurrentVolumeWeight => underwaterVolume != null ? underwaterVolume.weight : 0f;

        private void Awake()
        {
            EnsureVolume();
            if (belowSurfaceQuad != null)
            {
                belowSurfaceQuad.SetActive(false);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SubmergedChanged>(OnSubmergedChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SubmergedChanged>(OnSubmergedChanged);
            RestoreOriginalFog();
            if (underwaterVolume != null)
            {
                underwaterVolume.weight = 0f;
            }

            if (bubblesParticles != null && bubblesParticles.isPlaying)
            {
                bubblesParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            }

            if (belowSurfaceQuad != null)
            {
                belowSurfaceQuad.SetActive(false);
            }

            _isSubmerged = false;
            _targetWeight = 0f;
        }

        private void OnDestroy()
        {
            if (_runtimeProfile != null)
            {
                Destroy(_runtimeProfile);
                _runtimeProfile = null;
            }
        }

        /// <summary>
        /// Assigns volume, bubble particle system, and optional below-surface quad from editor setup tools.
        /// </summary>
        public void Configure(Volume vol, ParticleSystem bubbles, GameObject undersideQuad = null)
        {
            underwaterVolume = vol;
            bubblesParticles = bubbles;
            belowSurfaceQuad = undersideQuad;
            EnsureVolume();
        }

        private void Update()
        {
            if (underwaterVolume == null)
            {
                return;
            }

            if (!Mathf.Approximately(underwaterVolume.weight, _targetWeight))
            {
                underwaterVolume.weight = Mathf.MoveTowards(
                    underwaterVolume.weight,
                    _targetWeight,
                    volumeBlendSpeed * Time.unscaledDeltaTime);
            }
        }

        private void OnSubmergedChanged(SubmergedChanged evt)
        {
            ApplySubmergedState(evt.IsSubmerged);
        }

        /// <summary>
        /// Applies or exits underwater rendering effects immediately for fog/particles and smoothly for the URP Volume.
        /// </summary>
        /// <param name="submerged"><c>true</c> on submersion; <c>false</c> on emergence.</param>
        public void ApplySubmergedState(bool submerged)
        {
            if (_isSubmerged == submerged)
            {
                return;
            }

            _isSubmerged = submerged;
            _targetWeight = submerged ? 1f : 0f;

            if (submerged)
            {
                CaptureOriginalFog();
                RenderSettings.fog = true;
                RenderSettings.fogMode = FogMode.Exponential;
                RenderSettings.fogColor = underwaterFogColor;
                RenderSettings.fogDensity = underwaterFogDensity;

                if (bubblesParticles != null && !bubblesParticles.isPlaying)
                {
                    bubblesParticles.Play(true);
                }

                if (belowSurfaceQuad != null)
                {
                    belowSurfaceQuad.SetActive(true);
                }
            }
            else
            {
                RestoreOriginalFog();

                if (bubblesParticles != null && bubblesParticles.isPlaying)
                {
                    bubblesParticles.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }

                if (belowSurfaceQuad != null)
                {
                    belowSurfaceQuad.SetActive(false);
                }
            }
        }

        private void CaptureOriginalFog()
        {
            if (_hasSavedFog)
            {
                return;
            }

            _origFogEnabled = RenderSettings.fog;
            _origFogMode = RenderSettings.fogMode;
            _origFogColor = RenderSettings.fogColor;
            _origFogDensity = RenderSettings.fogDensity;
            _hasSavedFog = true;
        }

        private void RestoreOriginalFog()
        {
            if (!_hasSavedFog)
            {
                return;
            }

            RenderSettings.fog = _origFogEnabled;
            RenderSettings.fogMode = _origFogMode;
            RenderSettings.fogColor = _origFogColor;
            RenderSettings.fogDensity = _origFogDensity;
            _hasSavedFog = false;
        }

        private void EnsureVolume()
        {
            if (underwaterVolume == null)
            {
                underwaterVolume = GetComponent<Volume>();
                if (underwaterVolume == null)
                {
                    underwaterVolume = gameObject.AddComponent<Volume>();
                }
            }

            underwaterVolume.isGlobal = true;
            underwaterVolume.priority = 50f;
            underwaterVolume.weight = 0f;

            if (underwaterVolume.sharedProfile == null)
            {
                _runtimeProfile = ScriptableObject.CreateInstance<VolumeProfile>();
                _runtimeProfile.name = "UnderwaterRuntimeProfile";

                ColorAdjustments colorAdj = _runtimeProfile.Add<ColorAdjustments>(true);
                colorAdj.colorFilter.value = new Color(0.55f, 0.88f, 0.90f, 1f);
                colorAdj.postExposure.value = -0.35f;
                colorAdj.contrast.value = 10f;
                colorAdj.saturation.value = -12f;

                Vignette vignette = _runtimeProfile.Add<Vignette>(true);
                vignette.color.value = new Color(0.05f, 0.22f, 0.25f, 1f);
                vignette.intensity.value = 0.38f;
                vignette.smoothness.value = 0.45f;

                underwaterVolume.sharedProfile = _runtimeProfile;
            }
        }
    }
}
