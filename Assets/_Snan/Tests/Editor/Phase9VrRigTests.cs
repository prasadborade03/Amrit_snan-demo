using System;
using System.Reflection;
using NUnit.Framework;
using Snan.Core;
using Snan.Haptics;
using Snan.Interaction;
using Snan.Player;
using Snan.Ritual;
using Snan.Settings;
using Snan.UI;
using Snan.Water;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem.UI;
using UnityEngine.UI;
using Object = UnityEngine.Object;
#if SNAN_XR && !UNITY_WEBGL
using Unity.XR.CoreUtils;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
using UnityEngine.XR.Interaction.Toolkit.UI;
#endif

namespace Snan.Tests.Editor
{
    public sealed class Phase9VrRigTests
    {
        private sealed class FakeTimeProvider : ITimeProvider
        {
            public float CurrentTime { get; set; }
        }

        private sealed class FakeHapticsService : IHapticsService
        {
            public int SurfaceBreakCount;
            public int DipEnterCount;
            public int DipExitCount;
            public HandSide LastContinuousHand;
            public float LastContinuousAmplitude;
            public int ContinuousCalls;

            public void SendImpulse(bool leftHand, bool rightHand, float amplitude, float duration) { }
            public void SendGamepadRumble(float lowFrequency, float highFrequency, float duration) { }
            public void Impulse(HandSide hand, float amplitude, float duration) { }

            public void Continuous(HandSide hand, float amplitude)
            {
                ContinuousCalls++;
                LastContinuousHand = hand;
                LastContinuousAmplitude = amplitude;
            }

            public void PlayPreset(HapticPreset preset)
            {
                if (preset == HapticPreset.SurfaceBreak) SurfaceBreakCount++;
                else if (preset == HapticPreset.DipEnter) DipEnterCount++;
                else if (preset == HapticPreset.DipExit) DipExitCount++;
            }
        }

        private sealed class FakeInteractable : MonoBehaviour, IInteractable
        {
            public string PromptKey => "prompt.test";
            public float HoldSeconds => 0f;
            public bool CanInteractFlag = true;
            public int InteractCount;

            public bool CanInteract(GameObject actor) => CanInteractFlag;
            public void Interact(GameObject actor) => InteractCount++;
        }

        private sealed class FakeRigSwitcher : IRigSwitcherService
        {
            public bool IsXRRigActive { get; set; }
            public GameObject ActiveRig { get; set; }
            public Camera ActiveCamera { get; set; }
            public Transform ActiveHeadTransform { get; set; }
        }

#if SNAN_XR && !UNITY_WEBGL
        private sealed class FakeHapticImpulseProvider : MonoBehaviour, IXRHapticImpulseProvider, IXRHapticImpulseChannelGroup, IXRHapticImpulseChannel
        {
            public int ImpulseCount;
            public float LastAmplitude;

            public int channelCount => 1;
            public IXRHapticImpulseChannelGroup GetChannelGroup() => this;
            public IXRHapticImpulseChannel GetChannel(int channel = 0) => this;

