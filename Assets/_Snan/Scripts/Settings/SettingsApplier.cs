using System;
using Snan.Core;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace Snan.Settings
{
    /// <summary>
    /// Listens for <see cref="SettingsChanged"/> and applies runtime quality, URP render scale,
    /// audio channel volumes, and language synchronization.
    /// </summary>
    public sealed class SettingsApplier : MonoBehaviour, IBootstrapModule
    {
        private bool _subscribed;

        /// <inheritdoc />
        public int InitOrder => 50;

        /// <inheritdoc />
        public void Initialize()
        {
            Subscribe();
            ApplyAll();
        }

        private void OnEnable()
        {
            Subscribe();
        }

        private void OnDisable()
        {
            if (_subscribed)
            {
                _subscribed = false;
                EventBus.Unsubscribe<SettingsChanged>(OnSettingsChanged);
            }
        }

        private void Subscribe()
        {
            if (!_subscribed)
            {
                _subscribed = true;
                EventBus.Subscribe<SettingsChanged>(OnSettingsChanged);
            }
        }

        private void OnSettingsChanged(SettingsChanged evt)
        {
            if (!Services.TryGet(out ISettingsService settings))
            {
                return;
            }

            string key = evt.Key;
            if (string.IsNullOrEmpty(key) || string.Equals(key, "all", StringComparison.Ordinal))
            {
                ApplyAll();
                return;
            }

            switch (key)
            {
                case "qualityPreset":
                    ApplyQualityPreset(settings.QualityPreset);
                    ApplyRenderScale(settings.RenderScale);
                    break;
                case "renderScale":
                    ApplyRenderScale(settings.RenderScale);
                    break;
                case "masterVolume":
                    ApplyAudioVolume("master", settings.MasterVolume);
                    break;
                case "musicVolume":
                    ApplyAudioVolume("music", settings.MusicVolume);
                    break;
                case "ambienceVolume":
                    ApplyAudioVolume("ambience", settings.AmbienceVolume);
                    break;
                case "voiceVolume":
                    ApplyAudioVolume("voice", settings.VoiceVolume);
                    break;
                case "sfxVolume":
                    ApplyAudioVolume("sfx", settings.SfxVolume);
                    ApplyAudioVolume("ui", settings.SfxVolume);
                    break;
                case "muteWhenUnfocused":
                    if (!Application.isFocused)
                    {
                        AudioListener.pause = settings.MuteWhenUnfocused;
                        if (Services.TryGet(out IAudioService audioSvc))
                        {
                            audioSvc.SetMuted(settings.MuteWhenUnfocused);
                        }
                    }
                    break;
                case "language":
                    if (Services.TryGet(out ILocalizationService l10n) && l10n.Current != settings.Language)
                    {
                        l10n.SetLanguage(settings.Language);
                    }
                    break;
            }
        }

        /// <summary>
        /// Applies all global engine-level settings from <see cref="ISettingsService"/>.
        /// </summary>
        public void ApplyAll()
        {
            if (!Services.TryGet(out ISettingsService settings))
            {
                return;
            }

            ApplyQualityPreset(settings.QualityPreset);
            ApplyRenderScale(settings.RenderScale);
            ApplyAudioVolume("master", settings.MasterVolume);
            ApplyAudioVolume("music", settings.MusicVolume);
            ApplyAudioVolume("ambience", settings.AmbienceVolume);
            ApplyAudioVolume("voice", settings.VoiceVolume);
            ApplyAudioVolume("sfx", settings.SfxVolume);
            ApplyAudioVolume("ui", settings.SfxVolume);
        }

        private static void ApplyQualityPreset(QualityPreset preset)
        {
            string[] names = QualitySettings.names;
            if (names == null || names.Length == 0)
            {
                return;
            }

            string targetName = preset.ToString();
            int resolvedIndex = -1;
            for (int i = 0; i < names.Length; i++)
            {
                if (string.Equals(names[i], targetName, StringComparison.OrdinalIgnoreCase))
                {
                    resolvedIndex = i;
                    break;
                }
            }

            if (resolvedIndex < 0)
            {
                resolvedIndex = Mathf.Clamp((int)preset, 0, names.Length - 1);
            }

            if (QualitySettings.GetQualityLevel() != resolvedIndex)
            {
                QualitySettings.SetQualityLevel(resolvedIndex, true);
            }
        }

        private static void ApplyRenderScale(float renderScale)
        {
            UniversalRenderPipelineAsset urpAsset = UniversalRenderPipeline.asset;
            if (urpAsset == null)
            {
                urpAsset = QualitySettings.renderPipeline as UniversalRenderPipelineAsset
                    ?? GraphicsSettings.defaultRenderPipeline as UniversalRenderPipelineAsset;
            }

            if (urpAsset != null)
            {
                float clamped = Mathf.Clamp(renderScale, 0.6f, 1.0f);
                if (!Mathf.Approximately(urpAsset.renderScale, clamped))
                {
                    urpAsset.renderScale = clamped;
                }
            }
        }

        private static void ApplyAudioVolume(string channel, float value)
        {
            if (Services.TryGet(out IAudioService audio))
            {
                audio.SetChannelVolume(channel, value);
            }
        }
    }
}
