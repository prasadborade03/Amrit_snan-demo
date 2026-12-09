using Snan.Core;
using Snan.Localization;
using UnityEngine;

namespace Snan.Ritual
{
    /// <summary>
    /// Rule determining how a <see cref="RitualStepSO"/> completes.
    /// </summary>
    public enum RitualCompletionType
    {
        /// <summary>Complete via single tap interaction on the target <c>RitualAnchor</c>.</summary>
        Anchor = 0,
        /// <summary>Complete via hold interaction on the target <c>RitualAnchor</c>.</summary>
        HoldAnchor = 1,
        /// <summary>Complete after <see cref="RitualStepSO.Duration"/> seconds (skippable).</summary>
        Timer = 2,
        /// <summary>Complete once <see cref="DipCounter"/> reaches the required dip count (3/5/7).</summary>
        DipCount = 3,
        /// <summary>Complete once the mantra recitation finishes or is skipped.</summary>
        MantraFinished = 4,
        /// <summary>Complete only when explicitly advanced or skipped.</summary>
        Manual = 5,
        /// <summary>Complete when the player enters the river water / enter anchor.</summary>
        EnterWater = 6,
        /// <summary>Complete when the player returns out of the river onto the ghat steps.</summary>
        ExitWater = 7
    }

    /// <summary>
    /// Data-driven definition of a single step in the Amrit Snan ritual sequence.
    /// </summary>
    [CreateAssetMenu(menuName = "Snan/Ritual/Ritual Step", fileName = "RitualStep")]
    public sealed class RitualStepSO : ScriptableObject
    {
        [Header("Identity & Localization")]
        [SerializeField] private string id = "step";
        [SerializeField] private string titleKey = "step.arrival.title";
        [SerializeField] private string instructionKey = "step.arrival.instr";
        [SerializeField] private string subtitleKey = "";

        [Header("Completion Rule")]
        [SerializeField] private string anchorId = "";
        [SerializeField] private RitualCompletionType completion = RitualCompletionType.Anchor;
        [SerializeField] private float holdSeconds = 0f;
        [SerializeField] private float duration = 4.0f;
        [SerializeField] private bool optional = false;
        [SerializeField] private string xrGesture = "";

        [Header("Audio & Mantra")]
        [SerializeField] private LocalizedAudioSet voByLanguage;
        [SerializeField] private AudioClip[] voClipsByLanguage = new AudioClip[3];
        [SerializeField] private string autoPlayChimeCue = "";
        [SerializeField] private string mantraId = "";
        [SerializeField] private AudioClip mantraClip;
        [TextArea(2, 4)] [SerializeField] private string mantraDevanagari = "";
        [TextArea(2, 4)] [SerializeField] private string mantraTransliteration = "";
        [SerializeField] private string mantraMeaningKey = "mantra.snan.meaning";

        [Header("Atmosphere")]
        [Range(0f, 1f)] [SerializeField] private float dawnTarget = 0f;
        [SerializeField] private float dawnTransitionSeconds = 4.0f;

        /// <summary>Unique step identifier (e.g., <c>arrival</c>, <c>pranam</c>, <c>dips</c>).</summary>
        public string Id => id;

        /// <summary>Localization key for the HUD step title.</summary>
        public string TitleKey => titleKey;

        /// <summary>Localization key for the HUD step instruction.</summary>
        public string InstructionKey => instructionKey;

        /// <summary>Optional voice-over subtitle key.</summary>
        public string SubtitleKey => string.IsNullOrEmpty(subtitleKey) ? instructionKey : subtitleKey;

        /// <summary>Target <c>RitualAnchor.AnchorId</c> if applicable.</summary>
        public string AnchorId => anchorId;

        /// <summary>Completion rule governing step progression.</summary>
        public RitualCompletionType Completion => completion;

        /// <summary>Hold duration in seconds for <see cref="RitualCompletionType.HoldAnchor"/>.</summary>
        public float HoldSeconds => holdSeconds;

        /// <summary>Timer or fallback duration in seconds.</summary>
        public float Duration => duration;

