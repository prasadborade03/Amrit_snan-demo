using Snan.Core;

namespace Snan.UI
{
    /// <summary>
    /// Abstraction over localized text rendering backends (TextMeshPro vs prebaked sprite atlases).
    /// </summary>
    public interface ITextRenderer
    {
        /// <summary>
        /// Renders <paramref name="resolvedText"/> (or a prebaked asset for <paramref name="key"/> and <paramref name="language"/>).
        /// </summary>
        /// <param name="key">Localization key (including optional variant suffix).</param>
        /// <param name="resolvedText">Formatted UTF-8 string.</param>
        /// <param name="language">Active language.</param>
        void SetText(string key, string resolvedText, LanguageId language);

        /// <summary>
        /// Clears displayed text or sprite.
        /// </summary>
        void Clear();
    }
}
