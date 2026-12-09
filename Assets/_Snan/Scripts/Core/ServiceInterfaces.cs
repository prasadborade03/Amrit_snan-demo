using UnityEngine;

namespace Snan.Core
{
    /// <summary>
    /// Lifecycle hook implemented by scene or bootstrapper modules initialized by <see cref="GameBootstrap"/>.
    /// </summary>
    public interface IBootstrapModule
    {
        /// <summary>
        /// Ascending initialization priority (lower values initialize earlier).
        /// </summary>
        int InitOrder { get; }

        /// <summary>
        /// Initializes the module and registers its services.
        /// </summary>
        void Initialize();
    }

    /// <summary>
    /// Contract for audio mixing, muting, and one-shot playback.
    /// </summary>
    public interface IAudioService
    {
        /// <summary>
        /// Sets normalized linear volume [0, 1] for a named mixer channel (<c>master</c>, <c>music</c>, <c>ambience</c>, <c>voice</c>, <c>sfx</c>).
        /// </summary>
        /// <param name="channel">Logical channel name.</param>
        /// <param name="normalizedVolume">Normalized volume in [0, 1].</param>
        void SetChannelVolume(string channel, float normalizedVolume);

        /// <summary>
        /// Mutes or unmutes all output audio (e.g., on WebGL focus loss).
        /// </summary>
        /// <param name="muted"><c>true</c> to mute; <c>false</c> to restore.</param>
        void SetMuted(bool muted);

        /// <summary>
        /// Plays the standard UI confirmation click sound.
        /// </summary>
        void PlayUiClick();

        /// <summary>
        /// Plays a one-shot sound cue at a world-space position.
        /// </summary>
        /// <param name="cueId">Sound cue identifier.</param>
        /// <param name="worldPosition">World-space emission position.</param>
        void PlayOneShot(string cueId, Vector3 worldPosition);

        /// <summary>
        /// Plays a pooled one-shot <see cref="AudioClip"/> on the SFX mixer group at a world-space position.
        /// </summary>
        /// <param name="clip">Audio clip to play.</param>
        /// <param name="worldPosition">World-space position.</param>
        /// <param name="volume">Relative volume in [0, 1].</param>
        void PlaySfx(AudioClip clip, Vector3 worldPosition, float volume = 1f);

        /// <summary>
        /// Plays a one-shot UI <see cref="AudioClip"/> on the UI mixer group.
        /// </summary>
        /// <param name="clip">Audio clip to play.</param>
        /// <param name="volume">Relative volume in [0, 1].</param>
        void PlayUi(AudioClip clip, float volume = 1f);

        /// <summary>
        /// Plays a narration or mantra voice line, engaging smooth ducking on Music/Ambience and triggering subtitles.
        /// </summary>
        /// <param name="subtitleKey">Localization key for subtitles.</param>
        /// <param name="clip">Optional localized voice clip (null allowed for subtitle-only fallback).</param>
        void PlayVoice(string subtitleKey, AudioClip clip = null);

        /// <summary>
        /// Stops any currently playing voice line and releases ducking.
        /// </summary>
        void StopVoice();
    }

    /// <summary>
    /// Contract for multi-language string lookup and language switching.
    /// </summary>
    public interface ILocalizationService
    {
        /// <summary>
        /// Gets the currently active language.
        /// </summary>
        LanguageId Current { get; }

        /// <summary>
        /// Resolves a localized string by key, falling back to English and then the key identifier.
        /// </summary>
        /// <param name="key">Dot-separated localization key.</param>
        /// <returns>The localized string.</returns>
        string Get(string key);

        /// <summary>
        /// Resolves and formats a localized string with one argument.
        /// </summary>
        /// <param name="key">Dot-separated localization key.</param>
        /// <param name="arg0">First format argument.</param>
        /// <returns>The formatted localized string.</returns>
        string Format(string key, object arg0);

        /// <summary>
        /// Resolves and formats a localized string with two arguments.
        /// </summary>
        /// <param name="key">Dot-separated localization key.</param>
        /// <param name="arg0">First format argument.</param>
        /// <param name="arg1">Second format argument.</param>
        /// <returns>The formatted localized string.</returns>
        string Format(string key, object arg0, object arg1);

        /// <summary>
        /// Resolves and formats a localized string with variable arguments.
        /// </summary>
        /// <param name="key">Dot-separated localization key.</param>
        /// <param name="args">Format arguments.</param>
        /// <returns>The formatted localized string.</returns>
        string Format(string key, params object[] args);

