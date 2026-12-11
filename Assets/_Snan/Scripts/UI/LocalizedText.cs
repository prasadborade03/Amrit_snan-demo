using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Automatically resolves and displays a localized string through the active <see cref="ITextRenderer"/>
    /// (<see cref="TextBackend.Tmp"/> or <see cref="TextBackend.Prebaked"/>), updating on language or backend changes.
    /// </summary>
    public sealed class LocalizedText : MonoBehaviour
    {
        [SerializeField] private string localizationKey;
        [SerializeField] private TmpTextRenderer tmpRenderer;
        [SerializeField] private PrebakedTextRenderer prebakedRenderer;

        private object _arg0;
        private object _arg1;
        private int _argCount;

        /// <summary>
        /// Gets or sets the localization key displayed by this component.
        /// </summary>
        public string LocalizationKey
        {
            get => localizationKey;
            set
            {
                localizationKey = value;
                Refresh();
            }
        }

        private void Awake()
        {
            EnsureRenderers();
        }

        private void OnEnable()
        {
            EventBus.Subscribe<LanguageChanged>(OnLanguageChanged);
            EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            Refresh();
        }

        private void OnDisable()
        {
            EventBus.Unsubscribe<LanguageChanged>(OnLanguageChanged);
            EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
        }

        /// <summary>
        /// Sets the localization key with zero format arguments and refreshes.
        /// </summary>
        /// <param name="key">Localization key.</param>
        public void SetKey(string key)
        {
            localizationKey = key;
            _argCount = 0;
            _arg0 = null;
            _arg1 = null;
            Refresh();
        }

        /// <summary>
        /// Sets one format argument and refreshes.
        /// </summary>
        /// <param name="arg0">First format argument.</param>
        public void SetArgs(object arg0)
        {
            _argCount = 1;
            _arg0 = arg0;
            _arg1 = null;
            Refresh();
        }

        /// <summary>
        /// Sets two format arguments and refreshes.
        /// </summary>
        /// <param name="arg0">First format argument.</param>
        /// <param name="arg1">Second format argument.</param>
        public void SetArgs(object arg0, object arg1)
        {
            _argCount = 2;
            _arg0 = arg0;
            _arg1 = arg1;
            Refresh();
        }

        /// <summary>
        /// Resolves the localized text and routes it to the active <see cref="ITextRenderer"/>.
        /// </summary>
        public void Refresh()
        {
            EnsureRenderers();

            if (string.IsNullOrEmpty(localizationKey))
            {
                tmpRenderer?.Clear();
                prebakedRenderer?.Clear();
                return;
            }

            LanguageId language = LanguageId.English;
            string resolved = localizationKey;
            if (Services.TryGet(out ILocalizationService l10n))
            {
                language = l10n.Current;
                if (_argCount == 1)
                {
                    resolved = l10n.Format(localizationKey, _arg0);
                }
                else if (_argCount == 2)
                {
                    resolved = l10n.Format(localizationKey, _arg0, _arg1);
                }
                else
                {
                    resolved = l10n.Get(localizationKey);
                }
            }

            TextBackend backend = TextBackend.Tmp;
            if (Services.TryGet(out ISettingsService settings))
            {
                backend = settings.TextBackend;
            }

            string lookupKey = localizationKey;
            if (_argCount == 1 && _arg0 != null)
            {
                lookupKey = localizationKey + "__" + _arg0;
            }
            else if (_argCount == 2 && _arg0 != null && _arg1 != null)
            {
                lookupKey = localizationKey + "__" + _arg0 + "_" + _arg1;
            }

            bool needsShaping = HasDevanagari(resolved);
            if ((backend == TextBackend.Prebaked || needsShaping) && prebakedRenderer != null)
            {
                prebakedRenderer.SetText(lookupKey, resolved, language);
            }
            else
            {
                if (prebakedRenderer != null)
                {
                    prebakedRenderer.Clear();
                }

                if (tmpRenderer != null)
                {
                    tmpRenderer.SetText(lookupKey, resolved, language);
                }
            }
        }

        private static bool HasDevanagari(string text)
        {
            foreach (char character in text)
                if (character >= '\u0900' && character <= '\u097f') return true;
            return false;
        }

        /// <summary>
        /// Assigns renderers programmatically from editor scene builders.
        /// </summary>
        /// <param name="key">Initial localization key.</param>
        /// <param name="tmp">TMP renderer component.</param>
        /// <param name="prebaked">Optional prebaked renderer component.</param>
        public void Configure(string key, TmpTextRenderer tmp, PrebakedTextRenderer prebaked = null)
        {
            localizationKey = key;
            tmpRenderer = tmp;
            prebakedRenderer = prebaked;
        }

        private void EnsureRenderers()
        {
            if (tmpRenderer == null)
            {
                tmpRenderer = GetComponent<TmpTextRenderer>();
                if (tmpRenderer == null)
                {
                    TMP_Text tmp = GetComponent<TMP_Text>();
                    if (tmp != null)
                    {
                        tmpRenderer = gameObject.AddComponent<TmpTextRenderer>();
                        tmpRenderer.SetTarget(tmp);
                    }
                }
            }

            if (prebakedRenderer == null)
            {
                prebakedRenderer = GetComponent<PrebakedTextRenderer>();
                if (prebakedRenderer == null)
                {
                    Image img = GetComponent<Image>();
                    if (img != null)
                    {
                        prebakedRenderer = gameObject.AddComponent<PrebakedTextRenderer>();
                        prebakedRenderer.SetTargets(img, GetComponent<TMP_Text>());
                    }
                }
            }
        }

        private void OnLanguageChanged(LanguageChanged evt)
        {
            Refresh();
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (string.Equals(evt.Key, "textBackend", System.StringComparison.Ordinal) ||
                string.Equals(evt.Key, "all", System.StringComparison.Ordinal))
            {
                Refresh();
            }
        }
    }
}
