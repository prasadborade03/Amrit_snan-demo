using System;
using System.Globalization;
using System.Runtime.InteropServices;
using UnityEngine;
#if SNAN_XR && !UNITY_WEBGL
using UnityEngine.XR;
using UnityEngine.XR.Management;
#endif

namespace Snan.Platform
{
    /// <summary>
    /// Runtime platform, XR subsystem, and WebGL browser environment queries.
    /// </summary>
    public static class PlatformInfo
    {
#if UNITY_WEBGL && !UNITY_EDITOR
        [DllImport("__Internal")]
        private static extern int Snan_IsMobileBrowser();

        [DllImport("__Internal")]
        private static extern string Snan_GetBrowserLanguage();

        [DllImport("__Internal")]
        private static extern int Snan_IsPointerLocked();
#endif

        /// <summary>
        /// <c>true</c> when running in a WebGL browser player.
        /// </summary>
        public static bool IsWebGL
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return true;
#else
                return Application.platform == RuntimePlatform.WebGLPlayer;
#endif
            }
        }

        /// <summary>
        /// <c>true</c> when running on Android (e.g., Meta Quest).
        /// </summary>
        public static bool IsAndroid
        {
            get
            {
#if UNITY_ANDROID && !UNITY_EDITOR
                return true;
#else
                return Application.platform == RuntimePlatform.Android;
#endif
            }
        }

        /// <summary>
        /// <c>true</c> when running inside the Unity Editor.
        /// </summary>
        public static bool IsEditor => Application.isEditor;

        /// <summary>
        /// <c>true</c> when an XR display device is currently active at runtime.
        /// </summary>
        public static bool IsXRActive
        {
            get
            {
#if SNAN_XR && !UNITY_WEBGL
                return XRSettings.isDeviceActive;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// Safely attempts to initialize and start the XR loader when running on an XR-capable platform.
        /// Returns <c>false</c> cleanly on WebGL or when no XR headset/runtime is connected, without throwing errors.
        /// </summary>
        public static bool TryEnsureXRInitialized()
        {
#if SNAN_XR && !UNITY_WEBGL
            if (XRSettings.isDeviceActive)
            {
                return true;
            }

            try
            {
                XRGeneralSettings general = XRGeneralSettings.Instance;
                XRManagerSettings manager = general != null ? general.Manager : null;
                if (manager == null)
                {
                    return false;
                }

                if (manager.activeLoader == null)
                {
                    manager.InitializeLoaderSync();
                }

                if (manager.activeLoader != null)
                {
                    manager.StartSubsystems();
                }

                return XRSettings.isDeviceActive;
            }
            catch (Exception)
            {
                return false;
            }
#else
            return false;
#endif
        }

        /// <summary>
        /// <c>true</c> when running inside a mobile/tablet web browser on WebGL.
        /// </summary>
        public static bool IsMobileBrowser
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return Snan_IsMobileBrowser() != 0;
#else
                return false;
#endif
            }
        }

        /// <summary>
        /// <c>true</c> when browser pointer lock is active on WebGL, or <see cref="CursorLockMode.Locked"/> elsewhere.
        /// </summary>
        public static bool IsPointerLocked
        {
            get
            {
#if UNITY_WEBGL && !UNITY_EDITOR
                return Snan_IsPointerLocked() != 0;
#else
                return Cursor.lockState == CursorLockMode.Locked;
#endif
            }
        }

        /// <summary>
        /// Returns the browser or OS language code (e.g., <c>en</c>, <c>hi</c>, <c>mr</c>).
        /// </summary>
        /// <returns>BCP-47 or two-letter ISO language tag.</returns>
        public static string GetBrowserLanguageCode()
        {
#if UNITY_WEBGL && !UNITY_EDITOR
            string browserLang = Snan_GetBrowserLanguage();
            return string.IsNullOrEmpty(browserLang) ? "en" : browserLang;
#else
            if (Application.systemLanguage == SystemLanguage.Hindi)
            {
                return "hi";
            }

            string iso = CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
            return string.IsNullOrEmpty(iso) ? "en" : iso;
#endif
        }
    }
}
