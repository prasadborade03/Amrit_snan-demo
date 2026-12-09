using Snan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Global full-screen fade overlay for scene transitions and VR blink-dip comfort fades.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class FadeCanvas : MonoBehaviour
    {
        [SerializeField] private CanvasGroup canvasGroup;
        [SerializeField] private Image fadeImage;

        private bool _isFading;
        private float _elapsed;
        private float _duration;
        private float _startAlpha;
        private float _targetAlpha;

        /// <summary>Current normalized fade opacity in [0, 1].</summary>
        public float CurrentAlpha => canvasGroup != null ? canvasGroup.alpha : 0f;

        private void Awake()
        {
            if (canvasGroup == null) canvasGroup = GetComponent<CanvasGroup>();
            if (fadeImage == null) fadeImage = GetComponentInChildren<Image>(true);
            SetAlphaImmediate(0f);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<ScreenFadeRequested>(OnFadeRequested);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<ScreenFadeRequested>(OnFadeRequested);
        }

        /// <summary>
        /// Wires serialized references from editor setup builders.
        /// </summary>
        public void Configure(CanvasGroup group, Image img)
        {
            canvasGroup = group;
            fadeImage = img;
            SetAlphaImmediate(0f);
        }

        /// <summary>
        /// Fades the overlay to <paramref name="targetAlpha"/> over <paramref name="duration"/> seconds.
        /// </summary>
        public void FadeTo(float targetAlpha, float duration, Color? tint = null)
        {
            if (fadeImage != null && tint.HasValue)
            {
                fadeImage.color = tint.Value;
            }

            float clampedTarget = Mathf.Clamp01(targetAlpha);
            if (duration <= 0.001f)
            {
                _isFading = false;
                SetAlphaImmediate(clampedTarget);
                return;
            }

            _isFading = true;
            _elapsed = 0f;
            _duration = duration;
            _startAlpha = CurrentAlpha;
            _targetAlpha = clampedTarget;
            if (canvasGroup != null)
            {
                canvasGroup.blocksRaycasts = clampedTarget > 0.01f;
            }
        }

        private void Update()
        {
            if (!_isFading || canvasGroup == null)
            {
                return;
            }

            _elapsed += Time.unscaledDeltaTime;
            float t = Mathf.Clamp01(_elapsed / Mathf.Max(0.001f, _duration));
            float inv = 1f - t;
            float easeOut = 1f - inv * inv * inv;
            float alpha = Mathf.Lerp(_startAlpha, _targetAlpha, easeOut);
            canvasGroup.alpha = alpha;

            if (t >= 1f)
            {
                _isFading = false;
                SetAlphaImmediate(_targetAlpha);
            }
        }

        private void OnFadeRequested(ScreenFadeRequested evt)
        {
            FadeTo(evt.TargetAlpha, evt.DurationSeconds, evt.TintColor);
        }

        private void SetAlphaImmediate(float alpha)
        {
            if (canvasGroup != null)
            {
                canvasGroup.alpha = alpha;
                canvasGroup.interactable = false;
                canvasGroup.blocksRaycasts = alpha > 0.01f;
            }
        }
    }
}
