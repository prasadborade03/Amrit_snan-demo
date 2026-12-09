using NUnit.Framework;
using Snan.Atmosphere;
using Snan.Core;
using Snan.Interaction;
using Snan.Ritual;
using Snan.Settings;
using Snan.UI;
using Snan.Water;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace Snan.Tests.Editor
{
    public sealed class Phase7And8SystemsTests
    {
        private sealed class FakeTimeProvider : ITimeProvider
        {
            public float CurrentTime { get; set; }
        }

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
        public void DipCounter_Enforces600msSubmersionAnd1500msCooldown()
        {
            FakeTimeProvider clock = new FakeTimeProvider { CurrentTime = 10f };
            DipCounter counter = new DipCounter(clock, requiredDips: 3);

            int events = 0;
            int lastCount = 0;
            int lastRequired = 0;
            EventBus.Subscribe<DipCompleted>(e =>
            {
                events++;
                lastCount = e.Count;
                lastRequired = e.Required;
            });

            // Too short (< 0.6 s): ignored
            counter.HandleSubmergedChanged(true);
            clock.CurrentTime += 0.45f;
            counter.HandleSubmergedChanged(false);
            Assert.AreEqual(0, counter.Count);
            Assert.AreEqual(0, events);

            // Valid dip (>= 0.6 s)
            clock.CurrentTime += 0.5f;
            counter.HandleSubmergedChanged(true);
            clock.CurrentTime += 0.70f;
            counter.HandleSubmergedChanged(false);
            Assert.AreEqual(1, counter.Count);
            Assert.AreEqual(1, events);
            Assert.AreEqual(1, lastCount);
            Assert.AreEqual(3, lastRequired);

            // Within 1.5 s re-trigger cooldown: ignored
            clock.CurrentTime += 0.8f;
            counter.HandleSubmergedChanged(true);
            clock.CurrentTime += 0.8f;
            counter.HandleSubmergedChanged(false);
            Assert.AreEqual(1, counter.Count);
            Assert.AreEqual(1, events);

            // After 1.5 s cooldown from last completion: counts
            clock.CurrentTime += 2.0f;
            counter.HandleSubmergedChanged(true);
            clock.CurrentTime += 0.65f;
            counter.HandleSubmergedChanged(false);
            Assert.AreEqual(2, counter.Count);
            Assert.AreEqual(2, events);
        }

        [Test]
        public void DipCounter_ReadsRequiredTargetFromSettings()
        {
            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel { defaultDipCount = 5 });
            Services.Register<ISettingsService>(settings);

            FakeTimeProvider clock = new FakeTimeProvider { CurrentTime = 1f };
            DipCounter counter = new DipCounter(clock, requiredDips: 3);

            counter.HandleSubmergedChanged(true);
            clock.CurrentTime += 0.7f;
            counter.HandleSubmergedChanged(false);

            Assert.AreEqual(1, counter.Count);
            Assert.AreEqual(5, counter.Required);
            Assert.IsFalse(counter.IsCompleted);
        }

        [Test]
        public void AtmosphereController_RespectsUnderwaterFogAndRestoresDawnFogOnEmerge()
        {
            bool origFog = RenderSettings.fog;
            FogMode origMode = RenderSettings.fogMode;
            Color origColor = RenderSettings.fogColor;
            float origDensity = RenderSettings.fogDensity;

            GameObject go = new GameObject("AtmosphereTest");
            GameObject uwGo = new GameObject("UnderwaterEffectTest");
            GameObject lightGo = new GameObject("SunLight");
            AtmosphereProfile profile = ScriptableObject.CreateInstance<AtmosphereProfile>();
            profile.ApplyDefaultDawnDefaults();

            try
            {
                Light dirLight = lightGo.AddComponent<Light>();
                dirLight.type = LightType.Directional;

                UnderwaterEffect uwEffect = uwGo.AddComponent<UnderwaterEffect>();
                AtmosphereController atmo = go.AddComponent<AtmosphereController>();
                InvokeLifecycle(uwEffect, "OnEnable");
                InvokeLifecycle(atmo, "Awake");
                InvokeLifecycle(atmo, "OnEnable");
                atmo.Configure(profile, null, dirLight, null, null, enableFog: true);
                atmo.SetProgress(0.2f);

                Color earlyFog = RenderSettings.fogColor;
                float earlyDensity = RenderSettings.fogDensity;
                Assert.AreEqual(0.2f, atmo.DawnProgress, 0.001f);

                // Submerge: UnderwaterEffect sets teal fog, AtmosphereController must NOT overwrite it
                EventBus.Publish(new SubmergedChanged(true));
                Color uwFogColor = RenderSettings.fogColor;
                float uwFogDensity = RenderSettings.fogDensity;
                Assert.AreNotEqual(earlyFog, uwFogColor);

                atmo.SetProgress(0.8f);
                Assert.AreEqual(uwFogColor, RenderSettings.fogColor);
                Assert.AreEqual(uwFogDensity, RenderSettings.fogDensity, 0.0001f);

                // Emerge: fog must update to DawnProgress=0.8 (not stale 0.2 or underwater fog)
                EventBus.Publish(new SubmergedChanged(false));
                InvokeLifecycle(atmo, "LateUpdate");
                Assert.AreNotEqual(uwFogColor, RenderSettings.fogColor);
                Assert.AreNotEqual(earlyFog, RenderSettings.fogColor);
                Assert.AreNotEqual(earlyDensity, RenderSettings.fogDensity);

                InvokeLifecycle(atmo, "OnDisable");
                InvokeLifecycle(uwEffect, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(profile);
                Object.DestroyImmediate(lightGo);
                Object.DestroyImmediate(uwGo);
                Object.DestroyImmediate(go);
                RenderSettings.fog = origFog;
                RenderSettings.fogMode = origMode;
                RenderSettings.fogColor = origColor;
                RenderSettings.fogDensity = origDensity;
            }
        }

        [Test]
        public void BoundsGuard_ClampsOutsidePositionsInsideAllowedBoxes()
        {
            GameObject go = new GameObject("PlayableBoundsTest");
            try
            {
                BoundsGuard guard = go.AddComponent<BoundsGuard>();
                guard.Configure(Vector3.zero, new Vector3(10f, 4f, 10f), margin: 0.25f);

                Vector3 inside = new Vector3(2f, 0f, -3f);
                Assert.IsTrue(BoundsGuard.IsInsideAnyBox(inside, guard.AllowedBoxes));

                Vector3 outside = new Vector3(9f, 0f, -8f);
                Assert.IsFalse(BoundsGuard.IsInsideAnyBox(outside, guard.AllowedBoxes));

                Vector3 clamped = BoundsGuard.ClampToNearestBox(outside, guard.AllowedBoxes, margin: 0.25f);
                Assert.AreEqual(4.75f, clamped.x, 0.01f);
                Assert.AreEqual(-4.75f, clamped.z, 0.01f);
                Assert.IsTrue(BoundsGuard.IsInsideAnyBox(clamped, guard.AllowedBoxes));
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ArghyaStep_ValidatesFacingWithinTolerance()
        {
            Vector3 east = Vector3.right;
            Assert.IsTrue(ArghyaStep.EvaluateFacingAligned(east, east, 35f));
            Assert.IsTrue(ArghyaStep.EvaluateFacingAligned(Quaternion.Euler(0f, 30f, 0f) * east, east, 35f));
            Assert.IsFalse(ArghyaStep.EvaluateFacingAligned(Quaternion.Euler(0f, 45f, 0f) * east, east, 35f));
            Assert.IsFalse(ArghyaStep.EvaluateFacingAligned(Vector3.left, east, 35f));
        }

        [Test]
        public void RitualDirector_AdvancesFullSequenceAndCompletesIntoOutro()
        {
            ExperienceStateMachine sm = new ExperienceStateMachine();
            Services.Register(sm);
            sm.GoTo(ExperienceState.FreeRoam);

            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel { defaultDipCount = 3 });
            Services.Register<ISettingsService>(settings);

            GameObject go = new GameObject("RitualDirectorTest");
            RitualStepSO s1 = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualStepSO s2 = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualStepSO s3 = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualSequenceSO seq = ScriptableObject.CreateInstance<RitualSequenceSO>();

            try
            {
                s1.Configure("arrival", "step.arrival.title", "step.arrival.instr", "", RitualCompletionType.Timer, stepDuration: 2f, targetDawn: 0.1f);
                s2.Configure("dips", "step.dips.title", "step.dips.instr", "", RitualCompletionType.DipCount, targetDawn: 0.6f);
                s3.Configure("exit", "step.exit.title", "step.exit.instr", "", RitualCompletionType.Manual, targetDawn: 1.0f);
                seq.Configure(new[] { s1, s2, s3 });

                RitualDirector director = go.AddComponent<RitualDirector>();
                InvokeLifecycle(director, "Awake");
                InvokeLifecycle(director, "OnEnable");
                director.Configure(seq, null, null, autoStart: true);

                director.StartRitual();
                Assert.IsTrue(director.IsRunning);
                Assert.AreEqual("arrival", director.CurrentStepId);

                director.SkipCurrentStep();
                Assert.AreEqual("dips", director.CurrentStepId);

                EventBus.Publish(new DipCompleted(1, 3));
                Assert.AreEqual("dips", director.CurrentStepId);
                EventBus.Publish(new DipCompleted(3, 3));
                Assert.AreEqual("exit", director.CurrentStepId);

                director.SkipCurrentStep();
                Assert.IsTrue(director.IsCompleted);
                Assert.AreEqual(ExperienceState.Outro, sm.Current);
                InvokeLifecycle(director, "OnDisable");
                InvokeLifecycle(director, "OnDestroy");
            }
            finally
            {
                Object.DestroyImmediate(seq);
                Object.DestroyImmediate(s3);
                Object.DestroyImmediate(s2);
                Object.DestroyImmediate(s1);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MainMenuScreen_ModeSelectorHandlesFlatAndVrGracefully()
        {
            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel());
            Services.Register<ISettingsService>(settings);

            GameObject go = new GameObject("MainMenuTest");
            try
            {
                CanvasGroup cg = go.AddComponent<CanvasGroup>();
                MainMenuScreen menu = go.AddComponent<MainMenuScreen>();
                menu.ConfigureBase(null, cg, null);

                Button flatBtn = new GameObject("Flat").AddComponent<Button>();
                Button vrBtn = new GameObject("VR").AddComponent<Button>();
                flatBtn.transform.SetParent(go.transform, false);
                vrBtn.transform.SetParent(go.transform, false);

                menu.ConfigureModes(flatBtn, vrBtn, null);
                Assert.AreEqual(PlayModePreference.Flat, menu.SelectedMode);

                bool vrReady = menu.SelectVrMode();
                Assert.IsFalse(vrReady); // No XR device active in EditMode test
                Assert.AreEqual(PlayModePreference.VR, settings.PlayModePreference);

                menu.SelectFlatMode();
                Assert.AreEqual(PlayModePreference.Flat, settings.PlayModePreference);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MantraPanel_ToggleMantraMusicPlaysAndPausesClip()
        {
            GameObject go = new GameObject("MantraPanelTest");
            AudioClip testClip = AudioClip.Create("TestMantra", 44100, 1, 44100, false);
            try
            {
                CanvasGroup cg = go.AddComponent<CanvasGroup>();
                MantraPanel panel = go.AddComponent<MantraPanel>();
                panel.ConfigureBase(null, cg, null);

                Button recite = new GameObject("Recite").AddComponent<Button>();
                Button skip = new GameObject("Skip").AddComponent<Button>();
                Button music = new GameObject("Music").AddComponent<Button>();
                recite.transform.SetParent(go.transform, false);
                skip.transform.SetParent(go.transform, false);
                music.transform.SetParent(go.transform, false);

                panel.Configure(null, null, null, null, recite, skip, music, null, testClip);
                Assert.IsFalse(panel.IsMantraMusicPlaying);

                panel.ToggleMantraMusic();
                Assert.IsTrue(panel.IsMantraMusicPlaying);

                panel.ToggleMantraMusic();
                Assert.IsFalse(panel.IsMantraMusicPlaying);
            }
            finally
            {
                Object.DestroyImmediate(go);
                Object.DestroyImmediate(testClip);
            }
        }

        [Test]
        public void RitualDirector_ReplayResetsHudDipCountAndAtmosphereDawnProgress()
        {
            ExperienceStateMachine sm = new ExperienceStateMachine();
            Services.Register(sm);
            sm.GoTo(ExperienceState.FreeRoam);

            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel { defaultDipCount = 3 });
            Services.Register<ISettingsService>(settings);

            GameObject go = new GameObject("RitualReplayTest");
            GameObject atmoGo = new GameObject("AtmoReplayTest");
            GameObject hudGo = new GameObject("HudReplayTest");
            AtmosphereProfile profile = ScriptableObject.CreateInstance<AtmosphereProfile>();
            profile.ApplyDefaultDawnDefaults();

            RitualStepSO s1 = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualStepSO s2 = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualSequenceSO seq = ScriptableObject.CreateInstance<RitualSequenceSO>();

            try
            {
                s1.Configure("dips", "step.dips.title", "step.dips.instr", "", RitualCompletionType.DipCount, targetDawn: 0.7f, dawnSeconds: 0.0f);
                s2.Configure("exit", "step.exit.title", "step.exit.instr", "", RitualCompletionType.Manual, targetDawn: 1.0f, dawnSeconds: 0.0f);
                seq.Configure(new[] { s1, s2 });

                AtmosphereController atmo = atmoGo.AddComponent<AtmosphereController>();
                InvokeLifecycle(atmo, "Awake");
                atmo.Configure(profile, enableFog: false);

                CanvasGroup hudCg = hudGo.AddComponent<CanvasGroup>();
                HudController hud = hudGo.AddComponent<HudController>();
                TMP_Text dipTmp = hudGo.AddComponent<TextMeshProUGUI>();
                hud.ConfigureBase(null, hudCg, null);
                hud.Configure(null, null, null, dipTmp, System.Array.Empty<Image>(), null, null, null);
                InvokeLifecycle(hud, "OnEnable");

                RitualDirector director = go.AddComponent<RitualDirector>();
                InvokeLifecycle(director, "Awake");
                InvokeLifecycle(director, "OnEnable");
                director.Configure(seq, null, null, autoStart: true);

                director.StartRitual();
                Assert.AreEqual("0 / 3", dipTmp.text);

                // Complete 3 dips -> exit -> Outro
                EventBus.Publish(new DipCompleted(3, 3));
                Assert.AreEqual("3 / 3", dipTmp.text);
                director.SkipCurrentStep();
                Assert.IsTrue(director.IsCompleted);
                atmo.SetProgress(1.0f);
                Assert.AreEqual(1.0f, atmo.DawnProgress, 0.001f);

                // Replay with 5 dips via DipCountPicker -> FreeRoam
                sm.GoTo(ExperienceState.DipCountPicker);
                settings.DefaultDipCount = 5;
                sm.GoTo(ExperienceState.FreeRoam);

                Assert.IsTrue(director.IsRunning);
                Assert.AreEqual("0 / 5", dipTmp.text);
                Assert.AreEqual(0.0f, atmo.DawnProgress, 0.001f);

                InvokeLifecycle(hud, "OnDisable");
                InvokeLifecycle(director, "OnDisable");
                InvokeLifecycle(director, "OnDestroy");
                InvokeLifecycle(atmo, "OnDestroy");
            }
            finally
            {
                Object.DestroyImmediate(seq);
                Object.DestroyImmediate(s2);
                Object.DestroyImmediate(s1);
                Object.DestroyImmediate(profile);
                Object.DestroyImmediate(hudGo);
                Object.DestroyImmediate(atmoGo);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void MantraPlayer_PausesAndResumesOnGamePause()
        {
            GameObject go = new GameObject("MantraPauseTest");
            try
            {
                MantraPlayer player = go.AddComponent<MantraPlayer>();
                InvokeLifecycle(player, "Awake");
                InvokeLifecycle(player, "OnEnable");

                RitualStepSO step = ScriptableObject.CreateInstance<RitualStepSO>();
                step.Configure("mantra", "step.mantra.title", "step.mantra.instr", "", RitualCompletionType.MantraFinished, stepDuration: 2.0f);

                bool completed = false;
                player.BeginMantraStep(step, () => completed = true);
                Assert.IsTrue(player.IsStepActive);

                // Pause game: Update must not advance fallback countdown
                EventBus.Publish(new PauseChanged(true));
                InvokeLifecycle(player, "Update");
                Assert.IsTrue(player.IsStepActive);
                Assert.IsFalse(completed);

                // Resume game and skip
                EventBus.Publish(new PauseChanged(false));
                player.SkipActiveMantraStep();
                Assert.IsTrue(completed);
                Assert.IsFalse(player.IsStepActive);

                Object.DestroyImmediate(step);
                InvokeLifecycle(player, "OnDisable");
                InvokeLifecycle(player, "OnDestroy");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void UIManager_ShowsMantraPanelAndSubtitleBarEvenAfterHidden()
        {
            GameObject root = new GameObject("UIManagerOverlayTest");
            try
            {
                UIManager ui = root.AddComponent<UIManager>();

                GameObject mantraGo = new GameObject("MantraPanel");
                mantraGo.transform.SetParent(root.transform, false);
                CanvasGroup mantraCg = mantraGo.AddComponent<CanvasGroup>();
                MantraPanel mantra = mantraGo.AddComponent<MantraPanel>();
                mantra.ConfigureBase(null, mantraCg, null);

                GameObject subGo = new GameObject("SubtitleBar");
                subGo.transform.SetParent(root.transform, false);
                CanvasGroup subCg = subGo.AddComponent<CanvasGroup>();
                SubtitleBar sub = subGo.AddComponent<SubtitleBar>();
                sub.Configure(null, subCg, null, null);

                ui.Configure(null, null, null, null, null, null, null, null, null, null, null, null, null,
                    null, mantra, sub, null);
                InvokeLifecycle(ui, "Awake");
                InvokeLifecycle(ui, "OnEnable");

                Assert.IsFalse(mantra.gameObject.activeSelf);
                Assert.IsFalse(sub.gameObject.activeSelf);

                EventBus.Publish(new MantraChanged(true, "d", "t", "mantra.snan.meaning"));
                Assert.IsTrue(mantra.IsVisible);
                Assert.IsTrue(mantra.gameObject.activeSelf);

                EventBus.Publish(new SubtitleChanged(true, "vo.arrival", 3f));
                Assert.IsTrue(sub.IsVisible);
                Assert.IsTrue(sub.gameObject.activeSelf);

                EventBus.Publish(new MantraChanged(false, "d", "t", "mantra.snan.meaning"));
                Assert.IsFalse(mantra.IsVisible);

                InvokeLifecycle(ui, "OnDisable");
                InvokeLifecycle(ui, "OnDestroy");
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            System.Reflection.MethodInfo m = target.GetType().GetMethod(
                methodName,
                System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public);
            m?.Invoke(target, null);
        }
    }
}
