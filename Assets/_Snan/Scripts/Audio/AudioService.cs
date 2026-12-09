using System;
using System.Collections.Generic;
using Snan.Core;
using Snan.Localization;
using UnityEngine;
using UnityEngine.Audio;

namespace Snan.Audio
{
    /// <summary>
    /// Serializable mapping from a logical audio cue identifier to an <see cref="AudioClip"/> and relative volume.
    /// </summary>
    [Serializable]
    public struct AudioCueEntry
    {
        /// <summary>Logical cue identifier (e.g., <c>temple_bell</c>, <c>splash_small</c>).</summary>
        public string id;
        /// <summary>Assigned audio clip.</summary>
        public AudioClip clip;
        /// <summary>Default playback volume in [0, 1].</summary>
        [Range(0f, 1f)] public float volume;
    }

    /// <summary>
    /// Centralized audio service managing <see cref="AudioMixer"/> channel volumes,
    /// pooled one-shot SFX <see cref="AudioSource"/>s, UI feedback, and smooth voice ducking.
    /// Zero heap allocations in <see cref="Update"/> and playback hot paths.
    /// </summary>
    [DefaultExecutionOrder(-350)]
    public sealed class AudioService : MonoBehaviour, IAudioService, IBootstrapModule
    {
        private const float DuckTransitionDuration = 0.3f;
        private const float MusicDuckDb = -8.0f;
        private const float AmbienceDuckDb = -4.0f;
        private const float FallbackVoiceDuration = 3.5f;

        [Header("Mixer")]
        [SerializeField] private AudioMixer mixer;
        [SerializeField] private AudioMixerGroup masterGroup;
        [SerializeField] private AudioMixerGroup musicGroup;
        [SerializeField] private AudioMixerGroup ambienceGroup;
        [SerializeField] private AudioMixerGroup sfxGroup;
        [SerializeField] private AudioMixerGroup voiceGroup;
        [SerializeField] private AudioMixerGroup uiGroup;

        [Header("Default Clips & Cues")]
        [SerializeField] private AudioClip uiClickClip;
        [SerializeField] private AudioSource musicSource;
        [SerializeField] private AudioCueEntry[] cues = Array.Empty<AudioCueEntry>();

        [Header("Pooling & Subtitles")]
        [SerializeField, Range(4, 32)] private int sfxPoolSize = 12;
        [SerializeField] private SubtitleSource subtitleSource;

        private readonly Dictionary<string, AudioCueEntry> _cueMap = new Dictionary<string, AudioCueEntry>(16, StringComparer.OrdinalIgnoreCase);
        private AudioSource[] _sfxPool;
        private int _sfxCursor;
        private AudioSource _uiSource;
        private AudioSource _voiceSource;

        private bool _initialized;
        private bool _mixerHasExposedParams;
        private bool _isMuted;
        private float _masterVol = 1f;
        private float _musicVol = 0.6f;
        private float _ambienceVol = 0.8f;
        private float _voiceVol = 1f;
        private float _sfxVol = 0.8f;
        private float _uiVol = 0.85f;

        private float _duckBlend;
        private float _voiceSimTimer;

        /// <inheritdoc />
        public int InitOrder => 25;

        /// <summary>Gets the active <see cref="AudioMixer"/> (may be null in minimal test scenes).</summary>
        public AudioMixer Mixer => mixer;

        /// <summary>Gets the <c>Ambience</c> <see cref="AudioMixerGroup"/>.</summary>
        public AudioMixerGroup AmbienceGroup => ambienceGroup;

        /// <summary>Gets the <c>SFX</c> <see cref="AudioMixerGroup"/>.</summary>
        public AudioMixerGroup SfxGroup => sfxGroup;

        /// <summary>Gets the <c>Music</c> <see cref="AudioMixerGroup"/>.</summary>
        public AudioMixerGroup MusicGroup => musicGroup;

        /// <summary>Gets the current voice-ducking blend in [0, 1].</summary>
        public float CurrentDuckBlend => _duckBlend;

        /// <summary>Gets the current effective normalized volume of a channel (including ducking when applicable).</summary>
        public float GetEffectiveChannelVolume(string channel)
        {
            if (_isMuted)
            {
                return 0f;
            }

            if (string.Equals(channel, "music", StringComparison.OrdinalIgnoreCase))
            {
                float duckMult = Mathf.Lerp(1f, DecibelsToLinear(MusicDuckDb), _duckBlend);
                return _musicVol * duckMult;
            }

            if (string.Equals(channel, "ambience", StringComparison.OrdinalIgnoreCase))
            {
                float duckMult = Mathf.Lerp(1f, DecibelsToLinear(AmbienceDuckDb), _duckBlend);
                return _ambienceVol * duckMult;
            }

            if (string.Equals(channel, "voice", StringComparison.OrdinalIgnoreCase)) return _voiceVol;
            if (string.Equals(channel, "sfx", StringComparison.OrdinalIgnoreCase)) return _sfxVol;
            if (string.Equals(channel, "ui", StringComparison.OrdinalIgnoreCase)) return _uiVol;
            return _masterVol;
        }

