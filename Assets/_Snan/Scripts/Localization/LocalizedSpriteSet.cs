using Snan.Core;
using UnityEngine;

namespace Snan.Localization
{
    /// <summary>
    /// ScriptableObject mapping a localized sprite asset across English, Hindi, and Marathi with English fallback.
    /// </summary>
    [CreateAssetMenu(menuName = "Snan/Localization/Localized Sprite Set", fileName = "LocalizedSpriteSet")]
    public sealed class LocalizedSpriteSet : ScriptableObject
    {
        [SerializeField] private Sprite english;
        [SerializeField] private Sprite hindi;
        [SerializeField] private Sprite marathi;

        /// <summary>
        /// Returns the <see cref="Sprite"/> for <paramref name="language"/>, falling back to English when unset.
        /// </summary>
        /// <param name="language">Requested language.</param>
        /// <returns>The resolved <see cref="Sprite"/>, or <c>null</c> if none assigned.</returns>
        public Sprite GetSprite(LanguageId language)
        {
            switch (language)
            {
                case LanguageId.Hindi:
                    return hindi != null ? hindi : english;
                case LanguageId.Marathi:
                    return marathi != null ? marathi : english;
                default:
                    return english;
            }
        }
    }
}
