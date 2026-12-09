using Snan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Language selection screen offering large buttons for English, हिन्दी, and मराठी (each in its own script).
    /// </summary>
    public sealed class LanguageSelectScreen : ScreenBase
    {
        [SerializeField] private UIManager uiManager;
        [SerializeField] private Button englishButton;
        [SerializeField] private Button hindiButton;
        [SerializeField] private Button marathiButton;
        [SerializeField] private Button backButton;

        private void Awake()
        {
            if (englishButton != null) englishButton.onClick.AddListener(() => SelectLanguage(LanguageId.English));
            if (hindiButton != null) hindiButton.onClick.AddListener(() => SelectLanguage(LanguageId.Hindi));
            if (marathiButton != null) marathiButton.onClick.AddListener(() => SelectLanguage(LanguageId.Marathi));
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
        }

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(UIManager manager, Button enBtn, Button hiBtn, Button mrBtn, Button backBtn = null)
        {
            uiManager = manager;
            englishButton = enBtn;
            hindiButton = hiBtn;
            marathiButton = mrBtn;
            backButton = backBtn;
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            if (backButton != null)
            {
                backButton.gameObject.SetActive(uiManager != null && uiManager.StackDepth > 1);
            }
        }

        /// <inheritdoc />
        public override bool HandleBack()
        {
            if (uiManager == null || uiManager.StackDepth <= 1)
            {
                return false;
            }

            OnBackClicked();
            return true;
        }

        private void SelectLanguage(LanguageId language)
        {
            PlayUiClick();
            if (Services.TryGet(out ISettingsService settings))
            {
                settings.Language = language;
                settings.Save();
            }
            else if (Services.TryGet(out ILocalizationService l10n))
            {
                l10n.SetLanguage(language);
            }

            if (uiManager != null)
            {
                if (uiManager.StackDepth > 1)
                {
                    uiManager.PopTopScreen();
                }
                else
                {
                    uiManager.OpenMainMenu();
                }
            }
        }

        private void OnBackClicked()
        {
            PlayUiClick();
            if (uiManager != null && uiManager.StackDepth > 1)
            {
                uiManager.PopTopScreen();
            }
        }
    }
}
