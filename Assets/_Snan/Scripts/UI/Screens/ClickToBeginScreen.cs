using Snan.Core;
using Snan.Platform;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Browser user-gesture entry screen with legal/cultural disclaimer and mobile browser check.
    /// </summary>
    public sealed class ClickToBeginScreen : ScreenBase
    {
        [SerializeField] private UIManager uiManager;
        [SerializeField] private Button beginButton;
        [SerializeField] private LocalizedText disclaimerText;
        [SerializeField] private LocalizedText mobileNoticeText;

        private void Awake()
        {
            if (beginButton != null)
            {
                beginButton.onClick.AddListener(OnBeginClicked);
            }
        }

        private void OnDestroy()
        {
            if (beginButton != null)
            {
                beginButton.onClick.RemoveListener(OnBeginClicked);
            }
        }

        /// <summary>
        /// Assigns serialized references from builder scripts.
        /// </summary>
        public void Configure(UIManager manager, Button beginBtn, LocalizedText disclaimerLoc, LocalizedText mobileNoticeLoc = null)
        {
            uiManager = manager;
            beginButton = beginBtn;
            disclaimerText = disclaimerLoc;
            mobileNoticeText = mobileNoticeLoc;
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            disclaimerText?.Refresh();
            if (mobileNoticeText != null)
            {
                bool isMobile = PlatformInfo.IsMobileBrowser;
                mobileNoticeText.gameObject.SetActive(isMobile);
                if (isMobile)
                {
                    mobileNoticeText.Refresh();
                }
            }
        }

        private void OnBeginClicked()
        {
            PlayUiClick();
            if (uiManager != null)
            {
                uiManager.OpenLanguageSelect(pushOnStack: false);
            }
            else if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.BeginFromUserGesture();
            }
        }
    }
}
