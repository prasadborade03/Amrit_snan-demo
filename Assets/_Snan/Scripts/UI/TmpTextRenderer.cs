using Snan.Core;
using TMPro;
using UnityEngine;

namespace Snan.UI
{
    /// <summary>
    /// Default <see cref="ITextRenderer"/> backed by TextMeshPro (<see cref="TMP_Text"/>).
    /// </summary>
    public sealed class TmpTextRenderer : MonoBehaviour, ITextRenderer
    {
        [SerializeField] private TMP_Text targetText;
        [SerializeField] private TMP_FontAsset latinFontAsset;
        [SerializeField] private TMP_FontAsset devanagariFontAsset;

        private void Awake()
        {
            if (targetText == null)
            {
                targetText = GetComponent<TMP_Text>();
            }
        }

        /// <inheritdoc />
        public void SetText(string key, string resolvedText, LanguageId language)
        {
            if (targetText == null)
            {
                targetText = GetComponent<TMP_Text>();
            }

            if (targetText == null)
            {
                return;
            }

            targetText.enabled = true;
            if (language == LanguageId.English && latinFontAsset != null)
            {
                targetText.font = latinFontAsset;
            }
            else if (language != LanguageId.English && devanagariFontAsset != null)
            {
                targetText.font = devanagariFontAsset;
            }

            targetText.text = resolvedText ?? string.Empty;
        }

        /// <inheritdoc />
        public void Clear()
        {
            if (targetText != null)
            {
                targetText.text = string.Empty;
            }
        }

        /// <summary>
        /// Assigns the target <see cref="TMP_Text"/> component programmatically.
        /// </summary>
        /// <param name="tmp">Target TMP text component.</param>
        public void SetTarget(TMP_Text tmp)
        {
            targetText = tmp;
        }

        /// <summary>
        /// Assigns Latin and Devanagari <see cref="TMP_FontAsset"/> references for language-aware font switching.
        /// </summary>
        /// <param name="latin">Font asset used for English.</param>
        /// <param name="devanagari">Font asset used for Hindi and Marathi.</param>
        public void SetFonts(TMP_FontAsset latin, TMP_FontAsset devanagari)
        {
            latinFontAsset = latin;
            devanagariFontAsset = devanagari;
        }
    }
}
