using System;
using Snan.Core;
using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Floating diya / flower offering that bobs atop an <see cref="IWaterSurface"/>,
    /// drifts downstream along <see cref="IWaterSurface.GetFlow"/> using the zero-allocation
    /// <see cref="WaterZone"/> registry, flickers an optional shadowless <see cref="Light"/>,
    /// and returns cleanly to its pool upon leaving water bounds or exceeding <see cref="MaxLifetime"/>.
    /// </summary>
    public sealed class FloatingOffering : MonoBehaviour
    {
        [Header("Buoyancy & Drift")]
        [SerializeField, Min(0f)] private float waveFreq = 2.2f;
        [SerializeField, Min(0f)] private float waveAmp = 0.015f;
        [SerializeField] private float surfaceOffsetY = 0.015f;
        [SerializeField] private float phase;
        [SerializeField, Min(0f)] private float flowMultiplier = 1.0f;
        [SerializeField, Min(0f)] private float maxLifetime = 45f;
        [SerializeField, Min(0f)] private float bobTiltDegrees = 3.0f;
        [SerializeField] private bool launchOnStart;

        [Header("Flame Flicker (Shadows Forced None)")]
        [SerializeField] private Light flameLight;
        [SerializeField, Min(0f)] private float baseLightIntensity = 1.4f;
        [SerializeField, Min(0f)] private float flickerAmplitude = 0.32f;
        [SerializeField, Min(0f)] private float flickerSpeed = 6.5f;

        private static int _nextSeed = 1;

        private IWaterSurface _waterSurface;
        private FloatingOfferingPool _ownerPool;
        private Action<FloatingOffering> _releaseCallback;
        private float _age;
        private float _noiseSeed;
        private bool _isLaunched;
        private bool _isPaused;

        /// <summary>Gets whether this offering is currently active and floating.</summary>
        public bool IsLaunched => _isLaunched;

        /// <summary>Gets elapsed active lifetime in seconds.</summary>
        public float Age => _age;

        /// <summary>Gets or sets the maximum active lifetime in seconds (0 = unlimited).</summary>
        public float MaxLifetime
        {
            get => maxLifetime;
            set => maxLifetime = Mathf.Max(0f, value);
        }

        /// <summary>Gets the optional flame <see cref="Light"/> (always forced to <see cref="LightShadows.None"/>).</summary>
        public Light FlameLight => flameLight;

        private void Awake()
        {
            EnsureLightConfigured();
            _noiseSeed = (_nextSeed++ * 0.37f) % 97f;
        }

        private void OnValidate()
        {
            waveFreq = Mathf.Max(0f, waveFreq);
            waveAmp = Mathf.Max(0f, waveAmp);
            flowMultiplier = Mathf.Max(0f, flowMultiplier);
            maxLifetime = Mathf.Max(0f, maxLifetime);
            EnsureLightConfigured();
        }

        private void OnEnable()
        {
            _isPaused = Services.TryGet(out ExperienceStateMachine sm) && sm.IsPaused;
            EnsureLightConfigured();
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            _isPaused = false;
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
        }

        private void Start()
        {
            if (launchOnStart && !_isLaunched)
            {
                Launch(transform.position);
            }
        }

        private void Update()
        {
            Step(Time.deltaTime, Time.time);
        }

        /// <summary>
        /// Programmatically configures buoyancy, flicker, and lifetime settings.
        /// </summary>
        public void Configure(
            Light lightRef = null,
            float intensity = 1.4f,
            float flickerAmp = 0.32f,
            float waveFrequency = 2.2f,
            float waveAmplitude = 0.015f,
            float lifetime = 45f,
            float yOffset = 0.015f,
            float driftMultiplier = 1.0f)
        {
            if (lightRef != null)
            {
                flameLight = lightRef;
            }

            baseLightIntensity = Mathf.Max(0f, intensity);
            flickerAmplitude = Mathf.Max(0f, flickerAmp);
            waveFreq = Mathf.Max(0f, waveFrequency);
            waveAmp = Mathf.Max(0f, waveAmplitude);
            maxLifetime = Mathf.Max(0f, lifetime);
            surfaceOffsetY = yOffset;
            flowMultiplier = Mathf.Max(0f, driftMultiplier);
            EnsureLightConfigured();
        }

        /// <summary>
        /// Associates this offering with its owning <see cref="FloatingOfferingPool"/>.
        /// </summary>
        public void SetPool(FloatingOfferingPool pool)
        {
            _ownerPool = pool;
        }

        /// <summary>
        /// Sets an optional custom release callback invoked when this offering finishes or leaves water bounds.
        /// </summary>
        public void SetReleaseCallback(Action<FloatingOffering> onRelease)
        {
            _releaseCallback = onRelease;
        }

        /// <summary>
        /// Places and launches this offering onto <paramref name="surface"/> (or auto-resolves from <see cref="WaterZone"/>).
        /// </summary>
        public void Launch(Vector3 worldPos, IWaterSurface surface = null, float? customPhase = null)
        {
            EnsureLightConfigured();
            if (customPhase.HasValue)
            {
                phase = customPhase.Value;
            }
            else if (Mathf.Approximately(phase, 0f))
            {
                phase = (_noiseSeed * 1.7f) % (Mathf.PI * 2f);
            }

            _waterSurface = surface;
            if (_waterSurface == null && WaterZone.TryFindColumnAt(worldPos, out WaterZone zone))
            {
                _waterSurface = zone;
            }

            _age = 0f;
            _isLaunched = true;
            _isPaused = Services.TryGet(out ExperienceStateMachine sm) && sm.IsPaused;

            float y = _waterSurface != null
                ? _waterSurface.GetHeight(worldPos) + surfaceOffsetY + Mathf.Sin(Time.time * waveFreq + phase) * waveAmp
                : worldPos.y + surfaceOffsetY;

            transform.position = new Vector3(worldPos.x, y, worldPos.z);
            gameObject.SetActive(true);
        }

        /// <summary>
        /// Deactivates the offering and returns it to its <see cref="FloatingOfferingPool"/> if pooled.
        /// </summary>
        public void Release()
        {
            if (!_isLaunched && !gameObject.activeSelf)
            {
                return;
            }

            _isLaunched = false;
            if (_ownerPool != null)
            {
                _ownerPool.Release(this);
            }
            else if (_releaseCallback != null)
            {
                _releaseCallback.Invoke(this);
            }
            else
            {
                gameObject.SetActive(false);
            }
        }

        internal void ResetStateForPool()
        {
            _isLaunched = false;
            _age = 0f;
            _isPaused = false;
            gameObject.SetActive(false);
        }

        /// <summary>
        /// Advances buoyancy, downstream flow drift, light flicker, and bounds/lifetime checks (zero allocations).
        /// </summary>
        public void Step(float deltaTime, float currentTime)
        {
            if (!_isLaunched || _isPaused || deltaTime < 0f)
            {
                return;
            }

            _age += deltaTime;
            if (maxLifetime > 0f && _age >= maxLifetime)
            {
                Release();
                return;
            }

            Vector3 pos = transform.position;
            if (!TryResolveActiveWaterSurface(pos, out IWaterSurface surface))
            {
                Release();
                return;
            }

            Vector2 flow = surface.GetFlow(pos) * flowMultiplier;
            pos.x += flow.x * deltaTime;
            pos.z += flow.y * deltaTime;

            if (!IsInsideSurface(surface, pos))
            {
                if (WaterZone.TryFindColumnAt(pos, out WaterZone nextZone))
                {
                    _waterSurface = nextZone;
                    surface = nextZone;
                }
                else
                {
                    Release();
                    return;
                }
            }

            float waterHeight = surface.GetHeight(pos);
            pos.y = waterHeight + surfaceOffsetY + Mathf.Sin(currentTime * waveFreq + phase) * waveAmp;
            transform.position = pos;

            if (bobTiltDegrees > 0.001f)
            {
                float pitch = Mathf.Sin(currentTime * waveFreq * 0.9f + phase) * bobTiltDegrees;
                float roll = Mathf.Cos(currentTime * waveFreq * 0.7f + phase) * bobTiltDegrees * 0.75f;
                Vector3 euler = transform.eulerAngles;
                transform.rotation = Quaternion.Euler(pitch, euler.y, roll);
            }

            UpdateFlicker(currentTime);
        }

        private bool TryResolveActiveWaterSurface(Vector3 pos, out IWaterSurface surface)
        {
            if (_waterSurface == null)
            {
                if (WaterZone.TryFindColumnAt(pos, out WaterZone found))
                {
                    _waterSurface = found;
                }
            }

            if (_waterSurface == null)
            {
                surface = null;
                return false;
            }

            if (_waterSurface is WaterZone wz)
            {
                if (wz == null || !wz.isActiveAndEnabled)
                {
                    if (WaterZone.TryFindColumnAt(pos, out WaterZone replacement))
                    {
                        _waterSurface = replacement;
                    }
                    else
                    {
                        surface = null;
                        return false;
                    }
                }
                else if (!wz.ContainsXZ(pos))
                {
                    if (WaterZone.TryFindColumnAt(pos, out WaterZone nextZone))
                    {
                        _waterSurface = nextZone;
                    }
                    else
                    {
                        surface = null;
                        return false;
                    }
                }
            }
            else if (!IsInsideSurface(_waterSurface, pos))
            {
                surface = null;
                return false;
            }

            surface = _waterSurface;
            return surface != null;
        }

        private static bool IsInsideSurface(IWaterSurface surface, Vector3 pos)
        {
            if (surface is WaterZone wz)
            {
                return wz != null && wz.isActiveAndEnabled && wz.ContainsXZ(pos);
            }

            Vector3 surfaceSample = new Vector3(pos.x, surface.GetHeight(pos), pos.z);
            return surface.Contains(surfaceSample);
        }

        private void UpdateFlicker(float currentTime)
        {
            if (flameLight == null)
            {
                return;
            }

            float noise = Mathf.PerlinNoise(_noiseSeed, currentTime * flickerSpeed);
            float offset = (noise - 0.5f) * 2f * flickerAmplitude;
            flameLight.intensity = Mathf.Max(0.05f, baseLightIntensity + offset);
        }

        private void EnsureLightConfigured()
        {
            if (flameLight == null)
            {
                flameLight = GetComponentInChildren<Light>(true);
            }

            if (flameLight != null && flameLight.shadows != LightShadows.None)
            {
                flameLight.shadows = LightShadows.None;
            }
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isPaused = evt.Paused;
        }
    }
}