        /// <summary>
        /// Converts a normalized linear volume [0, 1] to decibels using <c>20 * log10(max(0.0001, linear))</c>.
        /// </summary>
        /// <param name="linear">Normalized linear gain in [0, 1].</param>
        /// <returns>Decibel value in [-80, 0].</returns>
        public static float LinearToDecibels(float linear)
        {
            if (linear <= 0.0001f)
            {
                return -80f;
            }

            return 20f * Mathf.Log10(Mathf.Min(1f, linear));
        }

        /// <summary>
        /// Converts decibels back to linear amplitude gain.
        /// </summary>
        /// <param name="db">Gain in decibels.</param>
        /// <returns>Linear gain multiplier.</returns>
        public static float DecibelsToLinear(float db)
        {
            return Mathf.Pow(10f, db / 20f);
        }

        private void Awake()
        {
            if (GameBootstrap.Instance != null && !ReferenceEquals(GameBootstrap.Instance.gameObject, gameObject) &&
                Services.TryGet(out IAudioService existing) && !ReferenceEquals(existing, this))
            {
                return;
            }

            Initialize();
        }

        private void OnDestroy()
        {
            if (Services.TryGet(out IAudioService registered) && ReferenceEquals(registered, this))
            {
                Services.Unregister<IAudioService>();
            }
        }

        /// <inheritdoc />
        public void Initialize()
        {
            if (_initialized)
            {
                return;
            }

            _initialized = true;
            RefreshMixerExposure();
            RebuildCueMap();
            BuildAudioSourcePool();

            if (subtitleSource == null)
            {
                subtitleSource = GetComponent<SubtitleSource>();
                if (subtitleSource == null)
                {
                    subtitleSource = gameObject.AddComponent<SubtitleSource>();
                }
            }

            Services.Register<IAudioService>(this);
            ApplyAllChannelVolumes();
        }

        /// <summary>
        /// Assigns mixer, groups, default UI click clip, and cues from editor setup tools.
        /// </summary>
        public void Configure(
            AudioMixer audioMixer,
            AudioMixerGroup master,
            AudioMixerGroup music,
            AudioMixerGroup ambience,
            AudioMixerGroup sfx,
            AudioMixerGroup voice,
            AudioMixerGroup ui,
            AudioClip clickClip,
            AudioSource musicAudioSource,
            AudioCueEntry[] audioCues)
        {
            mixer = audioMixer;
            masterGroup = master;
            musicGroup = music;
            ambienceGroup = ambience;
            sfxGroup = sfx;
            voiceGroup = voice;
            uiGroup = ui;
            uiClickClip = clickClip;
            musicSource = musicAudioSource;
            cues = audioCues ?? Array.Empty<AudioCueEntry>();

            RefreshMixerExposure();
            RebuildCueMap();
            if (_initialized)
            {
                AssignMixerGroupsToExistingSources();
                ApplyAllChannelVolumes();
            }
        }

        private void Update()
        {
            bool voicePlaying = _voiceSource != null && _voiceSource.isPlaying;
            if (_voiceSimTimer > 0f)
            {
                _voiceSimTimer -= Time.unscaledDeltaTime;
                if (_voiceSimTimer < 0f)
                {
                    _voiceSimTimer = 0f;
                }

                voicePlaying = true;
            }

            float targetDuck = voicePlaying ? 1f : 0f;
            if (!Mathf.Approximately(_duckBlend, targetDuck))
            {
                float step = Time.unscaledDeltaTime / DuckTransitionDuration;
                _duckBlend = Mathf.MoveTowards(_duckBlend, targetDuck, step);
                ApplyMusicAndAmbienceVolumes();
            }
        }

        /// <inheritdoc />
        public void SetChannelVolume(string channel, float normalizedVolume)
        {
            float clamped = Mathf.Clamp01(normalizedVolume);
            if (string.Equals(channel, "master", StringComparison.OrdinalIgnoreCase))
            {
                _masterVol = clamped;
                ApplyAllChannelVolumes();
            }
            else if (string.Equals(channel, "music", StringComparison.OrdinalIgnoreCase))
            {
                _musicVol = clamped;
                ApplyMusicAndAmbienceVolumes();
            }
            else if (string.Equals(channel, "ambience", StringComparison.OrdinalIgnoreCase))
            {
                _ambienceVol = clamped;
                ApplyMusicAndAmbienceVolumes();
            }
            else if (string.Equals(channel, "voice", StringComparison.OrdinalIgnoreCase))
            {
                _voiceVol = clamped;
                ApplyVoiceVolume();
            }
            else if (string.Equals(channel, "sfx", StringComparison.OrdinalIgnoreCase))
            {
                _sfxVol = clamped;
                ApplyMixerParam("SfxVol", _sfxVol);
            }
            else if (string.Equals(channel, "ui", StringComparison.OrdinalIgnoreCase))
            {
                _uiVol = clamped;
                ApplyUiVolume();
            }
        }

