using System.Collections.Generic;
using System.IO;
using Snan.Audio;
using Snan.Interaction;
using Snan.Player;
using Snan.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.InputSystem;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
#if SNAN_XR && !UNITY_WEBGL
using Unity.XR.CoreUtils;
using UnityEngine.InputSystem.XR;
using UnityEngine.XR.Interaction.Toolkit.Attachment;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Haptics;
using UnityEngine.XR.Interaction.Toolkit.Inputs.Readers;
using UnityEngine.XR.Interaction.Toolkit.Interactors;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Casters;
using UnityEngine.XR.Interaction.Toolkit.Interactors.Visuals;
using UnityEngine.XR.Interaction.Toolkit.Locomotion;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Gravity;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Movement;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Turning;
#endif

namespace Snan.Editor
{
    /// <summary>
    /// Idempotent prefab generator (`Snan > Setup > Create Player Prefabs`) building
    /// <c>Assets/_Snan/Prefabs/Player/SnanFlatPlayer.prefab</c> and
    /// <c>Assets/_Snan/Prefabs/Player/SnanXRRig.prefab</c> (with XRI 3.7.0 <see cref="XROrigin"/>,
    /// <see cref="NearFarInteractor"/>, teleportation ray, <see cref="HapticImpulsePlayer"/>,
    /// <see cref="VrComfortVignette"/>, <see cref="AssistedDip"/>, and <see cref="HandWaterInteraction"/>).
    /// </summary>
    public static class SnanPlayerPrefabCreator
    {
        private const string LogPrefix = "[SnanPlayerPrefabs] ";
        /// <summary>Output folder for generated player prefabs.</summary>
        public const string PlayerPrefabsDir = "Assets/_Snan/Prefabs/Player";
        /// <summary>Asset path of the generated flat-screen player prefab.</summary>
        public const string FlatPlayerPrefabPath = PlayerPrefabsDir + "/SnanFlatPlayer.prefab";
        /// <summary>Asset path of the generated 6DoF XR rig prefab.</summary>
        public const string XrRigPrefabPath = PlayerPrefabsDir + "/SnanXRRig.prefab";
        /// <summary>Asset path of the URP stereo-safe VR comfort vignette material.</summary>
        public const string VignetteMatPath = "Assets/_Snan/Shaders/Materials/Snan_VrComfortVignette.mat";
        private const string InputActionsPath = "Assets/_Snan/Input/SnanInputActions.inputactions";

        /// <summary>
        /// Creates or updates <c>SnanFlatPlayer.prefab</c>, <c>SnanXRRig.prefab</c>, and the VR comfort vignette material.
        /// </summary>
        [MenuItem("Snan/Setup/Create Player Prefabs", priority = 137)]
        public static void CreateAllPlayerPrefabs()
        {
            Directory.CreateDirectory(PlayerPrefabsDir);
            EnsureVignetteMaterial();

            CreateOrUpdateFlatPlayerPrefab();
#if SNAN_XR && !UNITY_WEBGL
            CreateOrUpdateXrRigPrefab();
#endif

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Created/updated SnanFlatPlayer.prefab and SnanXRRig.prefab.");
        }

