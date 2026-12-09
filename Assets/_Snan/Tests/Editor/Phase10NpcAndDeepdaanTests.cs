using System.Reflection;
using NUnit.Framework;
using Snan.Core;
using Snan.Interaction;
using Snan.NPC;
using Snan.Ritual;
using Snan.Water;
using Unity.Mathematics;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Splines;
using Object = UnityEngine.Object;

namespace Snan.Tests.Editor
{
    public sealed class Phase10NpcAndDeepdaanTests
    {
        private sealed class FakeAudioService : IAudioService
        {
            public int OneShotCount;
            public string LastCueId;
            public Vector3 LastPos;

            public void SetChannelVolume(string channel, float normalizedVolume) { }
            public void SetMuted(bool muted) { }
            public void PlayUiClick() { }
            public void PlayOneShot(string cueId, Vector3 worldPosition)
            {
                OneShotCount++;
                LastCueId = cueId;
                LastPos = worldPosition;
            }
            public void PlaySfx(AudioClip clip, Vector3 worldPosition, float volume = 1f) { }
            public void PlayUi(AudioClip clip, float volume = 1f) { }
            public void PlayVoice(string subtitleKey, AudioClip clip = null) { }
            public void StopVoice() { }
        }

        private sealed class FakeHapticsService : IHapticsService
        {
            public int ConchCount;
            public int SurfaceBreakCount;
            public HapticPreset? LastPreset;

            public void SendImpulse(bool leftHand, bool rightHand, float amplitude, float duration) { }
            public void SendGamepadRumble(float lowFrequency, float highFrequency, float duration) { }
            public void Impulse(HandSide hand, float amplitude, float duration) { }
            public void Continuous(HandSide hand, float amplitude) { }
            public void PlayPreset(HapticPreset preset)
            {
                LastPreset = preset;
                if (preset == HapticPreset.Conch) ConchCount++;
                else if (preset == HapticPreset.SurfaceBreak) SurfaceBreakCount++;
            }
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
        public void SplineFollower_SupportsLoopPingPongOnceOffsetsEasingAndRotation()
        {
            GameObject splineGo = new GameObject("TestSpline");
            GameObject walkerA = new GameObject("WalkerA");
            GameObject walkerB = new GameObject("WalkerB");

            try
            {
                SplineContainer sc = splineGo.AddComponent<SplineContainer>();
                sc.Spline.Clear();
                sc.Spline.Add(new BezierKnot(new float3(0f, 0f, 0f)));
                sc.Spline.Add(new BezierKnot(new float3(10f, 0f, 0f)));

                // 1. Offset & Loop
                SplineFollower fA = walkerA.AddComponent<SplineFollower>();
                SplineFollower fB = walkerB.AddComponent<SplineFollower>();
                fA.Configure(sc, moveSpeed: 2f, mode: SplineLoopMode.Loop, offset01: 0f, align: true, ease: false, autoPlay: true);
                fB.Configure(sc, moveSpeed: 2f, mode: SplineLoopMode.Loop, offset01: 0.5f, align: true, ease: false, autoPlay: true);

                Assert.AreEqual(0f, walkerA.transform.position.x, 0.05f);
                Assert.AreEqual(5f, walkerB.transform.position.x, 0.05f);
                Assert.Greater(Vector3.Dot(walkerA.transform.forward, Vector3.right), 0.95f);

                // Step 3s at 2m/s -> +6m on 10m spline -> 0.6 and 0.1 (wrapped)
                fA.Step(3.0f);
                fB.Step(3.0f);
                Assert.AreEqual(0.6f, fA.NormalizedProgress, 0.02f);
                Assert.AreEqual(0.1f, fB.NormalizedProgress, 0.02f);

                // 2. PingPong reverses direction & rotation
                fA.Configure(sc, moveSpeed: 5f, mode: SplineLoopMode.PingPong, offset01: 0.8f, align: true, ease: false, autoPlay: true);
                fA.Step(1.0f); // +0.5 -> bounces to 0.7 moving backwards
                Assert.AreEqual(0.7f, fA.NormalizedProgress, 0.02f);
                Assert.AreEqual(-1, fA.Direction);
                Assert.Greater(Vector3.Dot(walkerA.transform.forward, Vector3.left), 0.95f);

                // 3. Once + EaseInOut fires Completed once at t=1
                int completedCount = 0;
                fA.Completed += () => completedCount++;
                fA.Configure(sc, moveSpeed: 5f, mode: SplineLoopMode.Once, offset01: 0f, align: true, ease: true, autoPlay: true);
                fA.Step(0.5f); // linear = 0.25 -> eased < 0.25
                Assert.Less(fA.EvaluatedProgress, fA.NormalizedProgress);
                fA.Step(2.0f); // past end
                Assert.AreEqual(1f, fA.NormalizedProgress, 0.001f);
                Assert.IsTrue(fA.HasCompleted);
                Assert.IsFalse(fA.IsPlaying);
                Assert.AreEqual(1, completedCount);
            }
            finally
            {
                Object.DestroyImmediate(walkerB);
                Object.DestroyImmediate(walkerA);
                Object.DestroyImmediate(splineGo);
            }
        }

