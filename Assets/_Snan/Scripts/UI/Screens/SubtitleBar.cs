using Snan.Core;
using TMPro;
using UnityEngine;

namespace Snan.UI
{
    /// <summary>
    /// Accessibility-sized subtitle bar bound to <see cref="SubtitleChanged"/> events and <see cref="ISettingsService"/>.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class SubtitleBar : ScreenBase
    {
        [SerializeField] private LocalizedText subtitleLocalizedText;
        [SerializeField] private TMP_Text subtitleTmp;
        [SerializeField] private float smallFontSize = 20f;
        [SerializeField] private float mediumFontSize = 26f;
        [SerializeField] private float largeFontSize = 34f;

        private string _activeKey = string.Empty;
        private bool _hasActiveSubtitle;

        /// <inheritdoc />
        public override bool BlocksGameplay => false;

        private void OnEnable()
        {
            EventBus.Subscribe<SubtitleChanged>(OnSubtitleChanged);
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            ApplySubtitleSettings();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SubtitleChanged>(OnSubtitleChanged);
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
        }

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(ThemeSO uiTheme, CanvasGroup group, LocalizedText locText, TMP_Text tmp)
        {
            ConfigureBase(uiTheme, group, null);
            subtitleLocalizedText = locText;
            subtitleTmp = tmp;
            Hide(instant: true);
        }

        private void OnSubtitleChanged(SubtitleChanged evt)
        {
            ApplySubtitleEvent(evt);
        }

        /// <summary>
        /// Applies a <see cref="SubtitleChanged"/> event even when this overlay was previously deactivated via <see cref="ScreenBase.Hide"/>.
        /// </summary>
        public void ApplySubtitleEvent(SubtitleChanged evt)
        {
            _hasActiveSubtitle = evt.Visible && !string.IsNullOrEmpty(evt.Key);
            _activeKey = evt.Key ?? string.Empty;

            if (_hasActiveSubtitle && subtitleLocalizedText != null)
            {
                subtitleLocalizedText.SetKey(_activeKey);
            }

            ApplySubtitleSettings();
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (string.Equals(evt.Key, "subtitlesEnabled", System.StringComparison.Ordinal) ||
                string.Equals(evt.Key, "subtitleSize", System.StringComparison.Ordinal) ||
                string.Equals(evt.Key, "all", System.StringComparison.Ordinal))
            {
                ApplySubtitleSettings();
            }
        }

        public void ApplySubtitleSettings()
        {
            bool enabled = !Services.TryGet(out ISettingsService settings) || settings.SubtitlesEnabled;
            SubtitleSize size = settings != null ? settings.SubtitleSize : SubtitleSize.Medium;

            if (subtitleTmp != null)
            {
                switch (size)
                {
                    case SubtitleSize.Small:
                        subtitleTmp.fontSize = smallFontSize;
                        break;
                    case SubtitleSize.Large:
                        subtitleTmp.fontSize = largeFontSize;
                        break;
                    default:
                        subtitleTmp.fontSize = mediumFontSize;
                        break;
                }
            }

            if (_hasActiveSubtitle && enabled)
            {
                if (!IsVisible)
                {
                    Show();
                }
            }
            else if (IsVisible)
            {
                Hide();
            }
        }
    }
}
