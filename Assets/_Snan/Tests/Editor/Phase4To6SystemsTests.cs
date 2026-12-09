using NUnit.Framework;
using Snan.Audio;
using Snan.Core;
using Snan.Haptics;
using Snan.Localization;
using Snan.Player;
using Snan.Settings;
using Snan.UI;
using Snan.Water;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.Tests.Editor
{
    public sealed class Phase4To6SystemsTests
    {
        [SetUp]
        public void SetUp()
        {
            EventBus.ClearAll();
            Services.ClearAll();
        }

        [TearDown]
        public void TearDown()
        {
            EventBus.ClearAll();
            Services.ClearAll();
        }

        [Test]
        public void AudioService_LinearToDecibels_MatchesFormulaAndClampsSilence()
        {
            Assert.AreEqual(0f, AudioService.LinearToDecibels(1f), 0.01f);
            Assert.AreEqual(-6.02f, AudioService.LinearToDecibels(0.5f), 0.05f);
            Assert.AreEqual(-20f, AudioService.LinearToDecibels(0.1f), 0.05f);
            Assert.AreEqual(-80f, AudioService.LinearToDecibels(0f), 0.01f);
            Assert.AreEqual(-80f, AudioService.LinearToDecibels(-0.5f), 0.01f);
        }

        [Test]
        public void HapticsService_ScalesAmplitudeBySettingsIntensity_AndSafeNoOpWithoutGamepad()
        {
            SettingsModel model = new SettingsModel { hapticsIntensity = 0.5f, gamepadRumble = true };
            SettingsService settings = new SettingsService(usePersistence: false, initialModel: model);
            Services.Register<ISettingsService>(settings);

            GameObject go = new GameObject("HapticsTest");
            try
            {
                HapticsService haptics = go.AddComponent<HapticsService>();
                haptics.Initialize();

                haptics.PlayPreset(HapticPreset.DipEnter);
                Assert.AreEqual(HapticPreset.DipEnter, haptics.LastPreset);
                Assert.AreEqual(0.4f, haptics.LastScaledAmplitude, 0.01f); // 0.8 * 0.5

                settings.HapticsIntensity = 0f;
                haptics.Impulse(HandSide.Right, 0.9f, 0.1f);
                Assert.AreEqual(0f, haptics.LastScaledAmplitude, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void WaterZone_StaticRegistryLookup_AndHeightFlowQueriesWork()
        {
            GameObject go = new GameObject("TestWaterZone");
            try
            {
                go.transform.position = new Vector3(0f, 1.0f, 0f);
                WaterZone zone = go.AddComponent<WaterZone>();
                zone.Configure(Vector3.zero, new Vector3(10f, 2f, 10f), useTransformY: true, explicitSurfaceY: 0f, direction: new Vector2(3f, 4f), speed: 0.4f, requiredDipDepth: 0.5f, amplitude: 0f);

                Assert.IsTrue(WaterZone.TryFindAt(new Vector3(2f, 0.5f, -3f), out WaterZone found));
                Assert.AreSame(zone, found);
                Assert.IsFalse(WaterZone.TryFindAt(new Vector3(12f, 0.5f, 0f), out _));

                Assert.AreEqual(1.0f, zone.GetHeight(new Vector3(1f, 0f, 1f)), 0.001f);
                Vector2 flow = zone.GetFlow(Vector3.zero);
                Assert.AreEqual(0.24f, flow.x, 0.001f);
                Assert.AreEqual(0.32f, flow.y, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void SubmersionDetector_EnforcesHysteresisAndPublishesEvent()
        {
            GameObject zoneGo = new GameObject("TestWaterZone");
            GameObject camGo = new GameObject("TestCamera");
            try
            {
                zoneGo.transform.position = new Vector3(0f, 0f, 0f);
                WaterZone zone = zoneGo.AddComponent<WaterZone>();
                zone.Configure(new Vector3(0f, -0.5f, 0f), new Vector3(10f, 2f, 10f), useTransformY: true, explicitSurfaceY: 0f, direction: Vector2.right, speed: 0.2f, requiredDipDepth: 0.5f, amplitude: 0f);

                SubmersionDetector detector = camGo.AddComponent<SubmersionDetector>();
                int eventCount = 0;
                bool lastSubmerged = false;
                EventBus.Subscribe<SubmergedChanged>(e => { eventCount++; lastSubmerged = e.IsSubmerged; });

                detector.EvaluateAtPosition(new Vector3(0f, -0.01f, 0f));
                Assert.IsFalse(detector.IsSubmerged);
                Assert.AreEqual(0, eventCount);

                detector.EvaluateAtPosition(new Vector3(0f, -0.03f, 0f));
                Assert.IsTrue(detector.IsSubmerged);
                Assert.IsTrue(lastSubmerged);
                Assert.AreEqual(1, eventCount);

                detector.EvaluateAtPosition(new Vector3(0f, 0.01f, 0f));
                Assert.IsTrue(detector.IsSubmerged); // stays submerged inside hysteresis band
                Assert.AreEqual(1, eventCount);

                detector.EvaluateAtPosition(new Vector3(0f, 0.03f, 0f));
                Assert.IsFalse(detector.IsSubmerged);
                Assert.IsFalse(lastSubmerged);
                Assert.AreEqual(2, eventCount);
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(zoneGo);
            }
        }

        [Test]
        public void WadingController_ComputesSpeedMultiplierCorrectly()
        {
            Assert.AreEqual(1.0f, WadingController.ComputeSpeedMultiplier(0f), 0.001f);
            Assert.AreEqual(0.775f, WadingController.ComputeSpeedMultiplier(0.5f), 0.001f);
            Assert.AreEqual(0.55f, WadingController.ComputeSpeedMultiplier(1.0f), 0.001f);
            Assert.AreEqual(0.55f, WadingController.ComputeSpeedMultiplier(1.8f), 0.001f);
        }

        [Test]
        public void DipSequence_PhaseDurations_ShortenOnReduceMotionWhilePreserving600msRule()
        {
            DipSequence.GetPhaseDurations(reduceMotion: false, out float lower, out float hold, out float rise);
            Assert.AreEqual(0.50f, lower, 0.001f);
            Assert.GreaterOrEqual(hold, 1.0f);
            Assert.LessOrEqual(hold, 1.4f);
            Assert.AreEqual(0.80f, rise, 0.001f);

            DipSequence.GetPhaseDurations(reduceMotion: true, out float rLower, out float rHold, out float rRise);
            Assert.Less(rLower, lower);
            Assert.GreaterOrEqual(rHold, 0.60f);
            Assert.Less(rRise, rise);
        }

        [Test]
        public void UnderwaterEffect_RestoresOriginalFogSettingsOnExit()
        {
            bool origFog = RenderSettings.fog;
            FogMode origMode = RenderSettings.fogMode;
            Color origColor = RenderSettings.fogColor;
            float origDensity = RenderSettings.fogDensity;

            RenderSettings.fog = false;
            RenderSettings.fogMode = FogMode.Linear;
            RenderSettings.fogColor = Color.gray;
            RenderSettings.fogDensity = 0.01f;

            GameObject go = new GameObject("UnderwaterEffectTest");
            try
            {
                UnderwaterEffect effect = go.AddComponent<UnderwaterEffect>();
                effect.ApplySubmergedState(true);
                Assert.IsTrue(RenderSettings.fog);
                Assert.AreEqual(FogMode.Exponential, RenderSettings.fogMode);
                Assert.Greater(RenderSettings.fogDensity, 0.1f);

                effect.ApplySubmergedState(false);
                Assert.IsFalse(RenderSettings.fog);
                Assert.AreEqual(FogMode.Linear, RenderSettings.fogMode);
                Assert.AreEqual(Color.gray, RenderSettings.fogColor);
                Assert.AreEqual(0.01f, RenderSettings.fogDensity, 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
                RenderSettings.fog = origFog;
                RenderSettings.fogMode = origMode;
                RenderSettings.fogColor = origColor;
                RenderSettings.fogDensity = origDensity;
            }
        }

        [Test]
        public void UIManager_StackPushPopAndPauseOverlayWork()
        {
            GameObject root = new GameObject("UIRootTest");
            try
            {
                UIManager ui = root.AddComponent<UIManager>();
                MainMenuScreen main = CreateTestScreen<MainMenuScreen>("Main", root.transform);
                SettingsScreen settings = CreateTestScreen<SettingsScreen>("Settings", root.transform);
                PauseScreen pause = CreateTestScreen<PauseScreen>("Pause", root.transform);
                OutroScreen outro = CreateTestScreen<OutroScreen>("Outro", root.transform);
                FadeCanvas fade = root.AddComponent<FadeCanvas>();

                ui.Configure(null, null, null, null, main, null, pause, settings, null, outro, null, null, null, null, null, null, fade);

                ui.ShowRootScreen(main);
                Assert.AreSame(main, ui.TopScreen);
                Assert.AreEqual(1, ui.StackDepth);

                ui.PushScreen(settings);
                Assert.AreSame(settings, ui.TopScreen);
                Assert.AreEqual(2, ui.StackDepth);

                ui.PopTopScreen();
                Assert.AreSame(main, ui.TopScreen);
                Assert.AreEqual(1, ui.StackDepth);

                ui.ShowPause(true);
                Assert.AreSame(pause, ui.TopScreen);
                ui.ShowPause(false);
                Assert.AreSame(main, ui.TopScreen);

                // Resuming while MainMenu is root (not paused) must NOT pop MainMenu
                ui.ShowPause(false);
                Assert.AreSame(main, ui.TopScreen);
                Assert.AreEqual(1, ui.StackDepth);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        [Test]
        public void UnderwaterAudioBlend_CrossfadesStemPairDryAndMuffled()
        {
            GameObject go = new GameObject("AudioBlendTest");
            try
            {
                AudioSource dry = go.AddComponent<AudioSource>();
                GameObject child = new GameObject("Muffled");
                child.transform.SetParent(go.transform, false);
                AudioSource muf = child.AddComponent<AudioSource>();

                StemPair pair = go.AddComponent<StemPair>();
                pair.Configure(dry, muf, null, null, null, volume: 0.8f, spatialBlend: 0f);

                UnderwaterAudioBlend blend = go.AddComponent<UnderwaterAudioBlend>();
                blend.Configure(null, null, null, null, null, pair);

                Assert.AreEqual(1f, pair.DryWeight, 0.001f);
                Assert.AreEqual(0f, pair.MuffledWeight, 0.001f);

                blend.SetSubmerged(true, instant: true);
                Assert.AreEqual(0f, pair.DryWeight, 0.001f);
                Assert.AreEqual(1f, pair.MuffledWeight, 0.001f);
                Assert.AreEqual(0f, dry.volume, 0.001f);
                Assert.AreEqual(0.8f, muf.volume, 0.001f);

                blend.SetSubmerged(false, instant: true);
                Assert.AreEqual(1f, pair.DryWeight, 0.001f);
                Assert.AreEqual(0f, pair.MuffledWeight, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void RipplePool_WrapsFixed24PoolWithoutExceedingCapacity()
        {
            GameObject go = new GameObject("RipplePoolTest");
            try
            {
                RipplePool pool = go.AddComponent<RipplePool>();
                for (int i = 0; i < 30; i++)
                {
                    pool.Spawn(new Vector3(i * 0.2f, 0f, 0f), 0.8f, 1.0f);
                }

                Assert.AreEqual(24, pool.ActiveCount);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void FootstepSurfaces_SelectsClipByDepthAndShoreline()
        {
            GameObject go = new GameObject("FootstepsTest");
            AudioClip dryClip = AudioClip.Create("dry", 64, 1, 22050, false);
            AudioClip wetClip = AudioClip.Create("wet", 64, 1, 22050, false);
            AudioClip wadeClip = AudioClip.Create("wade", 64, 1, 22050, false);
            try
            {
                FootstepSurfaces footsteps = go.AddComponent<FootstepSurfaces>();
                footsteps.Configure(new[] { dryClip }, new[] { wetClip }, new[] { wadeClip });

                footsteps.SetSurfaceState(0f, nearWater: false);
                Assert.AreSame(dryClip, footsteps.SelectNextClip());

                footsteps.SetSurfaceState(0f, nearWater: true);
                Assert.AreSame(wetClip, footsteps.SelectNextClip());

                footsteps.SetSurfaceState(0.25f, nearWater: true);
                Assert.AreSame(wadeClip, footsteps.SelectNextClip());
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(dryClip);
                Object.DestroyImmediate(wetClip);
                Object.DestroyImmediate(wadeClip);
            }
        }

        [Test]
        public void AudioService_PlayVoicePublishesSubtitleAndStopVoiceClears()
        {
            GameObject go = new GameObject("AudioServiceTest");
            try
            {
                AudioService audio = go.AddComponent<AudioService>();
                audio.Initialize();

                bool lastVisible = false;
                string lastKey = string.Empty;
                EventBus.Subscribe<SubtitleChanged>(e => { lastVisible = e.Visible; lastKey = e.Key; });

                audio.PlayVoice("vo.river_welcome", null);
                Assert.IsTrue(lastVisible);
                Assert.AreEqual("vo.river_welcome", lastKey);

                audio.StopVoice();
                Assert.IsFalse(lastVisible);
                Assert.AreEqual(string.Empty, lastKey);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void HudController_FormatsDipsStepInstructionAndUpdatesOnDipCompleted()
        {
            LocalizationService l10n = new LocalizationService();
            Services.Register<ILocalizationService>(l10n);

            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel { defaultDipCount = 3 });
            Services.Register<ISettingsService>(settings);

            GameObject go = new GameObject("HudTest");
            try
            {
                CanvasGroup cg = go.AddComponent<CanvasGroup>();
                HudController hud = go.AddComponent<HudController>();
                hud.ConfigureBase(null, cg, null);

                LocalizedText titleLoc = CreateLocalizedTmpForTest("Title", go.transform);
                LocalizedText instrLoc = CreateLocalizedTmpForTest("Instr", go.transform);
                TMP_Text dipNum = new GameObject("DipNum").AddComponent<TextMeshProUGUI>();
                dipNum.transform.SetParent(go.transform, false);

                hud.Configure(null, titleLoc, instrLoc, dipNum, System.Array.Empty<Image>(), null, null, null, null);
                hud.Show(instant: true);
                System.Reflection.MethodInfo onEnable = typeof(HudController).GetMethod("OnEnable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                System.Reflection.MethodInfo onDisable = typeof(HudController).GetMethod("OnDisable", System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic);
                onEnable?.Invoke(hud, null);

                EventBus.Publish(new RitualStepChanged("dips", 5));
                Assert.AreEqual("Dip fully into the water. 0 / 3", instrLoc.GetComponent<TMP_Text>().text);

                EventBus.Publish(new DipCompleted(2, 3));
                Assert.AreEqual("Dip fully into the water. 2 / 3", instrLoc.GetComponent<TMP_Text>().text);
                Assert.AreEqual("2 / 3", dipNum.text);
                onDisable?.Invoke(hud, null);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void AudioService_MasterVolumeFallbackScalesMusicAndVoiceWithoutMixer()
        {
            GameObject go = new GameObject("AudioMasterFallbackTest");
            try
            {
                AudioSource music = new GameObject("Music").AddComponent<AudioSource>();
                music.transform.SetParent(go.transform, false);

                AudioService audio = go.AddComponent<AudioService>();
                audio.Configure(null, null, null, null, null, null, null, null, music, System.Array.Empty<AudioCueEntry>());
                audio.Initialize();

                audio.SetChannelVolume("music", 0.8f);
                audio.SetChannelVolume("voice", 0.6f);
                audio.SetChannelVolume("master", 0.5f);

                Assert.AreEqual(0.4f, music.volume, 0.001f);
                AudioSource voiceSource = go.transform.Find("Voice_AudioSource").GetComponent<AudioSource>();
                Assert.AreEqual(0.3f, voiceSource.volume, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static LocalizedText CreateLocalizedTmpForTest(string name, Transform parent)
        {
            GameObject child = new GameObject(name);
            child.transform.SetParent(parent, false);
            TextMeshProUGUI tmp = child.AddComponent<TextMeshProUGUI>();
            TmpTextRenderer tmpRend = child.AddComponent<TmpTextRenderer>();
            tmpRend.SetTarget(tmp);
            LocalizedText loc = child.AddComponent<LocalizedText>();
            loc.Configure(string.Empty, tmpRend, null);
            return loc;
        }

        private static T CreateTestScreen<T>(string name, Transform parent) where T : ScreenBase
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            CanvasGroup cg = go.AddComponent<CanvasGroup>();
            T comp = go.AddComponent<T>();
            comp.ConfigureBase(null, cg, null);
            return comp;
        }
    }
}
