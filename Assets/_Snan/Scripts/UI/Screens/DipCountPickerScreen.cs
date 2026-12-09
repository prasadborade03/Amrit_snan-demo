using Snan.Core;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Odd dip count selector (3 / 5 / 7) with lotus rosette selection highlight.
    /// </summary>
    public sealed class DipCountPickerScreen : ScreenBase
    {
        [SerializeField] private UIManager uiManager;
        [SerializeField] private Button dip3Button;
        [SerializeField] private Button dip5Button;
        [SerializeField] private Button dip7Button;
        [SerializeField] private Image lotus3Highlight;
        [SerializeField] private Image lotus5Highlight;
        [SerializeField] private Image lotus7Highlight;
        [SerializeField] private Button confirmButton;
        [SerializeField] private Button backButton;

        private int _selectedDips = 3;
        private Material _lotus3OrnamentMat;
        private Material _lotus5OrnamentMat;
        private Material _lotus7OrnamentMat;

        private void Awake()
        {
            CacheOrnamentMaterials();
            if (dip3Button != null) dip3Button.onClick.AddListener(() => SelectCount(3));
            if (dip5Button != null) dip5Button.onClick.AddListener(() => SelectCount(5));
            if (dip7Button != null) dip7Button.onClick.AddListener(() => SelectCount(7));
            if (confirmButton != null) confirmButton.onClick.AddListener(OnConfirmClicked);
            if (backButton != null) backButton.onClick.AddListener(OnBackClicked);
        }

        /// <summary>
        /// Assigns serialized UI references from builder scripts.
        /// </summary>
        public void Configure(
            UIManager manager,
            Button btn3,
            Button btn5,
            Button btn7,
            Image lotus3,
            Image lotus5,
            Image lotus7,
            Button confirmBtn,
            Button backBtn)
        {
            uiManager = manager;
            dip3Button = btn3;
            dip5Button = btn5;
            dip7Button = btn7;
            lotus3Highlight = lotus3;
            lotus5Highlight = lotus5;
            lotus7Highlight = lotus7;
            confirmButton = confirmBtn;
            backButton = backBtn;
            CacheOrnamentMaterials();
        }

        /// <inheritdoc />
        protected override void OnShown()
        {
            int saved = Services.TryGet(out ISettingsService settings) ? settings.DefaultDipCount : 3;
            _selectedDips = (saved == 3 || saved == 5 || saved == 7) ? saved : 3;
            RefreshSelectionVisuals();
        }

        /// <inheritdoc />
        public override bool HandleBack()
        {
            OnBackClicked();
            return true;
        }

        private void SelectCount(int count)
        {
            PlayUiClick();
            _selectedDips = count;
            if (Services.TryGet(out ISettingsService settings))
            {
                settings.DefaultDipCount = count;
                settings.Save();
            }

            RefreshSelectionVisuals();
        }

        private void RefreshSelectionVisuals()
        {
            bool reduceMotion = Services.TryGet(out ISettingsService settings) && settings.ReduceMotion;
            ApplyLotusVisual(lotus3Highlight, _lotus3OrnamentMat, _selectedDips == 3, reduceMotion);
            ApplyLotusVisual(lotus5Highlight, _lotus5OrnamentMat, _selectedDips == 5, reduceMotion);
            ApplyLotusVisual(lotus7Highlight, _lotus7OrnamentMat, _selectedDips == 7, reduceMotion);
        }

        private void CacheOrnamentMaterials()
        {
            if (lotus3Highlight != null && _lotus3OrnamentMat == null) _lotus3OrnamentMat = lotus3Highlight.material;
            if (lotus5Highlight != null && _lotus5OrnamentMat == null) _lotus5OrnamentMat = lotus5Highlight.material;
            if (lotus7Highlight != null && _lotus7OrnamentMat == null) _lotus7OrnamentMat = lotus7Highlight.material;
        }

        private static void ApplyLotusVisual(Image img, Material ornamentMat, bool selected, bool reduceMotion)
        {
            if (img == null) return;
            img.enabled = selected;
            img.material = reduceMotion ? null : ornamentMat;
        }

        private void OnConfirmClicked()
        {
            PlayUiClick();
            if (Services.TryGet(out ISettingsService settings))
            {
                settings.DefaultDipCount = _selectedDips;
                settings.Save();
            }

            uiManager?.BeginExperience();
        }

        private void OnBackClicked()
        {
            PlayUiClick();
            uiManager?.OpenMainMenu();
        }
    }
}
