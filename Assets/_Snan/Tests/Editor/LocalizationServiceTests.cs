using NUnit.Framework;
using Snan.Core;
using Snan.Localization;
using UnityEngine;
using UnityEngine.TestTools;

namespace Snan.Tests.Editor
{
    public sealed class LocalizationServiceTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
        }

        [Test]
        public void ResourcesTables_LoadAllThreeLanguagesAndFormat()
        {
            LocalizationService service = new LocalizationService();

            Assert.AreEqual(LanguageId.English, service.Current);
            Assert.AreEqual("Amrit Snan — Nashik Simhastha", service.Get("ui.title"));
            Assert.AreEqual("Dip fully into the water. 2 / 3", service.Format("step.dips.instr", 2, 3));

            LanguageId published = LanguageId.English;
            EventBus.Subscribe<LanguageChanged>(e => published = e.Language);

            service.SetLanguage(LanguageId.Hindi);
            Assert.AreEqual(LanguageId.Hindi, published);
            Assert.AreEqual("अमृत स्नान — नाशिक सिंहस्थ", service.Get("ui.title"));

            service.SetLanguage(LanguageId.Marathi);
            Assert.AreEqual(LanguageId.Marathi, published);
            Assert.AreEqual("सेटिंग्ज", service.Get("ui.settings"));
        }

        [Test]
        public void MissingKey_FallsBackToEnglishThenKeyId_WithOneTimeWarning()
        {
            LocalizationService service = new LocalizationService(lang =>
            {
                if (lang == LanguageId.English)
                {
                    return "{\"only.en\":\"English Only\"}";
                }

                return "{\"other\":\"Other\"}";
            });

            LogAssert.Expect(LogType.Warning, "[SnanL10n] Missing localization key 'only.en' for language 'hi'.");
            LogAssert.Expect(LogType.Warning, "[SnanL10n] Missing localization key 'totally.missing' for language 'hi'.");

            service.SetLanguage(LanguageId.Hindi);
            Assert.AreEqual("English Only", service.Get("only.en"));
            // Second call should not emit another warning
            Assert.AreEqual("English Only", service.Get("only.en"));
            Assert.AreEqual("totally.missing", service.Get("totally.missing"));
        }

        [Test]
        public void ResolveInitialLanguage_HonorsSavedElseDetectsBrowserTag()
        {
            Assert.AreEqual(LanguageId.Marathi, LocalizationService.ResolveInitialLanguage(true, LanguageId.Marathi, "en-US"));
            Assert.AreEqual(LanguageId.Hindi, LocalizationService.ResolveInitialLanguage(false, LanguageId.English, "hi-IN"));
            Assert.AreEqual(LanguageId.Marathi, LocalizationService.ResolveInitialLanguage(false, LanguageId.English, "mr-IN"));
            Assert.AreEqual(LanguageId.English, LocalizationService.ResolveInitialLanguage(false, LanguageId.English, "fr-FR"));
        }

        [Test]
        public void FlatJsonParser_HandlesUtf8BomAndEntriesArray()
        {
            var dict = new System.Collections.Generic.Dictionary<string, string>();
            Assert.IsTrue(FlatJsonParser.TryParseStringTable("\uFEFF{\"ui.test\":\"नमस्ते\"}", dict));
            Assert.AreEqual("नमस्ते", dict["ui.test"]);

            Assert.IsTrue(FlatJsonParser.TryParseStringTable("{\"entries\":[{\"key\":\"k1\",\"value\":\"v1\"}]}", dict));
            Assert.AreEqual("v1", dict["k1"]);
        }
    }
}
