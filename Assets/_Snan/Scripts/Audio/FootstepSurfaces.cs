using Snan.Core;
using UnityEngine;

namespace Snan.Audio
{
    /// <summary>
    /// Selects dry stone, wet stone, or wading footstep clips based on water depth and distance traveled.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class FootstepSurfaces : MonoBehaviour
    {
        [SerializeField] private float stepStrideMeters = 1.6f;
        [SerializeField] private float wadeDepthThreshold = 0.05f;
        [SerializeField] private AudioClip[] dryStoneClips = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] wetStoneClips = System.Array.Empty<AudioClip>();
        [SerializeField] private AudioClip[] wadeClips = System.Array.Empty<AudioClip>();
        [SerializeField, Range(0f, 1f)] private float footstepVolume = 0.45f;

        private Vector3 _lastPosition;
        private float _accumulatedDistance;
        private bool _hasLastPosition;
        private float _currentWaterDepth;
        private bool _isNearWater;
        private int _clipCursor;

        /// <summary>
        /// Updates the player's current water depth and shoreline wetness from <c>WadingController</c>.
        /// </summary>
        /// <param name="waterDepth">Water depth above ground in meters.</param>
        /// <param name="nearWater"><c>true</c> if on wet stone near the water's edge.</param>
        public void SetSurfaceState(float waterDepth, bool nearWater)
        {
            _currentWaterDepth = Mathf.Max(0f, waterDepth);
            _isNearWater = nearWater;
        }

        /// <summary>
        /// Assigns footstep clip pools programmatically from editor setup scripts.
        /// </summary>
        public void Configure(AudioClip[] dry, AudioClip[] wet, AudioClip[] wade)
        {
            dryStoneClips = dry ?? System.Array.Empty<AudioClip>();
            wetStoneClips = wet ?? System.Array.Empty<AudioClip>();
            wadeClips = wade ?? System.Array.Empty<AudioClip>();
        }

        /// <summary>
        /// Selects the next clip for the current surface state without allocating memory.
        /// </summary>
        public AudioClip SelectNextClip()
        {
            AudioClip[] pool;
            if (_currentWaterDepth > wadeDepthThreshold && wadeClips.Length > 0)
            {
                pool = wadeClips;
            }
            else if ((_isNearWater || _currentWaterDepth > 0.005f) && wetStoneClips.Length > 0)
            {
                pool = wetStoneClips;
            }
            else
            {
                pool = dryStoneClips;
            }

            if (pool == null || pool.Length == 0)
            {
                return null;
            }

            int idx = _clipCursor % pool.Length;
            _clipCursor++;
            return pool[idx];
        }

        private void Update()
        {
            Vector3 pos = transform.position;
            if (!_hasLastPosition)
            {
                _lastPosition = pos;
                _hasLastPosition = true;
                return;
            }

            float dx = pos.x - _lastPosition.x;
            float dz = pos.z - _lastPosition.z;
            float delta = Mathf.Sqrt(dx * dx + dz * dz);
            _lastPosition = pos;

            if (delta < 0.0005f || delta > 3.0f)
            {
                return;
            }

            _accumulatedDistance += delta;
            if (_accumulatedDistance >= stepStrideMeters)
            {
                _accumulatedDistance -= stepStrideMeters;
                PlayStep();
            }
        }

        private void PlayStep()
        {
            AudioClip clip = SelectNextClip();
            if (clip != null && Services.TryGet(out IAudioService audio))
            {
                audio.PlaySfx(clip, transform.position, footstepVolume);
            }

            if (_currentWaterDepth > wadeDepthThreshold && Services.TryGet(out IHapticsService haptics))
            {
                haptics.PlayPreset(HapticPreset.Wade);
            }
        }
    }
}
