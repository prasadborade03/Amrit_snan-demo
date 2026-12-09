using Snan.Core;
using Snan.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Primary title screen: Play Mode selector (Flat Mode / VR Mode), Begin Snan,
    /// Language, Settings, Controls, Credits, and Quit/Reload.
    /// </summary>
    public sealed class MainMenuScreen : ScreenBase
    {
        [SerializeField] private UIManager uiManager;
        [SerializeField] private Button flatModeButton;
        [SerializeField] private Button vrModeButton;
        [SerializeField] private LocalizedText modeStatusText;
        [SerializeField] private Button beginSnanButton;
        [SerializeField] private Button languageButton;
        [SerializeField] private Button settingsButton;
        [SerializeField] private Button controlsButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button quitButton;

        /// <summary>Gets the currently selected play mode preference.</summary>
        public PlayModePreference SelectedMode
        {
            get
            {
                if (Services.TryGet(out ISettingsService settings))
                {
                    return settings.PlayModePreference;
                }

                return PlayModePreference.Flat;
            }
        }

        private void Awake()
        {
            if (flatModeButton != null) flatModeButton.onClick.AddListener(OnFlatModeClicked);
            if (vrModeButton != null) vrModeButton.onClick.AddListener(OnVrModeClicked);
            if (beginSnanButton != null) beginSnanButton.onClick.AddListener(OnBeginClicked);
            if (languageButton != null) languageButton.onClick.AddListener(OnLanguageClicked);
            if (settingsButton != null) settingsButton.onClick.AddListener(OnSettingsClicked);
            if (controlsButton != null) controlsButton.onClick.AddListener(OnControlsClicked);
            if (creditsButton != null) creditsButton.onClick.AddListener(OnCreditsClicked);
            if (quitButton != null) quitButton.onClick.AddListener(OnQuitClicked);
        }

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(
            UIManager manager,
            Button beginBtn,
            Button langBtn,
            Button settingsBtn,
            Button controlsBtn,
            Button creditsBtn,
            Button quitBtn)
        {
            uiManager = manager;
            beginSnanButton = beginBtn;
            languageButton = langBtn;
            settingsButton = settingsBtn;
            controlsButton = controlsBtn;
            creditsButton = creditsBtn;
            quitButton = quitBtn;
        }

        /// <summary>
        /// Assigns Flat Mode / VR Mode selector UI references from builder scripts.
        /// </summary>
        public void ConfigureModes(Button flatBtn, Button vrBtn, LocalizedText statusLoc)
        {
            flatModeButton = flatBtn;
            vrModeButton = vrBtn;
            modeStatusText = statusLoc;
            RefreshModeVisuals(SelectedMode, vrReady: PlatformInfo.IsXRActive);
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            base.OnShown();
            RefreshModeVisuals(SelectedMode, vrReady: PlatformInfo.IsXRActive);
        }

        /// <summary>Selects Flat Mode (WASD + Mouse) and updates preference + visual feedback.</summary>
        public void SelectFlatMode()
        {
            if (Services.TryGet(out ISettingsService settings))
            {
                settings.PlayModePreference = PlayModePreference.Flat;
                settings.Save();
            }

            RefreshModeVisuals(PlayModePreference.Flat, vrReady: PlatformInfo.IsXRActive);
        }

        /// <summary>
        /// Selects VR Mode (6DoF XR) and checks/initializes XR cleanly, displaying a localized status message
        /// if no XR headset or runtime is active (e.g., on WebGL or desktop without headset).
        /// </summary>
        /// <returns><c>true</c> if XR runtime is active; otherwise <c>false</c>.</returns>
        public bool SelectVrMode()
        {
            if (Services.TryGet(out ISettingsService settings))
            {
                settings.PlayModePreference = PlayModePreference.VR;
                settings.Save();
            }

            bool xrReady = PlatformInfo.IsXRActive || PlatformInfo.TryEnsureXRInitialized();
            RefreshModeVisuals(PlayModePreference.VR, xrReady);
            if (!xrReady)
            {
                uiManager?.ShowNotice("ui.mode.vr_unavailable");
            }

            return xrReady;
        }

        private void OnFlatModeClicked()
        {
            PlayUiClick();
            SelectFlatMode();
        }

        private void OnVrModeClicked()
        {
            PlayUiClick();
            SelectVrMode();
        }

        private void OnBeginClicked()
        {
            PlayUiClick();
            if (SelectedMode == PlayModePreference.VR)
            {
                bool xrReady = PlatformInfo.IsXRActive || PlatformInfo.TryEnsureXRInitialized();
                if (!xrReady)
                {
                    RefreshModeVisuals(PlayModePreference.VR, vrReady: false);
                    uiManager?.ShowNotice("ui.mode.vr_unavailable");
                    return;
                }
            }

            uiManager?.OpenDipCountPicker();
        }

        private void RefreshModeVisuals(PlayModePreference mode, bool vrReady)
        {
            Color activeBg = Theme != null ? Theme.saffron : new Color(0.482f, 0.161f, 0.490f, 1f);
            Color activeText = Theme != null ? Theme.creamText : new Color(0.918f, 0.910f, 0.898f, 1f);
            Color inactiveBg = Theme != null ? Theme.sandalwood : new Color(0.933f, 0.769f, 0.545f, 1f);
            Color inactiveText = Theme != null ? Theme.ink : new Color(0.169f, 0.020f, 0.286f, 1f);
            Color warnColor = Theme != null ? Theme.kumkum : new Color(0.557f, 0.141f, 0.302f, 1f);

            ApplyButtonStyle(flatModeButton, mode == PlayModePreference.Flat ? activeBg : inactiveBg, mode == PlayModePreference.Flat ? activeText : inactiveText);
            ApplyButtonStyle(vrModeButton, mode == PlayModePreference.VR ? activeBg : inactiveBg, mode == PlayModePreference.VR ? activeText : inactiveText);

            if (modeStatusText != null)
            {
                string key = mode == PlayModePreference.Flat
                    ? "ui.mode.flat_active"
                    : (vrReady ? "ui.mode.vr_active" : "ui.mode.vr_unavailable");
                modeStatusText.SetKey(key);

                TMP_Text tmp = modeStatusText.GetComponent<TMP_Text>();
                if (tmp != null)
                {
                    tmp.color = (mode == PlayModePreference.VR && !vrReady) ? warnColor : inactiveText;
                }
            }
        }

        private static void ApplyButtonStyle(Button btn, Color bg, Color labelColor)
        {
            if (btn == null) return;
            if (btn.targetGraphic is Graphic g)
            {
                g.color = bg;
            }

            TMP_Text tmp = btn.GetComponentInChildren<TMP_Text>(true);
            if (tmp != null)
            {
                tmp.color = labelColor;
            }
        }

        private void OnLanguageClicked()
        {
            PlayUiClick();
            uiManager?.OpenLanguageSelect(pushOnStack: true);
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

        private void OnCreditsClicked()
        {
            PlayUiClick();
            uiManager?.OpenCredits();
        }

        private void OnQuitClicked()
        {
            PlayUiClick();
            if (PlatformInfo.IsWebGL)
            {
                uiManager?.OpenClickToBegin();
                return;
            }

            if (Application.isEditor)
            {
                uiManager?.OpenClickToBegin();
            }
            else
            {
                Application.Quit();
            }
        }
    }
}