            public bool SendHapticImpulse(float amplitude, float duration, float frequency = 0f)
            {
                ImpulseCount++;
                LastAmplitude = amplitude;
                return true;
            }
        }
#endif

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
        public void PlatformRigSwitcher_DefaultsToFlatWhenNoXrAndEnforcesSingleRigExclusivity()
        {
            Assert.IsFalse(PlatformRigSwitcher.ResolveUseXRRig(false, PlayModePreference.Flat, false));
            Assert.IsFalse(PlatformRigSwitcher.ResolveUseXRRig(false, PlayModePreference.VR, false));
            Assert.IsFalse(PlatformRigSwitcher.ResolveUseXRRig(false, PlayModePreference.VR, true));
            Assert.IsTrue(PlatformRigSwitcher.ResolveUseXRRig(true, PlayModePreference.VR, false));
            Assert.IsFalse(PlatformRigSwitcher.ResolveUseXRRig(true, PlayModePreference.Flat, false));
            Assert.IsTrue(PlatformRigSwitcher.ResolveUseXRRig(true, PlayModePreference.Flat, true));

            GameObject switcherGo = new GameObject("Switcher");
            GameObject flatRig = new GameObject("FlatRig");
            GameObject xrRig = new GameObject("XrRig");
            GameObject flatCamGo = new GameObject("FlatCam");
            GameObject xrCamGo = new GameObject("XrCam");
            GameObject esGo = new GameObject("EventSystem");

            try
            {
                flatCamGo.transform.SetParent(flatRig.transform, false);
                xrCamGo.transform.SetParent(xrRig.transform, false);

                Camera flatCam = flatCamGo.AddComponent<Camera>();
                AudioListener flatAl = flatCamGo.AddComponent<AudioListener>();
                SubmersionDetector flatSub = flatCamGo.AddComponent<SubmersionDetector>();

                Camera xrCam = xrCamGo.AddComponent<Camera>();
                AudioListener xrAl = xrCamGo.AddComponent<AudioListener>();
                SubmersionDetector xrSub = xrCamGo.AddComponent<SubmersionDetector>();

                esGo.AddComponent<EventSystem>();
                InputSystemUIInputModule flatInputModule = esGo.AddComponent<InputSystemUIInputModule>();

                PlatformRigSwitcher switcher = switcherGo.AddComponent<PlatformRigSwitcher>();
                switcher.Configure(flatRig, xrRig);

                int rigEvents = 0;
                bool lastXrFlag = false;
                Camera lastCam = null;
                EventBus.Subscribe<ActiveRigChanged>(e =>
                {
                    rigEvents++;
                    lastXrFlag = e.IsXRActive;
                    lastCam = e.ActiveCamera;
                });

                InvokeLifecycle(switcher, "Awake");
                Assert.IsFalse(switcher.IsXRRigActive);
                Assert.IsTrue(flatRig.activeSelf);
                Assert.IsFalse(xrRig.activeSelf);
                Assert.IsTrue(flatAl.enabled);
                Assert.IsFalse(xrAl.enabled);
                Assert.AreSame(flatCam, switcher.ActiveCamera);
                Assert.IsTrue(flatInputModule.enabled);
                Assert.GreaterOrEqual(rigEvents, 1);
                Assert.IsFalse(lastXrFlag);
                Assert.AreSame(flatCam, lastCam);
                Assert.IsNotNull(flatSub);
                Assert.IsNotNull(xrSub);

#if SNAN_XR && !UNITY_WEBGL
                switcher.ApplyRigSelection(true, force: true);
                Assert.IsTrue(switcher.IsXRRigActive);
                Assert.IsFalse(flatRig.activeSelf);
                Assert.IsTrue(xrRig.activeSelf);
                Assert.IsFalse(flatAl.enabled);
                Assert.IsTrue(xrAl.enabled);
                Assert.AreSame(xrCam, switcher.ActiveCamera);
                Assert.IsTrue(lastXrFlag);
                Assert.AreSame(xrCam, lastCam);
                Assert.IsFalse(flatInputModule.enabled);
                XRUIInputModule xrModule = esGo.GetComponent<XRUIInputModule>();
                Assert.IsNotNull(xrModule);
                Assert.IsTrue(xrModule.enabled);

                // Switch back to FlatPlayer cleanly
                switcher.ApplyRigSelection(false, force: true);
                Assert.IsFalse(switcher.IsXRRigActive);
                Assert.IsTrue(flatRig.activeSelf);
                Assert.IsFalse(xrRig.activeSelf);
                Assert.IsTrue(flatAl.enabled);
                Assert.IsFalse(xrAl.enabled);
                Assert.IsTrue(flatInputModule.enabled);
                Assert.IsFalse(xrModule.enabled);
#endif
                InvokeLifecycle(switcher, "OnDestroy");
            }
            finally
            {
                Object.DestroyImmediate(esGo);
                Object.DestroyImmediate(xrRig);
                Object.DestroyImmediate(flatRig);
                Object.DestroyImmediate(switcherGo);
            }
        }

