using Snan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Controls glyph chart screen adapting to Keyboard/Mouse, Gamepad, and Quest 2 XR controller schemes.
    /// </summary>
    public sealed class ControlsHelpScreen : ScreenBase
    {
        [SerializeField] private UIManager uiManager;
        [SerializeField] private Button kbmTabButton;
        [SerializeField] private Button gamepadTabButton;
        [SerializeField] private Button xrTabButton;
        [SerializeField] private LocalizedText schemeTitleText;
        [SerializeField] private LocalizedText schemeBodyText;
        [SerializeField] private Button backButton;

        private void Awake()
        {
            if (kbmTabButton != null) kbmTabButton.onClick.AddListener(() => { PlayUiClick(); ShowScheme(InputScheme.KeyboardMouse); });
            if (gamepadTabButton != null) gamepadTabButton.onClick.AddListener(() => { PlayUiClick(); ShowScheme(InputScheme.Gamepad); });
            if (xrTabButton != null) xrTabButton.onClick.AddListener(() => { PlayUiClick(); ShowScheme(InputScheme.XR); });
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
        }

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(
            UIManager manager,
            Button kbmBtn,
            Button padBtn,
            Button xrBtn,
            LocalizedText titleLoc,
            LocalizedText bodyLoc,
            Button backBtn)
        {
            uiManager = manager;
            kbmTabButton = kbmBtn;
            gamepadTabButton = padBtn;
            xrTabButton = xrBtn;
            schemeTitleText = titleLoc;
            schemeBodyText = bodyLoc;
            backButton = backBtn;
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            InputScheme active = Services.TryGet(out IInputRouter input) ? input.CurrentScheme : InputScheme.KeyboardMouse;
            ShowScheme(active);
        }

        /// <inheritdoc />
        public override bool HandleBack()
        {
            OnBackClicked();
            return true;
        }

        /// <summary>
        /// Displays the binding guide for <paramref name="scheme"/>.
        /// </summary>
        public void ShowScheme(InputScheme scheme)
        {
            switch (scheme)
            {
                case InputScheme.Gamepad:
                    schemeTitleText?.SetKey("controls.scheme.gamepad");
                    schemeBodyText?.SetKey("controls.body.gamepad");
                    break;
                case InputScheme.XR:
                    schemeTitleText?.SetKey("controls.scheme.xr");
                    schemeBodyText?.SetKey("controls.body.xr");
                    break;
                default:
                    schemeTitleText?.SetKey("controls.scheme.kbm");
                    bool visibleCursor = Services.TryGet(out IUIService service) &&
                        service is UIManager manager && manager.KeepDesktopCursorVisible;
                    schemeBodyText?.SetKey(visibleCursor ? "snan.controls.desktop" : "controls.body.kbm");
                    break;
            }
        }

        private void OnBackClicked()
        {
            PlayUiClick();
            uiManager?.PopTopScreen();
        }
    }
}
