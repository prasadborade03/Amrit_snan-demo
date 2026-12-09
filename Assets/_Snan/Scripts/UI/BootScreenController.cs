using Snan.Core;
using Snan.Platform;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Minimal <c>00_Boot</c> UI controller providing the browser-required user gesture button
    /// ("Click to Begin"), mobile browser notice, and cultural/legal disclaimer.
    /// </summary>
    public sealed class BootScreenController : MonoBehaviour
    {
        [SerializeField] private Button beginButton;
        [SerializeField] private TMP_Text mobileNoticeText;
        [SerializeField] private LocalizedText mobileNoticeLocalizedText;
        [SerializeField] private LocalizedText titleLocalizedText;
        [SerializeField] private LocalizedText beginButtonLocalizedText;
        [SerializeField] private LocalizedText disclaimerLocalizedText;

        private void Awake()
        {
            if (beginButton != null)
            {
                beginButton.onClick.AddListener(OnBeginClicked);
            }
        }

        private void Start()
        {
            if (mobileNoticeText != null)
            {
                bool isMobile = PlatformInfo.IsMobileBrowser;
                mobileNoticeText.gameObject.SetActive(isMobile);
                if (isMobile)
                {
                    if (mobileNoticeLocalizedText != null)
                    {
                        mobileNoticeLocalizedText.Refresh();
                    }
                    else if (Services.TryGet(out ILocalizationService l10n))
                    {
                        mobileNoticeText.text = l10n.Get("ui.mobile_notice");
                    }
                }
            }

            titleLocalizedText?.Refresh();
            beginButtonLocalizedText?.Refresh();
            disclaimerLocalizedText?.Refresh();
        }

        private void OnDestroy()
        {
            if (beginButton != null)
            {
                beginButton.onClick.RemoveListener(OnBeginClicked);
            }
        }

        /// <summary>
        /// Wires serialized UI references from editor scene setup scripts.
        /// </summary>
        public void Configure(
            Button beginBtn,
            TMP_Text mobileNotice,
            LocalizedText titleLoc,
            LocalizedText beginLoc,
            LocalizedText disclaimerLoc,
            LocalizedText mobileNoticeLoc = null)
        {
            beginButton = beginBtn;
            mobileNoticeText = mobileNotice;
            mobileNoticeLocalizedText = mobileNoticeLoc;
            titleLocalizedText = titleLoc;
            beginButtonLocalizedText = beginLoc;
            disclaimerLocalizedText = disclaimerLoc;
        }

        private static void OnBeginClicked()
        {
            if (GameBootstrap.Instance != null)
            {
                GameBootstrap.Instance.BeginFromUserGesture();
            }
        }
    }
}
