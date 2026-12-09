using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Closing reflection screen displaying dip summary, 3 navigable cultural info cards,
    /// Replay, Credits, Main Menu, and legal disclaimer.
    /// </summary>
    public sealed class OutroScreen : ScreenBase
    {
        private static readonly string[] CardTitleKeys =
        {
            "outro.card1.title",
            "outro.card2.title",
            "outro.card3.title"
        };

        private static readonly string[] CardBodyKeys =
        {
            "outro.card1.body",
            "outro.card2.body",
            "outro.card3.body"
        };

        [SerializeField] private UIManager uiManager;
        [SerializeField] private LocalizedText dipSummaryText;
        [SerializeField] private LocalizedText cardTitleText;
        [SerializeField] private LocalizedText cardBodyText;
        [SerializeField] private TMP_Text cardIndexText;
        [SerializeField] private Button prevCardButton;
        [SerializeField] private Button nextCardButton;
        [SerializeField] private Button replayButton;
        [SerializeField] private Button creditsButton;
        [SerializeField] private Button mainMenuButton;

        private int _dipCount = 3;
        private int _cardIndex;

        private void Awake()
        {
            if (prevCardButton != null) prevCardButton.onClick.AddListener(PrevCard);
            if (nextCardButton != null) nextCardButton.onClick.AddListener(NextCard);
            if (replayButton != null) replayButton.onClick.AddListener(OnReplayClicked);
            if (creditsButton != null) creditsButton.onClick.AddListener(OnCreditsClicked);
            if (mainMenuButton != null) mainMenuButton.onClick.AddListener(OnMainMenuClicked);
        }

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(
            UIManager manager,
            LocalizedText summaryLoc,
            LocalizedText cardTitleLoc,
            LocalizedText cardBodyLoc,
            TMP_Text cardIdxTmp,
            Button prevBtn,
            Button nextBtn,
            Button replayBtn,
            Button creditsBtn,
            Button mainMenuBtn)
        {
            uiManager = manager;
            dipSummaryText = summaryLoc;
            cardTitleText = cardTitleLoc;
            cardBodyText = cardBodyLoc;
            cardIndexText = cardIdxTmp;
            prevCardButton = prevBtn;
            nextCardButton = nextBtn;
            replayButton = replayBtn;
            creditsButton = creditsBtn;
            mainMenuButton = mainMenuBtn;
        }

        /// <summary>Sets the completed dip count displayed on the summary card.</summary>
        public void SetDipCount(int dips)
        {
            _dipCount = Mathf.Max(0, dips);
            dipSummaryText?.SetArgs(_dipCount);
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            dipSummaryText?.SetArgs(_dipCount);
            _cardIndex = 0;
            RefreshCard();
        }

        private void PrevCard()
        {
            PlayUiClick();
            _cardIndex = (_cardIndex - 1 + CardTitleKeys.Length) % CardTitleKeys.Length;
            RefreshCard();
        }

        private void NextCard()
        {
            PlayUiClick();
            _cardIndex = (_cardIndex + 1) % CardTitleKeys.Length;
            RefreshCard();
        }

        private void RefreshCard()
        {
            cardTitleText?.SetKey(CardTitleKeys[_cardIndex]);
            cardBodyText?.SetKey(CardBodyKeys[_cardIndex]);
            if (cardIndexText != null)
            {
                cardIndexText.text = (_cardIndex + 1) + " / " + CardTitleKeys.Length;
            }
        }

        private void OnReplayClicked()
        {
            PlayUiClick();
            uiManager?.OpenDipCountPicker();
        }

        private void OnCreditsClicked()
        {
            PlayUiClick();
            uiManager?.OpenCredits();
        }

        private void OnMainMenuClicked()
        {
            PlayUiClick();
            uiManager?.OpenMainMenu();
        }
    }
}