        /// <inheritdoc />
        public void SetMuted(bool muted)
        {
            _isMuted = muted;
            ApplyMixerParam("MasterVol", _isMuted ? 0f : _masterVol);
            AudioListener.volume = _isMuted ? 0f : 1f;
        }

        /// <inheritdoc />
        public void PlayUiClick()
        {
            if (uiClickClip != null)
            {
                PlayUi(uiClickClip, 0.85f);
            }
        }

        /// <inheritdoc />
        public void PlayOneShot(string cueId, Vector3 worldPosition)
        {
            if (string.IsNullOrEmpty(cueId))
            {
                return;
            }

            if (_cueMap.TryGetValue(cueId, out AudioCueEntry entry) && entry.clip != null)
            {
                PlaySfx(entry.clip, worldPosition, entry.volume > 0f ? entry.volume : 1f);
            }
        }

        /// <inheritdoc />
        public void PlaySfx(AudioClip clip, Vector3 worldPosition, float volume = 1f)
        {
            if (clip == null || _sfxPool == null || _sfxPool.Length == 0)
            {
                return;
            }

            AudioSource src = AcquireSfxSource();
            src.transform.position = worldPosition;
            src.spatialBlend = 1f;
            src.outputAudioMixerGroup = sfxGroup;
            float baseVol = !_mixerHasExposedParams ? Mathf.Clamp01(volume) * _sfxVol * _masterVol : Mathf.Clamp01(volume);
            src.volume = baseVol;
            src.pitch = 1f;
            src.clip = clip;
            src.Play();
        }

        /// <inheritdoc />
        public void PlayUi(AudioClip clip, float volume = 1f)
        {
            if (clip == null || _uiSource == null)
            {
                return;
            }

            _uiSource.outputAudioMixerGroup = uiGroup;
            float mult = !_mixerHasExposedParams ? _uiVol * _masterVol : 1f;
            _uiSource.PlayOneShot(clip, Mathf.Clamp01(volume) * mult);
        }

        /// <inheritdoc />
        public void PlayVoice(string subtitleKey, AudioClip clip = null)
        {
            float duration = FallbackVoiceDuration;

            if (_voiceSource != null)
            {
                _voiceSource.Stop();
                if (clip != null)
                {
                    _voiceSource.outputAudioMixerGroup = voiceGroup;
                    _voiceSource.clip = clip;
                    _voiceSource.volume = !_mixerHasExposedParams ? _voiceVol * _masterVol : 1f;
                    _voiceSource.Play();
                    duration = Mathf.Max(0.5f, clip.length);
                    _voiceSimTimer = 0f;
                }
                else
                {
                    _voiceSimTimer = duration;
                }
            }
            else if (clip != null)
            {
                duration = Mathf.Max(0.5f, clip.length);
                _voiceSimTimer = duration;
            }
            else
            {
                _voiceSimTimer = duration;
            }

            if (!string.IsNullOrEmpty(subtitleKey))
            {
                if (subtitleSource != null)
                {
                    subtitleSource.ShowSubtitle(subtitleKey, duration);
                }
                else
                {
                    EventBus.Publish(new SubtitleChanged(true, subtitleKey, duration));
                }
            }
        }

        /// <summary>
        /// Plays a localized voice clip from <paramref name="set"/> with subtitles and smooth ducking.
        /// </summary>
        /// <param name="set">Localized audio set.</param>
        /// <param name="subtitleKey">Localization key for subtitles.</param>
        public void PlayVoice(LocalizedAudioSet set, string subtitleKey)
        {
            LanguageId lang = Services.TryGet(out ILocalizationService l10n) ? l10n.Current : LanguageId.English;
            AudioClip clip = set != null ? set.GetClip(lang) : null;
            PlayVoice(subtitleKey, clip);
        }

        /// <inheritdoc />
        public void StopVoice()
        {
            _voiceSimTimer = 0f;
            if (_voiceSource != null)
            {
                _voiceSource.Stop();
            }

            if (subtitleSource != null)
            {
                subtitleSource.ClearSubtitle();
            }
            else
            {
                EventBus.Publish(new SubtitleChanged(false, string.Empty, 0f));
            }
        }