        /// <summary>
        /// Switches the active language and publishes <see cref="LanguageChanged"/>.
        /// </summary>
        /// <param name="id">Target language.</param>
        void SetLanguage(LanguageId id);

        /// <summary>
        /// Returns <c>true</c> if the key exists in the active or fallback dictionary.
        /// </summary>
        /// <param name="key">Localization key to check.</param>
        /// <returns><c>true</c> if present; otherwise <c>false</c>.</returns>
        bool HasKey(string key);
    }

    /// <summary>
    /// Contract for reading, mutating, applying, and persisting user settings.
    /// </summary>
    public interface ISettingsService
    {
        /// <summary>Selected language.</summary>
        LanguageId Language { get; set; }
        /// <summary>Whether the user explicitly chose a language rather than auto-detection.</summary>
        bool HasLanguageSelection { get; set; }
        /// <summary>Master volume [0, 1].</summary>
        float MasterVolume { get; set; }
        /// <summary>Music volume [0, 1].</summary>
        float MusicVolume { get; set; }
        /// <summary>Ambience volume [0, 1].</summary>
        float AmbienceVolume { get; set; }
        /// <summary>Narration voice volume [0, 1].</summary>
        float VoiceVolume { get; set; }
        /// <summary>SFX volume [0, 1].</summary>
        float SfxVolume { get; set; }
        /// <summary>Mute audio when the browser tab or window loses focus.</summary>
        bool MuteWhenUnfocused { get; set; }
        /// <summary>Enable subtitles.</summary>
        bool SubtitlesEnabled { get; set; }
        /// <summary>Subtitle font size preset.</summary>
        SubtitleSize SubtitleSize { get; set; }
        /// <summary>Show Devanagari mantra text.</summary>
        bool ShowDevanagari { get; set; }
        /// <summary>Show mantra transliteration.</summary>
        bool ShowTransliteration { get; set; }
        /// <summary>Show mantra meaning.</summary>
        bool ShowMeaning { get; set; }
        /// <summary>Active graphics quality preset.</summary>
        QualityPreset QualityPreset { get; set; }
        /// <summary>Whether the user manually overrode automatic quality selection.</summary>
        bool HasQualityOverride { get; set; }
        /// <summary>URP render scale [0.6, 1.0].</summary>
        float RenderScale { get; set; }
        /// <summary>Flat-screen camera vertical field of view [60, 100].</summary>
        float Fov { get; set; }
        /// <summary>Show developer FPS overlay.</summary>
        bool ShowFps { get; set; }
        /// <summary>Flat-screen look sensitivity multiplier.</summary>
        float MouseSensitivity { get; set; }
        /// <summary>Invert vertical look axis.</summary>
        bool InvertY { get; set; }
        /// <summary>Enable gamepad rumble.</summary>
        bool GamepadRumble { get; set; }
        /// <summary>Enable walking head bob.</summary>
        bool HeadBob { get; set; }
        /// <summary>Reduce motion accessibility setting (disables head bob and shortens dip).</summary>
        bool ReduceMotion { get; set; }
        /// <summary>XR turning style.</summary>
        TurnStyle TurnStyle { get; set; }
        /// <summary>XR locomotion mode.</summary>
        LocomotionMode Locomotion { get; set; }
        /// <summary>Enable XR movement vignette.</summary>
        bool MoveVignette { get; set; }
        /// <summary>Dominant XR hand.</summary>
        DominantHand DominantHand { get; set; }
        /// <summary>Enable XR seated height offset.</summary>
        bool SeatedMode { get; set; }
        /// <summary>Haptics intensity multiplier [0, 1].</summary>
        float HapticsIntensity { get; set; }
        /// <summary>Default sacred dip count (3, 5, or 7).</summary>
        int DefaultDipCount { get; set; }
        /// <summary>Active localized text rendering backend.</summary>
        TextBackend TextBackend { get; set; }
        /// <summary>Preferred play mode (Flat or VR) selected on the Main Menu.</summary>
        PlayModePreference PlayModePreference { get; set; }

        /// <summary>
        /// Notifies listeners that the specified setting key changed and should be applied.
        /// </summary>
        /// <param name="key">Setting key name, or <c>all</c>.</param>
        void Apply(string key);

        /// <summary>
        /// Resets all settings to factory defaults, applies, and persists them.
        /// </summary>
        void ResetToDefaults();

        /// <summary>
        /// Persists the current settings state via <see cref="SaveSystem"/>.
        /// </summary>
        void Save();
    }

