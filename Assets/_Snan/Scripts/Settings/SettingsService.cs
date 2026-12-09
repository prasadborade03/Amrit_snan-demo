using System;
using Snan.Core;
using Snan.Platform;
using UnityEngine;

namespace Snan.Settings
{
    /// <summary>
    /// Manages loading, mutating, clamping, persisting, and broadcasting user settings.
    /// </summary>
    public sealed class SettingsService : ISettingsService
    {
        private readonly SettingsModel _model;
        private readonly bool _usePersistence;

        /// <summary>
        /// Gets the underlying serializable <see cref="SettingsModel"/>.
        /// </summary>
        public SettingsModel Model => _model;

        /// <summary>
        /// Initializes a <see cref="SettingsService"/> backed by <see cref="SaveSystem"/>.
        /// </summary>
        public SettingsService() : this(usePersistence: true, initialModel: null)
        {
        }

        /// <summary>
        /// Initializes a <see cref="SettingsService"/> with optional persistence bypass (for unit tests).
        /// </summary>
        /// <param name="usePersistence">Whether to read/write <see cref="SaveSystem"/>.</param>
        /// <param name="initialModel">Optional seed model when persistence is disabled.</param>
        public SettingsService(bool usePersistence, SettingsModel initialModel = null)
        {
            _usePersistence = usePersistence;
            if (usePersistence)
            {
                _model = SaveSystem.Load<SettingsModel>(Migrate);
            }
            else
            {
                _model = initialModel ?? new SettingsModel();
            }

            _model.Clamp();

            if (!_model.hasLanguageSelection)
            {
                string browserCode = PlatformInfo.GetBrowserLanguageCode();
                if (LanguageIdExtensions.TryParseCode(browserCode, out LanguageId detected))
                {
                    _model.language = detected;
                }
            }
        }

        /// <inheritdoc />
        public LanguageId Language
        {
            get => _model.language;
            set
            {
                if (_model.language != value || !_model.hasLanguageSelection)
                {
                    _model.language = value;
                    _model.hasLanguageSelection = true;
                    Apply("language");
                }
            }
        }

        /// <inheritdoc />
        public bool HasLanguageSelection
        {
            get => _model.hasLanguageSelection;
            set => _model.hasLanguageSelection = value;
        }

        /// <inheritdoc />
        public float MasterVolume
        {
            get => _model.masterVolume;
            set { _model.masterVolume = Mathf.Clamp01(value); Apply("masterVolume"); }
        }

        /// <inheritdoc />
        public float MusicVolume
        {
            get => _model.musicVolume;
            set { _model.musicVolume = Mathf.Clamp01(value); Apply("musicVolume"); }
        }

        /// <inheritdoc />
        public float AmbienceVolume
        {
            get => _model.ambienceVolume;
            set { _model.ambienceVolume = Mathf.Clamp01(value); Apply("ambienceVolume"); }
        }

        /// <inheritdoc />
        public float VoiceVolume
        {
            get => _model.voiceVolume;
            set { _model.voiceVolume = Mathf.Clamp01(value); Apply("voiceVolume"); }
        }

        /// <inheritdoc />
        public float SfxVolume
        {
            get => _model.sfxVolume;
            set { _model.sfxVolume = Mathf.Clamp01(value); Apply("sfxVolume"); }
        }

        /// <inheritdoc />
        public bool MuteWhenUnfocused
        {
            get => _model.muteWhenUnfocused;
            set { _model.muteWhenUnfocused = value; Apply("muteWhenUnfocused"); }
        }

        /// <inheritdoc />
        public bool SubtitlesEnabled
        {
            get => _model.subtitlesEnabled;
            set { _model.subtitlesEnabled = value; Apply("subtitlesEnabled"); }
        }

        /// <inheritdoc />
        public SubtitleSize SubtitleSize
        {
            get => _model.subtitleSize;
            set { _model.subtitleSize = value; Apply("subtitleSize"); }
        }

        /// <inheritdoc />
        public bool ShowDevanagari
        {
            get => _model.showDevanagari;
            set { _model.showDevanagari = value; Apply("showDevanagari"); }
        }

        /// <inheritdoc />
        public bool ShowTransliteration
        {
            get => _model.showTransliteration;
            set { _model.showTransliteration = value; Apply("showTransliteration"); }
        }

        /// <inheritdoc />
        public bool ShowMeaning
        {
            get => _model.showMeaning;
            set { _model.showMeaning = value; Apply("showMeaning"); }
        }

        /// <inheritdoc />
        public QualityPreset QualityPreset
        {
            get => _model.qualityPreset;
            set { _model.qualityPreset = value; Apply("qualityPreset"); }
        }

        /// <inheritdoc />
        public bool HasQualityOverride
        {
            get => _model.hasQualityOverride;
            set => _model.hasQualityOverride = value;
        }

