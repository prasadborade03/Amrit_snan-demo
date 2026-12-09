using Snan.Core;
using UnityEngine;

namespace Snan.Platform
{
    /// <summary>
    /// Logs resolved runtime platform capabilities during <see cref="GameBootstrap"/> initialization.
    /// </summary>
    public sealed class PlatformBootstrapModule : MonoBehaviour, IBootstrapModule
    {
        /// <inheritdoc />
        public int InitOrder => 0;

        /// <inheritdoc />
        public void Initialize()
        {
            Debug.Log(
                "[SnanPlatform] WebGL=" + PlatformInfo.IsWebGL +
                ", Android=" + PlatformInfo.IsAndroid +
                ", Editor=" + PlatformInfo.IsEditor +
                ", XRActive=" + PlatformInfo.IsXRActive +
                ", MobileBrowser=" + PlatformInfo.IsMobileBrowser +
                ", BrowserLang=" + PlatformInfo.GetBrowserLanguageCode());
        }
    }
}
