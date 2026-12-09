using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Gameplay HUD displaying active ritual step title/instruction, 3-7 lit/unlit diya dip counter,
    /// interaction prompt reference, and quick Menu/Fullscreen actions.
    /// Zero heap allocations in <see cref="Update"/>.
    /// </summary>
    public sealed class HudController : ScreenBase
    {
        [Header("HUD Elements")]
        [SerializeField] private UIManager uiManager;
        [SerializeField] private LocalizedText stepTitleText;
        [SerializeField] private LocalizedText stepInstructionText;
        [SerializeField] private TMP_Text dipCountNumericText;
        [SerializeField] private Image[] diyaIcons = System.Array.Empty<Image>();
        [SerializeField] private Sprite diyaLitSprite;
        [SerializeField] private Sprite diyaUnlitSprite;
        [SerializeField] private InteractionPrompt interactionPrompt;
        [SerializeField] private Button menuButton;
        [SerializeField] private Button mantraButton;

        private int _completedDips;
        private int _requiredDips = 3;
        private string _currentStepId = string.Empty;

        /// <inheritdoc />
        public override bool BlocksGameplay => false;

        /// <summary>Gets the embedded <see cref="InteractionPrompt"/> controller.</summary>
        public InteractionPrompt Prompt => interactionPrompt;

        private void Awake()
        {
            if (menuButton != null)
            {
                menuButton.onClick.AddListener(OnMenuClicked);
            }

            if (mantraButton != null)
            {
                mantraButton.onClick.AddListener(OnMantraClicked);
            }
        }

        private void OnEnable()
        {
            EventBus.Subscribe<RitualStarted>(OnRitualStarted);
            EventBus.Subscribe<RitualStepChanged>(OnRitualStepChanged);
            EventBus.Subscribe<DipCompleted>(OnDipCompleted);
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            RefreshDipCounter();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<RitualStarted>(OnRitualStarted);
            EventBus.Unsubscribe<RitualStepChanged>(OnRitualStepChanged);
            EventBus.Unsubscribe<DipCompleted>(OnDipCompleted);
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
        }

        /// <summary>
        /// Assigns serialized HUD references from builder scripts.
        /// </summary>
        public void Configure(
            UIManager manager,
            LocalizedText titleLoc,
            LocalizedText instrLoc,
            TMP_Text dipNumeric,
            Image[] diyas,
            Sprite litSprite,
            Sprite unlitSprite,
            InteractionPrompt prompt,
            Button menuBtn = null,
            Button mantraBtn = null)
        {
            uiManager = manager;
            stepTitleText = titleLoc;
            stepInstructionText = instrLoc;
            dipCountNumericText = dipNumeric;
            diyaIcons = diyas ?? System.Array.Empty<Image>();
            diyaLitSprite = litSprite;
            diyaUnlitSprite = unlitSprite;
            interactionPrompt = prompt;
            menuButton = menuBtn;
            if (mantraBtn != null) mantraButton = mantraBtn;
            RefreshDipCounter();
        }

        /// <summary>
        /// Updates the step title and instruction localization keys explicitly.
        /// </summary>
        public void SetStepKeys(string titleKey, string instructionKey)
        {
            if (stepTitleText != null) stepTitleText.SetKey(titleKey);
            if (stepInstructionText != null)
            {
                if (string.Equals(_currentStepId, "dips", System.StringComparison.Ordinal))
                {
                    stepInstructionText.SetKey(instructionKey);
                    stepInstructionText.SetArgs(_completedDips, _requiredDips);
                }
                else
                {
                    stepInstructionText.SetKey(instructionKey);
                }
            }
        }

        /// <summary>
        /// Updates the dip counter visuals directly.
        /// </summary>
        public void SetDipProgress(int completed, int required)
        {
            _completedDips = Mathf.Max(0, completed);
            _requiredDips = Mathf.Clamp(required, 1, 7);
            RefreshDipCounter();
            RefreshStepInstructionArgsIfNeeded();
        }

        private void OnRitualStarted(RitualStarted evt)
        {
            _completedDips = 0;
            _requiredDips = evt.RequiredDips > 0 ? evt.RequiredDips : _requiredDips;
            RefreshDipCounter();
            RefreshStepInstructionArgsIfNeeded();
        }

        private void OnRitualStepChanged(RitualStepChanged evt)
        {
            if (string.IsNullOrEmpty(evt.StepId))
            {
                return;
            }

            _currentStepId = evt.StepId;
            SetStepKeys("step." + evt.StepId + ".title", "step." + evt.StepId + ".instr");
        }

        private void OnDipCompleted(DipCompleted evt)
        {
            _completedDips = evt.Count;
            _requiredDips = evt.Required > 0 ? evt.Required : _requiredDips;
            RefreshDipCounter();
            RefreshStepInstructionArgsIfNeeded();
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (string.Equals(evt.Key, "defaultDipCount", System.StringComparison.Ordinal) ||
                string.Equals(evt.Key, "all", System.StringComparison.Ordinal))
            {
                if (Services.TryGet(out ISettingsService settings))
                {
                    _requiredDips = settings.DefaultDipCount;
                }

                RefreshDipCounter();
                RefreshStepInstructionArgsIfNeeded();
            }
        }

        private void RefreshStepInstructionArgsIfNeeded()
        {
            if (stepInstructionText != null && string.Equals(_currentStepId, "dips", System.StringComparison.Ordinal))
            {
                stepInstructionText.SetArgs(_completedDips, _requiredDips);
            }
        }

        private void RefreshDipCounter()
        {
            if (Services.TryGet(out ISettingsService settings))
            {
                _requiredDips = Mathf.Clamp(settings.DefaultDipCount, 3, 7);
            }

            if (dipCountNumericText != null)
            {
                dipCountNumericText.text = _completedDips + " / " + _requiredDips;
            }

            for (int i = 0; i < diyaIcons.Length; i++)
            {
                Image img = diyaIcons[i];
                if (img == null)
                {
                    continue;
                }

                bool visible = i < _requiredDips;
                img.gameObject.SetActive(visible);
                if (visible)
                {
                    bool lit = i < _completedDips;
                    Sprite s = lit ? diyaLitSprite : diyaUnlitSprite;
                    if (s != null)
                    {
                        img.sprite = s;
                    }

                    img.color = lit ? Color.white : new Color(0.75f, 0.72f, 0.66f, 0.65f);
                }
            }
        }

        private void OnMenuClicked()
        {
            PlayUiClick();
            uiManager?.OpenMainMenu();
        }

        private void OnMantraClicked()
        {
            PlayUiClick();
            uiManager?.ToggleMantraPanel();
        }
    }
}