    /// <summary>
    /// Device-agnostic input surface exposed to gameplay, player, and UI systems.
    /// </summary>
    public interface IInputRouter
    {
        /// <summary>2D movement input vector.</summary>
        Vector2 Move { get; }
        /// <summary>2D look/turn delta vector.</summary>
        Vector2 Look { get; }
        /// <summary><c>true</c> while sprint is held.</summary>
        bool SprintHeld { get; }
        /// <summary><c>true</c> while crouch is held.</summary>
        bool CrouchHeld { get; }
        /// <summary><c>true</c> on the frame interact was pressed.</summary>
        bool InteractPressed { get; }
        /// <summary><c>true</c> while interact is held.</summary>
        bool InteractHeld { get; }
        /// <summary><c>true</c> on the frame interact was released.</summary>
        bool InteractReleased { get; }
        /// <summary>Seconds the interact input has been continuously held.</summary>
        float InteractHeldTime { get; }
        /// <summary><c>true</c> on the frame dip was pressed.</summary>
        bool DipPressed { get; }
        /// <summary><c>true</c> on the frame pause was pressed.</summary>
        bool PausePressed { get; }
        /// <summary><c>true</c> on the frame toggle-mantra was pressed.</summary>
        bool ToggleMantraPressed { get; }
        /// <summary><c>true</c> on the frame skip was triggered.</summary>
        bool SkipPressed { get; }
        /// <summary>Most recently active input scheme.</summary>
        InputScheme CurrentScheme { get; }
        /// <summary><c>true</c> when gameplay cursor lock is currently requested and active.</summary>
        bool IsGameplayCursorLocked { get; }

        /// <summary>
        /// Enables or disables the <c>Player</c> action map while keeping <c>UI</c> active.
        /// </summary>
        /// <param name="enabled"><c>true</c> to enable gameplay actions.</param>
        void SetGameplayInputEnabled(bool enabled);

        /// <summary>
        /// Requests or releases cursor lock for flat-screen first-person look.
        /// </summary>
        /// <param name="locked"><c>true</c> to lock and hide the cursor.</param>
        void SetCursorLockRequested(bool locked);

        /// <summary>
        /// Returns a cached human-readable input glyph label for the given action in the active <see cref="CurrentScheme"/>.
        /// </summary>
        /// <param name="actionName">Action name within the <c>Player</c> map (e.g., <c>Interact</c>, <c>Dip</c>).</param>
        /// <returns>Display glyph string.</returns>
        string GetGlyph(string actionName);
    }

    /// <summary>
    /// Contract for XR controller impulses and gamepad rumble.
    /// </summary>
    public interface IHapticsService
    {
        /// <summary>
        /// Triggers a haptic impulse on left and/or right XR controllers.
        /// </summary>
        /// <param name="leftHand">Send to left controller.</param>
        /// <param name="rightHand">Send to right controller.</param>
        /// <param name="amplitude">Amplitude in [0, 1].</param>
        /// <param name="duration">Duration in seconds.</param>
        void SendImpulse(bool leftHand, bool rightHand, float amplitude, float duration);

        /// <summary>
        /// Triggers dual-motor rumble on the active gamepad.
        /// </summary>
        /// <param name="lowFrequency">Low-frequency motor speed in [0, 1].</param>
        /// <param name="highFrequency">High-frequency motor speed in [0, 1].</param>
        /// <param name="duration">Duration in seconds.</param>
        void SendGamepadRumble(float lowFrequency, float highFrequency, float duration);

        /// <summary>
        /// Triggers a single haptic impulse targeting <paramref name="hand"/>.
        /// </summary>
        /// <param name="hand">Target hand(s).</param>
        /// <param name="amplitude">Normalized amplitude in [0, 1].</param>
        /// <param name="duration">Duration in seconds.</param>
        void Impulse(HandSide hand, float amplitude, float duration);

        /// <summary>
        /// Triggers continuous light haptic feedback (e.g., moving hand in water).
        /// </summary>
        /// <param name="hand">Target hand(s).</param>
        /// <param name="amplitude">Normalized amplitude in [0, 1].</param>
        void Continuous(HandSide hand, float amplitude);

        /// <summary>
        /// Triggers a named sensory haptic preset (Master Doc §9.3).
        /// </summary>
        /// <param name="preset">Preset identifier.</param>
        void PlayPreset(HapticPreset preset);
    }

    /// <summary>
    /// Minimal UI shell contract callable from Core, Input, and Ritual layers.
    /// </summary>
    public interface IUIService
    {
        /// <summary>
        /// Opens or closes the pause overlay UI.
        /// </summary>
        /// <param name="show"><c>true</c> to show pause overlay.</param>
        void ShowPause(bool show);