        [Test]
        public void SixDofPhysicalSubmersion_DrivesDipCounterWithZeroButtonPress()
        {
            FakeTimeProvider clock = new FakeTimeProvider { CurrentTime = 5f };
            DipCounter counter = new DipCounter(clock, requiredDips: 3);
            EventBus.Subscribe<SubmergedChanged>(e => counter.HandleSubmergedChanged(e.IsSubmerged));

            int dipEvents = 0;
            int lastCount = 0;
            EventBus.Subscribe<DipCompleted>(e =>
            {
                dipEvents++;
                lastCount = e.Count;
            });

            GameObject waterGo = new GameObject("WaterZone");
            GameObject headGo = new GameObject("XRHeadCamera");
            try
            {
                waterGo.transform.position = new Vector3(0f, 1.0f, 0f);
                WaterZone zone = waterGo.AddComponent<WaterZone>();
                zone.Configure(
                    boxCenter: new Vector3(0f, -0.5f, 0f),
                    boxSize: new Vector3(10f, 2f, 10f),
                    useTransformY: true,
                    explicitSurfaceY: 1.0f,
                    direction: Vector2.right,
                    speed: 0f,
                    requiredDipDepth: 0.5f,
                    amplitude: 0f,
                    frequency: 0f);

                SubmersionDetector detector = headGo.AddComponent<SubmersionDetector>();
                detector.SetCameraTransform(headGo.transform);

                // Standing above water: not submerged
                headGo.transform.position = new Vector3(0f, 1.45f, 0f);
                detector.EvaluateAtPosition(headGo.transform.position);
                Assert.IsFalse(detector.IsSubmerged);

                // Physical crouch below surface (1.0 m) with NO button pressed
                headGo.transform.position = new Vector3(0f, 0.80f, 0f);
                detector.EvaluateAtPosition(headGo.transform.position);
                Assert.IsTrue(detector.IsSubmerged);

                // Hold head underwater >= 0.6 s then physically stand back up
                clock.CurrentTime += 0.72f;
                headGo.transform.position = new Vector3(0f, 1.45f, 0f);
                detector.EvaluateAtPosition(headGo.transform.position);
                Assert.IsFalse(detector.IsSubmerged);

                Assert.AreEqual(1, counter.Count);
                Assert.AreEqual(1, dipEvents);
                Assert.AreEqual(1, lastCount);
            }
            finally
            {
                Object.DestroyImmediate(headGo);
                Object.DestroyImmediate(waterGo);
            }
        }

#if SNAN_XR && !UNITY_WEBGL
        [Test]
        public void AssistedDip_EnforcesDepthGuardAndExecutesInstantTeleportFadeCycle()
        {
            FakeHapticsService haptics = new FakeHapticsService();
            Services.Register<IHapticsService>(haptics);

            FakeTimeProvider clock = new FakeTimeProvider { CurrentTime = 1f };
            DipCounter counter = new DipCounter(clock, requiredDips: 3);
            EventBus.Subscribe<SubmergedChanged>(e => counter.HandleSubmergedChanged(e.IsSubmerged));

            GameObject waterGo = new GameObject("WaterZone");
            GameObject rigGo = new GameObject("XRRig");
            GameObject camOffsetGo = new GameObject("Camera Offset");
            GameObject camGo = new GameObject("Main Camera");

            try
            {
                waterGo.transform.position = new Vector3(0f, 0.8f, 0f);
                WaterZone zone = waterGo.AddComponent<WaterZone>();
                zone.Configure(
                    boxCenter: new Vector3(0f, -0.5f, 0f),
                    boxSize: new Vector3(12f, 2f, 12f),
                    useTransformY: true,
                    explicitSurfaceY: 0.8f,
                    direction: Vector2.right,
                    speed: 0f,
                    requiredDipDepth: 0.5f,
                    amplitude: 0f,
                    frequency: 0f);

                camOffsetGo.transform.SetParent(rigGo.transform, false);
                camGo.transform.SetParent(camOffsetGo.transform, false);
                camGo.transform.localPosition = new Vector3(0f, 1.55f, 0f);

                XROrigin origin = rigGo.AddComponent<XROrigin>();
                Camera cam = camGo.AddComponent<Camera>();
                origin.Origin = rigGo;
                origin.CameraFloorOffsetObject = camOffsetGo;
                origin.Camera = cam;

                XRRigController rigCtrl = rigGo.AddComponent<XRRigController>();
                rigCtrl.Configure(origin, camOffsetGo.transform, cam, null, null,
                    null, null, null, null, null, null, null, null, null, null, null, null);

                SubmersionDetector submersion = camGo.AddComponent<SubmersionDetector>();
                submersion.SetCameraTransform(camGo.transform);

                WadingController wading = rigGo.AddComponent<WadingController>();
                InvokeLifecycle(wading, "Awake");
                wading.SetHorizontalSampleTransform(camGo.transform);

                AssistedDip assisted = rigGo.AddComponent<AssistedDip>();
                assisted.Configure(rigCtrl, wading, submersion, null);

                int fadeCount = 0;
                float lastFadeTarget = -1f;
                EventBus.Subscribe<ScreenFadeRequested>(e =>
                {
                    fadeCount++;
                    lastFadeTarget = e.TargetAlpha;
                });

                // Outside water: guard rejects
                rigGo.transform.position = new Vector3(25f, 0f, 0f);
                Assert.IsFalse(assisted.TryStartAssistedDip());
                Assert.AreEqual(AssistedDip.Phase.Idle, assisted.CurrentPhase);

                // Shallow depth (< MinDipDepth 0.5 m): guard rejects
                rigGo.transform.position = new Vector3(0f, 0.5f, 0f);
                wading.EvaluateAtPosition(rigGo.transform.position);
                Assert.IsFalse(assisted.TryStartAssistedDip());

                // Deep water (depth = 0.8 m >= 0.5 m): starts fade-out without moving camera yet
                rigGo.transform.position = new Vector3(0f, 0f, 0f);
                wading.EvaluateAtPosition(rigGo.transform.position);
                Assert.IsTrue(assisted.TryStartAssistedDip());
                Assert.AreEqual(AssistedDip.Phase.FadingOut, assisted.CurrentPhase);
                Assert.IsTrue(rigCtrl.ExternalLocomotionLocked);
                Assert.AreEqual(1, fadeCount);
                Assert.AreEqual(1f, lastFadeTarget, 0.001f);
                Assert.AreEqual(1.55f, camGo.transform.position.y, 0.01f);
                Assert.AreEqual(1, haptics.DipEnterCount);

                // Complete fade-out -> instant Y-teleport below surface
                assisted.Step(0.20f);
                Assert.AreEqual(AssistedDip.Phase.HoldingSubmerged, assisted.CurrentPhase);
                Assert.Less(camGo.transform.position.y, 0.8f);
                Assert.IsTrue(submersion.IsSubmerged);

                // Advance clock & step hold >= 0.65 s -> instant Y-restore + fade-in + DipCounter count
                clock.CurrentTime += assisted.HoldDurationSeconds;
                assisted.Step(assisted.HoldDurationSeconds + 0.02f);
                Assert.AreEqual(AssistedDip.Phase.FadingIn, assisted.CurrentPhase);
                Assert.AreEqual(1.55f, camGo.transform.position.y, 0.01f);
                Assert.IsFalse(submersion.IsSubmerged);
                Assert.AreEqual(0f, lastFadeTarget, 0.001f);
                Assert.AreEqual(1, haptics.DipExitCount);
                Assert.AreEqual(1, counter.Count);

                // Complete fade-in -> Idle & unlocked
                assisted.Step(0.30f);
                Assert.AreEqual(AssistedDip.Phase.Idle, assisted.CurrentPhase);
                Assert.IsFalse(rigCtrl.ExternalLocomotionLocked);
            }
            finally
            {
                Object.DestroyImmediate(rigGo);
                Object.DestroyImmediate(waterGo);
            }
        }

