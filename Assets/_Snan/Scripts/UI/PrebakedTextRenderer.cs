using System;
using System.Collections.Generic;
using Snan.Core;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.UI
{
    /// <summary>
    /// Gate-0 Devanagari fallback <see cref="ITextRenderer"/> that loads pre-rendered PNG sprites
    /// and a manifest from <c>Resources/PrebakedText/</c>, falling back to <see cref="TMP_Text"/> if a sprite is absent.
    /// </summary>
    public sealed class PrebakedTextRenderer : MonoBehaviour, ITextRenderer
    {
        private const string ManifestResourcePath = "PrebakedText/manifest";

        [Serializable]
        private sealed class PrebakedManifest
        {
            public PrebakedEntry[] entries;
        }

        [Serializable]
        private sealed class PrebakedEntry
        {
            public string lang;
            public string key;
            public string resourcePath;
        }

        private static readonly Dictionary<string, string>[] ManifestByLang =
        {
            new Dictionary<string, string>(64, StringComparer.Ordinal),
            new Dictionary<string, string>(64, StringComparer.Ordinal),
            new Dictionary<string, string>(64, StringComparer.Ordinal)
        };

        private static readonly Dictionary<string, Sprite> SpriteCache = new Dictionary<string, Sprite>(64, StringComparer.Ordinal);
        private static bool s_ManifestLoaded;

        [SerializeField] private Image targetImage;
        [SerializeField] private TMP_Text fallbackTmpText;

        private void Awake()
        {
            if (targetImage == null)
            {
                targetImage = GetComponent<Image>();
            }

            if (fallbackTmpText == null)
            {
                fallbackTmpText = GetComponent<TMP_Text>();
            }
        }

        /// <summary>
        /// Clears the static manifest and sprite caches (primarily for editor reloads and tests).
        /// </summary>
        public static void ClearCache()
        {
            s_ManifestLoaded = false;
            ManifestByLang[0].Clear();
            ManifestByLang[1].Clear();
            ManifestByLang[2].Clear();
            SpriteCache.Clear();
        }

        /// <inheritdoc />
        public void SetText(string key, string resolvedText, LanguageId language)
        {
            EnsureManifestLoaded();

            if (!string.IsNullOrEmpty(key) &&
                ManifestByLang[(int)language].TryGetValue(key, out string resourcePath))
            {
                Sprite sprite = LoadSpriteCached(resourcePath);
                if (sprite != null && targetImage != null)
                {
                    targetImage.sprite = sprite;
                    targetImage.preserveAspect = true;
                    targetImage.enabled = true;
                    if (fallbackTmpText != null)
                    {
                        targetImage.color = fallbackTmpText.color;
                        fallbackTmpText.enabled = false;
                    }

                    return;
                }
            }

            if (targetImage != null)
            {
                targetImage.sprite = null;
                targetImage.enabled = false;
            }

            if (fallbackTmpText != null)
            {
                fallbackTmpText.enabled = true;
                fallbackTmpText.text = resolvedText ?? string.Empty;
            }
        }

        /// <inheritdoc />
        public void Clear()
        {
            if (targetImage != null)
            {
                targetImage.sprite = null;
                targetImage.enabled = false;
            }

            if (fallbackTmpText != null)
            {
                fallbackTmpText.text = string.Empty;
            }
        }

        /// <summary>
        /// Assigns sprite and TMP fallback targets programmatically.
        /// </summary>
        /// <param name="image">Target UI Image for prebaked sprite display.</param>
        /// <param name="fallbackTmp">Optional TMP text fallback when no prebaked sprite exists.</param>
        public void SetTargets(Image image, TMP_Text fallbackTmp)
        {
            targetImage = image;
            fallbackTmpText = fallbackTmp;
        }

        private static void EnsureManifestLoaded()
        {
            if (s_ManifestLoaded)
            {
                return;
            }

            s_ManifestLoaded = true;
            TextAsset manifestAsset = Resources.Load<TextAsset>(ManifestResourcePath);
            if (manifestAsset == null || string.IsNullOrEmpty(manifestAsset.text))
            {
                return;
            }

            PrebakedManifest manifest = JsonUtility.FromJson<PrebakedManifest>(manifestAsset.text);
            if (manifest == null || manifest.entries == null)
            {
                return;
            }

            for (int i = 0; i < manifest.entries.Length; i++)
            {
                PrebakedEntry entry = manifest.entries[i];
                if (entry == null || string.IsNullOrEmpty(entry.key) || string.IsNullOrEmpty(entry.resourcePath))
                {
                    continue;
                }

                if (LanguageIdExtensions.TryParseCode(entry.lang, out LanguageId langId))
                {
                    ManifestByLang[(int)langId][entry.key] = entry.resourcePath;
                }
            }
        }

        private static Sprite LoadSpriteCached(string resourcePath)
        {
            if (SpriteCache.TryGetValue(resourcePath, out Sprite cached))
            {
                return cached;
            }

            Sprite loaded = Resources.Load<Sprite>(resourcePath);
            if (loaded == null)
            {
                Texture2D texture = Resources.Load<Texture2D>(resourcePath);
                if (texture != null)
                    loaded = Sprite.Create(texture, new Rect(0, 0, texture.width, texture.height), new Vector2(.5f, .5f));
            }
            if (loaded != null)
            {
                SpriteCache[resourcePath] = loaded;
            }

            return loaded;
        }
    }
}