        /// <summary><c>true</c> if this step can be optionally skipped.</summary>
        public bool Optional => optional;

        /// <summary>Informational XR gesture hint identifier for Phase 9.</summary>
        public string XRGesture => xrGesture;

        /// <summary>Localized voice-over clip set.</summary>
        public LocalizedAudioSet VoByLanguage => voByLanguage;

        /// <summary>Optional direct clip array indexed by <see cref="LanguageId"/>.</summary>
        public AudioClip[] VoClipsByLanguage => voClipsByLanguage;

        /// <summary>Optional SFX cue id played when entering this step (e.g., <c>conch</c>, <c>temple_bell</c>).</summary>
        public string AutoPlayChimeCue => autoPlayChimeCue;

        /// <summary>Mantra identifier (e.g., <c>snan</c>, <c>arghya</c>).</summary>
        public string MantraId => mantraId;

        /// <summary>Dedicated mantra audio clip (e.g., Sanskrit recitation / chant).</summary>
        public AudioClip MantraClip => mantraClip;

        /// <summary>Devanagari script text shown in <c>MantraPanel</c>.</summary>
        public string MantraDevanagari => mantraDevanagari;

        /// <summary>Latin transliteration text shown in <c>MantraPanel</c>.</summary>
        public string MantraTransliteration => mantraTransliteration;

        /// <summary>Localization key for the mantra meaning tier.</summary>
        public string MantraMeaningKey => mantraMeaningKey;

        /// <summary>Target normalized dawn progression [0, 1] when entering this step.</summary>
        public float DawnTarget => dawnTarget;

        /// <summary>Atmosphere transition duration in seconds.</summary>
        public float DawnTransitionSeconds => dawnTransitionSeconds;

        /// <summary>
        /// Resolves the best available voice-over clip for <paramref name="language"/>.
        /// </summary>
        public AudioClip ResolveVoiceClip(LanguageId language)
        {
            if (voByLanguage != null)
            {
                AudioClip fromSet = voByLanguage.GetClip(language);
                if (fromSet != null)
                {
                    return fromSet;
                }
            }

            if (voClipsByLanguage != null)
            {
                int idx = (int)language;
                if (idx >= 0 && idx < voClipsByLanguage.Length && voClipsByLanguage[idx] != null)
                {
                    return voClipsByLanguage[idx];
                }

                if (voClipsByLanguage.Length > 0 && voClipsByLanguage[0] != null)
                {
                    return voClipsByLanguage[0];
                }
            }

            return null;
        }

        /// <summary>
        /// Programmatic configuration helper used by editor setup generators and unit tests.
        /// </summary>
        public void Configure(
            string stepId,
            string title,
            string instruction,
            string targetAnchorId,
            RitualCompletionType completionType,
            float holdSec = 0f,
            float stepDuration = 4f,
            float targetDawn = 0f,
            bool isOptional = false,
            string gesture = "",
            string chimeCue = "",
            string voSubtitleKey = "",
            string mantraIdentifier = "",
            AudioClip mantraAudio = null,
            string devanagari = "",
            string transliteration = "",
            string meaningKey = "mantra.snan.meaning",
            LocalizedAudioSet localizedVo = null,
            float dawnSeconds = 4.0f)
        {
            id = stepId;
            titleKey = title;
            instructionKey = instruction;
            anchorId = targetAnchorId;
            completion = completionType;
            holdSeconds = holdSec;
            duration = stepDuration;
            dawnTarget = Mathf.Clamp01(targetDawn);
            optional = isOptional;
            xrGesture = gesture;
            autoPlayChimeCue = chimeCue;
            subtitleKey = voSubtitleKey;
            mantraId = mantraIdentifier;
            mantraClip = mantraAudio;
            mantraDevanagari = devanagari;
            mantraTransliteration = transliteration;
            mantraMeaningKey = meaningKey;
            voByLanguage = localizedVo;
            dawnTransitionSeconds = Mathf.Max(0.1f, dawnSeconds);
        }
    }
}
