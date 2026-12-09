using Snan.Core;
using UnityEngine;

namespace Snan.Settings
{
    /// <summary>
    /// Initializes and registers <see cref="SettingsService"/> during <see cref="GameBootstrap"/> startup.
    /// </summary>
    public sealed class SettingsBootstrapModule : MonoBehaviour, IBootstrapModule
    {
        private SettingsService _service;

        /// <inheritdoc />
        public int InitOrder => 10;

        /// <inheritdoc />
        public void Initialize()
        {
            if (_service != null)
            {
                return;
            }

            _service = new SettingsService();
            Services.Register<ISettingsService>(_service);
        }

        private void OnDestroy()
        {
            if (_service != null && Services.TryGet(out ISettingsService current) && ReferenceEquals(current, _service))
            {
                Services.Unregister<ISettingsService>();
            }
        }
    }
}
