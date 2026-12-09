using Snan.Core;
using UnityEngine;

namespace Snan.Localization
{
    /// <summary>
    /// Initializes and registers <see cref="LocalizationService"/> during <see cref="GameBootstrap"/> startup.
    /// </summary>
    public sealed class LocalizationBootstrapModule : MonoBehaviour, IBootstrapModule
    {
        private LocalizationService _service;

        /// <inheritdoc />
        public int InitOrder => 20;

        /// <inheritdoc />
        public void Initialize()
        {
            if (_service != null)
            {
                return;
            }

            _service = new LocalizationService();
            Services.Register<ILocalizationService>(_service);

            if (Services.TryGet(out ISettingsService settings))
            {
                _service.SetLanguage(settings.Language);
            }
        }

        private void OnDestroy()
        {
            if (_service != null && Services.TryGet(out ILocalizationService current) && ReferenceEquals(current, _service))
            {
                Services.Unregister<ILocalizationService>();
            }
        }
    }
}