        [Test]
        public void AmbientBather_FsmCyclesAndRespectsConchGateWithNullAnimatorFallback()
        {
            GameObject go = new GameObject("BatherTest");
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);

            try
            {
                AmbientBather bather = go.AddComponent<AmbientBather>();
                bather.Configure(idleSec: 1.0f, praySec: 1.0f, dipSec: 1.0f, waitForConch: false, anim: null, visual: visual.transform);
                InvokeLifecycle(bather, "Awake");
                InvokeLifecycle(bather, "OnEnable");

                Assert.AreEqual(BatherState.Idle, bather.CurrentState);

                // Idle -> Pray
                bather.Step(1.05f);
                Assert.AreEqual(BatherState.Pray, bather.CurrentState);
                bather.Step(0.5f);
                // Procedural bow tilts forward
                Assert.Greater(Vector3.Angle(Vector3.up, visual.transform.up), 1f);

                // Pray -> Dip
                bather.Step(0.55f);
                Assert.AreEqual(BatherState.Dip, bather.CurrentState);
                bather.Step(0.5f); // Midpoint of dip sinks Y below 0
                Assert.Less(visual.transform.localPosition.y, -0.1f);

                // Dip -> Idle
                bather.Step(0.6f);
                Assert.AreEqual(BatherState.Idle, bather.CurrentState);

                // Conch gate blocks Dip until ProcessionConchTriggered fires
                bather.Configure(idleSec: 0.5f, praySec: 0.5f, dipSec: 0.5f, waitForConch: true, anim: null, visual: visual.transform);
                bather.Step(2.0f);
                Assert.AreEqual(BatherState.Idle, bather.CurrentState);
                Assert.IsFalse(bather.IsPublicBathingOpened);

                EventBus.Publish(new ProcessionConchTriggered(Vector3.zero));
                Assert.IsTrue(bather.IsPublicBathingOpened);
                Assert.AreEqual(BatherState.Pray, bather.CurrentState);
                bather.Step(0.55f);
                Assert.AreEqual(BatherState.Dip, bather.CurrentState);

                InvokeLifecycle(bather, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void ProcessionDirector_PoolsSpacesTriggersConchAndReplaysCleanly()
        {
            FakeAudioService audio = new FakeAudioService();
            FakeHapticsService haptics = new FakeHapticsService();
            Services.Register<IAudioService>(audio);
            Services.Register<IHapticsService>(haptics);

            int conchBusEvents = 0;
            EventBus.Subscribe<ProcessionConchTriggered>(_ => conchBusEvents++);

            GameObject procGo = new GameObject("ProcessionPathTest");
            try
            {
                SplineContainer sc = procGo.AddComponent<SplineContainer>();
                sc.Spline.Clear();
                sc.Spline.Add(new BezierKnot(new float3(0f, 0f, 0f)));
                sc.Spline.Add(new BezierKnot(new float3(20f, 0f, 0f)));

                ProcessionDirector director = procGo.AddComponent<ProcessionDirector>();
                director.Configure(sc, null, count: 3, spacingMeters: 4f, marchSpeed: 2f, audioSource: null, loopClip: null, conchFallbackClip: null, startAutomatically: false, poolOnComplete: true);

                int cSharpConchEvents = 0;
                director.ConchTriggered += () => cSharpConchEvents++;

                director.StartProcession();
                Assert.IsTrue(director.IsRunning);
                Assert.AreEqual(3, director.PoolSize);
                Assert.AreEqual(3, director.ActiveMemberCount);

                // Verify spacing along 20m spline: 4m between adjacent members
                Transform m0 = director.GetMemberTransform(0);
                Transform m1 = director.GetMemberTransform(1);
                Transform m2 = director.GetMemberTransform(2);
                Assert.IsNotNull(m0);
                Assert.IsNotNull(m1);
                Assert.IsNotNull(m2);
                Assert.AreEqual(4f, Vector3.Distance(m0.position, m1.position), 0.1f);
                Assert.AreEqual(4f, Vector3.Distance(m1.position, m2.position), 0.1f);

                // Step 11s at 2m/s = 22m -> all 3 members reach end of 20m spline
                for (int i = 0; i < 22; i++)
                {
                    director.Step(0.5f);
                }

                Assert.IsFalse(director.IsRunning);
                Assert.IsTrue(director.HasCompleted);
                Assert.AreEqual(0, director.ActiveMemberCount);
                Assert.IsFalse(m0.gameObject.activeSelf);
                Assert.IsFalse(m2.gameObject.activeSelf);
                Assert.AreEqual(1, cSharpConchEvents);
                Assert.AreEqual(1, conchBusEvents);
                Assert.AreEqual(1, haptics.ConchCount);
                Assert.AreEqual(1, audio.OneShotCount);
                Assert.AreEqual("conch", audio.LastCueId);

                // Replay reuses the exact same 3-member pool without allocating extra pool entries
                director.StartProcession();
                Assert.IsTrue(director.IsRunning);
                Assert.AreEqual(3, director.PoolSize);
                Assert.AreEqual(3, director.ActiveMemberCount);
            }
            finally
            {
                Object.DestroyImmediate(procGo);
            }
        }

        [Test]
        public void FloatingOffering_BobsDriftsFlickersWithoutShadowsAndPoolsOnExitOrLifetime()
        {
            GameObject waterGo = new GameObject("WaterZoneTest");
            GameObject poolGo = new GameObject("DiyaPoolTest");

            try
            {
                waterGo.transform.position = new Vector3(0f, 1.0f, 0f);
                WaterZone zone = waterGo.AddComponent<WaterZone>();
                zone.Configure(
                    boxCenter: Vector3.zero,
                    boxSize: new Vector3(6f, 2f, 6f),
                    useTransformY: true,
                    explicitSurfaceY: 1.0f,
                    direction: new Vector2(1f, 0f),
                    speed: 2.0f,
                    requiredDipDepth: 0.5f,
                    amplitude: 0f,
                    frequency: 0f);
                InvokeLifecycle(zone, "OnEnable");

                FloatingOfferingPool pool = poolGo.AddComponent<FloatingOfferingPool>();
                pool.Configure(null, prewarm: 2, maxSize: 4);
                InvokeLifecycle(pool, "Awake");
                Assert.AreEqual(2, pool.PooledCount);

                FloatingOffering diya = pool.Spawn(new Vector3(0f, 1.0f, 0f));
                Assert.IsNotNull(diya);
                Assert.AreEqual(1, pool.ActiveCount);
                Assert.AreEqual(1, pool.PooledCount);
                Assert.IsNotNull(diya.FlameLight);
                Assert.AreEqual(LightShadows.None, diya.FlameLight.shadows);

                // Force shadows on and verify OnValidate/Awake resets to None
                diya.FlameLight.shadows = LightShadows.Soft;
                InvokeLifecycle(diya, "OnValidate");
                Assert.AreEqual(LightShadows.None, diya.FlameLight.shadows);

                float startX = diya.transform.position.x;
                diya.Step(0.5f, 1.25f); // +1.0m along +X flow
                Assert.AreEqual(startX + 1.0f, diya.transform.position.x, 0.05f);
                Assert.AreEqual(1.0f, diya.transform.position.y, 0.08f);

                // Drift past X = +3.0 bounds -> returns to pool automatically
                diya.Step(1.5f, 2.75f);
                Assert.IsFalse(diya.IsLaunched);
                Assert.IsFalse(diya.gameObject.activeSelf);
                Assert.AreEqual(0, pool.ActiveCount);
                Assert.AreEqual(2, pool.PooledCount);

                // Exceeding maxLifetime also returns to pool
                FloatingOffering timedDiya = pool.Spawn(new Vector3(0f, 1.0f, 0f), zone);
                timedDiya.MaxLifetime = 1.0f;
                timedDiya.Step(1.2f, 5.0f);
                Assert.IsFalse(timedDiya.IsLaunched);
                Assert.AreEqual(0, pool.ActiveCount);

                InvokeLifecycle(pool, "OnDestroy");
                InvokeLifecycle(zone, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(poolGo);
                Object.DestroyImmediate(waterGo);
            }
        }

        [Test]
        public void DeepdaanStep_LaunchesDiyaOntoWaterAndAdvancesRitualToExit()
        {
            FakeAudioService audio = new FakeAudioService();
            FakeHapticsService haptics = new FakeHapticsService();
            Services.Register<IAudioService>(audio);
            Services.Register<IHapticsService>(haptics);

            ExperienceStateMachine sm = new ExperienceStateMachine();
            Services.Register(sm);
            sm.GoTo(ExperienceState.FreeRoam);

            GameObject waterGo = new GameObject("WaterZone");
            GameObject poolGo = new GameObject("DiyaPool");
            GameObject anchorGo = new GameObject("RitualAnchor_Deepdaan");
            GameObject directorGo = new GameObject("RitualDirector");
            GameObject actorGo = new GameObject("Actor");

            RitualStepSO deepdaanSo = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualStepSO exitSo = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualSequenceSO seq = ScriptableObject.CreateInstance<RitualSequenceSO>();

            try
            {
                waterGo.transform.position = new Vector3(0f, 0f, 10f);
                WaterZone zone = waterGo.AddComponent<WaterZone>();
                zone.Configure(Vector3.zero, new Vector3(12f, 2f, 12f), true, 0f, new Vector2(1f, 0f), 1.5f);
                InvokeLifecycle(zone, "OnEnable");

                FloatingOfferingPool pool = poolGo.AddComponent<FloatingOfferingPool>();
                pool.Configure(null, prewarm: 2, maxSize: 4);
                InvokeLifecycle(pool, "Awake");

                anchorGo.transform.position = new Vector3(0f, 0f, 7.5f);
                SphereCollider col = anchorGo.AddComponent<SphereCollider>();
                col.isTrigger = true;
                RitualAnchor anchor = anchorGo.AddComponent<RitualAnchor>();
                anchor.Configure("deepdaan", "prompt.deepdaan", 0f, 2f, mustBeInside: false);
                DeepdaanStep deepdaanStep = anchorGo.AddComponent<DeepdaanStep>();
                deepdaanStep.Configure(anchor, pool, null, zone);
                InvokeLifecycle(deepdaanStep, "Awake");
                InvokeLifecycle(deepdaanStep, "OnEnable");

                deepdaanSo.Configure("deepdaan", "step.deepdaan.title", "step.deepdaan.instr", "deepdaan", RitualCompletionType.Anchor, isOptional: true);
                exitSo.Configure("exit", "step.exit.title", "step.exit.instr", "", RitualCompletionType.Manual);
                seq.Configure(new[] { deepdaanSo, exitSo });

                RitualDirector director = directorGo.AddComponent<RitualDirector>();
                InvokeLifecycle(director, "Awake");
                InvokeLifecycle(director, "OnEnable");
                director.Configure(seq, null, null, autoStart: false, deepdaanStep);
                director.StartRitual();

                Assert.AreEqual("deepdaan", director.CurrentStepId);
                Assert.IsTrue(deepdaanStep.IsActiveStep);
                Assert.IsTrue(anchor.InteractionEnabled);

                int releasedEvents = 0;
                deepdaanStep.OfferingReleased += _ => releasedEvents++;

                // Player interacts at RitualAnchor_Deepdaan
                anchor.Interact(actorGo);

                Assert.AreEqual(1, releasedEvents);
                Assert.IsNotNull(deepdaanStep.LastSpawnedOffering);
                Assert.IsTrue(deepdaanStep.LastSpawnedOffering.IsLaunched);
                Assert.AreEqual(1, pool.ActiveCount);
                Assert.AreEqual(1, haptics.SurfaceBreakCount);
                Assert.AreEqual("splash_small", audio.LastCueId);

                // Advances to exit, then Skip completes into Outro
                Assert.AreEqual("exit", director.CurrentStepId);
                Assert.IsFalse(deepdaanStep.IsActiveStep);

                director.SkipCurrentStep();
                Assert.IsTrue(director.IsCompleted);
                Assert.AreEqual(ExperienceState.Outro, sm.Current);

                InvokeLifecycle(director, "OnDisable");
                InvokeLifecycle(director, "OnDestroy");
                InvokeLifecycle(deepdaanStep, "OnDisable");
                InvokeLifecycle(pool, "OnDestroy");
                InvokeLifecycle(zone, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(seq);
                Object.DestroyImmediate(exitSo);
                Object.DestroyImmediate(deepdaanSo);
                Object.DestroyImmediate(actorGo);
                Object.DestroyImmediate(directorGo);
                Object.DestroyImmediate(anchorGo);
                Object.DestroyImmediate(poolGo);
                Object.DestroyImmediate(waterGo);
            }
        }

        [Test]
        public void DeepdaanStep_SupportsSkipAndOptionalTimerFallback()
        {
            ExperienceStateMachine sm = new ExperienceStateMachine();
            Services.Register(sm);
            sm.GoTo(ExperienceState.FreeRoam);

            GameObject directorGo = new GameObject("RitualDirector");
            RitualStepSO deepdaanSo = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualStepSO exitSo = ScriptableObject.CreateInstance<RitualStepSO>();
            RitualSequenceSO seq = ScriptableObject.CreateInstance<RitualSequenceSO>();

            try
            {
                // 1. SkipCurrentStep advances cleanly from deepdaan to exit
                deepdaanSo.Configure("deepdaan", "step.deepdaan.title", "step.deepdaan.instr", "deepdaan", RitualCompletionType.Anchor, stepDuration: 0f, isOptional: true);
                exitSo.Configure("exit", "step.exit.title", "step.exit.instr", "", RitualCompletionType.Manual);
                seq.Configure(new[] { deepdaanSo, exitSo });

                RitualDirector director = directorGo.AddComponent<RitualDirector>();
                InvokeLifecycle(director, "Awake");
                InvokeLifecycle(director, "OnEnable");
                director.Configure(seq, null, null, autoStart: false, null);
                director.StartRitual();

                Assert.AreEqual("deepdaan", director.CurrentStepId);
                director.SkipCurrentStep();
                Assert.AreEqual("exit", director.CurrentStepId);

                // 2. Optional timer fallback (when duration > 0) advances automatically
                deepdaanSo.Configure("deepdaan", "step.deepdaan.title", "step.deepdaan.instr", "deepdaan", RitualCompletionType.Anchor, stepDuration: 1.0f, isOptional: true);
                director.JumpToStep("deepdaan");
                Assert.AreEqual("deepdaan", director.CurrentStepId);

                FieldInfo elapsedField = typeof(RitualDirector).GetField("_stepElapsed", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(elapsedField);
                elapsedField.SetValue(director, 1.05f);
                InvokeLifecycle(director, "Update");

                Assert.AreEqual("exit", director.CurrentStepId);

                InvokeLifecycle(director, "OnDisable");
                InvokeLifecycle(director, "OnDestroy");
            }
            finally
            {
                Object.DestroyImmediate(seq);
                Object.DestroyImmediate(exitSo);
                Object.DestroyImmediate(deepdaanSo);
                Object.DestroyImmediate(directorGo);
            }
        }

        [Test]
        public void ProcessionDirector_DoesNotDoubleStepFollowersAndHandlesLoopClipAndPause()
        {
            GameObject procGo = new GameObject("ProcessionSingleStepTest");
            AudioClip clipA = AudioClip.Create("LoopA", 4410, 1, 44100, false);
            AudioClip clipB = AudioClip.Create("LoopB", 4410, 1, 44100, false);

            try
            {
                SplineContainer sc = procGo.AddComponent<SplineContainer>();
                sc.Spline.Clear();
                sc.Spline.Add(new BezierKnot(new float3(0f, 0f, 0f)));
                sc.Spline.Add(new BezierKnot(new float3(20f, 0f, 0f)));

                AudioSource src = procGo.AddComponent<AudioSource>();
                ProcessionDirector director = procGo.AddComponent<ProcessionDirector>();
                director.Configure(sc, null, count: 2, spacingMeters: 4f, marchSpeed: 2f, audioSource: src, loopClip: clipA, conchFallbackClip: null, startAutomatically: false, poolOnComplete: true);
                InvokeLifecycle(director, "OnEnable");
                director.StartProcession();

                SplineFollower tailFollower = director.GetMemberTransform(1).GetComponent<SplineFollower>();
                Assert.IsNotNull(tailFollower);
                Assert.IsTrue(tailFollower.ManualUpdate, "ProcessionDirector must enable ManualUpdate to prevent double-stepping.");
                Assert.AreEqual(clipA, src.clip);

                // Calling SplineFollower.Update() alongside ProcessionDirector.Step(1.0f) must advance exactly 1x (2m on 20m spline = 0.1)
                InvokeLifecycle(tailFollower, "Update");
                director.Step(1.0f);
                Assert.AreEqual(0.1f, tailFollower.NormalizedProgress, 0.005f);

                // Pause & resume + clip reconfiguration
                EventBus.Publish(new PauseChanged(true));
                director.Step(1.0f);
                Assert.AreEqual(0.1f, tailFollower.NormalizedProgress, 0.005f);
                EventBus.Publish(new PauseChanged(false));
                director.Step(1.0f);
                Assert.AreEqual(0.2f, tailFollower.NormalizedProgress, 0.005f);

                director.StopProcession();
                director.Configure(sc, null, count: 2, spacingMeters: 4f, marchSpeed: 2f, audioSource: src, loopClip: clipB, conchFallbackClip: null, startAutomatically: false, poolOnComplete: true);
                director.StartProcession();
                Assert.AreEqual(clipB, src.clip);

                InvokeLifecycle(director, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(clipB);
                Object.DestroyImmediate(clipA);
                Object.DestroyImmediate(procGo);
            }
        }

        [Test]
        public void AmbientBather_WithAnimatorController_DrivesParametersAndRecoversBasePoseOnReconfigure()
        {
            GameObject go = new GameObject("BatherAnimTest");
            GameObject visual = new GameObject("Visual");
            visual.transform.SetParent(go.transform, false);
            visual.transform.localPosition = new Vector3(0f, 0.25f, 0f);

            AnimatorController controller = new AnimatorController();
            controller.AddParameter("Speed", AnimatorControllerParameterType.Float);
            controller.AddParameter("IsPraying", AnimatorControllerParameterType.Bool);
            controller.AddParameter("IsDipping", AnimatorControllerParameterType.Bool);
            controller.AddLayer("Base");

            try
            {
                Animator anim = go.AddComponent<Animator>();
                anim.runtimeAnimatorController = controller;
                SplineFollower follower = go.AddComponent<SplineFollower>();
                follower.Configure(null, moveSpeed: 1.5f, mode: SplineLoopMode.Loop, offset01: 0f, align: false, ease: false, autoPlay: true);
                Assert.IsFalse(follower.IsMoving, "Follower without valid spline must not report IsMoving.");

                AmbientBather bather = go.AddComponent<AmbientBather>();
                bather.Configure(idleSec: 1.0f, praySec: 1.0f, dipSec: 1.0f, waitForConch: false, anim: anim, visual: visual.transform, follower: follower);
                InvokeLifecycle(bather, "Awake");
                InvokeLifecycle(bather, "OnEnable");

                // Stationary follower -> Speed == 0
                bather.Step(0.1f);
                Assert.AreEqual(0f, anim.GetFloat("Speed"), 0.01f);
                Assert.IsFalse(anim.GetBool("IsPraying"));
                Assert.IsFalse(anim.GetBool("IsDipping"));

                // Idle -> Pray
                bather.Step(1.0f);
                Assert.AreEqual(BatherState.Pray, bather.CurrentState);
                Assert.IsTrue(anim.GetBool("IsPraying"));
                Assert.IsFalse(anim.GetBool("IsDipping"));

                // Pray -> Dip
                bather.Step(1.05f);
                Assert.AreEqual(BatherState.Dip, bather.CurrentState);
                Assert.IsFalse(anim.GetBool("IsPraying"));
                Assert.IsTrue(anim.GetBool("IsDipping"));

                // Also verify procedural fallback re-Configure() mid-dip restores original base localPosition
                anim.runtimeAnimatorController = null;
                bather.Configure(idleSec: 1.0f, praySec: 1.0f, dipSec: 1.0f, waitForConch: false, anim: null, visual: visual.transform, follower: follower, startState: BatherState.Dip);
                bather.Step(0.5f); // Sunk mid-dip
                Assert.Less(visual.transform.localPosition.y, 0.1f);
                bather.Configure(idleSec: 1.0f, praySec: 1.0f, dipSec: 1.0f, waitForConch: false, anim: null, visual: visual.transform, follower: follower, startState: BatherState.Idle);
                Assert.AreEqual(0.25f, visual.transform.localPosition.y, 0.02f);

                InvokeLifecycle(bather, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(controller);
                Object.DestroyImmediate(go);
            }
        }

        [Test]
        public void FloatingOfferingPool_ReleaseAllAndStalePauseRecoveryWorkCleanly()
        {
            GameObject waterGo = new GameObject("WaterZonePauseTest");
            GameObject poolGo = new GameObject("DiyaPoolPauseTest");

            try
            {
                WaterZone zone = waterGo.AddComponent<WaterZone>();
                zone.Configure(Vector3.zero, new Vector3(10f, 2f, 10f), true, 0f, Vector2.right, 2.0f, amplitude: 0f, frequency: 0f);
                InvokeLifecycle(zone, "OnEnable");

                FloatingOfferingPool pool = poolGo.AddComponent<FloatingOfferingPool>();
                pool.Configure(null, prewarm: 2, maxSize: 2);
                InvokeLifecycle(pool, "Awake");

                FloatingOffering diya = pool.Spawn(Vector3.zero, zone);
                Assert.IsTrue(diya.IsLaunched);

                // Simulate pause while active, then ReleaseAll, then unpause while pooled, then re-spawn
                EventBus.Publish(new PauseChanged(true));
                pool.ReleaseAll();
                Assert.IsFalse(diya.IsLaunched, "ReleaseAll must clear IsLaunched.");
                Assert.AreEqual(0, pool.ActiveCount);
                Assert.AreEqual(2, pool.PooledCount);

                EventBus.Publish(new PauseChanged(false));
                FloatingOffering respawned = pool.Spawn(Vector3.zero, zone);
                float startX = respawned.transform.position.x;
                respawned.Step(0.5f, 1.0f);
                Assert.AreEqual(startX + 1.0f, respawned.transform.position.x, 0.05f, "Respawned offering must not stay frozen from prior pause.");

                InvokeLifecycle(pool, "OnDestroy");
                InvokeLifecycle(zone, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(poolGo);
                Object.DestroyImmediate(waterGo);
            }
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo method = target.GetType().GetMethod(methodName, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            method?.Invoke(target, null);
        }
    }
}
