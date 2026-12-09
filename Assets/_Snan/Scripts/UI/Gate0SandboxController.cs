using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Gate-0 Devanagari verification and sandbox test controller for <c>99_Sandbox_Test</c>.
    /// Displays the 3 canonical Devanagari test strings, live localization sample, and 1/2/3/4 keyboard toggles.
    /// </summary>
    public sealed class Gate0SandboxController : MonoBehaviour
    {
        /// <summary>Canonical Gate-0 test string 1 (Snan mantra opening).</summary>
        public const string Gate0String1 = "\u0917\u0919\u094D\u0917\u0947 \u091A \u092F\u092E\u0941\u0928\u0947 \u091A\u0948\u0935 \u0917\u094B\u0926\u093E\u0935\u0930\u093F \u0938\u0930\u0938\u094D\u0935\u0924\u093F";
        /// <summary>Canonical Gate-0 test string 2 (Conjuncts ksha, jna, shri, krishna).</summary>
        public const string Gate0String2 = "\u0915\u094D\u0937\u092E\u093E \u091C\u094D\u091E\u093E\u0928 \u0936\u094D\u0930\u0940 \u0915\u0943\u0937\u094D\u0923";
        /// <summary>Canonical Gate-0 test string 3 (Marathi UI matras and conjuncts).</summary>
        public const string Gate0String3 = "\u092E\u0930\u093E\u0920\u0940 \u0938\u0947\u091F\u093F\u0902\u0917\u094D\u091C \u0909\u092A\u0936\u0940\u0930\u094D\u0937\u0915\u0947";

        [SerializeField] private TMP_Text statusText;
        [SerializeField] private TMP_Text backendLabelText;
        [SerializeField] private TMP_Text sampleLine1Text;
        [SerializeField] private TMP_Text sampleLine2Text;
        [SerializeField] private TMP_Text sampleLine3Text;
        [SerializeField] private Button englishButton;
        [SerializeField] private Button hindiButton;
        [SerializeField] private Button marathiButton;
        [SerializeField] private Button toggleBackendButton;
        [SerializeField] private bool startInFreeRoam = true;

        private string _lastInteractionStatus = string.Empty;
        private Canvas _canvas;
        private GraphicRaycaster _raycaster;
        private bool _diagnosticsRequested;

        private void Awake()
        {
            _canvas = GetComponentInParent<Canvas>();
            _raycaster = _canvas != null ? _canvas.GetComponent<GraphicRaycaster>() : null;
            if (!startInFreeRoam) SetPanelVisible(false);
            if (englishButton != null) englishButton.onClick.AddListener(() => SetLanguage(LanguageId.English));
            if (hindiButton != null) hindiButton.onClick.AddListener(() => SetLanguage(LanguageId.Hindi));
            if (marathiButton != null) marathiButton.onClick.AddListener(() => SetLanguage(LanguageId.Marathi));
            if (toggleBackendButton != null) toggleBackendButton.onClick.AddListener(ToggleTextBackend);
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LanguageChanged>(OnLanguageChanged);
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Subscribe<PauseChanged>(OnPauseChanged);
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LanguageChanged>(OnLanguageChanged);
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
            EventBus.Unsubscribe<PauseChanged>(OnPauseChanged);
        }

        private void Start()
        {
            if (startInFreeRoam && Services.TryGet(out ExperienceStateMachine stateMachine) &&
                stateMachine.Current == ExperienceState.Boot)
            {
                stateMachine.GoTo(ExperienceState.FreeRoam);
            }

            if (sampleLine1Text != null) sampleLine1Text.text = Gate0String1;
            if (sampleLine2Text != null) sampleLine2Text.text = Gate0String2;
            if (sampleLine3Text != null) sampleLine3Text.text = Gate0String3;
            RefreshStatus();
        }

        private void Update()
        {
            if (!startInFreeRoam && Services.TryGet(out ExperienceStateMachine state))
            {
                bool inGameplay = !state.IsPaused && (state.Current == ExperienceState.FreeRoam || state.Current == ExperienceState.Ritual);
                if (inGameplay && Keyboard.current != null && Keyboard.current.f8Key.wasPressedThisFrame)
                    _diagnosticsRequested = !_diagnosticsRequested;
                bool visible = inGameplay && _diagnosticsRequested;
                SetPanelVisible(visible);
                if (!visible) return;
            }
            Keyboard kb = Keyboard.current;
            if (kb == null)
            {
                return;
            }

            if (kb.digit1Key.wasPressedThisFrame) SetLanguage(LanguageId.English);
            else if (kb.digit2Key.wasPressedThisFrame) SetLanguage(LanguageId.Hindi);
            else if (kb.digit3Key.wasPressedThisFrame) SetLanguage(LanguageId.Marathi);
            else if (kb.digit4Key.wasPressedThisFrame) ToggleTextBackend();
        }

        private void SetPanelVisible(bool visible)
        {
            if (_canvas != null) _canvas.enabled = visible;
            if (_raycaster != null) _raycaster.enabled = visible;
        }

        /// <summary>
        /// Invoked by the sandbox <c>RitualAnchor</c> UnityEvent when hold-to-interact completes.
        /// </summary>
        public void NotifyAnchorInteracted()
        {
            _lastInteractionStatus = Services.TryGet(out ILocalizationService l10n)
                ? l10n.Get("sandbox.interact_done")
                : "Ritual Anchor interaction completed.";
            RefreshStatus();
        }

        /// <summary>
        /// Assigns Gate-0 sandbox UI references from editor scene builder scripts.
        /// </summary>
        public void Configure(
            TMP_Text status,
            TMP_Text backendLabel,
            TMP_Text line1,
            TMP_Text line2,
            TMP_Text line3,
            Button enBtn,
            Button hiBtn,
            Button mrBtn,
            Button backendBtn)
        {
            statusText = status;
            backendLabelText = backendLabel;
            sampleLine1Text = line1;
            sampleLine2Text = line2;
            sampleLine3Text = line3;
            englishButton = enBtn;
            hindiButton = hiBtn;
            marathiButton = mrBtn;
            toggleBackendButton = backendBtn;
        }

        private void SetLanguage(LanguageId language)
        {
            if (Services.TryGet(out ISettingsService settings))
            {
                settings.Language = language;
                settings.Save();
            }
            else if (Services.TryGet(out ILocalizationService l10n))
            {
                l10n.SetLanguage(language);
            }

            RefreshStatus();
        }

        private void ToggleTextBackend()
        {
            if (!Services.TryGet(out ISettingsService settings))
            {
                return;
            }

            settings.TextBackend = settings.TextBackend == TextBackend.Tmp
                ? TextBackend.Prebaked
                : TextBackend.Tmp;
            settings.Save();
            RefreshStatus();
        }

        private void RefreshStatus()
        {
            LanguageId lang = Services.TryGet(out ILocalizationService l10n)
                ? l10n.Current
                : LanguageId.English;

            TextBackend backend = Services.TryGet(out ISettingsService settings)
                ? settings.TextBackend
                : TextBackend.Tmp;

            if (backendLabelText != null)
            {
                string key = backend == TextBackend.Prebaked ? "ui.text_backend.prebaked" : "ui.text_backend.tmp";
                backendLabelText.text = l10n != null ? l10n.Get(key) : backend.ToString();
            }

            if (statusText != null)
            {
                string baseLine = "Lang: " + lang.ToCode().ToUpperInvariant() + " | Backend: " + backend;
                statusText.text = string.IsNullOrEmpty(_lastInteractionStatus)
                    ? baseLine
                    : baseLine + " — " + _lastInteractionStatus;
            }
        }

        private void OnLanguageChanged(LanguageChanged evt)
        {
            RefreshStatus();
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            RefreshStatus();
        }

        private void OnPauseChanged(PauseChanged evt)
        {
            if (evt.Paused && Services.TryGet(out ILocalizationService l10n))
            {
                _lastInteractionStatus = l10n.Get("ui.click_to_resume");
            }
            else if (!evt.Paused)
            {
                _lastInteractionStatus = string.Empty;
            }

            RefreshStatus();
        }
    }
}
