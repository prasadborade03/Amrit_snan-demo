using System;
using System.Collections.Generic;
using System.Globalization;
using Snan.Core;
using UnityEngine;

namespace Snan.Localization
{
    /// <summary>
    /// JSON-backed localization service loading <c>Resources/Localization/{code}.json</c>
    /// with cached English fallback and one-time missing-key warnings.
    /// </summary>
    public sealed class LocalizationService : ILocalizationService
    {
        private const string ResourceFolder = "Localization/";

        private readonly Dictionary<string, string> _englishTable = new Dictionary<string, string>(96, StringComparer.Ordinal);
        private readonly Dictionary<string, string> _activeTable = new Dictionary<string, string>(96, StringComparer.Ordinal);
        private readonly HashSet<string> _warnedMissingKeys = new HashSet<string>(StringComparer.Ordinal);
        private readonly Func<LanguageId, string> _jsonLoader;

        private bool _englishLoaded;
        private bool _activeLoaded;

        /// <summary>
        /// Gets the active language.
        /// </summary>
        public LanguageId Current { get; private set; } = LanguageId.English;

        /// <summary>
        /// Initializes a <see cref="LocalizationService"/> using Unity <see cref="Resources"/>.
        /// </summary>
        public LocalizationService() : this(LoadJsonFromResources)
        {
        }

        /// <summary>
        /// Initializes a <see cref="LocalizationService"/> with a custom JSON loader (useful for Edit-mode tests).
        /// </summary>
        /// <param name="jsonLoader">Function returning raw JSON text for a <see cref="LanguageId"/>.</param>
        public LocalizationService(Func<LanguageId, string> jsonLoader)
        {
            _jsonLoader = jsonLoader ?? LoadJsonFromResources;
            EnsureEnglishLoaded();
            LoadLanguageTable(LanguageId.English);
        }

        /// <summary>
        /// Resolves the initial language from saved override or browser/OS language tag.
        /// </summary>
        /// <param name="hasSavedSelection"><c>true</c> if the user previously chose a language.</param>
        /// <param name="savedLanguage">Saved language value.</param>
        /// <param name="platformLanguageCode">Browser or OS language code (e.g., <c>hi-IN</c>, <c>mr</c>).</param>
        /// <returns>The resolved <see cref="LanguageId"/>.</returns>
        public static LanguageId ResolveInitialLanguage(bool hasSavedSelection, LanguageId savedLanguage, string platformLanguageCode)
        {
            if (hasSavedSelection)
            {
                return savedLanguage;
            }

            if (LanguageIdExtensions.TryParseCode(platformLanguageCode, out LanguageId detected))
            {
                return detected;
            }

            return DetectFromSystemCulture();
        }

        /// <summary>
        /// Detects a supported language from <see cref="Application.systemLanguage"/> or <see cref="CultureInfo"/>.
        /// </summary>
        /// <returns>Detected <see cref="LanguageId"/> or <see cref="LanguageId.English"/>.</returns>
        public static LanguageId DetectFromSystemCulture()
        {
            if (Application.systemLanguage == SystemLanguage.Hindi)
            {
                return LanguageId.Hindi;
            }

            string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            if (LanguageIdExtensions.TryParseCode(iso, out LanguageId detected))
            {
                return detected;
            }

            return LanguageId.English;
        }

        /// <inheritdoc />
        public void SetLanguage(LanguageId id)
        {
            if (_activeLoaded && Current == id)
            {
                return;
            }

            Current = id;
            LoadLanguageTable(id);
            EventBus.Publish(new LanguageChanged(Current));
        }

        /// <inheritdoc />
        public string Get(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return string.Empty;
            }

            EnsureEnglishLoaded();

            if (_activeTable.TryGetValue(key, out string localized) && !string.IsNullOrEmpty(localized))
            {
                return localized;
            }

            if (_englishTable.TryGetValue(key, out string fallback) && !string.IsNullOrEmpty(fallback))
            {
                WarnMissingKeyOnce(key, Current);
                return fallback;
            }

            WarnMissingKeyOnce(key, Current);
            return key;
        }

        /// <inheritdoc />
        public string Format(string key, object arg0)
        {
            string pattern = Get(key);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, arg0);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        /// <inheritdoc />
        public string Format(string key, object arg0, object arg1)
        {
            string pattern = Get(key);
            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, arg0, arg1);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        /// <inheritdoc />
        public string Format(string key, params object[] args)
        {
            string pattern = Get(key);
            if (args == null || args.Length == 0)
            {
                return pattern;
            }

            try
            {
                return string.Format(CultureInfo.InvariantCulture, pattern, args);
            }
            catch (FormatException)
            {
                return pattern;
            }
        }

        /// <inheritdoc />
        public bool HasKey(string key)
        {
            if (string.IsNullOrEmpty(key))
            {
                return false;
            }

            EnsureEnglishLoaded();
            return _activeTable.ContainsKey(key) || _englishTable.ContainsKey(key);
        }

        private void EnsureEnglishLoaded()
        {
            if (_englishLoaded)
            {
                return;
            }

            _englishLoaded = true;
            string json = _jsonLoader(LanguageId.English);
            if (!FlatJsonParser.TryParseStringTable(json, _englishTable))
            {
                Debug.LogWarning("[SnanL10n] Failed to load English fallback localization JSON.");
            }
        }

        private void LoadLanguageTable(LanguageId id)
        {
            _activeLoaded = true;
            if (id == LanguageId.English)
            {
                _activeTable.Clear();
                foreach (KeyValuePair<string, string> pair in _englishTable)
                {
                    _activeTable[pair.Key] = pair.Value;
                }

                return;
            }

            string json = _jsonLoader(id);
            if (!FlatJsonParser.TryParseStringTable(json, _activeTable))
            {
                Debug.LogWarning("[SnanL10n] Failed to load localization JSON for '" + id.ToCode() + "'; using English fallback.");
                _activeTable.Clear();
            }
        }

        private void WarnMissingKeyOnce(string key, LanguageId language)
        {
            string cacheKey = language.ToCode() + ":" + key;
            if (_warnedMissingKeys.Add(cacheKey))
            {
                Debug.LogWarning("[SnanL10n] Missing localization key '" + key + "' for language '" + language.ToCode() + "'.");
            }
        }

        private static string LoadJsonFromResources(LanguageId id)
        {
            TextAsset asset = Resources.Load<TextAsset>(ResourceFolder + id.ToCode());
            return asset != null ? asset.text : string.Empty;
        }
    }
}
