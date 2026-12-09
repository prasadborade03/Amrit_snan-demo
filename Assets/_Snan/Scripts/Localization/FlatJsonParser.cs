using System;
using System.Collections.Generic;
using System.Globalization;
using System.Text;
using UnityEngine;

namespace Snan.Localization
{
    /// <summary>
    /// Zero-dependency flat JSON string-table parser supporting both <c>{"key":"value"}</c>
    /// and <c>{"entries":[{"key":"...","value":"..."}]}</c> formats.
    /// </summary>
    public static class FlatJsonParser
    {
        [Serializable]
        private sealed class EntriesWrapper
        {
            public EntryItem[] entries;
        }

        [Serializable]
        private sealed class EntryItem
        {
            public string key;
            public string value;
        }

        /// <summary>
        /// Parses a localization JSON string into <paramref name="destination"/>.
        /// </summary>
        /// <param name="json">Raw JSON text.</param>
        /// <param name="destination">Target dictionary populated with key-value pairs.</param>
        /// <returns><c>true</c> if parsing succeeded; otherwise <c>false</c>.</returns>
        public static bool TryParseStringTable(string json, Dictionary<string, string> destination)
        {
            if (destination == null)
            {
                throw new ArgumentNullException(nameof(destination));
            }

            destination.Clear();
            if (string.IsNullOrWhiteSpace(json))
            {
                return false;
            }

            int index = 0;
            if (json.Length > 0 && json[0] == '\uFEFF')
            {
                index = 1;
            }

            SkipWhitespace(json, ref index);
            if (index >= json.Length || json[index] != '{')
            {
                return false;
            }

            index++; // skip '{'
            StringBuilder sb = new StringBuilder(64);
            bool sawEntriesArray = false;

            while (index < json.Length)
            {
                SkipWhitespace(json, ref index);
                if (index >= json.Length)
                {
                    return false;
                }

                if (json[index] == '}')
                {
                    return true;
                }

                if (json[index] == ',')
                {
                    index++;
                    continue;
                }

                if (json[index] != '"')
                {
                    return false;
                }

                if (!TryReadString(json, ref index, sb, out string key))
                {
                    return false;
                }

                SkipWhitespace(json, ref index);
                if (index >= json.Length || json[index] != ':')
                {
                    return false;
                }

                index++; // skip ':'
                SkipWhitespace(json, ref index);
                if (index >= json.Length)
                {
                    return false;
                }

                if (json[index] == '"')
                {
                    if (!TryReadString(json, ref index, sb, out string value))
                    {
                        return false;
                    }

                    destination[key] = value;
                }
                else if (string.Equals(key, "entries", StringComparison.Ordinal) && json[index] == '[')
                {
                    sawEntriesArray = true;
                    break;
                }
                else
                {
                    return false;
                }
            }

            if (sawEntriesArray)
            {
                EntriesWrapper wrapper = JsonUtility.FromJson<EntriesWrapper>(json);
                if (wrapper != null && wrapper.entries != null)
                {
                    destination.Clear();
                    for (int i = 0; i < wrapper.entries.Length; i++)
                    {
                        EntryItem item = wrapper.entries[i];
                        if (item != null && !string.IsNullOrEmpty(item.key))
                        {
                            destination[item.key] = item.value ?? string.Empty;
                        }
                    }

                    return true;
                }
            }

            return false;
        }

        private static void SkipWhitespace(string text, ref int index)
        {
            while (index < text.Length)
            {
                char c = text[index];
                if (c == ' ' || c == '\t' || c == '\r' || c == '\n')
                {
                    index++;
                }
                else
                {
                    break;
                }
            }
        }

        private static bool TryReadString(string text, ref int index, StringBuilder sb, out string result)
        {
            sb.Length = 0;
            if (index >= text.Length || text[index] != '"')
            {
                result = string.Empty;
                return false;
            }

            index++; // skip opening quote
            while (index < text.Length)
            {
                char c = text[index++];
                if (c == '"')
                {
                    result = sb.ToString();
                    return true;
                }

                if (c == '\\')
                {
                    if (index >= text.Length)
                    {
                        result = string.Empty;
                        return false;
                    }

                    char esc = text[index++];
                    switch (esc)
                    {
                        case '"':
                            sb.Append('"');
                            break;
                        case '\\':
                            sb.Append('\\');
                            break;
                        case '/':
                            sb.Append('/');
                            break;
                        case 'b':
                            sb.Append('\b');
                            break;
                        case 'f':
                            sb.Append('\f');
                            break;
                        case 'n':
                            sb.Append('\n');
                            break;
                        case 'r':
                            sb.Append('\r');
                            break;
                        case 't':
                            sb.Append('\t');
                            break;
                        case 'u':
                            if (index + 4 > text.Length)
                            {
                                result = string.Empty;
                                return false;
                            }

                            string hex = text.Substring(index, 4);
                            if (!ushort.TryParse(hex, NumberStyles.HexNumber, CultureInfo.InvariantCulture, out ushort code))
                            {
                                result = string.Empty;
                                return false;
                            }

                            sb.Append((char)code);
                            index += 4;
                            break;
                        default:
                            sb.Append(esc);
                            break;
                    }
                }
                else
                {
                    sb.Append(c);
                }
            }

            result = string.Empty;
            return false;
        }
    }
}
