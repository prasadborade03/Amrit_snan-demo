using System;
using Snan.Core;
using UnityEngine;

namespace Snan.Settings
{
    /// <summary>
    /// Serializable user settings payload persisted as a single JSON blob under <c>snan.settings.v1</c>.
    /// </summary>
    [Serializable]
    public sealed class SettingsModel
    {
        /// <summary>Current schema version for migration support.</summary>
        public const int CurrentVersion = 1;

        /// <summary>Schema version.</summary>
        public int version = CurrentVersion;

        // Language
        /// <summary>Selected language.</summary>
        public LanguageId language = LanguageId.English;
        /// <summary><c>true</c> if the user explicitly chose a language.</summary>
        public bool hasLanguageSelection = false;

        // Audio
        /// <summary>Master volume [0, 1].</summary>
        public float masterVolume = 1.0f;
        /// <summary>Music volume [0, 1].</summary>
        public float musicVolume = 0.6f;
        /// <summary>Ambience volume [0, 1].</summary>
        public float ambienceVolume = 0.8f;
        /// <summary>Narration voice volume [0, 1].</summary>
        public float voiceVolume = 1.0f;
        /// <summary>Sound effects volume [0, 1].</summary>
        public float sfxVolume = 0.8f;
        /// <summary>Mute audio when the application/browser tab loses focus.</summary>
        public bool muteWhenUnfocused = true;

        // Subtitles & Mantra
        /// <summary>Enable narration subtitles.</summary>
        public bool subtitlesEnabled = true;
        /// <summary>Subtitle font size preset.</summary>
        public SubtitleSize subtitleSize = SubtitleSize.Medium;
        /// <summary>Show Devanagari mantra text.</summary>
        public bool showDevanagari = true;
        /// <summary>Show Latin transliteration of mantras.</summary>
        public bool showTransliteration = true;
        /// <summary>Show localized meaning of mantras.</summary>
        public bool showMeaning = true;

        // Graphics
        /// <summary>Graphics quality preset.</summary>
        public QualityPreset qualityPreset = QualityPreset.Medium;
        /// <summary><c>true</c> if the user explicitly chose a quality preset.</summary>
        public bool hasQualityOverride = false;
        /// <summary>URP render scale [0.6, 1.0].</summary>
        public float renderScale = 1.0f;
        /// <summary>Flat-screen camera vertical field of view [60, 100].</summary>
        public float fov = 75.0f;
        /// <summary>Show FPS overlay.</summary>
        public bool showFps = false;

        // Controls & Comfort (Flat)
        /// <summary>Mouse/stick look sensitivity multiplier.</summary>
        public float mouseSensitivity = 1.0f;
        /// <summary>Invert vertical look axis.</summary>
        public bool invertY = false;
        /// <summary>Enable gamepad rumble.</summary>
        public bool gamepadRumble = true;
        /// <summary>Enable walking head bob.</summary>
        public bool headBob = true;
        /// <summary>Reduce motion accessibility flag.</summary>
        public bool reduceMotion = false;

        // VR Comfort
        /// <summary>XR turn style.</summary>
        public TurnStyle turnStyle = TurnStyle.Snap;
        /// <summary>XR locomotion mode.</summary>
        public LocomotionMode locomotion = LocomotionMode.Smooth;
        /// <summary>Enable XR locomotion vignette.</summary>
        public bool moveVignette = true;
        /// <summary>Dominant XR controller hand.</summary>
        public DominantHand dominantHand = DominantHand.Right;
        /// <summary>Seated mode height offset.</summary>
        public bool seatedMode = false;
        /// <summary>Haptics intensity [0, 1].</summary>
        public float hapticsIntensity = 0.7f;

        // Ritual & Text Rendering
        /// <summary>Default dip count (3, 5, or 7).</summary>
        public int defaultDipCount = 3;
        /// <summary>Active localized text renderer backend.</summary>
        public TextBackend textBackend = TextBackend.Tmp;
        /// <summary>Preferred play mode (Flat or VR) selected from Main Menu.</summary>
        public PlayModePreference playModePreference = PlayModePreference.Flat;

        /// <summary>
        /// Resets every field to its documented factory default.
        /// </summary>
        public void ResetToDefaults()
        {
            version = CurrentVersion;
            language = LanguageId.English;
            hasLanguageSelection = false;

            masterVolume = 1.0f;
            musicVolume = 0.6f;
            ambienceVolume = 0.8f;
            voiceVolume = 1.0f;
            sfxVolume = 0.8f;
            muteWhenUnfocused = true;

            subtitlesEnabled = true;
            subtitleSize = SubtitleSize.Medium;
            showDevanagari = true;
            showTransliteration = true;
            showMeaning = true;

            qualityPreset = QualityPreset.Medium;
            hasQualityOverride = false;
            renderScale = 1.0f;
            fov = 75.0f;
            showFps = false;

            mouseSensitivity = 1.0f;
            invertY = false;
            gamepadRumble = true;
            headBob = true;
            reduceMotion = false;

            turnStyle = TurnStyle.Snap;
            locomotion = LocomotionMode.Smooth;
            moveVignette = true;
            dominantHand = DominantHand.Right;
            seatedMode = false;
            hapticsIntensity = 0.7f;

            defaultDipCount = 3;
            textBackend = TextBackend.Tmp;
            playModePreference = PlayModePreference.Flat;
        }

        /// <summary>
        /// Clamps numeric and discrete fields into valid domain ranges.
        /// </summary>
        public void Clamp()
        {
            version = CurrentVersion;
            masterVolume = Mathf.Clamp01(masterVolume);
            musicVolume = Mathf.Clamp01(musicVolume);
            ambienceVolume = Mathf.Clamp01(ambienceVolume);
            voiceVolume = Mathf.Clamp01(voiceVolume);
            sfxVolume = Mathf.Clamp01(sfxVolume);

            renderScale = Mathf.Clamp(renderScale, 0.6f, 1.0f);
            fov = Mathf.Clamp(fov, 60.0f, 100.0f);
            mouseSensitivity = Mathf.Clamp(mouseSensitivity, 0.1f, 5.0f);
            hapticsIntensity = Mathf.Clamp01(hapticsIntensity);

            if (defaultDipCount != 3 && defaultDipCount != 5 && defaultDipCount != 7)
            {
                defaultDipCount = 3;
            }
        }
    }
}
