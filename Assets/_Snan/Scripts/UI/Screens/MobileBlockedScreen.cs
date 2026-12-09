using UnityEngine;

namespace Snan.UI
{
    /// <summary>
    /// Friendly desktop-only notice screen displayed when WebGL detects a mobile/tablet browser.
    /// </summary>
    public sealed class MobileBlockedScreen : ScreenBase
    {
        [SerializeField] private LocalizedText titleText;
        [SerializeField] private LocalizedText noticeText;
        [SerializeField] private LocalizedText disclaimerText;

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(LocalizedText titleLoc, LocalizedText noticeLoc, LocalizedText disclaimerLoc)
        {
            titleText = titleLoc;
            noticeText = noticeLoc;
            disclaimerText = disclaimerLoc;
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            titleText?.Refresh();
            noticeText?.Refresh();
            disclaimerText?.Refresh();
        }
    }
}