        [Test]
        public void HandWaterInteraction_TriggersCrossingHapticsAndSpeedScaledContinuous()
        {
            FakeHapticsService haptics = new FakeHapticsService();
            Services.Register<IHapticsService>(haptics);

            GameObject waterGo = new GameObject("WaterZone");
            GameObject rootGo = new GameObject("HandWaterTest");
            GameObject leftHand = new GameObject("LeftHand");
            GameObject rightHand = new GameObject("RightHand");

            try
            {
                waterGo.transform.position = new Vector3(0f, 1.0f, 0f);
                WaterZone zone = waterGo.AddComponent<WaterZone>();
                zone.Configure(
                    boxCenter: new Vector3(0f, -0.5f, 0f),
                    boxSize: new Vector3(10f, 2f, 10f),
                    useTransformY: true,
                    explicitSurfaceY: 1.0f,
                    direction: Vector2.right,
                    speed: 0f,
                    requiredDipDepth: 0.5f,
                    amplitude: 0f,
                    frequency: 0f);

                leftHand.transform.position = new Vector3(-0.3f, 1.3f, 0f);
                rightHand.transform.position = new Vector3(0.3f, 1.3f, 0f);

                HandWaterInteraction handWater = rootGo.AddComponent<HandWaterInteraction>();
                handWater.SetHands(leftHand.transform, rightHand.transform);

                // Frame 1: initialize previous positions above water
                handWater.EvaluateHands(0.02f);
                Assert.IsFalse(handWater.IsLeftSubmerged);
                Assert.IsFalse(handWater.IsRightSubmerged);
                Assert.AreEqual(0, haptics.SurfaceBreakCount);

                // Frame 2: plunge right hand below water surface (1.3 -> 0.8 in 0.25s = 2.0 m/s)
                rightHand.transform.position = new Vector3(0.3f, 0.8f, 0f);
                handWater.EvaluateHands(0.25f);
                Assert.IsTrue(handWater.IsRightSubmerged);
                Assert.IsFalse(handWater.IsLeftSubmerged);
                Assert.AreEqual(1, haptics.SurfaceBreakCount);
                Assert.Greater(haptics.LastContinuousAmplitude, 0.1f);
                Assert.AreEqual(HandSide.Right, haptics.LastContinuousHand);

                // Frame 3: keep right hand stationary underwater -> speed 0 -> no positive continuous impulse
                int prevContinuousCalls = haptics.ContinuousCalls;
                handWater.EvaluateHands(0.05f);
                Assert.AreEqual(prevContinuousCalls, haptics.ContinuousCalls);

                // Frame 4: exit water -> SurfaceBreak + stops continuous (amplitude 0)
                rightHand.transform.position = new Vector3(0.3f, 1.25f, 0f);
                handWater.EvaluateHands(0.1f);
                Assert.IsFalse(handWater.IsRightSubmerged);
                Assert.AreEqual(2, haptics.SurfaceBreakCount);
                Assert.AreEqual(0f, haptics.LastContinuousAmplitude, 0.001f);

                // Verify pure static speed-to-amplitude curve
                Assert.AreEqual(0f, HandWaterInteraction.ComputeContinuousAmplitude(0.02f), 0.0001f);
                Assert.AreEqual(0.35f, HandWaterInteraction.ComputeContinuousAmplitude(3.0f), 0.0001f);
            }
            finally
            {
                Object.DestroyImmediate(rightHand);
                Object.DestroyImmediate(leftHand);
                Object.DestroyImmediate(rootGo);
                Object.DestroyImmediate(waterGo);
            }
        }

