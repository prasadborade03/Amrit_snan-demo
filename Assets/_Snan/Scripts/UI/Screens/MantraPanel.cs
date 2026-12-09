using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Displays the three mantra tiers (Devanagari, transliteration, localized meaning) bound to user visibility settings,
    /// with Recite, Mantra Music play/pause toggle, and Skip/Close controls.
    /// </summary>
    public sealed class MantraPanel : ScreenBase
    {
        /// <summary>Default provisional Snan mantra Devanagari text (Master Doc §9.2).</summary>
        public const string DefaultDevanagari = "गङ्गे च यमुने चैव गोदावरि सरस्वति । नर्मदे सिन्धु कावेरि जलेऽस्मिन् सन्निधिं कुरु ॥";
        /// <summary>Default provisional Snan mantra transliteration.</summary>
        public const string DefaultTransliteration = "Gange cha Yamune chaiva Godavari Sarasvati,\nNarmade Sindhu Kaveri jale 'smin sannidhim kuru";

        [SerializeField] private UIManager uiManager;
        [SerializeField] private TMP_Text devanagariText;
        [SerializeField] private TMP_Text transliterationText;
        [SerializeField] private LocalizedText meaningLocalizedText;
        [SerializeField] private Button reciteButton;
        [SerializeField] private Button mantraMusicButton;
        [SerializeField] private LocalizedText mantraMusicButtonLabel;
        [SerializeField] private Button skipButton;
        [SerializeField] private AudioClip mantraMusicClip;

        private string _meaningKey = "mantra.snan.meaning";
        private AudioSource _fallbackMusicSource;
        private bool _fallbackPaused;

        /// <summary>Gets whether the Mantra Music toggle is currently playing audio.</summary>
        public bool IsMantraMusicPlaying
        {
            get
            {
                if (Services.TryGet(out IMantraService mantraService))
                {
                    return mantraService.IsMusicPlaying;
                }

                return _fallbackMusicSource != null && _fallbackMusicSource.isPlaying;
            }
        }

        private void Awake()
        {
            if (reciteButton != null) reciteButton.onClick.AddListener(OnReciteClicked);
            if (mantraMusicButton != null) mantraMusicButton.onClick.AddListener(OnMantraMusicClicked);
            if (skipButton != null) skipButton.onClick.AddListener(OnSkipClicked);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<MantraChanged>(OnMantraChanged);
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Subscribe<MantraMusicStateChanged>(OnMantraMusicStateChanged);
            ApplyTierVisibility();
            RefreshMusicButtonLabel(IsMantraMusicPlaying);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MantraChanged>(OnMantraChanged);
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Unsubscribe<MantraMusicStateChanged>(OnMantraMusicStateChanged);
        }

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(
            UIManager manager,
            TMP_Text devanagari,
            TMP_Text transliteration,
            LocalizedText meaningLoc,
            Button reciteBtn,
            Button skipBtn,
            Button musicBtn = null,
            LocalizedText musicLabel = null,
            AudioClip musicClip = null)
        {
            uiManager = manager;
            devanagariText = devanagari;
            transliterationText = transliteration;
            meaningLocalizedText = meaningLoc;
            reciteButton = reciteBtn;
            skipButton = skipBtn;
            if (musicBtn != null) mantraMusicButton = musicBtn;
            if (musicLabel != null) mantraMusicButtonLabel = musicLabel;
            if (musicClip != null) mantraMusicClip = musicClip;

            SetMantraContent(DefaultDevanagari, DefaultTransliteration, _meaningKey);
            RefreshMusicButtonLabel(IsMantraMusicPlaying);
        }

        /// <summary>
        /// Updates the displayed mantra text tiers.
        /// </summary>
        public void SetMantraContent(string devanagari, string transliteration, string meaningKey)
        {
            if (devanagariText != null) devanagariText.text = devanagari ?? DefaultDevanagari;
            if (transliterationText != null) transliterationText.text = transliteration ?? DefaultTransliteration;
            _meaningKey = string.IsNullOrEmpty(meaningKey) ? "mantra.snan.meaning" : meaningKey;
            meaningLocalizedText?.SetKey(_meaningKey);
            ApplyTierVisibility();
        }

        /// <summary>
        /// Toggles Mantra Music play/pause directly (callable by UI button or tests).
        /// </summary>
        public void ToggleMantraMusic()
        {
            OnMantraMusicClicked();
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            ApplyTierVisibility();
            meaningLocalizedText?.Refresh();
            RefreshMusicButtonLabel(IsMantraMusicPlaying);
        }

        private void ApplyTierVisibility()
        {
            bool showDev = true;
            bool showTrans = true;
            bool showMean = true;
            if (Services.TryGet(out ISettingsService settings))
            {
                showDev = settings.ShowDevanagari;
                showTrans = settings.ShowTransliteration;
                showMean = settings.ShowMeaning;
            }

            if (devanagariText != null) devanagariText.gameObject.SetActive(showDev);
            if (transliterationText != null) transliterationText.gameObject.SetActive(showTrans);
            if (meaningLocalizedText != null) meaningLocalizedText.gameObject.SetActive(showMean);
        }

        private void OnMantraChanged(MantraChanged evt)
        {
            SetMantraContent(evt.Devanagari, evt.Transliteration, evt.MeaningKey);
            if (evt.Visible)
            {
                Show();
            }
            else
            {
                Hide();
            }
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            ApplyTierVisibility();
        }

        private void OnMantraMusicStateChanged(MantraMusicStateChanged evt)
        {
            RefreshMusicButtonLabel(evt.IsPlaying);
        }

        private void OnReciteClicked()
        {
            PlayUiClick();
            EventBus.Publish(new MantraReciteRequested());

            if (!Services.TryGet(out IMantraService _) && Services.TryGet(out IAudioService audio))
            {
                audio.PlayVoice(_meaningKey, mantraMusicClip);
            }
        }

        private void OnMantraMusicClicked()
        {
            PlayUiClick();
            if (Services.TryGet(out IMantraService mantraService))
            {
                mantraService.ToggleMantraMusic(mantraMusicClip);
                RefreshMusicButtonLabel(mantraService.IsMusicPlaying);
                return;
            }

            // Fallback when MantraPanel runs standalone without MantraPlayer in scene
            if (mantraMusicClip == null)
            {
                return;
            }

            if (_fallbackMusicSource == null)
            {
                _fallbackMusicSource = gameObject.AddComponent<AudioSource>();
                _fallbackMusicSource.playOnAwake = false;
                _fallbackMusicSource.spatialBlend = 0f;
            }

            if (_fallbackMusicSource.isPlaying)
            {
                _fallbackMusicSource.Pause();
                _fallbackPaused = true;
            }
            else if (_fallbackPaused && _fallbackMusicSource.clip == mantraMusicClip && _fallbackMusicSource.time > 0f)
            {
                _fallbackMusicSource.UnPause();
                _fallbackPaused = false;
            }
            else
            {
                _fallbackMusicSource.clip = mantraMusicClip;
                _fallbackMusicSource.volume = Services.TryGet(out ISettingsService s) ? s.MasterVolume * s.MusicVolume : 0.7f;
                _fallbackMusicSource.Play();
                _fallbackPaused = false;
            }

            RefreshMusicButtonLabel(_fallbackMusicSource.isPlaying);
        }

        private void OnSkipClicked()
        {
            PlayUiClick();
            if (Services.TryGet(out IAudioService audio))
            {
                audio.StopVoice();
            }

            EventBus.Publish(new MantraSkipRequested());

            if (uiManager != null && IsVisible)
            {
                uiManager.ToggleMantraPanel();
            }
            else
            {
                Hide();
            }
        }

        private void RefreshMusicButtonLabel(bool isPlaying)
        {
            if (mantraMusicButtonLabel != null)
            {
                mantraMusicButtonLabel.SetKey(isPlaying ? "mantra.music_pause" : "mantra.music_play");
            }
        }
    }
}
