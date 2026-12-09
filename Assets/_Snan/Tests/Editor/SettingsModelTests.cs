using NUnit.Framework;
using Snan.Core;
using Snan.Settings;
using UnityEngine;

namespace Snan.Tests.Editor
{
    public sealed class SettingsModelTests
    {
        private string _backupBlob;
        private bool _hadBackupBlob;

        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            _hadBackupBlob = PlayerPrefs.HasKey(SaveSystem.SettingsKey);
            _backupBlob = _hadBackupBlob ? PlayerPrefs.GetString(SaveSystem.SettingsKey) : string.Empty;
            SaveSystem.Reset();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            if (_hadBackupBlob)
            {
                PlayerPrefs.SetString(SaveSystem.SettingsKey, _backupBlob);
                PlayerPrefs.Save();
            }
            else
            {
                SaveSystem.Reset();
            }
        }

        [Test]
        public void Defaults_MatchMasterDocumentSpecification()
        {
            SettingsModel model = new SettingsModel();
            Assert.AreEqual(SettingsModel.CurrentVersion, model.version);
            Assert.AreEqual(1.0f, model.masterVolume, 0.001f);
            Assert.AreEqual(0.6f, model.musicVolume, 0.001f);
            Assert.AreEqual(0.8f, model.ambienceVolume, 0.001f);
            Assert.AreEqual(1.0f, model.voiceVolume, 0.001f);
            Assert.AreEqual(0.8f, model.sfxVolume, 0.001f);
            Assert.AreEqual(75.0f, model.fov, 0.001f);
            Assert.AreEqual(0.7f, model.hapticsIntensity, 0.001f);
            Assert.AreEqual(3, model.defaultDipCount);
            Assert.IsTrue(model.subtitlesEnabled);
            Assert.IsTrue(model.headBob);
            Assert.IsFalse(model.reduceMotion);
        }

        [Test]
        public void SaveSystem_RoundTripsSettingsModel()
        {
            SettingsModel saved = new SettingsModel
            {
                language = LanguageId.Marathi,
                hasLanguageSelection = true,
                fov = 90f,
                defaultDipCount = 7,
                reduceMotion = true,
                textBackend = TextBackend.Prebaked
            };

            SaveSystem.Save(saved);
            SettingsModel loaded = SaveSystem.Load<SettingsModel>();

            Assert.AreEqual(LanguageId.Marathi, loaded.language);
            Assert.IsTrue(loaded.hasLanguageSelection);
            Assert.AreEqual(90f, loaded.fov, 0.001f);
            Assert.AreEqual(7, loaded.defaultDipCount);
            Assert.IsTrue(loaded.reduceMotion);
            Assert.AreEqual(TextBackend.Prebaked, loaded.textBackend);
        }

        [Test]
        public void ClampAndReset_EnforceValidBounds()
        {
            SettingsModel model = new SettingsModel
            {
                fov = 140f,
                renderScale = 0.2f,
                defaultDipCount = 4,
                masterVolume = 2.0f
            };
            model.Clamp();

            Assert.AreEqual(100f, model.fov, 0.001f);
            Assert.AreEqual(0.6f, model.renderScale, 0.001f);
            Assert.AreEqual(3, model.defaultDipCount);
            Assert.AreEqual(1.0f, model.masterVolume, 0.001f);

            SettingsService service = new SettingsService(usePersistence: false, initialModel: model);
            string changedKey = string.Empty;
            EventBus.Subscribe<SettingsChanged>(e => changedKey = e.Key);

            service.Fov = 82f;
            Assert.AreEqual("fov", changedKey);
            Assert.AreEqual(82f, service.Fov, 0.001f);

            service.ResetToDefaults();
            Assert.AreEqual("all", changedKey);
            Assert.AreEqual(75f, service.Fov, 0.001f);
        }
    }
}