        [Test]
        public void VrComfortVignette_RespondsToMoveVignetteAndReduceMotionSettings()
        {
            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel
            {
                moveVignette = true,
                reduceMotion = false
            });
            Services.Register<ISettingsService>(settings);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            try
            {
                MeshRenderer mr = quad.GetComponent<MeshRenderer>();
                VrComfortVignette vignette = quad.AddComponent<VrComfortVignette>();
                vignette.Configure(mr);
                InvokeLifecycle(vignette, "Awake");
                InvokeLifecycle(vignette, "OnEnable");

                // Stationary: intensity stays 0 and renderer disabled
                vignette.SetMotionSample(0f, 0f);
                vignette.Step(0.05f);
                Assert.AreEqual(0f, vignette.CurrentIntensity, 0.001f);
                Assert.IsFalse(mr.enabled);

                // Moving with ReduceMotion = false: ramps gradually
                vignette.SetMotionSample(1.6f, 0f);
                vignette.Step(0.02f);
                Assert.Greater(vignette.CurrentIntensity, 0f);
                Assert.Less(vignette.CurrentIntensity, vignette.TargetIntensity);
                Assert.IsTrue(mr.enabled);

                // Enable ReduceMotion: snaps immediately without ramp lag
                settings.ReduceMotion = true;
                settings.Apply("reduceMotion");
                vignette.SetMotionSample(1.6f, 0f);
                vignette.Step(0.01f);
                Assert.AreEqual(vignette.TargetIntensity, vignette.CurrentIntensity, 0.001f);

                // Disable MoveVignette: immediately clears & disables renderer
                settings.MoveVignette = false;
                settings.Apply("moveVignette");
                vignette.SetMotionSample(1.6f, 90f);
                vignette.Step(0.05f);
                Assert.AreEqual(0f, vignette.CurrentIntensity, 0.001f);
                Assert.IsFalse(mr.enabled);

                InvokeLifecycle(vignette, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(quad);
            }
        }

