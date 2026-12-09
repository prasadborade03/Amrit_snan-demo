using System;
using Snan.Core;
using Snan.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Tabbed settings screen (Audio, Language, Graphics, Controls, Comfort/VR, Accessibility)
    /// two-way bound to <see cref="ISettingsService"/> with immediate application, persistence, and Reset to Defaults.
    /// </summary>
    public sealed class SettingsScreen : ScreenBase
    {
        [Header("Navigation & Tabs")]
        [SerializeField] private UIManager uiManager;
        [SerializeField] private Button[] tabButtons = Array.Empty<Button>();
        [SerializeField] private GameObject[] tabPages = Array.Empty<GameObject>();
        [SerializeField] private Image[] activeTabMarkers = Array.Empty<Image>();
        [SerializeField] private Button resetDefaultsButton;
        [SerializeField] private Button backButton;

        [Header("Audio Tab")]
        [SerializeField] private Slider masterSlider;
        [SerializeField] private Slider musicSlider;
        [SerializeField] private Slider ambienceSlider;
        [SerializeField] private Slider voiceSlider;
        [SerializeField] private Slider sfxSlider;
        [SerializeField] private Toggle muteUnfocusedToggle;
        [SerializeField] private TMP_Text masterValueText;
        [SerializeField] private TMP_Text musicValueText;
        [SerializeField] private TMP_Text ambienceValueText;
        [SerializeField] private TMP_Text voiceValueText;
        [SerializeField] private TMP_Text sfxValueText;

        [Header("Language Tab")]
        [SerializeField] private Button englishButton;
        [SerializeField] private Button hindiButton;
        [SerializeField] private Button marathiButton;
        [SerializeField] private Toggle prebakedTextToggle;

        [Header("Graphics Tab")]
        [SerializeField] private Button qualityLowButton;
        [SerializeField] private Button qualityMediumButton;
        [SerializeField] private Button qualityHighButton;
        [SerializeField] private TMP_Text qualityCurrentText;
        [SerializeField] private Slider renderScaleSlider;
        [SerializeField] private TMP_Text renderScaleValueText;
        [SerializeField] private Slider fovSlider;
        [SerializeField] private TMP_Text fovValueText;
        [SerializeField] private Toggle showFpsToggle;
        [SerializeField] private Button fullscreenButton;

        [Header("Controls Tab")]
        [SerializeField] private Slider sensitivitySlider;
        [SerializeField] private TMP_Text sensitivityValueText;
        [SerializeField] private Toggle invertYToggle;
        [SerializeField] private Toggle gamepadRumbleToggle;

        [Header("Comfort / VR Tab")]
        [SerializeField] private Toggle headBobToggle;
        [SerializeField] private Toggle reduceMotionToggle;
        [SerializeField] private Toggle snapTurnToggle;
        [SerializeField] private Toggle teleportLocomotionToggle;
        [SerializeField] private Toggle moveVignetteToggle;
        [SerializeField] private Toggle leftHandedToggle;
        [SerializeField] private Toggle seatedModeToggle;
        [SerializeField] private Slider hapticsIntensitySlider;
        [SerializeField] private TMP_Text hapticsValueText;

        [Header("Accessibility Tab")]
        [SerializeField] private Toggle subtitlesToggle;
        [SerializeField] private Button subtitleSmallButton;
        [SerializeField] private Button subtitleMediumButton;
        [SerializeField] private Button subtitleLargeButton;
        [SerializeField] private TMP_Text subtitleSizeValueText;
        [SerializeField] private Toggle showDevanagariToggle;
        [SerializeField] private Toggle showTransliterationToggle;
        [SerializeField] private Toggle showMeaningToggle;
        [SerializeField] private Button dip3Button;
        [SerializeField] private Button dip5Button;
        [SerializeField] private Button dip7Button;
        [SerializeField] private TMP_Text defaultDipValueText;

        private bool _suppressCallbacks;
        private int _activeTab;

        private void Awake()
        {
            BindEvents();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            SyncFromService();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
        }

        /// <summary>
        /// Assigns tab buttons/pages and all bound UI controls from editor builder scripts.
        /// </summary>
        public void ConfigureNavigation(UIManager manager, Button[] tabs, GameObject[] pages, Button resetBtn, Button backBtn)
        {
            uiManager = manager;
            tabButtons = tabs ?? Array.Empty<Button>();
            tabPages = pages ?? Array.Empty<GameObject>();
            resetDefaultsButton = resetBtn;
            backButton = backBtn;
        }

        /// <summary>Assigns Audio tab controls.</summary>
        public void ConfigureAudioTab(
            Slider master, Slider music, Slider ambience, Slider voice, Slider sfx, Toggle muteUnfocused,
            TMP_Text masterVal, TMP_Text musicVal, TMP_Text ambienceVal, TMP_Text voiceVal, TMP_Text sfxVal)
        {
            masterSlider = master;
            musicSlider = music;
            ambienceSlider = ambience;
            voiceSlider = voice;
            sfxSlider = sfx;
            muteUnfocusedToggle = muteUnfocused;
            masterValueText = masterVal;
            musicValueText = musicVal;
            ambienceValueText = ambienceVal;
            voiceValueText = voiceVal;
            sfxValueText = sfxVal;
        }

        /// <summary>Assigns Language tab controls.</summary>
        public void ConfigureLanguageTab(Button enBtn, Button hiBtn, Button mrBtn, Toggle prebakedToggle)
        {
            englishButton = enBtn;
            hindiButton = hiBtn;
            marathiButton = mrBtn;
            prebakedTextToggle = prebakedToggle;
        }

        /// <summary>Assigns Graphics tab controls.</summary>
        public void ConfigureGraphicsTab(
            Button lowBtn, Button medBtn, Button highBtn, TMP_Text currentQuality,
            Slider scaleSlider, TMP_Text scaleVal, Slider fovSl, TMP_Text fovVal, Toggle fpsToggle, Button fullBtn)
        {
            qualityLowButton = lowBtn;
            qualityMediumButton = medBtn;
            qualityHighButton = highBtn;
            qualityCurrentText = currentQuality;
            renderScaleSlider = scaleSlider;
            renderScaleValueText = scaleVal;
            fovSlider = fovSl;
            fovValueText = fovVal;
            showFpsToggle = fpsToggle;
            fullscreenButton = fullBtn;
        }

        /// <summary>Assigns Controls tab controls.</summary>
        public void ConfigureControlsTab(Slider sensSlider, TMP_Text sensVal, Toggle invY, Toggle rumble)
        {
            sensitivitySlider = sensSlider;
            sensitivityValueText = sensVal;
            invertYToggle = invY;
            gamepadRumbleToggle = rumble;
        }

        /// <summary>Assigns Comfort / VR tab controls.</summary>
        public void ConfigureComfortTab(
            Toggle headBob, Toggle reduceMotion, Toggle snapTurn, Toggle teleport,
            Toggle vignette, Toggle leftHand, Toggle seated, Slider haptics, TMP_Text hapticsVal)
        {
            headBobToggle = headBob;
            reduceMotionToggle = reduceMotion;
            snapTurnToggle = snapTurn;
            teleportLocomotionToggle = teleport;
            moveVignetteToggle = vignette;
            leftHandedToggle = leftHand;
            seatedModeToggle = seated;
            hapticsIntensitySlider = haptics;
            hapticsValueText = hapticsVal;
        }

        /// <summary>Assigns Accessibility tab controls.</summary>
        public void ConfigureAccessibilityTab(
            Toggle subtitles, Button subS, Button subM, Button subL, TMP_Text subSizeVal,
            Toggle devanagari, Toggle translit, Toggle meaning,
            Button d3, Button d5, Button d7, TMP_Text dipVal)
        {
            subtitlesToggle = subtitles;
            subtitleSmallButton = subS;
            subtitleMediumButton = subM;
            subtitleLargeButton = subL;
            subtitleSizeValueText = subSizeVal;
            showDevanagariToggle = devanagari;
            showTransliterationToggle = translit;
            showMeaningToggle = meaning;
            dip3Button = d3;
            dip5Button = d5;
            dip7Button = d7;
            defaultDipValueText = dipVal;
        }

        /// <summary>Selects the active settings tab by zero-based index.</summary>
        public void SelectTab(int index)
        {
            _activeTab = Mathf.Clamp(index, 0, Mathf.Max(0, tabPages.Length - 1));
            for (int i = 0; i < tabPages.Length; i++)
            {
                if (tabPages[i] != null)
                {
                    tabPages[i].SetActive(i == _activeTab);
                }
            }

            for (int i = 0; i < activeTabMarkers.Length; i++)
            {
                if (activeTabMarkers[i] != null)
                {
                    activeTabMarkers[i].enabled = i == _activeTab;
                }
            }
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            SelectTab(_activeTab);
            SyncFromService();
        }

        /// <inheritdoc />
        public override bool HandleBack()
        {
            OnBackClicked();
            return true;
        }

        /// <summary>
        /// Refreshes all UI slider, toggle, and label values from <see cref="ISettingsService"/>.
        /// </summary>
        public void SyncFromService()
        {
            if (!Services.TryGet(out ISettingsService s))
            {
                return;
            }

            _suppressCallbacks = true;
            try
            {
                if (masterSlider != null) masterSlider.value = s.MasterVolume;
                if (musicSlider != null) musicSlider.value = s.MusicVolume;
                if (ambienceSlider != null) ambienceSlider.value = s.AmbienceVolume;
                if (voiceSlider != null) voiceSlider.value = s.VoiceVolume;
                if (sfxSlider != null) sfxSlider.value = s.SfxVolume;
                if (muteUnfocusedToggle != null) muteUnfocusedToggle.isOn = s.MuteWhenUnfocused;

                if (prebakedTextToggle != null) prebakedTextToggle.isOn = s.TextBackend == TextBackend.Prebaked;

                if (renderScaleSlider != null) renderScaleSlider.value = s.RenderScale;
                if (fovSlider != null) fovSlider.value = s.Fov;
                if (showFpsToggle != null) showFpsToggle.isOn = s.ShowFps;

                if (sensitivitySlider != null) sensitivitySlider.value = s.MouseSensitivity;
                if (invertYToggle != null) invertYToggle.isOn = s.InvertY;
                if (gamepadRumbleToggle != null) gamepadRumbleToggle.isOn = s.GamepadRumble;

                if (headBobToggle != null) headBobToggle.isOn = s.HeadBob;
                if (reduceMotionToggle != null) reduceMotionToggle.isOn = s.ReduceMotion;
                if (snapTurnToggle != null) snapTurnToggle.isOn = s.TurnStyle == TurnStyle.Snap;
                if (teleportLocomotionToggle != null) teleportLocomotionToggle.isOn = s.Locomotion == LocomotionMode.Teleport;
                if (moveVignetteToggle != null) moveVignetteToggle.isOn = s.MoveVignette;
                if (leftHandedToggle != null) leftHandedToggle.isOn = s.DominantHand == DominantHand.Left;
                if (seatedModeToggle != null) seatedModeToggle.isOn = s.SeatedMode;
                if (hapticsIntensitySlider != null) hapticsIntensitySlider.value = s.HapticsIntensity;

                if (subtitlesToggle != null) subtitlesToggle.isOn = s.SubtitlesEnabled;
                if (showDevanagariToggle != null) showDevanagariToggle.isOn = s.ShowDevanagari;
                if (showTransliterationToggle != null) showTransliterationToggle.isOn = s.ShowTransliteration;
                if (showMeaningToggle != null) showMeaningToggle.isOn = s.ShowMeaning;

                UpdateValueLabels(s);
            }
            finally
            {
                _suppressCallbacks = false;
            }
        }

        private void UpdateValueLabels(ISettingsService s)
        {
            if (masterValueText != null) masterValueText.text = Mathf.RoundToInt(s.MasterVolume * 100f) + "%";
            if (musicValueText != null) musicValueText.text = Mathf.RoundToInt(s.MusicVolume * 100f) + "%";
            if (ambienceValueText != null) ambienceValueText.text = Mathf.RoundToInt(s.AmbienceVolume * 100f) + "%";
            if (voiceValueText != null) voiceValueText.text = Mathf.RoundToInt(s.VoiceVolume * 100f) + "%";
            if (sfxValueText != null) sfxValueText.text = Mathf.RoundToInt(s.SfxVolume * 100f) + "%";
            Services.TryGet(out ILocalizationService l10n);
            if (qualityCurrentText != null)
            {
                string key = "ui.quality." + s.QualityPreset.ToString().ToLowerInvariant();
                qualityCurrentText.text = l10n != null && l10n.HasKey(key) ? l10n.Get(key) : s.QualityPreset.ToString();
            }
            if (renderScaleValueText != null) renderScaleValueText.text = s.RenderScale.ToString("F2");
            if (fovValueText != null) fovValueText.text = Mathf.RoundToInt(s.Fov) + "°";
            if (sensitivityValueText != null) sensitivityValueText.text = s.MouseSensitivity.ToString("F2");
            if (hapticsValueText != null) hapticsValueText.text = Mathf.RoundToInt(s.HapticsIntensity * 100f) + "%";
            if (subtitleSizeValueText != null)
            {
                string sizeKey = "ui.size." + s.SubtitleSize.ToString().ToLowerInvariant();
                subtitleSizeValueText.text = l10n != null && l10n.HasKey(sizeKey) ? l10n.Get(sizeKey) : s.SubtitleSize.ToString();
            }
            if (defaultDipValueText != null) defaultDipValueText.text = s.DefaultDipCount.ToString();
        }

        private void BindEvents()
        {
            for (int i = 0; i < tabButtons.Length; i++)
            {
                int captured = i;
                if (tabButtons[i] != null)
                {
                    tabButtons[i].onClick.AddListener(() => { PlayUiClick(); SelectTab(captured); });
                }
            }

            if (resetDefaultsButton != null) resetDefaultsButton.onClick.AddListener(OnResetDefaultsClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);

            if (masterSlider != null) masterSlider.onValueChanged.AddListener(v => ApplySetting(s => s.MasterVolume = v));
            if (musicSlider != null) musicSlider.onValueChanged.AddListener(v => ApplySetting(s => s.MusicVolume = v));
            if (ambienceSlider != null) ambienceSlider.onValueChanged.AddListener(v => ApplySetting(s => s.AmbienceVolume = v));
            if (voiceSlider != null) voiceSlider.onValueChanged.AddListener(v => ApplySetting(s => s.VoiceVolume = v));
            if (sfxSlider != null) sfxSlider.onValueChanged.AddListener(v => ApplySetting(s => s.SfxVolume = v));
            if (muteUnfocusedToggle != null) muteUnfocusedToggle.onValueChanged.AddListener(v => ApplySetting(s => s.MuteWhenUnfocused = v));

            if (englishButton != null) englishButton.onClick.AddListener(() => ApplySetting(s => s.Language = LanguageId.English));
            if (hindiButton != null) hindiButton.onClick.AddListener(() => ApplySetting(s => s.Language = LanguageId.Hindi));
            if (marathiButton != null) marathiButton.onClick.AddListener(() => ApplySetting(s => s.Language = LanguageId.Marathi));
            if (prebakedTextToggle != null) prebakedTextToggle.onValueChanged.AddListener(v => ApplySetting(s => s.TextBackend = v ? TextBackend.Prebaked : TextBackend.Tmp));

            if (qualityLowButton != null) qualityLowButton.onClick.AddListener(() => SetQuality(QualityPreset.Low));
            if (qualityMediumButton != null) qualityMediumButton.onClick.AddListener(() => SetQuality(QualityPreset.Medium));
            if (qualityHighButton != null) qualityHighButton.onClick.AddListener(() => SetQuality(QualityPreset.High));
            if (renderScaleSlider != null) renderScaleSlider.onValueChanged.AddListener(v => ApplySetting(s => s.RenderScale = v));
            if (fovSlider != null) fovSlider.onValueChanged.AddListener(v => ApplySetting(s => s.Fov = v));
            if (showFpsToggle != null) showFpsToggle.onValueChanged.AddListener(v => ApplySetting(s => s.ShowFps = v));
            if (fullscreenButton != null) fullscreenButton.onClick.AddListener(ToggleFullscreen);

            if (sensitivitySlider != null) sensitivitySlider.onValueChanged.AddListener(v => ApplySetting(s => s.MouseSensitivity = v));
            if (invertYToggle != null) invertYToggle.onValueChanged.AddListener(v => ApplySetting(s => s.InvertY = v));
            if (gamepadRumbleToggle != null) gamepadRumbleToggle.onValueChanged.AddListener(v => ApplySetting(s => s.GamepadRumble = v));

            if (headBobToggle != null) headBobToggle.onValueChanged.AddListener(v => ApplySetting(s => s.HeadBob = v));
            if (reduceMotionToggle != null) reduceMotionToggle.onValueChanged.AddListener(v => ApplySetting(s => s.ReduceMotion = v));
            if (snapTurnToggle != null) snapTurnToggle.onValueChanged.AddListener(v => ApplySetting(s => s.TurnStyle = v ? TurnStyle.Snap : TurnStyle.Smooth));
            if (teleportLocomotionToggle != null) teleportLocomotionToggle.onValueChanged.AddListener(v => ApplySetting(s => s.Locomotion = v ? LocomotionMode.Teleport : LocomotionMode.Smooth));
            if (moveVignetteToggle != null) moveVignetteToggle.onValueChanged.AddListener(v => ApplySetting(s => s.MoveVignette = v));
            if (leftHandedToggle != null) leftHandedToggle.onValueChanged.AddListener(v => ApplySetting(s => s.DominantHand = v ? DominantHand.Left : DominantHand.Right));
            if (seatedModeToggle != null) seatedModeToggle.onValueChanged.AddListener(v => ApplySetting(s => s.SeatedMode = v));
            if (hapticsIntensitySlider != null) hapticsIntensitySlider.onValueChanged.AddListener(v => ApplySetting(s => s.HapticsIntensity = v));

            if (subtitlesToggle != null) subtitlesToggle.onValueChanged.AddListener(v => ApplySetting(s => s.SubtitlesEnabled = v));
            if (subtitleSmallButton != null) subtitleSmallButton.onClick.AddListener(() => ApplySetting(s => s.SubtitleSize = SubtitleSize.Small));
            if (subtitleMediumButton != null) subtitleMediumButton.onClick.AddListener(() => ApplySetting(s => s.SubtitleSize = SubtitleSize.Medium));
            if (subtitleLargeButton != null) subtitleLargeButton.onClick.AddListener(() => ApplySetting(s => s.SubtitleSize = SubtitleSize.Large));
            if (showDevanagariToggle != null) showDevanagariToggle.onValueChanged.AddListener(v => ApplySetting(s => s.ShowDevanagari = v));
            if (showTransliterationToggle != null) showTransliterationToggle.onValueChanged.AddListener(v => ApplySetting(s => s.ShowTransliteration = v));
            if (showMeaningToggle != null) showMeaningToggle.onValueChanged.AddListener(v => ApplySetting(s => s.ShowMeaning = v));
            if (dip3Button != null) dip3Button.onClick.AddListener(() => ApplySetting(s => s.DefaultDipCount = 3));
            if (dip5Button != null) dip5Button.onClick.AddListener(() => ApplySetting(s => s.DefaultDipCount = 5));
            if (dip7Button != null) dip7Button.onClick.AddListener(() => ApplySetting(s => s.DefaultDipCount = 7));
        }

        private void ApplySetting(Action<ISettingsService> mutator)
        {
            if (_suppressCallbacks || !Services.TryGet(out ISettingsService s))
            {
                return;
            }

            mutator(s);
            s.Save();
            UpdateValueLabels(s);
        }

        private void SetQuality(QualityPreset preset)
        {
            PlayUiClick();
            if (_suppressCallbacks || !Services.TryGet(out ISettingsService s))
            {
                return;
            }

            s.HasQualityOverride = true;
            s.QualityPreset = preset;
            s.Save();
            UpdateValueLabels(s);
        }

        private static void ToggleFullscreen()
        {
            PlayUiClick();
            Screen.fullScreen = !Screen.fullScreen;
        }

        private void OnResetDefaultsClicked()
        {
            PlayUiClick();
            if (Services.TryGet(out ISettingsService s))
            {
                s.ResetToDefaults();
                SyncFromService();
            }
        }

        private void OnBackClicked()
        {
            PlayUiClick();
            if (Services.TryGet(out ISettingsService s))
            {
                s.Save();
            }

            uiManager?.PopTopScreen();
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (IsVisible && !_suppressCallbacks)
            {
                SyncFromService();
            }
        }
    }
}
