using Snan.Core;
using UnityEngine;

namespace Snan.Localization
{
    /// <summary>
    /// ScriptableObject mapping an audio asset across English, Hindi, and Marathi with English fallback.
    /// </summary>
    [CreateAssetMenu(menuName = "Snan/Localization/Localized Audio Set", fileName = "LocalizedAudioSet")]
    public sealed class LocalizedAudioSet : ScriptableObject
    {
        [SerializeField] private AudioClip english;
        [SerializeField] private AudioClip hindi;
        [SerializeField] private AudioClip marathi;

        /// <summary>
        /// Returns the <see cref="AudioClip"/> for <paramref name="language"/>, falling back to English when unset.
        /// </summary>
        /// <param name="language">Requested language.</param>
        /// <returns>The resolved <see cref="AudioClip"/>, or <c>null</c> if none assigned.</returns>
        public AudioClip GetClip(LanguageId language)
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