        /// <summary>
        /// Displays a non-blocking localized notice toast or banner.
        /// </summary>
        /// <param name="localizationKey">Localization key for the notice message.</param>
        void ShowNotice(string localizationKey);

        /// <summary>
        /// Forces all active localized UI components to refresh immediately.
        /// </summary>
        void RefreshLocalizedUi();

        /// <summary>
        /// Fades the global screen overlay to <paramref name="targetAlpha"/> over <paramref name="duration"/> seconds.
        /// </summary>
        /// <param name="targetAlpha">Target alpha in [0, 1].</param>
        /// <param name="duration">Duration in seconds.</param>
        void Fade(float targetAlpha, float duration);

        /// <summary>
        /// Toggles the mantra panel overlay visibility.
        /// </summary>
        void ToggleMantraPanel();

        /// <summary>
        /// Opens the Outro summary screen with the completed dip count.
        /// </summary>
        /// <param name="dipsCompleted">Number of sacred dips completed.</param>
        void ShowOutro(int dipsCompleted);
    }

    /// <summary>
    /// Contract for dawn sky/lighting/fog progression driven by <see cref="RitualDirector"/>.
    /// </summary>
    public interface IAtmosphereService
    {
        /// <summary>Normalized dawn progression in [0, 1].</summary>
        float DawnProgress { get; }

        /// <summary>Immediately sets dawn progress in [0, 1].</summary>
        void SetProgress(float progress);

        /// <summary>Smoothly transitions dawn progress to <paramref name="target"/> over <paramref name="seconds"/>.</summary>
        void PlayTo(float target, float seconds);
    }

    /// <summary>
    /// Contract for authoritative sacred dip counting (shared between flat-screen and 6DoF VR).
    /// </summary>
    public interface IDipCounter
    {
        /// <summary>Completed valid dips so far.</summary>
        int Count { get; }

        /// <summary>Required dip target (3, 5, or 7).</summary>
        int Required { get; }

        /// <summary><c>true</c> once <see cref="Count"/> reaches <see cref="Required"/>.</summary>
        bool IsCompleted { get; }

        /// <summary>Resets the dip count and sets a new required target.</summary>
        void Reset(int requiredDips);
    }

    /// <summary>
    /// Contract for mantra recitation and Mantra Music toggle playback.
    /// </summary>
    public interface IMantraService
    {
        /// <summary><c>true</c> while mantra music is playing.</summary>
        bool IsMusicPlaying { get; }

        /// <summary><c>true</c> if a mantra audio clip is loaded.</summary>
        bool HasClip { get; }

        /// <summary>Toggles mantra music playback (play/pause), optionally supplying a fallback clip.</summary>
        void ToggleMantraMusic(AudioClip fallbackClip = null);

        /// <summary>Stops mantra music playback.</summary>
        void StopMantraMusic();
    }

    /// <summary>
    /// Contract for controlling the guided Amrit Snan ritual sequence.
    /// </summary>
    public interface IRitualDirector
    {
        /// <summary><c>true</c> while the ritual sequence is actively running.</summary>
        bool IsRunning { get; }

        /// <summary><c>true</c> once all ritual steps have completed.</summary>
        bool IsCompleted { get; }

        /// <summary>Zero-based index of the active ritual step.</summary>
        int CurrentStepIndex { get; }

        /// <summary>Identifier of the active ritual step.</summary>
        string CurrentStepId { get; }

        /// <summary>Starts or restarts the ritual from step 0.</summary>
        void StartRitual();

        /// <summary>Skips the currently active ritual step.</summary>
        void SkipCurrentStep();

        /// <summary>Resets and restarts the ritual cleanly.</summary>
        void RestartRitual();
    }

    /// <summary>
    /// Contract exposing the currently active player rig (FlatPlayer or XRRig) without coupling UI to Player assembly.
    /// </summary>
    public interface IRigSwitcherService
    {
        /// <summary><c>true</c> when the 6DoF XR rig is currently active; <c>false</c> for FlatPlayer.</summary>
        bool IsXRRigActive { get; }

        /// <summary>Root GameObject of the currently active player rig.</summary>
        GameObject ActiveRig { get; }

        /// <summary>Active main camera belonging to the active player rig.</summary>
        Camera ActiveCamera { get; }

        /// <summary>Active head/eye transform belonging to the active player rig.</summary>
        Transform ActiveHeadTransform { get; }
    }
}
