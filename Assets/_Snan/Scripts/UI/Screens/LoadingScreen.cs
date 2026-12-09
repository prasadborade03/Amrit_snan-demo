using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Saffron/lotus loading screen with <c>ReduceMotion</c>-aware rosette rotation and progress readout.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class LoadingScreen : ScreenBase
    {
        [SerializeField] private RectTransform lotusTransform;
        [SerializeField] private Image progressFillImage;
        [SerializeField] private TMP_Text progressText;
        [SerializeField] private float rotationSpeedDegreesPerSec = 45f;

        private int _lastPercent = -1;

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(RectTransform lotus, Image fillImg, TMP_Text pctTmp)
        {
            lotusTransform = lotus;
            progressFillImage = fillImg;
            progressText = pctTmp;
            SetProgress(0f);
        }

        /// <summary>Updates loading progress [0, 1].</summary>
        public void SetProgress(float normalized)
        {
            float clamped = Mathf.Clamp01(normalized);
            if (progressFillImage != null)
            {
                progressFillImage.fillAmount = clamped;
            }

            int pct = Mathf.RoundToInt(clamped * 100f);
            if (progressText != null && pct != _lastPercent)
            {
                _lastPercent = pct;
                progressText.text = pct + "%";
            }
        }

        /// <inheritdoc />
        protected override void Update()
        {
            base.Update();
            if (!IsVisible || lotusTransform == null)
            {
                return;
            }

            bool reduceMotion = Services.TryGet(out ISettingsService settings) && settings.ReduceMotion;
            if (!reduceMotion)
            {
                lotusTransform.Rotate(0f, 0f, -rotationSpeedDegreesPerSec * Time.unscaledDeltaTime);
            }
        }
    }
}
