using Snan.Core;
using Snan.Platform;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Pause overlay with Resume, Settings, Controls, Main Menu, and WebGL "Click to resume" pointer-lock hint.
    /// </summary>
    public sealed class PauseScreen : ScreenBase
    {
        [SerializeField] private UIManager uiManager;
        [SerializeField] private Button resumeButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button mainMenuButton;
        [SerializeField] private LocalizedText clickToResumeHint;

        private void Awake()
        {
            if (resumeButton != null) resumeButton.onClick.AddListener(OnResumeClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (controlsButton != null) controlsButton.onClick.AddListener(OnControlsClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(
            UIManager manager,
            Button resumeBtn,
            Button settingsBtn,
            Button controlsBtn,
            Button mainMenuBtn,
            LocalizedText resumeHint)
        {
            uiManager = manager;
            resumeButton = resumeBtn;
            settingsButton = settingsBtn;
            controlsButton = controlsBtn;
            mainMenuButton = mainMenuBtn;
            clickToResumeHint = resumeHint;
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            if (clickToResumeHint != null)
            {
                bool showHint = PlatformInfo.IsWebGL || PlatformInfo.IsEditor;
                clickToResumeHint.gameObject.SetActive(showHint);
                if (showHint)
                {
                    clickToResumeHint.Refresh();
                }
            }
        }

        /// <inheritdoc />
        public override bool HandleBack()
        {
            OnResumeClicked();
            return true;
        }

        private void OnResumeClicked()
        {
            PlayUiClick();
            if (Services.TryGet(out ExperienceStateMachine sm))
            {
                sm.Resume();
            }
            else
            {
                uiManager?.ShowPause(false);
            }
        }

        private void OnSettingsClicked()
        {
            PlayUiClick();
            uiManager?.OpenSettings();
        }

        private void OnControlsClicked()
        {
            PlayUiClick();
            uiManager?.OpenControls();
        }

        private void OnMainMenuClicked()
        {
            PlayUiClick();
            uiManager?.OpenMainMenu();
        }
    }
}