        [Test]
        public void CanvasModeSwitcher_SwitchesBetweenFlatOverlayAndXrWorldSpace()
        {
            GameObject canvasGo = new GameObject("CanvasTest");
            GameObject camGo = new GameObject("HeadCam");

            try
            {
                camGo.transform.position = new Vector3(0f, 1.6f, 0f);
                camGo.transform.rotation = Quaternion.identity;
                Camera cam = camGo.AddComponent<Camera>();

                Canvas canvas = canvasGo.AddComponent<Canvas>();
                CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
                GraphicRaycaster flatRay = canvasGo.AddComponent<GraphicRaycaster>();
                CanvasModeSwitcher switcher = canvasGo.AddComponent<CanvasModeSwitcher>();

                InvokeLifecycle(switcher, "Awake");
                InvokeLifecycle(switcher, "OnEnable");

                Assert.IsFalse(switcher.IsXrMode);
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
                Assert.IsTrue(flatRay.enabled);
                Assert.IsNotNull(scaler);

                // Publish ActiveRigChanged -> XR mode
                EventBus.Publish(new ActiveRigChanged(true, camGo, cam));
                Assert.IsTrue(switcher.IsXrMode);
                Assert.AreEqual(RenderMode.WorldSpace, canvas.renderMode);
                Assert.AreSame(cam, canvas.worldCamera);
                Assert.IsFalse(flatRay.enabled);
                TrackedDeviceGraphicRaycaster xrRay = canvasGo.GetComponent<TrackedDeviceGraphicRaycaster>();
                Assert.IsNotNull(xrRay);
                Assert.IsTrue(xrRay.enabled);
                Assert.AreEqual(0.001f, canvasGo.transform.localScale.x, 0.0001f);
                Assert.AreEqual(1.6f, Vector3.Distance(camGo.transform.position, canvasGo.transform.position), 0.05f);

                // Switch back to Flat
                EventBus.Publish(new ActiveRigChanged(false, camGo, cam));
                Assert.IsFalse(switcher.IsXrMode);
                Assert.AreEqual(RenderMode.ScreenSpaceOverlay, canvas.renderMode);
                Assert.IsTrue(flatRay.enabled);
                Assert.IsFalse(xrRay.enabled);

                InvokeLifecycle(switcher, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(camGo);
                Object.DestroyImmediate(canvasGo);
            }
        }

        [Test]
        public void XRRigController_AppliesLocomotionTurnHandAndSeatedSettings()
        {
            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel
            {
                locomotion = LocomotionMode.Smooth,
                turnStyle = TurnStyle.Snap,
                dominantHand = DominantHand.Right,
                seatedMode = false
            });
            Services.Register<ISettingsService>(settings);

            GameObject rigGo = new GameObject("XrRigCtrlTest");
            GameObject camOffsetGo = new GameObject("Camera Offset");
            GameObject camGo = new GameObject("Main Camera");
            GameObject leftHand = new GameObject("LeftHand");
            GameObject rightHand = new GameObject("RightHand");
            GameObject locoGo = new GameObject("Locomotion");

            try
            {
                camOffsetGo.transform.SetParent(rigGo.transform, false);
                camGo.transform.SetParent(camOffsetGo.transform, false);
                leftHand.transform.SetParent(camOffsetGo.transform, false);
                rightHand.transform.SetParent(camOffsetGo.transform, false);
                locoGo.transform.SetParent(rigGo.transform, false);

                XROrigin origin = rigGo.AddComponent<XROrigin>();
                Camera cam = camGo.AddComponent<Camera>();
                origin.Origin = rigGo;
                origin.CameraFloorOffsetObject = camOffsetGo;
                origin.Camera = cam;

                LocomotionMediator mediator = locoGo.AddComponent<LocomotionMediator>();
                ContinuousMoveProvider move = locoGo.AddComponent<ContinuousMoveProvider>();
                SnapTurnProvider snap = locoGo.AddComponent<SnapTurnProvider>();
                ContinuousTurnProvider smoothTurn = locoGo.AddComponent<ContinuousTurnProvider>();
                TeleportationProvider teleport = locoGo.AddComponent<TeleportationProvider>();

                XRRigController ctrl = rigGo.AddComponent<XRRigController>();
                ctrl.Configure(origin, camOffsetGo.transform, cam, leftHand.transform, rightHand.transform,
                    mediator, move, snap, smoothTurn, teleport, null, null, null, null, null, null, null);
                InvokeLifecycle(ctrl, "Awake");
                InvokeLifecycle(ctrl, "OnEnable");

                Assert.IsTrue(move.enabled);
                Assert.IsFalse(teleport.enabled);
                Assert.IsTrue(snap.enabled);
                Assert.AreEqual(30f, snap.turnAmount, 0.01f);
                Assert.IsFalse(smoothTurn.enabled);
                Assert.AreEqual(0f, camOffsetGo.transform.localPosition.y, 0.001f);

                // Switch to Teleport + Smooth turn + Seated + Left-handed
                settings.Locomotion = LocomotionMode.Teleport;
                settings.TurnStyle = TurnStyle.Smooth;
                settings.SeatedMode = true;
                settings.DominantHand = DominantHand.Left;
                settings.Apply("all");

                Assert.IsFalse(move.enabled);
                Assert.IsTrue(teleport.enabled);
                Assert.IsFalse(snap.enabled);
                Assert.IsTrue(smoothTurn.enabled);
                Assert.IsTrue(ctrl.IsSeatedMode);
                Assert.AreEqual(XRRigController.DefaultSeatedOffsetMeters, camOffsetGo.transform.localPosition.y, 0.001f);
                Assert.AreEqual(DominantHand.Left, ctrl.ActiveDominantHand);

                InvokeLifecycle(ctrl, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(rigGo);
            }
        }

        [Test]
        public void InteractionProbe_HandlesXrHoverFocusAndTapActivation()
        {
            GameObject probeGo = new GameObject("ProbeTest");
            GameObject targetGo = new GameObject("TargetTest");
            try
            {
                InteractionProbe probe = probeGo.AddComponent<InteractionProbe>();
                probe.SetReferences(probeGo.transform, probeGo);
                FakeInteractable target = targetGo.AddComponent<FakeInteractable>();

                probe.NotifyXrHover(target, true);
                probe.StepProbe(0.02f, interactPressed: false, interactHeld: false, interactReleased: false);
                Assert.AreSame(target, probe.FocusedTarget);

                probe.StepProbe(0.02f, interactPressed: true, interactHeld: true, interactReleased: false);
                Assert.AreEqual(1, target.InteractCount);

                probe.NotifyXrHover(target, false);
                probe.StepProbe(0.02f, interactPressed: false, interactHeld: false, interactReleased: false);
                Assert.IsNull(probe.FocusedTarget);
            }
            finally
            {
                Object.DestroyImmediate(targetGo);
                Object.DestroyImmediate(probeGo);
            }
        }

        [Test]
        public void InteractionProbe_DoesNotDoubleFireOnSameFrameXrSelectAndStepProbe()
        {
            GameObject probeGo = new GameObject("ProbeTest");
            GameObject targetGo = new GameObject("TargetTest");
            try
            {
                InteractionProbe probe = probeGo.AddComponent<InteractionProbe>();
                probe.SetReferences(probeGo.transform, probeGo);
                FakeInteractable target = targetGo.AddComponent<FakeInteractable>();
                XRSimpleInteractable xrTarget = targetGo.AddComponent<XRSimpleInteractable>();

                probe.NotifyXrHover(target, true);
                var args = new SelectEnterEventArgs { interactableObject = xrTarget };
                MethodInfo onSelect = typeof(InteractionProbe).GetMethod("OnXrSelectEntered", BindingFlags.Instance | BindingFlags.NonPublic);
                Assert.IsNotNull(onSelect);
                onSelect.Invoke(probe, new object[] { args });

                // Same-frame StepProbe with selectInput performed must NOT double-trigger Interact()
                probe.StepProbe(0.02f, interactPressed: true, interactHeld: true, interactReleased: false);
                Assert.AreEqual(1, target.InteractCount);

                // Releasing and pressing again works normally
                probe.StepProbe(0.02f, interactPressed: false, interactHeld: false, interactReleased: true);
                probe.StepProbe(0.02f, interactPressed: true, interactHeld: true, interactReleased: false);
                Assert.AreEqual(2, target.InteractCount);
            }
            finally
            {
                Object.DestroyImmediate(targetGo);
                Object.DestroyImmediate(probeGo);
            }
        }

        [Test]
        public void HapticsService_ContinuousThrottlesLeftAndRightHandsIndependently()
        {
            GameObject serviceGo = new GameObject("HapticsServiceTest");
            GameObject leftGo = new GameObject("LeftHaptics");
            GameObject rightGo = new GameObject("RightHaptics");
            try
            {
                FakeHapticImpulseProvider leftProv = leftGo.AddComponent<FakeHapticImpulseProvider>();
                FakeHapticImpulseProvider rightProv = rightGo.AddComponent<FakeHapticImpulseProvider>();

                HapticImpulsePlayer leftPlayer = leftGo.AddComponent<HapticImpulsePlayer>();
                leftPlayer.hapticOutput = new XRInputHapticImpulseProvider { inputSourceMode = XRInputHapticImpulseProvider.InputSourceMode.ObjectReference };
                leftPlayer.hapticOutput.SetObjectReference(leftProv);

                HapticImpulsePlayer rightPlayer = rightGo.AddComponent<HapticImpulsePlayer>();
                rightPlayer.hapticOutput = new XRInputHapticImpulseProvider { inputSourceMode = XRInputHapticImpulseProvider.InputSourceMode.ObjectReference };
                rightPlayer.hapticOutput.SetObjectReference(rightProv);

                HapticsService service = serviceGo.AddComponent<HapticsService>();
                service.Initialize();
                service.SetControllers(leftPlayer, rightPlayer);

                // Both hands moving underwater on the exact same frame must both receive impulses
                service.Continuous(HandSide.Left, 0.25f);
                service.Continuous(HandSide.Right, 0.30f);

                Assert.AreEqual(1, leftProv.ImpulseCount);
                Assert.AreEqual(1, rightProv.ImpulseCount);
                Assert.Greater(leftProv.LastAmplitude, 0f);
                Assert.Greater(rightProv.LastAmplitude, 0f);
            }
            finally
            {
                Object.DestroyImmediate(rightGo);
                Object.DestroyImmediate(leftGo);
                Object.DestroyImmediate(serviceGo);
            }
        }

        [Test]
        public void VrComfortVignette_PulseTurnPersistsBrieflyAcrossFramesThenClears()
        {
            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel
            {
                moveVignette = true,
                reduceMotion = false
            });
            Services.Register<ISettingsService>(settings);

            GameObject quad = GameObject.CreatePrimitive(PrimitiveType.Quad);
            try
            {
                MeshRenderer mr = quad.GetComponent<MeshRenderer>();
                VrComfortVignette vignette = quad.AddComponent<VrComfortVignette>();
                vignette.Configure(mr);
                InvokeLifecycle(vignette, "Awake");
                InvokeLifecycle(vignette, "OnEnable");

                vignette.PulseTurn(90f);
                vignette.Step(0.05f);
                Assert.Greater(vignette.CurrentIntensity, 0.1f);
                Assert.IsTrue(mr.enabled);

                // Advance past pulse window + fade out -> returns cleanly to 0
                for (int i = 0; i < 15; i++)
                {
                    vignette.Step(0.05f);
                }

                Assert.AreEqual(0f, vignette.CurrentIntensity, 0.001f);
                Assert.IsFalse(mr.enabled);
                InvokeLifecycle(vignette, "OnDisable");
            }
            finally
            {
                Object.DestroyImmediate(quad);
            }
        }

