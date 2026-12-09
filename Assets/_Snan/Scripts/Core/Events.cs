namespace Snan.Core
{
    /// <summary>
    /// Published when the active ritual step changes.
    /// </summary>
    public readonly struct RitualStepChanged
    {
        /// <summary>Identifier of the active ritual step.</summary>
        public readonly string StepId;
        /// <summary>Zero-based index of the active step.</summary>
        public readonly int Index;

        /// <summary>
        /// Initializes a new <see cref="RitualStepChanged"/> event.
        /// </summary>
        /// <param name="stepId">Identifier of the active ritual step.</param>
        /// <param name="index">Zero-based index of the active step.</param>
        public RitualStepChanged(string stepId, int index)
        {
            StepId = stepId;
            Index = index;
        }
    }

    /// <summary>
    /// Published when a sacred dip completes and emerges.
    /// </summary>
    public readonly struct DipCompleted
    {
        /// <summary>Completed dip count so far.</summary>
        public readonly int Count;
        /// <summary>Target dip count selected by the user (3, 5, or 7).</summary>
        public readonly int Required;

        /// <summary>
        /// Initializes a new <see cref="DipCompleted"/> event.
        /// </summary>
        /// <param name="count">Completed dip count so far.</param>
        /// <param name="required">Target dip count selected by the user.</param>
        public DipCompleted(int count, int required)
        {
            Count = count;
            Required = required;
        }
    }

    /// <summary>
    /// Published when the camera crosses below or above the water surface.
    /// </summary>
    public readonly struct SubmergedChanged
    {
        /// <summary><c>true</c> if the player camera is submerged; otherwise <c>false</c>.</summary>
        public readonly bool IsSubmerged;

        /// <summary>
        /// Initializes a new <see cref="SubmergedChanged"/> event.
        /// </summary>
        /// <param name="isSubmerged"><c>true</c> if submerged; otherwise <c>false</c>.</param>
        public SubmergedChanged(bool isSubmerged)
        {
            IsSubmerged = isSubmerged;
        }
    }

    /// <summary>
    /// Published when the active UI and narration language changes.
    /// </summary>
    public readonly struct LanguageChanged
    {
        /// <summary>The newly active language.</summary>
        public readonly LanguageId Language;

        /// <summary>
        /// Initializes a new <see cref="LanguageChanged"/> event.
        /// </summary>
        /// <param name="language">The newly active language.</param>
        public LanguageChanged(LanguageId language)
        {
            Language = language;
        }
    }

    /// <summary>
    /// Published when any user setting is updated or reset.
    /// </summary>
    public readonly struct SettingsChanged
    {
        /// <summary>Name of the modified setting key, or <c>all</c> on reset/load.</summary>
        public readonly string Key;

        /// <summary>
        /// Initializes a new <see cref="SettingsChanged"/> event.
        /// </summary>
        /// <param name="key">Name of the modified setting key.</param>
        public SettingsChanged(string key)
        {
            Key = key;
        }
    }

    /// <summary>
    /// Published when the pause overlay state toggles.
    /// </summary>
    public readonly struct PauseChanged
    {
        /// <summary><c>true</c> when paused; <c>false</c> when resumed.</summary>
        public readonly bool Paused;

        /// <summary>
        /// Initializes a new <see cref="PauseChanged"/> event.
        /// </summary>
        /// <param name="paused"><c>true</c> when paused; <c>false</c> when resumed.</param>
        public PauseChanged(bool paused)
        {
            Paused = paused;
        }
    }

    /// <summary>
    /// Published when the <see cref="ExperienceStateMachine"/> enters a new state.
    /// </summary>
    public readonly struct ExperienceStateChanged
    {
        /// <summary>The newly entered experience state.</summary>
        public readonly ExperienceState State;

        /// <summary>
        /// Initializes a new <see cref="ExperienceStateChanged"/> event.
        /// </summary>
        /// <param name="state">The newly entered experience state.</param>
        public ExperienceStateChanged(ExperienceState state)
        {
            State = state;
        }
    }

    /// <summary>
    /// Published when the player's interaction probe gains, updates, or loses focus on an interactable target.
    /// </summary>
    public readonly struct InteractionFocusChanged
    {
        /// <summary><c>true</c> if an interactable target is currently in focus.</summary>
        public readonly bool HasTarget;
        /// <summary>Localization key for the prompt text.</summary>
        public readonly string PromptKey;
        /// <summary>Required hold duration in seconds (0 for tap).</summary>
        public readonly float HoldSeconds;
        /// <summary><c>true</c> if the actor can currently interact with the focused target.</summary>
        public readonly bool CanInteract;

        /// <summary>
        /// Initializes a new <see cref="InteractionFocusChanged"/> event.
        /// </summary>
        /// <param name="hasTarget"><c>true</c> if an interactable target is in focus.</param>
        /// <param name="promptKey">Localization key for the prompt text.</param>
        /// <param name="holdSeconds">Required hold duration in seconds.</param>
        /// <param name="canInteract"><c>true</c> if interaction is currently allowed.</param>
        public InteractionFocusChanged(bool hasTarget, string promptKey, float holdSeconds, bool canInteract)
        {
            HasTarget = hasTarget;
            PromptKey = promptKey;
            HoldSeconds = holdSeconds;
            CanInteract = canInteract;
        }
    }

    /// <summary>
    /// Published while a hold-to-confirm interaction progresses or cancels.
    /// </summary>
    public readonly struct HoldProgressChanged
    {
        /// <summary><c>true</c> while a hold is actively progressing.</summary>
        public readonly bool IsHolding;
        /// <summary>Normalized hold progress in [0, 1].</summary>
        public readonly float Progress;

        /// <summary>
        /// Initializes a new <see cref="HoldProgressChanged"/> event.
        /// </summary>
        /// <param name="isHolding"><c>true</c> while holding.</param>
        /// <param name="progress">Normalized hold progress in [0, 1].</param>
        public HoldProgressChanged(bool isHolding, float progress)
        {
            IsHolding = isHolding;
            Progress = progress;
        }
    }

    /// <summary>
    /// Published when the active physical input scheme changes (e.g., KeyboardMouse to Gamepad or XR).
    /// </summary>
    public readonly struct InputSchemeChanged
    {
        /// <summary>Newly active input scheme.</summary>
        public readonly InputScheme Scheme;

        /// <summary>
        /// Initializes a new <see cref="InputSchemeChanged"/> event.
        /// </summary>
        /// <param name="scheme">Newly active input scheme.</param>
        public InputSchemeChanged(InputScheme scheme)
        {
            Scheme = scheme;
        }
    }

    /// <summary>
    /// Published by <c>SubtitleSource</c> when a narration or mantra subtitle begins, updates, or clears.
    /// </summary>
    public readonly struct SubtitleChanged
    {
        /// <summary><c>true</c> to display the subtitle; <c>false</c> to hide.</summary>
        public readonly bool Visible;
        /// <summary>Localization key for the subtitle text.</summary>
        public readonly string Key;
        /// <summary>Display duration in seconds (0 = stay until cleared).</summary>
        public readonly float DurationSeconds;

        /// <summary>
        /// Initializes a new <see cref="SubtitleChanged"/> event.
        /// </summary>
        /// <param name="visible"><c>true</c> to show; <c>false</c> to hide.</param>
        /// <param name="key">Localization key.</param>
        /// <param name="durationSeconds">Display duration in seconds.</param>
        public SubtitleChanged(bool visible, string key, float durationSeconds)
        {
            Visible = visible;
            Key = key;
            DurationSeconds = durationSeconds;
        }
    }

    /// <summary>
    /// Published when mantra panel content or visibility updates.
    /// </summary>
    public readonly struct MantraChanged
    {
        /// <summary><c>true</c> to show the mantra panel; <c>false</c> to hide.</summary>
        public readonly bool Visible;
        /// <summary>Devanagari script text.</summary>
        public readonly string Devanagari;
        /// <summary>Latin transliteration text.</summary>
        public readonly string Transliteration;
        /// <summary>Localization key for the meaning text.</summary>
        public readonly string MeaningKey;

        /// <summary>
        /// Initializes a new <see cref="MantraChanged"/> event.
        /// </summary>
        public MantraChanged(bool visible, string devanagari, string transliteration, string meaningKey)
        {
            Visible = visible;
            Devanagari = devanagari;
            Transliteration = transliteration;
            MeaningKey = meaningKey;
        }
    }

    /// <summary>
    /// Published when a screen fade (e.g., scene transition or VR blink-dip) is requested.
    /// </summary>
    public readonly struct ScreenFadeRequested
    {
        /// <summary>Target opacity in [0, 1].</summary>
        public readonly float TargetAlpha;
        /// <summary>Fade duration in seconds.</summary>
        public readonly float DurationSeconds;
        /// <summary>Fade overlay color.</summary>
        public readonly UnityEngine.Color TintColor;

        /// <summary>
        /// Initializes a new <see cref="ScreenFadeRequested"/> event.
        /// </summary>
        public ScreenFadeRequested(float targetAlpha, float durationSeconds, UnityEngine.Color tintColor)
        {
            TargetAlpha = targetAlpha;
            DurationSeconds = durationSeconds;
            TintColor = tintColor;
        }
    }

    /// <summary>
    /// Published when the user clicks Skip on the Mantra Panel.
    /// </summary>
    public readonly struct MantraSkipRequested
    {
    }

    /// <summary>
    /// Published when the user clicks Recite on the Mantra Panel.
    /// </summary>
    public readonly struct MantraReciteRequested
    {
    }

    /// <summary>
    /// Published when mantra music play/pause state changes.
    /// </summary>
    public readonly struct MantraMusicStateChanged
    {
        /// <summary><c>true</c> if mantra music is currently playing.</summary>
        public readonly bool IsPlaying;
        /// <summary><c>true</c> if a mantra clip is loaded and playable.</summary>
        public readonly bool HasClip;

        /// <summary>
        /// Initializes a new <see cref="MantraMusicStateChanged"/> event.
        /// </summary>
        public MantraMusicStateChanged(bool isPlaying, bool hasClip)
        {
            IsPlaying = isPlaying;
            HasClip = hasClip;
        }
    }

    /// <summary>
    /// Published when Surya Arghya facing alignment changes while inside the Arghya anchor.
    /// </summary>
    public readonly struct ArghyaFacingStatusChanged
    {
        /// <summary><c>true</c> when the player is inside the Arghya zone.</summary>
        public readonly bool InZone;
        /// <summary><c>true</c> when the player is facing within tolerance of East/anchor forward.</summary>
        public readonly bool IsAligned;

        /// <summary>
        /// Initializes a new <see cref="ArghyaFacingStatusChanged"/> event.
        /// </summary>
        public ArghyaFacingStatusChanged(bool inZone, bool isAligned)
        {
            InZone = inZone;
            IsAligned = isAligned;
        }
    }

    /// <summary>
    /// Published when a ritual run starts or restarts so HUD/dip state resets cleanly.
    /// </summary>
    public readonly struct RitualStarted
    {
        /// <summary>Required sacred dip count (3, 5, or 7) for this run.</summary>
        public readonly int RequiredDips;

        /// <summary>
        /// Initializes a new <see cref="RitualStarted"/> event.
        /// </summary>
        public RitualStarted(int requiredDips)
        {
            RequiredDips = requiredDips;
        }
    }

    /// <summary>
    /// Published by <c>PlatformRigSwitcher</c> when the active player rig (Flat or XR) is selected or switched.
    /// </summary>
    public readonly struct ActiveRigChanged
    {
        /// <summary><c>true</c> when the 6DoF XR rig is active; <c>false</c> for FlatPlayer.</summary>
        public readonly bool IsXRActive;
        /// <summary>The active player rig root GameObject.</summary>
        public readonly UnityEngine.GameObject ActiveRig;
        /// <summary>The active main camera.</summary>
        public readonly UnityEngine.Camera ActiveCamera;

        /// <summary>
        /// Initializes a new <see cref="ActiveRigChanged"/> event.
        /// </summary>
        public ActiveRigChanged(bool isXRActive, UnityEngine.GameObject activeRig, UnityEngine.Camera activeCamera)
        {
            IsXRActive = isXRActive;
            ActiveRig = activeRig;
            ActiveCamera = activeCamera;
        }
    }

    /// <summary>
    /// Published by <c>ProcessionDirector</c> when the ceremonial Peshwai procession completes
    /// and the conch cue signals that public bathing has opened.
    /// </summary>
    public readonly struct ProcessionConchTriggered
    {
        /// <summary>World-space position where the conch cue sounded.</summary>
        public readonly UnityEngine.Vector3 CuePosition;

        /// <summary>
        /// Initializes a new <see cref="ProcessionConchTriggered"/> event.
        /// </summary>
        /// <param name="cuePosition">World-space position of the conch cue.</param>
        public ProcessionConchTriggered(UnityEngine.Vector3 cuePosition)
        {
            CuePosition = cuePosition;
        }
    }
}
