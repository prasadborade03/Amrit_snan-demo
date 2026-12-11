using System;
using Snan.Audio;
using Snan.Core;
using Snan.Localization;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Coordinates mantra recitation playback, fallback timer for muted/missing-clip environments,
    /// <c>MantraPanel</c> 3-tier content, and the persistent Mantra Music play/pause toggle.
    /// </summary>
    public sealed class MantraPlayer : MonoBehaviour, IMantraService
    {
        public const string DefaultSnanDevanagari = "गङ्गे च यमुने चैव गोदावरि सरस्वति । नर्मदे सिन्धु कावेरि जलेऽस्मिन् सन्निधिं कुरु ॥";
        public const string DefaultSnanTransliteration = "Gange cha Yamune chaiva Godavari Sarasvati,\nNarmade Sindhu Kaveri jale 'smin sannidhim kuru";

        [Header("Audio")]
        [SerializeField] private AudioClip defaultMantraClip;
        [SerializeField] private AudioSource mantraMusicSource;
        [SerializeField] private float fallbackDurationSeconds = 8.0f;

        private bool _stepActive;
        private float _stepRemaining;
        private RitualStepSO _activeStep;
        private Action _onStepCompleted;
        private bool _musicPaused;
        private bool _isGamePaused;
        private bool _pausedByGamePause;
        private bool _isRegistered;

        /// <inheritdoc />
        public bool IsMusicPlaying => mantraMusicSource != null && mantraMusicSource.isPlaying;
        public bool LoopMusic { get; set; }

        /// <inheritdoc />
        public bool HasClip => defaultMantraClip != null || (_activeStep != null && _activeStep.MantraClip != null);

        /// <summary>Gets whether a mantra ritual step is currently running.</summary>
        public bool IsStepActive => _stepActive;

        private void Awake()
        {
            EnsureAudioSource();
            Services.Register<IMantraService>(this);
            _isRegistered = true;
        }

        private void OnEnable()
        {
            EventBus.Subscribe<MantraSkipRequested>(OnMantraSkipRequested);
            EventBus.Subscribe<MantraReciteRequested>(OnMantraReciteRequested);
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<MantraSkipRequested>(OnMantraSkipRequested);
            EventBus.Unsubscribe<MantraReciteRequested>(OnMantraReciteRequested);
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDestroy()
        {
            if (_isRegistered && Services.TryGet(out IMantraService reg) && ReferenceEquals(reg, this))
            {
                Services.Unregister<IMantraService>();
            }
        }

        /// <summary>
        /// Assigns the mantra audio clip and optional AudioSource from editor setup tools.
        /// </summary>
        public void Configure(AudioClip mantraClip, AudioSource musicSource = null, float fallbackSeconds = 8.0f)
        {
            defaultMantraClip = mantraClip;
            if (musicSource != null)
            {
                mantraMusicSource = musicSource;
            }

            fallbackDurationSeconds = Mathf.Max(1.0f, fallbackSeconds);
            EnsureAudioSource();
            if (mantraMusicSource != null && defaultMantraClip != null && mantraMusicSource.clip == null)
            {
                mantraMusicSource.clip = defaultMantraClip;
            }
        }

        /// <summary>
        /// Starts mantra presentation and recitation for <paramref name="step"/>, invoking <paramref name="onCompleted"/> when finished or skipped.
        /// </summary>
        public void BeginMantraStep(RitualStepSO step, Action onCompleted)
        {
            _activeStep = step;
            _onStepCompleted = onCompleted;
            _stepActive = true;

            string devanagari = step != null && !string.IsNullOrEmpty(step.MantraDevanagari) ? step.MantraDevanagari : DefaultSnanDevanagari;
            string translit = step != null && !string.IsNullOrEmpty(step.MantraTransliteration) ? step.MantraTransliteration : DefaultSnanTransliteration;
            string meaningKey = step != null && !string.IsNullOrEmpty(step.MantraMeaningKey) ? step.MantraMeaningKey : "mantra.snan.meaning";

            AudioClip clip = ResolveClip(step);
            if (clip != null && defaultMantraClip == null)
            {
                defaultMantraClip = clip;
            }

            EventBus.Publish(new MantraChanged(true, devanagari, translit, meaningKey));

            if (clip != null)
            {
                PlayClipOnMantraSource(clip);
                _stepRemaining = Mathf.Max(1.5f, clip.length);
            }
            else
            {
                float duration = step != null && step.Duration > 0.5f ? step.Duration : fallbackDurationSeconds;
                _stepRemaining = duration;
                if (Services.TryGet(out IAudioService audio))
                {
                    audio.PlayVoice(meaningKey, null);
                }
            }

            PublishMusicState();
        }

        /// <summary>
        /// Stops the active mantra step without firing completion (used on reset/abort).
        /// </summary>
        public void CancelMantraStep()
        {
            _stepActive = false;
            _stepRemaining = 0f;
            _activeStep = null;
            _onStepCompleted = null;
            EventBus.Publish(new MantraChanged(false, DefaultSnanDevanagari, DefaultSnanTransliteration, "mantra.snan.meaning"));
        }

        /// <summary>
        /// Skips the active mantra step immediately and invokes completion callback.
        /// </summary>
        public void SkipActiveMantraStep()
        {
            if (!_stepActive)
            {
                return;
            }

            Action callback = _onStepCompleted;
            _stepActive = false;
            _stepRemaining = 0f;
            _activeStep = null;
            _onStepCompleted = null;

            EventBus.Publish(new MantraChanged(false, DefaultSnanDevanagari, DefaultSnanTransliteration, "mantra.snan.meaning"));
            callback?.Invoke();
        }

        /// <inheritdoc />
        public void ToggleMantraMusic(AudioClip fallbackClip = null)
        {
            EnsureAudioSource();
            AudioClip clip = ResolveClip(_activeStep) ?? fallbackClip ?? defaultMantraClip;
            if (clip == null || mantraMusicSource == null)
            {
                PublishMusicState();
                return;
            }

            if (defaultMantraClip == null)
            {
                defaultMantraClip = clip;
            }

            if (mantraMusicSource.isPlaying)
            {
                mantraMusicSource.Pause();
                _musicPaused = true;
            }
            else if (_musicPaused && mantraMusicSource.clip == clip && mantraMusicSource.time > 0f)
            {
                ApplySourceVolume();
                mantraMusicSource.UnPause();
                _musicPaused = false;
            }
            else
            {
                PlayClipOnMantraSource(clip);
            }

            PublishMusicState();
        }

        /// <inheritdoc />
        public void StopMantraMusic()
        {
            _musicPaused = false;
            if (mantraMusicSource != null)
            {
                mantraMusicSource.Stop();
            }

            PublishMusicState();
        }

        private void Update()
        {
            if (!_stepActive || _isGamePaused)
            {
                return;
            }

            // If user paused Mantra Music during the mantra step, pause countdown only while paused?
            // Keep responsive: if clip finished naturally or fallback timer elapsed, finish step.
            if (mantraMusicSource != null && mantraMusicSource.isPlaying)
            {
                if (mantraMusicSource.clip != null && mantraMusicSource.time >= mantraMusicSource.clip.length - 0.05f)
                {
                    CompleteMantraStep();
                }

                return;
            }

            if (_musicPaused)
            {
                return;
            }

            _stepRemaining -= Time.deltaTime;
            if (_stepRemaining <= 0f)
            {
                CompleteMantraStep();
            }
        }

        private void CompleteMantraStep()
        {
            if (!_stepActive)
            {
                return;
            }

            Action callback = _onStepCompleted;
            _stepActive = false;
            _stepRemaining = 0f;
            _activeStep = null;
            _onStepCompleted = null;

            EventBus.Publish(new MantraChanged(false, DefaultSnanDevanagari, DefaultSnanTransliteration, "mantra.snan.meaning"));
            PublishMusicState();
            callback?.Invoke();
        }

        private void PlayClipOnMantraSource(AudioClip clip)
        {
            EnsureAudioSource();
            if (mantraMusicSource == null || clip == null)
            {
                return;
            }

            mantraMusicSource.clip = clip;
            mantraMusicSource.loop = LoopMusic;
            ApplySourceVolume();
            mantraMusicSource.Play();
            _musicPaused = false;
        }

        private void EnsureAudioSource()
        {
            if (mantraMusicSource == null)
            {
                mantraMusicSource = GetComponent<AudioSource>();
                if (mantraMusicSource == null)
                {
                    mantraMusicSource = gameObject.AddComponent<AudioSource>();
                }
            }

            mantraMusicSource.playOnAwake = false;
            mantraMusicSource.spatialBlend = 0f;
            mantraMusicSource.loop = LoopMusic;

            if (Services.TryGet(out IAudioService svc) && svc is AudioService audioService && audioService.MusicGroup != null)
            {
                mantraMusicSource.outputAudioMixerGroup = audioService.MusicGroup;
            }

            ApplySourceVolume();
        }

        private void ApplySourceVolume()
        {
            if (mantraMusicSource == null)
            {
                return;
            }

            if (Services.TryGet(out IAudioService svc) && svc is AudioService audioService)
            {
                if (audioService.Mixer != null && audioService.MusicGroup != null)
                {
                    mantraMusicSource.volume = 1f;
                    return;
                }
            }

            if (Services.TryGet(out ISettingsService settings))
            {
                mantraMusicSource.volume = settings.MasterVolume * settings.MusicVolume;
            }
            else
            {
                mantraMusicSource.volume = 0.7f;
            }
        }

        private AudioClip ResolveClip(RitualStepSO step)
        {
            if (step != null)
            {
                if (step.MantraClip != null)
                {
                    return step.MantraClip;
                }

                LanguageId lang = Services.TryGet(out ILocalizationService l10n) ? l10n.Current : LanguageId.English;
                AudioClip vo = step.ResolveVoiceClip(lang);
                if (vo != null)
                {
                    return vo;
                }
            }

            return defaultMantraClip;
        }

        private void PublishMusicState()
        {
            EventBus.Publish(new MantraMusicStateChanged(IsMusicPlaying, HasClip));
        }

        private void OnMantraSkipRequested(MantraSkipRequested evt)
        {
            SkipActiveMantraStep();
        }

        private void OnMantraReciteRequested(MantraReciteRequested evt)
        {
            AudioClip clip = ResolveClip(_activeStep) ?? defaultMantraClip;
            if (clip != null)
            {
                PlayClipOnMantraSource(clip);
                PublishMusicState();
            }
            else if (Services.TryGet(out IAudioService audio))
            {
                string key = _activeStep != null ? _activeStep.MantraMeaningKey : "mantra.snan.meaning";
                audio.PlayVoice(key, null);
            }
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            ApplySourceVolume();
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            _isGamePaused = evt.Paused;
            if (evt.Paused)
            {
                if (mantraMusicSource != null && mantraMusicSource.isPlaying)
                {
                    mantraMusicSource.Pause();
                    _pausedByGamePause = true;
                    PublishMusicState();
                }
            }
            else if (_pausedByGamePause)
            {
                _pausedByGamePause = false;
                if (!_musicPaused && mantraMusicSource != null && mantraMusicSource.clip != null)
                {
                    ApplySourceVolume();
                    mantraMusicSource.UnPause();
                    PublishMusicState();
                }
            }

            if (!evt.Paused && _stepActive)
            {
                string devanagari = _activeStep != null && !string.IsNullOrEmpty(_activeStep.MantraDevanagari) ? _activeStep.MantraDevanagari : DefaultSnanDevanagari;
                string translit = _activeStep != null && !string.IsNullOrEmpty(_activeStep.MantraTransliteration) ? _activeStep.MantraTransliteration : DefaultSnanTransliteration;
                string meaningKey = _activeStep != null && !string.IsNullOrEmpty(_activeStep.MantraMeaningKey) ? _activeStep.MantraMeaningKey : "mantra.snan.meaning";
                EventBus.Publish(new MantraChanged(true, devanagari, translit, meaningKey));
            }
        }
    }
}