        [Test]
        public void XRRigController_LateUpdatePreservesSeatedOffsetAfterExternalReset()
        {
            SettingsService settings = new SettingsService(usePersistence: false, initialModel: new SettingsModel
            {
                seatedMode = true
            });
            Services.Register<ISettingsService>(settings);

            GameObject rigGo = new GameObject("XrSeatedTest");
            GameObject camOffsetGo = new GameObject("Camera Offset");
            GameObject camGo = new GameObject("Main Camera");
            try
            {
                camOffsetGo.transform.SetParent(rigGo.transform, false);
                camGo.transform.SetParent(camOffsetGo.transform, false);
                XROrigin origin = rigGo.AddComponent<XROrigin>();
                Camera cam = camGo.AddComponent<Camera>();
                origin.Origin = rigGo;
                origin.CameraFloorOffsetObject = camOffsetGo;
                origin.Camera = cam;

                XRRigController ctrl = rigGo.AddComponent<XRRigController>();
                ctrl.Configure(origin, camOffsetGo.transform, cam, null, null,
                    null, null, null, null, null, null, null, null, null, null, null, null);
                InvokeLifecycle(ctrl, "Awake");
                InvokeLifecycle(ctrl, "OnEnable");
                Assert.AreEqual(XRRigController.DefaultSeatedOffsetMeters, camOffsetGo.transform.localPosition.y, 0.001f);

                // Simulate XROrigin.MoveOffsetHeight(0f) resetting CameraOffset in Floor mode
                camOffsetGo.transform.localPosition = Vector3.zero;
                InvokeLifecycle(ctrl, "LateUpdate");
                Assert.AreEqual(XRRigController.DefaultSeatedOffsetMeters, camOffsetGo.transform.localPosition.y, 0.001f);
            }
            finally
            {
                Object.DestroyImmediate(rigGo);
            }
        }
#endif

