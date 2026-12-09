using Snan.Core;
using UnityEngine;

namespace Snan.Water
{
    /// <summary>
    /// Camera-parented droplet overlay quad (~0.15 m ahead) that appears upon emerging from water
    /// and fades smoothly over 4 seconds. Works identically on flat screen and VR.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class LensDroplets : MonoBehaviour
    {
        private static readonly int ColorId = Shader.PropertyToID("_Color");

        [SerializeField] private MeshRenderer dropletRenderer;
        [SerializeField] private float fadeDurationSeconds = 4.0f;
        [SerializeField] private Color dropletTint = new Color(0.90f, 0.97f, 1.0f, 0.85f);

        private MaterialPropertyBlock _mpb;
        private float _remainingSeconds;
        private float _activeDuration = 4.0f;
        private bool _wasSubmerged;

        /// <summary>Gets the current normalized droplet alpha in [0, 1].</summary>
        public float CurrentAlpha => _activeDuration > 0.001f ? Mathf.Clamp01(_remainingSeconds / _activeDuration) : 0f;

        private void Awake()
        {
            _mpb = new MaterialPropertyBlock();
            if (dropletRenderer == null)
            {
                dropletRenderer = GetComponent<MeshRenderer>();
            }

            ApplyAlpha(0f);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SubmergedChanged>(OnSubmergedChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SubmergedChanged>(OnSubmergedChanged);
            _remainingSeconds = 0f;
            _wasSubmerged = false;
            ApplyAlpha(0f);
        }

        /// <summary>
        /// Assigns the overlay renderer programmatically.
        /// </summary>
        public void Configure(MeshRenderer rend)
        {
            dropletRenderer = rend;
            ApplyAlpha(0f);
        }

        /// <summary>
        /// Triggers the droplet overlay manually (e.g., on emerge or touch-water-to-head).
        /// </summary>
        /// <param name="duration">Fade-out duration in seconds.</param>
        public void TriggerDroplets(float duration = -1f)
        {
            _activeDuration = duration > 0f ? duration : Mathf.Max(0.5f, fadeDurationSeconds);
            _remainingSeconds = _activeDuration;
            ApplyAlpha(1f);
        }

        private void Update()
        {
            if (_remainingSeconds <= 0f)
            {
                return;
            }

            _remainingSeconds -= Time.deltaTime;
            if (_remainingSeconds <= 0f)
            {
                _remainingSeconds = 0f;
                ApplyAlpha(0f);
                return;
            }

            float normalized = Mathf.Clamp01(_remainingSeconds / _activeDuration);
            ApplyAlpha(normalized);
        }

        private void OnSubmergedChanged(SubmergedChanged evt)
        {
            if (evt.IsSubmerged)
            {
                _wasSubmerged = true;
                _remainingSeconds = 0f;
                ApplyAlpha(0f);
            }
            else if (_wasSubmerged)
            {
                _wasSubmerged = false;
                TriggerDroplets(fadeDurationSeconds);
            }
        }

        private void ApplyAlpha(float normalized)
        {
            if (dropletRenderer == null)
            {
                return;
            }

            if (_mpb == null)
            {
                _mpb = new MaterialPropertyBlock();
            }

            bool visible = normalized > 0.002f;
            dropletRenderer.enabled = visible;
            if (visible)
            {
                Color c = dropletTint;
                c.a = dropletTint.a * normalized;
                _mpb.SetColor(ColorId, c);
                dropletRenderer.SetPropertyBlock(_mpb);
            }
        }
    }
}