        /// <inheritdoc />
        public float RenderScale
        {
            get => _model.renderScale;
            set { _model.renderScale = Mathf.Clamp(value, 0.6f, 1.0f); Apply("renderScale"); }
        }

        /// <inheritdoc />
        public float Fov
        {
            get => _model.fov;
            set { _model.fov = Mathf.Clamp(value, 60.0f, 100.0f); Apply("fov"); }
        }

        /// <inheritdoc />
        public bool ShowFps
        {
            get => _model.showFps;
            set { _model.showFps = value; Apply("showFps"); }
        }

        /// <inheritdoc />
        public float MouseSensitivity
        {
            get => _model.mouseSensitivity;
            set { _model.mouseSensitivity = Mathf.Clamp(value, 0.1f, 5.0f); Apply("mouseSensitivity"); }
        }

        /// <inheritdoc />
        public bool InvertY
        {
            get => _model.invertY;
            set { _model.invertY = value; Apply("invertY"); }
        }

        /// <inheritdoc />
        public bool GamepadRumble
        {
            get => _model.gamepadRumble;
            set { _model.gamepadRumble = value; Apply("gamepadRumble"); }
        }

        /// <inheritdoc />
        public bool HeadBob
        {
            get => _model.headBob;
            set { _model.headBob = value; Apply("headBob"); }
        }

        /// <inheritdoc />
        public bool ReduceMotion
        {
            get => _model.reduceMotion;
            set { _model.reduceMotion = value; Apply("reduceMotion"); }
        }

        /// <inheritdoc />
        public TurnStyle TurnStyle
        {
            get => _model.turnStyle;
            set { _model.turnStyle = value; Apply("turnStyle"); }
        }

        /// <inheritdoc />
        public LocomotionMode Locomotion
        {
            get => _model.locomotion;
            set { _model.locomotion = value; Apply("locomotion"); }
        }

        /// <inheritdoc />
        public bool MoveVignette
        {
            get => _model.moveVignette;
            set { _model.moveVignette = value; Apply("moveVignette"); }
        }

        /// <inheritdoc />
        public DominantHand DominantHand
        {
            get => _model.dominantHand;
            set { _model.dominantHand = value; Apply("dominantHand"); }
        }

        /// <inheritdoc />
        public bool SeatedMode
        {
            get => _model.seatedMode;
            set { _model.seatedMode = value; Apply("seatedMode"); }
        }

        /// <inheritdoc />
        public float HapticsIntensity
        {
            get => _model.hapticsIntensity;
            set { _model.hapticsIntensity = Mathf.Clamp01(value); Apply("hapticsIntensity"); }
        }

        /// <inheritdoc />
        public int DefaultDipCount
        {
            get => _model.defaultDipCount;
            set
            {
                int validated = (value == 3 || value == 5 || value == 7) ? value : 3;
                _model.defaultDipCount = validated;
                Apply("defaultDipCount");
            }
        }

        /// <inheritdoc />
        public TextBackend TextBackend
        {
            get => _model.textBackend;
            set { _model.textBackend = value; Apply("textBackend"); }
        }

        /// <inheritdoc />
        public PlayModePreference PlayModePreference
        {
            get => _model.playModePreference;
            set { _model.playModePreference = value; Apply("playModePreference"); }
        }

        /// <inheritdoc />
        public void Apply(string key)
        {
            _model.Clamp();
            string resolvedKey = string.IsNullOrEmpty(key) ? "all" : key;

            if (string.Equals(resolvedKey, "language", StringComparison.Ordinal) ||
                string.Equals(resolvedKey, "all", StringComparison.Ordinal))
            {
                if (Services.TryGet(out ILocalizationService localization) && localization.Current != _model.language)
                {
                    localization.SetLanguage(_model.language);
                }
            }

            EventBus.Publish(new SettingsChanged(resolvedKey));
        }

        /// <inheritdoc />
        public void ResetToDefaults()
        {
            _model.ResetToDefaults();
            string browserCode = PlatformInfo.GetBrowserLanguageCode();
            if (LanguageIdExtensions.TryParseCode(browserCode, out LanguageId detected))
            {
                _model.language = detected;
            }

            if (_usePersistence)
            {
                SaveSystem.Reset();
                SaveSystem.Save(_model);
            }

            Apply("all");
        }

        /// <inheritdoc />
        public void Save()
        {
            _model.Clamp();
            if (_usePersistence)
            {
                SaveSystem.Save(_model);
            }
        }

        private static SettingsModel Migrate(int savedVersion, SettingsModel loaded)
        {
            if (savedVersion <= 0 || savedVersion < SettingsModel.CurrentVersion)
            {
                loaded.version = SettingsModel.CurrentVersion;
            }

            loaded.Clamp();
            return loaded;
        }
    }
}
