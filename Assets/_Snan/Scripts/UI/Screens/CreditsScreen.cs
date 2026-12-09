using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Displays attribution and license text from a synced <see cref="TextAsset"/> of <c>docs/CREDITS.md</c>
    /// along with the required <c>legal.disclaimer</c>.
    /// </summary>
    public sealed class CreditsScreen : ScreenBase
    {
        [SerializeField] private UIManager uiManager;
        [SerializeField] private TextAsset creditsTextAsset;
        [SerializeField] private TMP_Text creditsBodyText;
        [SerializeField] private LocalizedText disclaimerText;
        [SerializeField] private Button backButton;

        private void Awake()
        {
            if (backButton != null)
            {
                backButton.onClick.AddListener(OnBackClicked);
            }
        }

        /// <summary>
        /// Assigns serialized UI references and synced credits <see cref="TextAsset"/> from builder scripts.
        /// </summary>
        public void Configure(UIManager manager, TextAsset creditsAsset, TMP_Text bodyTmp, LocalizedText disclaimerLoc, Button backBtn)
        {
            uiManager = manager;
            creditsTextAsset = creditsAsset;
            creditsBodyText = bodyTmp;
            disclaimerText = disclaimerLoc;
            backButton = backBtn;
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            if (creditsBodyText != null)
            {
                if (creditsTextAsset != null && !string.IsNullOrEmpty(creditsTextAsset.text))
                {
                    creditsBodyText.text = creditsTextAsset.text;
                }
                else
                {
                    TextAsset fallback = Resources.Load<TextAsset>("CREDITS");
                    creditsBodyText.text = fallback != null
                        ? fallback.text
                        : "Amrit Snan — Nashik Simhastha\nSee docs/CREDITS.md for full attribution.";
                }

                ResizeScrollContentToFitBody();
            }

            disclaimerText?.Refresh();
        }

        private void ResizeScrollContentToFitBody()
        {
            if (creditsBodyText == null)
            {
                return;
            }

            creditsBodyText.ForceMeshUpdate();
            float preferred = Mathf.Max(400f, creditsBodyText.preferredHeight + 48f);

            RectTransform bodyRt = creditsBodyText.rectTransform;
            bodyRt.sizeDelta = new Vector2(bodyRt.sizeDelta.x, preferred);

            if (bodyRt.parent is RectTransform contentRt)
            {
                contentRt.sizeDelta = new Vector2(contentRt.sizeDelta.x, preferred + 24f);
                ScrollRect scroll = contentRt.GetComponentInParent<ScrollRect>();
                if (scroll != null)
                {
                    scroll.verticalNormalizedPosition = 1f;
                }
            }
        }

        /// <inheritdoc />
        public override bool HandleBack()
        {
            OnBackClicked();
            return true;
        }

        private void OnBackClicked()
        {
            PlayUiClick();
            uiManager?.PopTopScreen();
        }
    }
}