        private AudioSource AcquireSfxSource()
        {
            int count = _sfxPool.Length;
            for (int i = 0; i < count; i++)
            {
                int idx = (_sfxCursor + i) % count;
                if (!_sfxPool[idx].isPlaying)
                {
                    _sfxCursor = (idx + 1) % count;
                    return _sfxPool[idx];
                }
            }

            AudioSource fallback = _sfxPool[_sfxCursor];
            _sfxCursor = (_sfxCursor + 1) % count;
            return fallback;
        }

        private void BuildAudioSourcePool()
        {
            int count = Mathf.Clamp(sfxPoolSize, 4, 32);
            _sfxPool = new AudioSource[count];
            for (int i = 0; i < count; i++)
            {
                GameObject go = new GameObject("SFX_Pooled_" + i);
                go.transform.SetParent(transform, false);
                AudioSource src = go.AddComponent<AudioSource>();
                src.playOnAwake = false;
                src.loop = false;
                src.spatialBlend = 1f;
                src.minDistance = 1.5f;
                src.maxDistance = 25f;
                src.rolloffMode = AudioRolloffMode.Logarithmic;
                src.outputAudioMixerGroup = sfxGroup;
                _sfxPool[i] = src;
            }

            GameObject uiGo = new GameObject("UI_AudioSource");
            uiGo.transform.SetParent(transform, false);
            _uiSource = uiGo.AddComponent<AudioSource>();
            _uiSource.playOnAwake = false;
            _uiSource.spatialBlend = 0f;
            _uiSource.outputAudioMixerGroup = uiGroup;

            GameObject voiceGo = new GameObject("Voice_AudioSource");
            voiceGo.transform.SetParent(transform, false);
            _voiceSource = voiceGo.AddComponent<AudioSource>();
            _voiceSource.playOnAwake = false;
            _voiceSource.spatialBlend = 0f;
            _voiceSource.outputAudioMixerGroup = voiceGroup;

            if (musicSource != null)
            {
                musicSource.outputAudioMixerGroup = musicGroup;
            }
        }

        private void AssignMixerGroupsToExistingSources()
        {
            if (_sfxPool != null)
            {
                for (int i = 0; i < _sfxPool.Length; i++)
                {
                    if (_sfxPool[i] != null)
                    {
                        _sfxPool[i].outputAudioMixerGroup = sfxGroup;
                    }
                }
            }

            if (_uiSource != null) _uiSource.outputAudioMixerGroup = uiGroup;
            if (_voiceSource != null) _voiceSource.outputAudioMixerGroup = voiceGroup;
            if (musicSource != null) musicSource.outputAudioMixerGroup = musicGroup;
        }

        private void RebuildCueMap()
        {
            _cueMap.Clear();
            if (cues == null)
            {
                return;
            }

            for (int i = 0; i < cues.Length; i++)
            {
                if (!string.IsNullOrEmpty(cues[i].id))
                {
                    _cueMap[cues[i].id] = cues[i];
                }
            }
        }

        private void ApplyAllChannelVolumes()
        {
            ApplyMixerParam("MasterVol", _isMuted ? 0f : _masterVol);
            ApplyVoiceVolume();
            ApplyMixerParam("SfxVol", _sfxVol);
            ApplyUiVolume();
            ApplyMusicAndAmbienceVolumes();
        }

        private void ApplyVoiceVolume()
        {
            ApplyMixerParam("VoiceVol", _voiceVol);
            if (_voiceSource != null && !_mixerHasExposedParams)
            {
                _voiceSource.volume = _voiceVol * _masterVol;
            }
        }

        private void ApplyUiVolume()
        {
            ApplyMixerParam("UiVol", _uiVol);
            if (_uiSource != null && !_mixerHasExposedParams)
            {
                _uiSource.volume = _uiVol * _masterVol;
            }
        }

        private void ApplyMusicAndAmbienceVolumes()
        {
            float musicDuckDb = Mathf.Lerp(0f, MusicDuckDb, _duckBlend);
            float ambienceDuckDb = Mathf.Lerp(0f, AmbienceDuckDb, _duckBlend);

            if (mixer != null && _mixerHasExposedParams)
            {
                mixer.SetFloat("MusicVol", LinearToDecibels(_musicVol) + musicDuckDb);
                mixer.SetFloat("AmbienceVol", LinearToDecibels(_ambienceVol) + ambienceDuckDb);
            }

            if (musicSource != null)
            {
                float duckMult = DecibelsToLinear(musicDuckDb);
                musicSource.volume = !_mixerHasExposedParams ? _musicVol * duckMult * _masterVol : _musicVol * duckMult;
            }
        }

        private void RefreshMixerExposure()
        {
            _mixerHasExposedParams = mixer != null && mixer.GetFloat("MasterVol", out _);
        }

        private void ApplyMixerParam(string paramName, float linearVolume)
        {
            if (mixer != null && _mixerHasExposedParams)
            {
                mixer.SetFloat(paramName, LinearToDecibels(linearVolume));
            }
        }
    }
}
