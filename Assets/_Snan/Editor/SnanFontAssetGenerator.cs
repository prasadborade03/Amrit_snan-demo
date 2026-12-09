using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using Snan.UI;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.TextCore.LowLevel;

namespace Snan.Editor
{
    /// <summary>
    /// Generates Dynamic TextMeshPro Font Assets (with Devanagari <c>0900-097F</c> + Latin + punctuation)
    /// from any <c>.ttf</c> / <c>.otf</c> source fonts placed in <c>Assets/_Snan/Fonts/</c>.
    /// </summary>
    public static class SnanFontAssetGenerator
    {
        private const string LogPrefix = "[SnanFonts] ";
        private const string FontsDir = "Assets/_Snan/Fonts";

        /// <summary>
        /// Converts <c>.ttf</c>/<c>.otf</c> font files in <c>Assets/_Snan/Fonts/</c> into TMP Font Assets.
        /// </summary>
        [MenuItem("Snan/Fonts/Generate TMP Font Assets", priority = 210)]
        public static void GenerateTmpFontAssets()
        {
            if (!Directory.Exists(FontsDir))
            {
                Debug.LogError(LogPrefix + "Missing directory: " + FontsDir);
                return;
            }

            string[] ttfFiles = Directory.GetFiles(FontsDir, "*.ttf", SearchOption.AllDirectories);
            string[] otfFiles = Directory.GetFiles(FontsDir, "*.otf", SearchOption.AllDirectories);
            List<string> fontPaths = SelectPrimaryFontFiles(ttfFiles, otfFiles);

            if (fontPaths.Count == 0)
            {
                Debug.Log(
                    LogPrefix + "[MANUAL] No .ttf or .otf source fonts found in " + FontsDir + ".\n" +
                    "Download the SIL OFL Google Fonts listed in Assets/_Snan/Fonts/README.md " +
                    "(Tiro Devanagari Hindi, Tiro Devanagari Marathi, Noto Sans Devanagari, Noto Sans, Eczar), " +
                    "drop the .ttf files into Assets/_Snan/Fonts/, then re-run 'Snan > Fonts > Generate TMP Font Assets'.");
                return;
            }

            List<TMP_FontAsset> generatedAssets = new List<TMP_FontAsset>(fontPaths.Count);
            TMP_FontAsset latinFallback = null;
            TMP_FontAsset devanagariFallback = null;
            TMP_FontAsset displayFont = null;
            TMP_FontAsset mantraFont = null;
            string devanagariAndLatinChars = BuildDevanagariPlusLatinCharacterSet();
            string latinChars = BuildLatinCharacterSet();

            for (int i = 0; i < fontPaths.Count; i++)
            {
                string assetPath = fontPaths[i].Replace('\\', '/');
                Font sourceFont = AssetDatabase.LoadAssetAtPath<Font>(assetPath);
                if (sourceFont == null)
                {
                    Debug.LogWarning(LogPrefix + "Could not load Font asset at: " + assetPath);
                    continue;
                }

                string fileStem = Path.GetFileNameWithoutExtension(assetPath);
                string outputPath = Path.Combine(Path.GetDirectoryName(assetPath) ?? FontsDir, fileStem + "_SDF.asset").Replace('\\', '/');

                TMP_FontAsset existing = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(outputPath);
                if (existing != null)
                {
                    AssetDatabase.DeleteAsset(outputPath);
                }

                TMP_FontAsset tmpFont = TMP_FontAsset.CreateFontAsset(
                    sourceFont,
                    samplingPointSize: 64,
                    atlasPadding: 6,
                    renderMode: GlyphRenderMode.SDFAA,
                    atlasWidth: 2048,
                    atlasHeight: 2048,
                    atlasPopulationMode: AtlasPopulationMode.Dynamic,
                    enableMultiAtlasSupport: true);

                if (tmpFont == null)
                {
                    Debug.LogError(LogPrefix + "Failed to create TMP_FontAsset for " + assetPath);
                    continue;
                }

                tmpFont.name = fileStem + "_SDF";
                bool isDevanagariFont = fileStem.IndexOf("Devanagari", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        fileStem.IndexOf("Tiro", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        fileStem.IndexOf("Eczar", StringComparison.OrdinalIgnoreCase) >= 0 ||
                                        fileStem.IndexOf("Rozha", StringComparison.OrdinalIgnoreCase) >= 0;

                AssetDatabase.CreateAsset(tmpFont, outputPath);
                if (tmpFont.material != null)
                {
                    tmpFont.material.name = tmpFont.name + " Material";
                    AssetDatabase.AddObjectToAsset(tmpFont.material, tmpFont);
                }

                PersistAtlasTextures(tmpFont);

                string charsToSeed = isDevanagariFont ? devanagariAndLatinChars : latinChars;
                tmpFont.TryAddCharacters(charsToSeed, out string _);

                PersistAtlasTextures(tmpFont);
                EditorUtility.SetDirty(tmpFont);
                generatedAssets.Add(tmpFont);

                if (!isDevanagariFont && fileStem.IndexOf("NotoSans", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    latinFallback = tmpFont;
                }

                if (fileStem.IndexOf("NotoSansDevanagari", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    devanagariFallback = tmpFont;
                }

                if (fileStem.IndexOf("Eczar", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    displayFont = tmpFont;
                }

                if (fileStem.IndexOf("TiroDevanagariHindi", StringComparison.OrdinalIgnoreCase) >= 0)
                {
                    mantraFont = tmpFont;
                }

                Debug.Log(LogPrefix + "Generated Dynamic TMP Font Asset: " + outputPath);
            }

            for (int i = 0; i < generatedAssets.Count; i++)
            {
                TMP_FontAsset asset = generatedAssets[i];
                if (asset.fallbackFontAssetTable == null)
                {
                    asset.fallbackFontAssetTable = new List<TMP_FontAsset>();
                }

                if (latinFallback != null && asset != latinFallback && !asset.fallbackFontAssetTable.Contains(latinFallback))
                {
                    asset.fallbackFontAssetTable.Add(latinFallback);
                    EditorUtility.SetDirty(asset);
                }

                if (devanagariFallback != null && asset != devanagariFallback && !asset.fallbackFontAssetTable.Contains(devanagariFallback))
                {
                    asset.fallbackFontAssetTable.Add(devanagariFallback);
                    EditorUtility.SetDirty(asset);
                }
            }

            RegisterGlobalTmpFallbacks(latinFallback, devanagariFallback);
            AssignFontsToTheme(displayFont ?? latinFallback, latinFallback, mantraFont ?? devanagariFallback);

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Generated " + generatedAssets.Count + " TMP Font Asset(s).");
        }

        private static List<string> SelectPrimaryFontFiles(string[] ttfFiles, string[] otfFiles)
        {
            string[] preferredNames =
            {
                "NotoSans-Regular.ttf",
                "NotoSansDevanagari-Regular.ttf",
                "TiroDevanagariHindi-Regular.ttf",
                "TiroDevanagariMarathi-Regular.ttf",
                "Eczar-Regular.ttf",
                "RozhaOne-Regular.ttf",
                "ABeeZee-Regular.ttf"
            };

            List<string> selected = new List<string>(preferredNames.Length);
            List<string> all = new List<string>(ttfFiles.Length + otfFiles.Length);
            all.AddRange(ttfFiles);
            all.AddRange(otfFiles);

            for (int i = 0; i < all.Count; i++)
            {
                string fileName = Path.GetFileName(all[i]);
                for (int p = 0; p < preferredNames.Length; p++)
                {
                    if (string.Equals(fileName, preferredNames[p], StringComparison.OrdinalIgnoreCase))
                    {
                        selected.Add(all[i]);
                        break;
                    }
                }
            }

            if (selected.Count > 0)
            {
                return selected;
            }

            return all;
        }

        private static void RegisterGlobalTmpFallbacks(TMP_FontAsset latin, TMP_FontAsset devanagari)
        {
            if (TMP_Settings.instance == null)
            {
                return;
            }

            List<TMP_FontAsset> fallbacks = TMP_Settings.fallbackFontAssets;
            if (fallbacks == null)
            {
                return;
            }

            bool changed = false;
            if (devanagari != null && !fallbacks.Contains(devanagari))
            {
                fallbacks.Add(devanagari);
                changed = true;
            }

            if (latin != null && !fallbacks.Contains(latin))
            {
                fallbacks.Add(latin);
                changed = true;
            }

            if (changed)
            {
                EditorUtility.SetDirty(TMP_Settings.instance);
            }
        }

        private static void AssignFontsToTheme(TMP_FontAsset displayFont, TMP_FontAsset bodyFont, TMP_FontAsset mantraFont)
        {
            ThemeSO theme = AssetDatabase.LoadAssetAtPath<ThemeSO>(SnanUiSpriteGenerator.ThemeAssetPath);
            if (theme == null)
            {
                return;
            }

            if (displayFont != null) theme.displayFont = displayFont;
            if (bodyFont != null) theme.bodyFont = bodyFont;
            if (mantraFont != null) theme.mantraFont = mantraFont;
            EditorUtility.SetDirty(theme);
        }

        private static void PersistAtlasTextures(TMP_FontAsset fontAsset)
        {
            Texture2D[] atlases = fontAsset.atlasTextures;
            if (atlases == null)
            {
                return;
            }

            for (int i = 0; i < atlases.Length; i++)
            {
                Texture2D tex = atlases[i];
                if (tex == null)
                {
                    continue;
                }

                tex.name = i == 0 ? fontAsset.name + " Atlas" : fontAsset.name + " Atlas " + i;
                if (!EditorUtility.IsPersistent(tex))
                {
                    AssetDatabase.AddObjectToAsset(tex, fontAsset);
                }
            }
        }

        private static string BuildDevanagariPlusLatinCharacterSet()
        {
            StringBuilder sb = new StringBuilder(512);
            for (int cp = 0x0020; cp <= 0x007E; cp++)
            {
                sb.Append((char)cp);
            }

            for (int cp = 0x0900; cp <= 0x097F; cp++)
            {
                sb.Append((char)cp);
            }

            sb.Append('\u200C'); // ZWNJ
            sb.Append('\u200D'); // ZWJ
            sb.Append('\u2014'); // em-dash
            return sb.ToString();
        }

        private static string BuildLatinCharacterSet()
        {
            StringBuilder sb = new StringBuilder(384);
            for (int cp = 0x0020; cp <= 0x007E; cp++)
            {
                sb.Append((char)cp);
            }

            for (int cp = 0x00A0; cp <= 0x017F; cp++)
            {
                sb.Append((char)cp);
            }

            sb.Append('\u2014');
            return sb.ToString();
        }
    }
}