        [Test]
        public void RitualAnchor_EvaluatesActiveHeadTransformFacingForSixDofVr()
        {
            GameObject rigRoot = new GameObject("VrRigRoot");
            GameObject headGo = new GameObject("VrHeadCam");
            GameObject anchorGo = new GameObject("ArghyaAnchor");
            try
            {
                // Rig root faces North (+Z), while head physically turns East (+X) matching Arghya anchor
                rigRoot.transform.rotation = Quaternion.identity;
                headGo.transform.SetParent(rigRoot.transform, false);
                headGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);
                anchorGo.transform.rotation = Quaternion.Euler(0f, 90f, 0f);

                Services.Register<IRigSwitcherService>(new FakeRigSwitcher
                {
                    IsXRRigActive = true,
                    ActiveRig = rigRoot,
                    ActiveHeadTransform = headGo.transform
                });

                anchorGo.AddComponent<SphereCollider>().isTrigger = true;
                RitualAnchor anchor = anchorGo.AddComponent<RitualAnchor>();
                anchor.Configure("arghya", "prompt.arghya", 1.5f, 2.0f, mustBeInside: false, facing: AnchorFacingMode.MatchAnchorForward, toleranceDeg: 35f);

                Assert.IsTrue(anchor.CanInteract(rigRoot));

                // Turn head West (-X): fails facing check even though rig root is unchanged
                headGo.transform.rotation = Quaternion.Euler(0f, -90f, 0f);
                Assert.IsFalse(anchor.CanInteract(rigRoot));
            }
            finally
            {
                Object.DestroyImmediate(anchorGo);
                Object.DestroyImmediate(rigRoot);
            }
        }

        private static void InvokeLifecycle(object target, string methodName)
        {
            MethodInfo m = target.GetType().GetMethod(
                methodName,
                BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public);
            m?.Invoke(target, null);
        }
    }
}