        /// <summary>
        /// Ensures the URP stereo-safe VR comfort vignette material exists at <see cref="VignetteMatPath"/>.
        /// </summary>
        public static Material EnsureVignetteMaterial()
        {
            string dir = Path.GetDirectoryName(VignetteMatPath);
            if (!string.IsNullOrEmpty(dir))
            {
                Directory.CreateDirectory(dir);
            }

            Shader shader = Shader.Find("Snan/VrComfortVignette");
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(VignetteMatPath);
            if (mat == null)
            {
                if (shader == null)
                {
                    Debug.LogWarning(LogPrefix + "Could not find shader 'Snan/VrComfortVignette'.");
                    return null;
                }

                mat = new Material(shader);
                mat.SetColor("_Color", new Color(0.05f, 0.01f, 0.10f, 0.92f));
                mat.SetFloat("_Intensity", 0f);
                mat.SetFloat("_InnerRadius", 0.28f);
                mat.SetFloat("_OuterRadius", 0.62f);
                AssetDatabase.CreateAsset(mat, VignetteMatPath);
            }
            else if (shader != null && mat.shader != shader)
            {
                mat.shader = shader;
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static void CreateOrUpdateFlatPlayerPrefab()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            GameObject playerGo = new GameObject("FlatPlayer");
            playerGo.tag = "Player";
            if (playerLayer >= 0) playerGo.layer = playerLayer;

            CharacterController cc = playerGo.AddComponent<CharacterController>();
            cc.height = 1.8f;
            cc.center = new Vector3(0f, 0.9f, 0f);
            cc.radius = 0.32f;
            cc.stepOffset = 0.48f;
            cc.slopeLimit = 45f;

            GameObject camRootGo = new GameObject("CameraRoot");
            camRootGo.transform.SetParent(playerGo.transform, false);
            camRootGo.transform.localPosition = new Vector3(0f, 1.65f, 0f);

            GameObject playerCamGo = new GameObject("PlayerCamera");
            playerCamGo.tag = "MainCamera";
            playerCamGo.transform.SetParent(camRootGo.transform, false);
            Camera playerCam = playerCamGo.AddComponent<Camera>();
            playerCam.nearClipPlane = 0.08f;
            UniversalAdditionalCameraData urpCamData = playerCamGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;
            playerCamGo.AddComponent<AudioListener>();

            AttachCameraWaterStack(playerCamGo);

            playerGo.AddComponent<HeadBob>();
            FlatPlayerController playerController = playerGo.AddComponent<FlatPlayerController>();
            playerController.SetCameraReferences(camRootGo.transform, playerCam);

            InteractionProbe probe = playerGo.AddComponent<InteractionProbe>();
            probe.SetReferences(camRootGo.transform, playerGo);

            FootstepSurfaces footsteps = playerGo.AddComponent<FootstepSurfaces>();
            footsteps.Configure(
                LoadClipArray("Assets/_Snan/Audio/SFX/Footstep_DryStone.wav"),
                LoadClipArray("Assets/_Snan/Audio/SFX/Footstep_WetStone.wav"),
                LoadClipArray("Assets/_Snan/Audio/SFX/Footstep_Wade.wav"));

            playerGo.AddComponent<WadingController>();
            playerGo.AddComponent<DipSequence>();

            PrefabUtility.SaveAsPrefabAsset(playerGo, FlatPlayerPrefabPath);
            Object.DestroyImmediate(playerGo);
        }

#if SNAN_XR && !UNITY_WEBGL
        private static void CreateOrUpdateXrRigPrefab()
        {
            int playerLayer = LayerMask.NameToLayer("Player");
            int groundLayer = LayerMask.NameToLayer("Ground");
            LayerMask groundMask = groundLayer >= 0 ? (1 << groundLayer) : Physics.DefaultRaycastLayers;

            GameObject rigGo = new GameObject("SnanXRRig");
            rigGo.tag = "Player";
            if (playerLayer >= 0) rigGo.layer = playerLayer;

            CharacterController cc = rigGo.AddComponent<CharacterController>();
            cc.height = 1.75f;
            cc.center = new Vector3(0f, 0.875f, 0f);
            cc.radius = 0.30f;
            cc.stepOffset = 0.3f;
            cc.slopeLimit = 45f;

            XROrigin origin = rigGo.AddComponent<XROrigin>();
            origin.Origin = rigGo;
            origin.RequestedTrackingOriginMode = XROrigin.TrackingOriginMode.Floor;
            origin.CameraYOffset = 1.1176f;

            GameObject cameraOffsetGo = new GameObject("Camera Offset");
            cameraOffsetGo.transform.SetParent(rigGo.transform, false);
            if (playerLayer >= 0) cameraOffsetGo.layer = playerLayer;
            origin.CameraFloorOffsetObject = cameraOffsetGo;

            // XR Main Camera
            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            if (playerLayer >= 0) camGo.layer = playerLayer;
            camGo.transform.SetParent(cameraOffsetGo.transform, false);
            Camera xrCam = camGo.AddComponent<Camera>();
            xrCam.nearClipPlane = 0.05f;
            UniversalAdditionalCameraData urpCamData = camGo.AddComponent<UniversalAdditionalCameraData>();
            urpCamData.renderPostProcessing = true;
            camGo.AddComponent<AudioListener>();
            origin.Camera = xrCam;

            TrackedPoseDriver hmdTracker = camGo.AddComponent<TrackedPoseDriver>();
            hmdTracker.positionInput = new InputActionProperty(new InputAction("HMD Position", InputActionType.Value, "<XRHMD>/centerEyePosition", expectedControlType: "Vector3"));
            hmdTracker.rotationInput = new InputActionProperty(new InputAction("HMD Rotation", InputActionType.Value, "<XRHMD>/centerEyeRotation", expectedControlType: "Quaternion"));
            hmdTracker.trackingStateInput = new InputActionProperty(new InputAction("HMD Tracking State", InputActionType.Value, "<XRHMD>/trackingState", expectedControlType: "Integer"));
            hmdTracker.ignoreTrackingState = false;

            (SubmersionDetector submersion, _, LensDroplets droplets) = AttachCameraWaterStack(camGo);

            // Comfort Vignette Quad attached to XR camera (no post-processing)
            GameObject vignetteGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            vignetteGo.name = "VrComfortVignetteQuad";
            Object.DestroyImmediate(vignetteGo.GetComponent<Collider>());
            vignetteGo.transform.SetParent(camGo.transform, false);
            vignetteGo.transform.localPosition = new Vector3(0f, 0f, 0.14f);
            vignetteGo.transform.localScale = new Vector3(0.45f, 0.45f, 1f);
            MeshRenderer vignetteRend = vignetteGo.GetComponent<MeshRenderer>();
            Material vignetteMat = EnsureVignetteMaterial();
            if (vignetteMat != null) vignetteRend.sharedMaterial = vignetteMat;
            vignetteRend.shadowCastingMode = ShadowCastingMode.Off;
            vignetteRend.receiveShadows = false;
            VrComfortVignette comfortVignette = vignetteGo.AddComponent<VrComfortVignette>();
            comfortVignette.Configure(vignetteRend, rigGo.transform);

            // Hands (Left & Right)
            (Transform leftHandTf, NearFarInteractor leftNearFar, XRRayInteractor leftTeleport, HapticImpulsePlayer leftHaptics) =
                CreateHandHierarchy("LeftHand", "{LeftHand}", cameraOffsetGo.transform, playerLayer, groundMask);
            (Transform rightHandTf, NearFarInteractor rightNearFar, XRRayInteractor rightTeleport, HapticImpulsePlayer rightHaptics) =
                CreateHandHierarchy("RightHand", "{RightHand}", cameraOffsetGo.transform, playerLayer, groundMask);

            // Locomotion Rig
            GameObject locoGo = new GameObject("Locomotion");
            locoGo.transform.SetParent(rigGo.transform, false);
            XRBodyTransformer transformer = locoGo.AddComponent<XRBodyTransformer>();
            transformer.xrOrigin = origin;
            LocomotionMediator mediator = locoGo.AddComponent<LocomotionMediator>();

            GravityProvider gravityProvider = locoGo.AddComponent<GravityProvider>();
            gravityProvider.mediator = mediator;
            gravityProvider.useGravity = true;
            gravityProvider.sphereCastLayerMask = groundMask;
            gravityProvider.sphereCastTriggerInteraction = QueryTriggerInteraction.Ignore;

            ContinuousMoveProvider moveProvider = locoGo.AddComponent<ContinuousMoveProvider>();
            moveProvider.mediator = mediator;
            moveProvider.gravityProvider = gravityProvider;
            moveProvider.forwardSource = xrCam.transform;
            moveProvider.moveSpeed = 1.5f;

            SnapTurnProvider snapTurnProvider = locoGo.AddComponent<SnapTurnProvider>();
            snapTurnProvider.mediator = mediator;
            snapTurnProvider.turnAmount = XRRigController.DefaultSnapTurnDegrees;
            snapTurnProvider.debounceTime = 0.35f;

            ContinuousTurnProvider continuousTurnProvider = locoGo.AddComponent<ContinuousTurnProvider>();
            continuousTurnProvider.mediator = mediator;
            continuousTurnProvider.turnSpeed = 90f;

            TeleportationProvider teleportProvider = locoGo.AddComponent<TeleportationProvider>();
            teleportProvider.mediator = mediator;

            BindThumbstickActionReferences(moveProvider, snapTurnProvider, continuousTurnProvider);

            // Rig Controller, Water, Footsteps, AssistedDip, InteractionProbe
            XRRigController rigController = rigGo.AddComponent<XRRigController>();
            rigController.Configure(
                origin,
                cameraOffsetGo.transform,
                xrCam,
                leftHandTf,
                rightHandTf,
                mediator,
                moveProvider,
                snapTurnProvider,
                continuousTurnProvider,
                teleportProvider,
                leftNearFar,
                rightNearFar,
                leftTeleport,
                rightTeleport,
                leftHaptics,
                rightHaptics,
                comfortVignette);

            InteractionProbe probe = rigGo.AddComponent<InteractionProbe>();
            probe.SetReferences(xrCam.transform, rigGo);
            probe.SetXrReferences(rightHandTf, leftHandTf, rightNearFar, leftNearFar);

            FootstepSurfaces footsteps = rigGo.AddComponent<FootstepSurfaces>();
            footsteps.Configure(
                LoadClipArray("Assets/_Snan/Audio/SFX/Footstep_DryStone.wav"),
                LoadClipArray("Assets/_Snan/Audio/SFX/Footstep_WetStone.wav"),
                LoadClipArray("Assets/_Snan/Audio/SFX/Footstep_Wade.wav"));

            WadingController wading = rigGo.AddComponent<WadingController>();
            wading.SetHorizontalSampleTransform(xrCam.transform);

            AssistedDip assistedDip = rigGo.AddComponent<AssistedDip>();
            assistedDip.Configure(rigController, wading, submersion, droplets);

            HandWaterInteraction handWater = rigGo.AddComponent<HandWaterInteraction>();
            handWater.SetHands(leftHandTf, rightHandTf);

            PrefabUtility.SaveAsPrefabAsset(rigGo, XrRigPrefabPath);
            Object.DestroyImmediate(rigGo);
        }

        private static (Transform handTf, NearFarInteractor nearFar, XRRayInteractor teleportRay, HapticImpulsePlayer haptics) CreateHandHierarchy(
            string name,
            string controllerTag,
            Transform parent,
            int playerLayer,
            LayerMask groundMask)
        {
            GameObject handGo = new GameObject(name);
            handGo.transform.SetParent(parent, false);
            if (playerLayer >= 0) handGo.layer = playerLayer;

            TrackedPoseDriver poseDriver = handGo.AddComponent<TrackedPoseDriver>();
            poseDriver.positionInput = new InputActionProperty(new InputAction(name + " Pos", InputActionType.Value, "<XRController>" + controllerTag + "/devicePosition", expectedControlType: "Vector3"));
            poseDriver.rotationInput = new InputActionProperty(new InputAction(name + " Rot", InputActionType.Value, "<XRController>" + controllerTag + "/deviceRotation", expectedControlType: "Quaternion"));
            poseDriver.trackingStateInput = new InputActionProperty(new InputAction(name + " Track", InputActionType.Value, "<XRController>" + controllerTag + "/trackingState", expectedControlType: "Integer"));
            poseDriver.ignoreTrackingState = false;

            HapticImpulsePlayer hapticPlayer = handGo.AddComponent<HapticImpulsePlayer>();
            hapticPlayer.hapticOutput = new XRInputHapticImpulseProvider
            {
                inputSourceMode = XRInputHapticImpulseProvider.InputSourceMode.InputAction,
                inputAction = new InputAction(name + " Haptic", InputActionType.PassThrough, "<XRController>" + controllerTag + "/haptic")
            };

            // Near-Far Interactor for UI & Interactables
            GameObject nearFarGo = new GameObject("NearFarInteractor");
            nearFarGo.transform.SetParent(handGo.transform, false);
            NearFarInteractor nearFar = nearFarGo.AddComponent<NearFarInteractor>();
            InteractionAttachController attachController = nearFarGo.AddComponent<InteractionAttachController>();
            SphereInteractionCaster nearCaster = nearFarGo.AddComponent<SphereInteractionCaster>();
            CurveInteractionCaster farCaster = nearFarGo.AddComponent<CurveInteractionCaster>();
            nearCaster.physicsTriggerInteraction = QueryTriggerInteraction.Collide;
            farCaster.raycastTriggerInteraction = QueryTriggerInteraction.Collide;
            nearFar.interactionAttachController = attachController;
            nearFar.nearInteractionCaster = nearCaster;
            nearFar.farInteractionCaster = farCaster;
            nearFar.enableUIInteraction = true;

            nearFar.selectInput = new XRInputButtonReader
            {
                inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction,
                inputActionPerformed = new InputAction(name + " Select", InputActionType.Button, "<XRController>" + controllerTag + "/{TriggerButton}"),
                inputActionValue = new InputAction(name + " SelectVal", InputActionType.Value, "<XRController>" + controllerTag + "/{Trigger}")
            };
            nearFar.activateInput = new XRInputButtonReader
            {
                inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction,
                inputActionPerformed = new InputAction(name + " Activate", InputActionType.Button, "<XRController>" + controllerTag + "/{GripButton}"),
                inputActionValue = new InputAction(name + " ActivateVal", InputActionType.Value, "<XRController>" + controllerTag + "/{Grip}")
            };
            nearFar.uiPressInput = new XRInputButtonReader
            {
                inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction,
                inputActionPerformed = new InputAction(name + " UIPress", InputActionType.Button, "<XRController>" + controllerTag + "/{TriggerButton}"),
                inputActionValue = new InputAction(name + " UIPressVal", InputActionType.Value, "<XRController>" + controllerTag + "/{Trigger}")
            };

            GameObject lineVisualGo = new GameObject("Line Visual");
            lineVisualGo.transform.SetParent(nearFarGo.transform, false);
            LineRenderer lineRenderer = lineVisualGo.AddComponent<LineRenderer>();
            SetupLineRenderer(lineRenderer);
            CurveVisualController curveVisual = lineVisualGo.AddComponent<CurveVisualController>();
            curveVisual.lineRenderer = lineRenderer;
            curveVisual.curveInteractionDataProvider = nearFar;
            curveVisual.lineOriginTransform = lineVisualGo.transform;
            SortingGroup sg = lineVisualGo.AddComponent<SortingGroup>();
            sg.sortingOrder = 30005;

            // Dedicated Teleport Ray Interactor (active when LocomotionMode.Teleport is enabled)
            GameObject tpGo = new GameObject("TeleportRayInteractor");
            tpGo.transform.SetParent(handGo.transform, false);
            XRRayInteractor tpRay = tpGo.AddComponent<XRRayInteractor>();
            tpRay.lineType = XRRayInteractor.LineType.ProjectileCurve;
            tpRay.velocity = 12f;
            tpRay.raycastMask = groundMask;
            tpRay.enableUIInteraction = false;
            tpRay.selectInput = new XRInputButtonReader
            {
                inputSourceMode = XRInputButtonReader.InputSourceMode.InputAction,
                inputActionPerformed = new InputAction(name + " Teleport", InputActionType.Button, "<XRController>" + controllerTag + "/{GripButton}"),
                inputActionValue = new InputAction(name + " TeleportVal", InputActionType.Value, "<XRController>" + controllerTag + "/{Grip}")
            };
            LineRenderer tpLine = tpGo.AddComponent<LineRenderer>();
            SetupLineRenderer(tpLine);
            XRInteractorLineVisual tpLineVisual = tpGo.AddComponent<XRInteractorLineVisual>();
            tpLineVisual.lineOriginTransform = tpGo.transform;
            SortingGroup tpSg = tpGo.AddComponent<SortingGroup>();
            tpSg.sortingOrder = 30004;
            tpGo.SetActive(false);

            return (handGo.transform, nearFar, tpRay, hapticPlayer);
        }

        private static void BindThumbstickActionReferences(
            ContinuousMoveProvider moveProvider,
            SnapTurnProvider snapTurnProvider,
            ContinuousTurnProvider continuousTurnProvider)
        {
            Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
            InputActionReference leftStick = null;
            InputActionReference rightStick = null;
            for (int i = 0; i < subAssets.Length; i++)
            {
                if (subAssets[i] is InputActionReference actionRef && actionRef.action != null &&
                    actionRef.action.actionMap != null &&
                    string.Equals(actionRef.action.actionMap.name, "Player", System.StringComparison.Ordinal))
                {
                    if (string.Equals(actionRef.action.name, "LeftThumbstick", System.StringComparison.Ordinal))
                    {
                        leftStick = actionRef;
                    }
                    else if (string.Equals(actionRef.action.name, "RightThumbstick", System.StringComparison.Ordinal))
                    {
                        rightStick = actionRef;
                    }
                }
            }

            if (leftStick != null && rightStick != null)
            {
                moveProvider.leftHandMoveInput = new XRInputValueReader<Vector2> { inputSourceMode = XRInputValueReader.InputSourceMode.InputActionReference, inputActionReference = leftStick };
                moveProvider.rightHandMoveInput = new XRInputValueReader<Vector2> { inputSourceMode = XRInputValueReader.InputSourceMode.Unused, inputActionReference = rightStick };

                snapTurnProvider.leftHandTurnInput = new XRInputValueReader<Vector2> { inputSourceMode = XRInputValueReader.InputSourceMode.Unused, inputActionReference = leftStick };
                snapTurnProvider.rightHandTurnInput = new XRInputValueReader<Vector2> { inputSourceMode = XRInputValueReader.InputSourceMode.InputActionReference, inputActionReference = rightStick };

                continuousTurnProvider.leftHandTurnInput = new XRInputValueReader<Vector2> { inputSourceMode = XRInputValueReader.InputSourceMode.Unused, inputActionReference = leftStick };
                continuousTurnProvider.rightHandTurnInput = new XRInputValueReader<Vector2> { inputSourceMode = XRInputValueReader.InputSourceMode.InputActionReference, inputActionReference = rightStick };
            }
        }

        private static void SetupLineRenderer(LineRenderer lineRenderer)
        {
            Material mat = AssetDatabase.GetBuiltinExtraResource<Material>("Default-Line.mat");
            if (mat != null)
            {
                lineRenderer.sharedMaterial = mat;
            }
            lineRenderer.loop = false;
            lineRenderer.widthMultiplier = 0.005f;
            lineRenderer.numCornerVertices = 4;
            lineRenderer.numCapVertices = 4;
            lineRenderer.shadowCastingMode = ShadowCastingMode.Off;
            lineRenderer.receiveShadows = false;
            lineRenderer.useWorldSpace = true;
        }
#endif

        private static (SubmersionDetector submersion, UnderwaterEffect underwater, LensDroplets droplets) AttachCameraWaterStack(GameObject camGo)
        {
            SubmersionDetector submersion = camGo.AddComponent<SubmersionDetector>();
            submersion.SetCameraTransform(camGo.transform);

            ParticleSystem bubblesPs = null;
            GameObject bubblesPrefab = AssetDatabase.LoadAssetAtPath<GameObject>("Assets/_Snan/Prefabs/VFX/UnderwaterBubbles.prefab");
            if (bubblesPrefab != null)
            {
                GameObject bubblesGo = PrefabUtility.InstantiatePrefab(bubblesPrefab, camGo.transform) as GameObject;
                if (bubblesGo != null)
                {
                    bubblesGo.transform.localPosition = new Vector3(0f, -0.2f, 0.8f);
                    bubblesPs = bubblesGo.GetComponent<ParticleSystem>();
                }
            }

            UnderwaterEffect underwaterEffect = camGo.AddComponent<UnderwaterEffect>();
            Volume uwVolume = camGo.AddComponent<Volume>();
            underwaterEffect.Configure(uwVolume, bubblesPs);

            GameObject lensGo = GameObject.CreatePrimitive(PrimitiveType.Quad);
            lensGo.name = "LensDropletsQuad";
            Object.DestroyImmediate(lensGo.GetComponent<Collider>());
            lensGo.transform.SetParent(camGo.transform, false);
            lensGo.transform.localPosition = new Vector3(0f, 0f, 0.16f);
            lensGo.transform.localScale = new Vector3(0.35f, 0.24f, 1f);
            Material dropletMat = AssetDatabase.LoadAssetAtPath<Material>(SnanWaterTextureGenerator.DropletsMatPath);
            MeshRenderer lensRend = lensGo.GetComponent<MeshRenderer>();
            if (dropletMat != null) lensRend.sharedMaterial = dropletMat;
            lensRend.shadowCastingMode = ShadowCastingMode.Off;
            lensRend.receiveShadows = false;
            LensDroplets lensDroplets = lensGo.AddComponent<LensDroplets>();
            lensDroplets.Configure(lensRend);

            return (submersion, underwaterEffect, lensDroplets);
        }

        private static AudioClip[] LoadClipArray(string path)
        {
            AudioClip clip = AssetDatabase.LoadAssetAtPath<AudioClip>(path);
            return clip != null ? new[] { clip } : System.Array.Empty<AudioClip>();
        }
    }
}
