using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using Snan.Localization;
using UnityEditor;
using UnityEngine;

namespace Snan.Editor
{
    /// <summary>
    /// Validates localization JSON files (<c>en.json</c>, <c>hi.json</c>, <c>mr.json</c>)
    /// for key parity, non-empty values, and format placeholder consistency.
    /// </summary>
    public static class SnanLocalizationValidator
    {
        private const string LogPrefix = "[SnanL10nValidator] ";
        private const string LocalizationDir = "Assets/_Snan/Resources/Localization";
        private static readonly string[] Languages = { "en", "hi", "mr" };
        private static readonly Regex PlaceholderRegex = new Regex(@"\{(\d+)\}", RegexOptions.Compiled);

        /// <summary>
        /// Validates key parity across <c>en.json</c>, <c>hi.json</c>, and <c>mr.json</c>.
        /// </summary>
        [MenuItem("Snan/Localization/Validate", priority = 200)]
        public static void Validate()
        {
            Dictionary<string, Dictionary<string, string>> tables = new Dictionary<string, Dictionary<string, string>>(3);
            int failures = 0;

            for (int i = 0; i < Languages.Length; i++)
            {
                string code = Languages[i];
                string path = Path.Combine(LocalizationDir, code + ".json");
                if (!File.Exists(path))
                {
                    Debug.LogError(LogPrefix + "[FAIL] Missing localization file: " + path.Replace('\\', '/'));
                    failures++;
                    continue;
                }

                string json = File.ReadAllText(path);
                Dictionary<string, string> dict = new Dictionary<string, string>(StringComparer.Ordinal);
                if (!FlatJsonParser.TryParseStringTable(json, dict))
                {
                    Debug.LogError(LogPrefix + "[FAIL] Invalid JSON syntax in " + path.Replace('\\', '/'));
                    failures++;
                    continue;
                }

                tables[code] = dict;
            }

            if (!tables.TryGetValue("en", out Dictionary<string, string> enTable))
            {
                Debug.LogError(LogPrefix + "[FAIL] Cannot validate parity without en.json.");
                return;
            }

            for (int i = 0; i < Languages.Length; i++)
            {
                string code = Languages[i];
                if (!tables.TryGetValue(code, out Dictionary<string, string> table))
                {
                    continue;
                }

                foreach (KeyValuePair<string, string> pair in enTable)
                {
                    if (!table.TryGetValue(pair.Key, out string localizedValue))
                    {
                        Debug.LogError(LogPrefix + "[FAIL] Missing key '" + pair.Key + "' in " + code + ".json");
                        failures++;
                        continue;
                    }

                    if (string.IsNullOrWhiteSpace(localizedValue))
                    {
                        Debug.LogError(LogPrefix + "[FAIL] Empty value for key '" + pair.Key + "' in " + code + ".json");
                        failures++;
                        continue;
                    }

                    if (!HasSamePlaceholders(pair.Value, localizedValue))
                    {
                        Debug.LogError(LogPrefix + "[FAIL] Placeholder mismatch for key '" + pair.Key + "' in " + code + ".json");
                        failures++;
                    }
                }

                foreach (string key in table.Keys)
                {
                    if (!enTable.ContainsKey(key))
                    {
                        Debug.LogError(LogPrefix + "[FAIL] Extra key '" + key + "' in " + code + ".json not present in en.json");
                        failures++;
                    }
                }
            }

            if (failures == 0)
            {
                Debug.Log(LogPrefix + "[PASS] Localization validated cleanly (" + enTable.Count + " keys across en/hi/mr with 100% parity and valid placeholders).");
            }
            else
            {
                Debug.LogError(LogPrefix + "[FAIL] Localization validation failed with " + failures + " issue(s).");
            }
        }

        private static bool HasSamePlaceholders(string a, string b)
        {
            HashSet<string> setA = ExtractPlaceholders(a);
            HashSet<string> setB = ExtractPlaceholders(b);
            return setA.SetEquals(setB);
        }

        private static HashSet<string> ExtractPlaceholders(string text)
        {
            HashSet<string> result = new HashSet<string>(StringComparer.Ordinal);
            if (string.IsNullOrEmpty(text))
            {
                return result;
            }

            MatchCollection matches = PlaceholderRegex.Matches(text);
            for (int i = 0; i < matches.Count; i++)
            {
                result.Add(matches[i].Value);
            }

            return result;
        }
    }
}
