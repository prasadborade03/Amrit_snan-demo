using Snan.Core;
using UnityEngine;

namespace Snan.Audio
{
    /// <summary>
    /// Tracks the currently active VO subtitle line and notifies UI via <see cref="SubtitleChanged"/>.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class SubtitleSource : MonoBehaviour
    {
        private string _activeKey = string.Empty;
        private float _remainingSeconds;
        private bool _isActive;

        /// <summary>Gets whether a subtitle is currently active.</summary>
        public bool IsActive => _isActive;

        /// <summary>Gets the active localization key.</summary>
        public string ActiveKey => _activeKey;

        /// <summary>
        /// Displays a localized subtitle for <paramref name="durationSeconds"/>.
        /// </summary>
        /// <param name="key">Localization key.</param>
        /// <param name="durationSeconds">Duration in seconds (&lt;= 0 means stay until cleared).</param>
        public void ShowSubtitle(string key, float durationSeconds)
        {
            if (string.IsNullOrEmpty(key))
            {
                ClearSubtitle();
                return;
            }

            _activeKey = key;
            _remainingSeconds = durationSeconds;
            _isActive = true;
            EventBus.Publish(new SubtitleChanged(true, _activeKey, durationSeconds));
        }

        /// <summary>
        /// Clears the currently displayed subtitle immediately.
        /// </summary>
        public void ClearSubtitle()
        {
            if (!_isActive)
            {
                return;
            }

            _isActive = false;
            _activeKey = string.Empty;
            _remainingSeconds = 0f;
            EventBus.Publish(new SubtitleChanged(false, string.Empty, 0f));
        }

        private void Update()
        {
            if (!_isActive || _remainingSeconds <= 0f)
            {
                return;
            }

            _remainingSeconds -= Time.unscaledDeltaTime;
            if (_remainingSeconds <= 0f)
            {
                ClearSubtitle();
            }
        }
    }
}
