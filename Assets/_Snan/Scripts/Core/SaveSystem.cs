using System;
using UnityEngine;

namespace Snan.Core
{
    /// <summary>
    /// Persistent storage helper backed by a single JSON blob in <see cref="PlayerPrefs"/>.
    /// </summary>
    public static class SaveSystem
    {
        /// <summary>
        /// Canonical <see cref="PlayerPrefs"/> key for serialized settings data.
        /// </summary>
        public const string SettingsKey = "snan.settings.v1";

        [Serializable]
        private struct VersionProbe
        {
            public int version;
        }

        /// <summary>
        /// Returns <c>true</c> if a saved settings blob currently exists.
        /// </summary>
        public static bool HasSavedData()
        {
            return PlayerPrefs.HasKey(SettingsKey);
        }

        /// <summary>
        /// Loads and deserializes <typeparamref name="T"/> from <see cref="PlayerPrefs"/>,
        /// returning a fresh default instance when missing or corrupt.
        /// </summary>
        /// <typeparam name="T">Serializable settings model type.</typeparam>
        /// <param name="migrator">Optional migration callback invoked with `(savedVersion, loadedInstance)`.</param>
        /// <returns>The loaded or default instance.</returns>
        public static T Load<T>(Func<int, T, T> migrator = null) where T : class, new()
        {
            if (!PlayerPrefs.HasKey(SettingsKey))
            {
                return new T();
            }

            string json = PlayerPrefs.GetString(SettingsKey, string.Empty);
            if (string.IsNullOrEmpty(json))
            {
                return new T();
            }

            try
            {
                VersionProbe probe = JsonUtility.FromJson<VersionProbe>(json);
                T data = JsonUtility.FromJson<T>(json);
                if (data == null)
                {
                    Debug.LogWarning("[SaveSystem] Deserialized null settings blob; using defaults.");
                    return new T();
                }

                if (migrator != null)
                {
                    data = migrator(probe.version, data) ?? data;
                }

                return data;
            }
            catch (Exception ex)
            {
                Debug.LogWarning("[SaveSystem] Failed to parse saved settings JSON; using defaults. Error: " + ex.Message);
                return new T();
            }
        }

        /// <summary>
        /// Serializes <paramref name="data"/> to JSON and flushes <see cref="PlayerPrefs"/> immediately (required on WebGL).
        /// </summary>
        /// <typeparam name="T">Serializable settings model type.</typeparam>
        /// <param name="data">Data object to persist.</param>
        public static void Save<T>(T data) where T : class
        {
            if (data == null)
            {
                return;
            }

            string json = JsonUtility.ToJson(data);
            PlayerPrefs.SetString(SettingsKey, json);
            PlayerPrefs.Save();
        }

        /// <summary>
        /// Deletes saved settings from <see cref="PlayerPrefs"/> and flushes immediately.
        /// </summary>
        public static void Reset()
        {
            if (PlayerPrefs.HasKey(SettingsKey))
            {
                PlayerPrefs.DeleteKey(SettingsKey);
            }

            PlayerPrefs.Save();
        }
    }
}
