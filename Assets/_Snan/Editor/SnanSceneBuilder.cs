using System;
using System.Collections.Generic;
using System.IO;
using Snan.Atmosphere;
using Snan.Audio;
using Snan.Core;
using Snan.Haptics;
using Snan.Input;
using Snan.Interaction;
using Snan.Localization;
using Snan.NPC;
using Snan.Platform;
using Snan.Player;
using Snan.Ritual;
using Snan.Settings;
using Snan.UI;
using Snan.Water;
using TMPro;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Audio;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using UnityEngine.UI;
#if SNAN_XR && !UNITY_WEBGL
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
using UnityEngine.XR.Interaction.Toolkit.UI;
#endif

namespace Snan.Editor
{
    /// <summary>
    /// Idempotent scene builders for <c>00_Boot.unity</c>, <c>01_Experience.unity</c>, and <c>99_Sandbox_Test.unity</c>
    /// wiring Phases 1–8 (Core, Input, Player, Localization, Settings, UI Shell, Water, Audio, Haptics, Ritual, Atmosphere, Markers).
    /// </summary>
    public static class SnanSceneBuilder
    {
        private const string LogPrefix = "[SnanSceneBuilder] ";
        public const string BootScenePath = "Assets/_Snan/Scenes/00_Boot.unity";
        public const string ExperienceScenePath = "Assets/_Snan/Scenes/01_Experience.unity";
        public const string SandboxScenePath = "Assets/_Snan/Scenes/99_Sandbox_Test.unity";
        private const string InputActionsPath = "Assets/_Snan/Input/SnanInputActions.inputactions";

        // Updated cohesive palette (#2B0549, #7B297D, #E87888, #EEC48B, #EAE8E5)
        private static readonly Color IndigoDawn = new Color(0.169f, 0.020f, 0.286f, 1f);
        private static readonly Color Saffron = new Color(0.482f, 0.161f, 0.490f, 1f);
        private static readonly Color SaffronLight = new Color(0.910f, 0.471f, 0.533f, 1f);
        private static readonly Color Sandalwood = new Color(0.933f, 0.769f, 0.545f, 1f);
        private static readonly Color CreamText = new Color(0.918f, 0.910f, 0.898f, 1f);
        private static readonly Color InkText = new Color(0.169f, 0.020f, 0.286f, 1f);

        /// <summary>
        /// Runs all asset generators, ritual/marker builders, builds <c>00_Boot.unity</c>,
        /// <c>01_Experience.unity</c>, and <c>99_Sandbox_Test.unity</c>, and updates Build Settings.
        /// </summary>
        [MenuItem("Snan/Setup/Build Scenes", priority = 139)]
        public static void BuildAllScenes()
        {
            string previousScenePath = SceneManager.GetActiveScene().path;

            SnanAudioPlaceholderGenerator.GenerateAllPlaceholders();
            SnanAudioMixerCreator.CreateOrLoadMixer();
            SnanFontAssetGenerator.GenerateTmpFontAssets();
            SnanUiBuilder.BuildAllUiPrefabs();
            SnanRitualDataCreator.CreateAllRitualData();
            SnanNpcAndPropCreator.CreateAllNpcAndPropPrefabs();
            SnanMarkerPrefabCreator.CreateAllMarkerPrefabs();
            SnanPlayerPrefabCreator.CreateAllPlayerPrefabs();

            BuildBootScene();
            BuildExperienceScene();
            BuildSandboxScene();
            EnsureScenesInBuildSettings();

            if (!string.IsNullOrEmpty(previousScenePath) && File.Exists(previousScenePath))
            {
                EditorSceneManager.OpenScene(previousScenePath, OpenSceneMode.Single);
            }

            Debug.Log(LogPrefix + "[PASS] Built Phases 1-10 assets, ritual data, 14 markers, NPC/prop prefabs, player/XR prefabs, UI prefabs, and scenes (00_Boot, 01_Experience, 99_Sandbox_Test).");
        }

        /// <summary>
        /// Backwards-compatible alias for building all scenes.
        /// </summary>
        [MenuItem("Snan/Setup/Build Phase 1-6 Scenes", priority = 142)]
        public static void BuildAllPhase1To6Scenes()
        {
            BuildAllScenes();
        }

        /// <summary>
        /// Backwards-compatible alias for building all scenes.
        /// </summary>
        [MenuItem("Snan/Setup/Build Phase 1-3 Scenes", priority = 143)]
        public static void BuildAllPhase1To3Scenes()
        {
            BuildAllScenes();
        }

        /// <summary>
        /// Generates and saves <c>Assets/_Snan/Scenes/00_Boot.unity</c>.
        /// </summary>
        [MenuItem("Snan/Setup/Build 00_Boot Scene", priority = 140)]
        public static void BuildBootScene()
        {
            EnsureParentDirectory(BootScenePath);
            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);

            GameObject camGo = new GameObject("Main Camera");
            camGo.tag = "MainCamera";
            Camera cam = camGo.AddComponent<Camera>();
            cam.clearFlags = CameraClearFlags.SolidColor;
            cam.backgroundColor = IndigoDawn;
            camGo.AddComponent<AudioListener>();

            CreateBootstrapRoot();
            CreateEventSystem();

            ThemeSO theme = AssetDatabase.LoadAssetAtPath<ThemeSO>(SnanUiSpriteGenerator.ThemeAssetPath)
                ?? SnanUiSpriteGenerator.GenerateUiSpritesAndTheme();

            Canvas canvas = CreateScreenCanvas("BootCanvas", sortingOrder: 0);
            GameObject bgGo = CreatePanel("Backdrop", canvas.transform, IndigoDawn, null);
            StretchFull(bgGo.GetComponent<RectTransform>());

            GameObject cardGo = CreatePanel("BootCard", canvas.transform, new Color(IndigoDawn.r, IndigoDawn.g, IndigoDawn.b, 0.96f), theme.parchmentPanel);
            cardGo.GetComponent<Image>().type = Image.Type.Sliced;
            RectTransform cardRt = cardGo.GetComponent<RectTransform>();
            cardRt.anchorMin = new Vector2(0.5f, 0.5f);
            cardRt.anchorMax = new Vector2(0.5f, 0.5f);
            cardRt.sizeDelta = new Vector2(880f, 460f);

            GameObject frameGo = CreatePanel("BrassFrame", cardGo.transform, Color.white, theme.brassFrame);
            frameGo.GetComponent<Image>().type = Image.Type.Sliced;
            frameGo.GetComponent<Image>().raycastTarget = false;
            StretchFull(frameGo.GetComponent<RectTransform>());

            LocalizedText titleLoc = CreateLocalizedTmp("TitleText", cardGo.transform, "ui.title", "Amrit Snan — Nashik Simhastha", 42f, Sandalwood, FontStyles.Bold, new Vector2(0f, 125f), new Vector2(780f, 72f));
            (Button beginBtn, LocalizedText beginLoc) = CreateLocalizedButton("BeginButton", cardGo.transform, "ui.click_to_begin", "Click to begin", Saffron, CreamText, new Vector2(0f, 8f), new Vector2(360f, 68f), 26f, theme.parchmentPanel);
            LocalizedText mobileNoticeLoc = CreateLocalizedTmp("MobileNoticeText", cardGo.transform, "ui.mobile_notice", "For the best experience, please open Amrit Snan on a desktop browser.", 19f, SaffronLight, FontStyles.Italic, new Vector2(0f, -80f), new Vector2(760f, 44f));
            TMP_Text mobileNotice = mobileNoticeLoc.GetComponent<TMP_Text>();
            mobileNotice.gameObject.SetActive(false);

            LocalizedText disclaimerLoc = CreateLocalizedTmp("DisclaimerText", cardGo.transform, "legal.disclaimer", "This is an educational and cultural demo. It is not an official Kumbh Mela product.", 18f, CreamText, FontStyles.Normal, new Vector2(0f, -155f), new Vector2(780f, 64f));

            BootScreenController bootController = canvas.gameObject.AddComponent<BootScreenController>();
            bootController.Configure(beginBtn, mobileNotice, titleLoc, beginLoc, disclaimerLoc, mobileNoticeLoc);

            EditorSceneManager.SaveScene(scene, BootScenePath);
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "Saved " + BootScenePath);
        }

        /// <summary>
        /// Generates and saves <c>Assets/_Snan/Scenes/01_Experience.unity</c> ready for human-owned environment art,
        /// with all 14 integration markers, managers, player, water, audio, atmosphere, and UI wired.
        /// </summary>
        [MenuItem("Snan/Setup/Build 01_Experience Scene", priority = 141)]
        public static void BuildExperienceScene()
        {
            EnsureParentDirectory(ExperienceScenePath);
            RitualSequenceSO sequence = EnsureRitualDataAndMarkersExist();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildCoreExperienceWorld(scene, sequence, includeGate0Panel: false, includeOptionalNpcPaths: true);

            EditorSceneManager.SaveScene(scene, ExperienceScenePath);
            EnsureScenesInBuildSettings();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "Saved " + ExperienceScenePath);
        }

        /// <summary>
        /// Builds the full core experience world (bootstrap, managers, markers, UI, player rigs) into an existing scene.
        /// </summary>
        internal static void BuildCoreExperienceIntoScene(Scene scene)
        {
            RitualSequenceSO sequence = EnsureRitualDataAndMarkersExist();
            BuildCoreExperienceWorld(scene, sequence, includeGate0Panel: false, includeOptionalNpcPaths: true);
        }

        /// <summary>
        /// Generates and saves <c>Assets/_Snan/Scenes/99_Sandbox_Test.unity</c> with ghat steps, WaterZone,
        /// WaterSurface, wading, dip, underwater VFX/audio, haptics, Gate-0 panel, full ritual sequence, and UIManager.
        /// </summary>
        [MenuItem("Snan/Setup/Build 99_Sandbox_Test Scene", priority = 142)]
        public static void BuildSandboxScene()
        {
            EnsureParentDirectory(SandboxScenePath);
            RitualSequenceSO sequence = EnsureRitualDataAndMarkersExist();

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            BuildCoreExperienceWorld(scene, sequence, includeGate0Panel: true, includeOptionalNpcPaths: true);

            EditorSceneManager.SaveScene(scene, SandboxScenePath);
            EnsureScenesInBuildSettings();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "Saved " + SandboxScenePath);
        }

        private static RitualSequenceSO EnsureRitualDataAndMarkersExist()
        {
            RitualSequenceSO seq = AssetDatabase.LoadAssetAtPath<RitualSequenceSO>(SnanRitualDataCreator.SequenceAssetPath);
            if (seq == null || seq.Count == 0)
            {
                seq = SnanRitualDataCreator.CreateAllRitualData();
            }

            if (!File.Exists(SnanNpcAndPropCreator.FloatingDiyaPrefabPath) ||
                !File.Exists(SnanNpcAndPropCreator.CapsuleBatherPrefabPath) ||
                !File.Exists(SnanNpcAndPropCreator.ProcessionGroupPrefabPath))
            {
                SnanNpcAndPropCreator.CreateAllNpcAndPropPrefabs();
            }

            if (!File.Exists(SnanMarkerPrefabCreator.MarkersDir + "/PlayerSpawn.prefab"))
            {
                SnanMarkerPrefabCreator.CreateAllMarkerPrefabs();
            }

            return seq;
        }

        private static void BuildCoreExperienceWorld(Scene scene, RitualSequenceSO sequence, bool includeGate0Panel, bool includeOptionalNpcPaths)
        {
            Camera defaultCam = UnityEngine.Object.FindAnyObjectByType<Camera>();
            if (defaultCam != null)
            {
                UnityEngine.Object.DestroyImmediate(defaultCam.gameObject);
            }

            Light dirLight = UnityEngine.Object.FindAnyObjectByType<Light>();
            if (dirLight != null && RenderSettings.sun == null)
            {
                RenderSettings.sun = dirLight;
            }

            CreateBootstrapRoot();
            CreateEventSystem();

#if SNAN_XR && !UNITY_WEBGL
            GameObject xrManagerGo = new GameObject("XR Interaction Manager");
            xrManagerGo.AddComponent<XRInteractionManager>();
#endif

            // 1. Starter Ground Geometry on Ground layer (marked Static for baking/batching)
            int groundLayer = LayerMask.NameToLayer("Ground");
            GameObject envRoot = new GameObject("StarterGhatEnvironment");
            CreateGroundBox("GhatPlaza", envRoot.transform, new Vector3(0f, -0.5f, -4f), new Vector3(24f, 1f, 16f), groundLayer, new Color(0.58f, 0.53f, 0.45f, 1f), markStatic: true);

            for (int s = 0; s < 6; s++)
            {
                float topY = -0.2f * (s + 1);
                float centerZ = 4.4f + s * 0.8f;
                CreateGroundBox("GhatStep_" + (s + 1), envRoot.transform, new Vector3(0f, topY - 0.5f, centerZ), new Vector3(24f, 1f, 0.85f), groundLayer, new Color(0.52f, 0.48f, 0.41f, 1f), markStatic: true);
            }

            CreateGroundBox("KundFloor", envRoot.transform, new Vector3(0f, -1.7f, 15.4f), new Vector3(24f, 1f, 13.2f), groundLayer, new Color(0.38f, 0.40f, 0.36f, 1f), markStatic: true);

            // 2. Environment Integration Markers Root
            GameObject markersRoot = new GameObject("[SnanMarkers]");
            const float waterSurfaceY = -0.25f;

            // PlayerSpawn
            InstantiateMarker("PlayerSpawn", markersRoot.transform, new Vector3(0f, 0.05f, -3.5f), Quaternion.identity);

            // WaterZone + WaterSurface
            GameObject waterZoneGo = InstantiateMarker("WaterZone", markersRoot.transform, new Vector3(0f, waterSurfaceY, 13.0f), Quaternion.identity);
            WaterZone waterZone = waterZoneGo.GetComponent<WaterZone>();
            waterZone.Configure(
                boxCenter: new Vector3(0f, -0.6f, 0f),
                boxSize: new Vector3(24f, 1.5f, 18.0f),
                useTransformY: true,
                explicitSurfaceY: waterSurfaceY,
                direction: new Vector2(1f, 0f),
                speed: 0.25f,
                requiredDipDepth: 0.5f,
                amplitude: 0.01f,
                frequency: 1.6f);

            GameObject waterSurfGo = InstantiateMarker("WaterSurface", markersRoot.transform, new Vector3(0f, waterSurfaceY, 13.0f), Quaternion.identity);
            waterSurfGo.transform.localScale = new Vector3(2.4f, 1f, 1.8f);
            MeshRenderer waterMr = waterSurfGo.GetComponent<MeshRenderer>();
            WaterSurfaceBinder surfaceBinder = waterSurfGo.GetComponent<WaterSurfaceBinder>();
            surfaceBinder.Configure(waterZone, waterMr);

            // Ritual Anchors
            InstantiateMarker("RitualAnchor_Pranam", markersRoot.transform, new Vector3(0f, 0.8f, 2.2f), Quaternion.identity);
            InstantiateMarker("RitualAnchor_Sankalp", markersRoot.transform, new Vector3(0f, 0.8f, 3.6f), Quaternion.identity);
            InstantiateMarker("RitualAnchor_Enter", markersRoot.transform, new Vector3(0f, -0.1f, 6.2f), Quaternion.identity);
            InstantiateMarker("RitualAnchor_DipArea", markersRoot.transform, new Vector3(0f, -0.1f, 12.2f), Quaternion.identity);

            // Arghya faces East (+X = yaw 90 deg)
            GameObject arghyaGo = InstantiateMarker("RitualAnchor_Arghya", markersRoot.transform, new Vector3(0f, -0.1f, 9.8f), Quaternion.Euler(0f, 90f, 0f));
            ArghyaStep arghyaStep = arghyaGo.GetComponent<ArghyaStep>();

            GameObject deepdaanGo = InstantiateMarker("RitualAnchor_Deepdaan", markersRoot.transform, new Vector3(2.6f, -0.1f, 8.2f), Quaternion.identity);
            RitualAnchor deepdaanAnchor = deepdaanGo.GetComponent<RitualAnchor>();
            DeepdaanStep deepdaanStep = deepdaanGo.GetComponent<DeepdaanStep>() ?? deepdaanGo.AddComponent<DeepdaanStep>();

            // SunDirection
            GameObject sunDirGo = InstantiateMarker("SunDirection", markersRoot.transform, new Vector3(12f, 4f, 12f), Quaternion.identity);
            AtmosphereAnchor atmoAnchor = sunDirGo.GetComponent<AtmosphereAnchor>();
            atmoAnchor.Configure(dirLight, new Vector3(4f, 75f, 0f), new Vector3(26f, 95f, 0f));

            // PlayableBounds
            GameObject boundsGo = InstantiateMarker("PlayableBounds", markersRoot.transform, Vector3.zero, Quaternion.identity);
            BoundsGuard boundsGuard = boundsGo.GetComponent<BoundsGuard>();
            boundsGuard.Configure(new Vector3(0f, 1.5f, 5.0f), new Vector3(23.5f, 8.0f, 33.5f), 0.25f);

            // AudioZone (RiverAmbientZone + StemPair + UnderwaterAudioBlend)
            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(SnanAudioMixerCreator.MixerAssetPath);
            AudioMixerGroup ambienceGroup = FindGroup(mixer, "Ambience");

            GameObject riverAudioGo = InstantiateMarker("AudioZone", markersRoot.transform, new Vector3(0f, waterSurfaceY, 11f), Quaternion.identity);
            riverAudioGo.name = "RiverAmbientZone";
            AudioSource riverDrySrc = riverAudioGo.AddComponent<AudioSource>();
            GameObject riverMuffledChild = new GameObject("MuffledStem");
            riverMuffledChild.transform.SetParent(riverAudioGo.transform, false);
            AudioSource riverMufSrc = riverMuffledChild.AddComponent<AudioSource>();

            StemPair riverStem = riverAudioGo.AddComponent<StemPair>();
            riverStem.Configure(
                riverDrySrc,
                riverMufSrc,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/Ambience/River_Dry.wav"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/Ambience/River_Muffled.wav"),
                ambienceGroup,
                volume: 0.55f,
                spatialBlend: 0.45f);

            AmbientZone ambientZone = riverAudioGo.GetComponent<AmbientZone>();
            ambientZone.Configure(8f, 26f, 0, riverStem);

            if (includeOptionalNpcPaths)
            {
                SetupSceneNpcsAndProcession(markersRoot.transform, ambienceGroup);
            }

            // 3. VFX Pools & Underwater Audio Blend
            GameObject vfxRoot = new GameObject("WaterVFX");
            RipplePool ripplePool = vfxRoot.AddComponent<RipplePool>();
            ripplePool.Configure(AssetDatabase.LoadAssetAtPath<Material>(SnanWaterTextureGenerator.RippleMatPath));

            SplashVFX splashVfx = vfxRoot.AddComponent<SplashVFX>();
            ParticleSystem smallSplashPrefab = AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Snan/Prefabs/VFX/Splash_Small.prefab");
            ParticleSystem largeSplashPrefab = AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Snan/Prefabs/VFX/Splash_Large.prefab");
            ParticleSystem dropletsHeadPrefab = AssetDatabase.LoadAssetAtPath<ParticleSystem>("Assets/_Snan/Prefabs/VFX/Droplets_Head.prefab");
            splashVfx.Configure(smallSplashPrefab, largeSplashPrefab, dropletsHeadPrefab);

            GameObject diyaPoolGo = new GameObject("DeepdaanDiyaPool");
            diyaPoolGo.transform.SetParent(vfxRoot.transform, false);
            FloatingOfferingPool diyaPool = diyaPoolGo.AddComponent<FloatingOfferingPool>();
            FloatingOffering diyaPrefab = AssetDatabase.LoadAssetAtPath<FloatingOffering>(SnanNpcAndPropCreator.FloatingDiyaPrefabPath);
            diyaPool.Configure(diyaPrefab, prewarm: 8, maxSize: 16);
            deepdaanStep.Configure(deepdaanAnchor, diyaPool, diyaPrefab, waterZone);

            GameObject uwAudioGo = new GameObject("UnderwaterAudioBlend");
            AudioSource rumbleSrc = uwAudioGo.AddComponent<AudioSource>();
            UnderwaterAudioBlend uwAudio = uwAudioGo.AddComponent<UnderwaterAudioBlend>();
            uwAudio.Configure(
                rumbleSrc,
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/Ambience/Underwater_Rumble.wav"),
                ambienceGroup,
                mixer != null ? mixer.FindSnapshot("Normal") : null,
                mixer != null ? mixer.FindSnapshot("Underwater") : null,
                riverStem);

            // 4. FlatPlayer + SnanXRRig + PlatformRigSwitcher
            if (!File.Exists(SnanPlayerPrefabCreator.FlatPlayerPrefabPath) ||
                !File.Exists(SnanPlayerPrefabCreator.XrRigPrefabPath))
            {
                SnanPlayerPrefabCreator.CreateAllPlayerPrefabs();
            }

            GameObject flatPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SnanPlayerPrefabCreator.FlatPlayerPrefabPath);
            GameObject playerGo = flatPrefab != null
                ? PrefabUtility.InstantiatePrefab(flatPrefab) as GameObject
                : null;
            if (playerGo == null)
            {
                playerGo = new GameObject("FlatPlayer");
                playerGo.tag = "Player";
                int pLayer = LayerMask.NameToLayer("Player");
                if (pLayer >= 0) playerGo.layer = pLayer;
                playerGo.AddComponent<CharacterController>();
                playerGo.AddComponent<FlatPlayerController>();
            }
            playerGo.name = "FlatPlayer";
            playerGo.transform.position = new Vector3(0f, 0.05f, -3.5f);
            playerGo.SetActive(true);

            GameObject xrRigGo = null;
#if SNAN_XR && !UNITY_WEBGL
            GameObject xrPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SnanPlayerPrefabCreator.XrRigPrefabPath);
            if (xrPrefab != null)
            {
                xrRigGo = PrefabUtility.InstantiatePrefab(xrPrefab) as GameObject;
                if (xrRigGo != null)
                {
                    xrRigGo.name = "SnanXRRig";
                    xrRigGo.transform.position = new Vector3(0f, 0.05f, -3.5f);
                    // Disabled in EditMode so FlatPlayer is the single active default rig when no headset is present.
                    xrRigGo.SetActive(false);
                }
            }
#endif

            GameObject switcherGo = new GameObject("[SnanPlayerRigSwitcher]");
            PlatformRigSwitcher rigSwitcher = switcherGo.AddComponent<PlatformRigSwitcher>();
            rigSwitcher.Configure(playerGo, xrRigGo);

            // 5. [SnanManagers]: RitualDirector, MantraPlayer, AtmosphereController
            GameObject managersGo = new GameObject("[SnanManagers]");
            AtmosphereProfile atmoProfile = SnanRitualDataCreator.EnsureAtmosphereProfile();
            AtmosphereController atmoController = managersGo.AddComponent<AtmosphereController>();
            atmoController.Configure(atmoProfile, atmoAnchor, dirLight, RenderSettings.skybox, waterMr, enableFog: true);

            AudioClip mantraClip = AssetDatabase.LoadAssetAtPath<AudioClip>(SnanRitualDataCreator.MantraWavPath);
            MantraPlayer mantraPlayer = managersGo.AddComponent<MantraPlayer>();
            mantraPlayer.Configure(mantraClip);

            RitualDirector ritualDirector = managersGo.AddComponent<RitualDirector>();
            ritualDirector.Configure(sequence, mantraPlayer, arghyaStep, autoStart: true, deepdaanStep);

            // 6. Full 14-Screen UI Shell (SnanUIRoot, sortOrder = 10)
            SnanUiBuilder.InstantiateUiRootInScene();

            // 7. Optional Sandbox Gate-0 Panel
            if (includeGate0Panel)
            {
                RitualAnchor sandboxAnchor = BuildSandboxTestAnchor();
                BuildGate0Canvas(sandboxAnchor);
            }
        }

        private static GameObject InstantiateMarker(string prefabName, Transform parent, Vector3 pos, Quaternion rot)
        {
            string path = SnanMarkerPrefabCreator.MarkersDir + "/" + prefabName + ".prefab";
            GameObject prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            GameObject instance = prefab != null
                ? PrefabUtility.InstantiatePrefab(prefab, parent) as GameObject
                : new GameObject(prefabName);

            if (instance != null)
            {
                instance.transform.SetParent(parent, false);
                instance.transform.SetPositionAndRotation(pos, rot);
            }

            return instance;
        }

        private static void SetupSceneNpcsAndProcession(Transform markersParent, AudioMixerGroup ambienceGroup)
        {
            // NPCPath along the upper ghat plaza
            GameObject npcPathGo = InstantiateMarker("NPCPath", markersParent, new Vector3(0f, 0.05f, -0.5f), Quaternion.identity);
            SplineContainer npcSpline = npcPathGo.GetComponent<SplineContainer>();
            if (npcSpline != null && npcSpline.Spline != null)
            {
                npcSpline.Spline.Clear();
                npcSpline.Spline.Add(new BezierKnot(new float3(-7.5f, 0f, -1.2f)));
                npcSpline.Spline.Add(new BezierKnot(new float3(0f, 0f, 1.4f)));
                npcSpline.Spline.Add(new BezierKnot(new float3(7.5f, 0f, -1.2f)));
                npcSpline.Spline.Closed = true;
            }

            // ProcessionPath along the far bank across the Kund
            GameObject procPathGo = InstantiateMarker("ProcessionPath", markersParent, new Vector3(0f, 0.05f, 21.5f), Quaternion.identity);
            SplineContainer procSpline = procPathGo.GetComponent<SplineContainer>();
            if (procSpline != null && procSpline.Spline != null)
            {
                procSpline.Spline.Clear();
                procSpline.Spline.Add(new BezierKnot(new float3(-10.5f, 0f, 0f)));
                procSpline.Spline.Add(new BezierKnot(new float3(0f, 0f, 1.5f)));
                procSpline.Spline.Add(new BezierKnot(new float3(10.5f, 0f, 0f)));
                procSpline.Spline.Closed = false;
            }

            GameObject procGroupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SnanNpcAndPropCreator.ProcessionGroupPrefabPath);
            AudioClip conchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/SFX/Conch_Placeholder.wav");
            ProcessionDirector procDirector = procPathGo.GetComponent<ProcessionDirector>() ?? procPathGo.AddComponent<ProcessionDirector>();
            AudioSource procAudio = procPathGo.GetComponent<AudioSource>() ?? procPathGo.AddComponent<AudioSource>();
            procAudio.playOnAwake = false;
            procAudio.loop = true;
            procAudio.spatialBlend = 0.65f;
            if (ambienceGroup != null)
            {
                procAudio.outputAudioMixerGroup = ambienceGroup;
            }
            procDirector.Configure(
                path: procSpline,
                prefabs: procGroupPrefab != null ? new[] { procGroupPrefab } : Array.Empty<GameObject>(),
                count: 3,
                spacingMeters: 3.5f,
                marchSpeed: 1.6f,
                audioSource: procAudio,
                loopClip: null,
                conchFallbackClip: conchClip,
                startAutomatically: true,
                poolOnComplete: true);

            // Spawn placeholder CapsuleBathers (2 spline walkers + 2 riverside bathers waiting on conch)
            GameObject batherPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SnanNpcAndPropCreator.CapsuleBatherPrefabPath);
            if (batherPrefab == null)
            {
                return;
            }

            GameObject npcRoot = new GameObject("[SnanNPCs]");
            float[] walkerOffsets = { 0.12f, 0.58f };
            for (int i = 0; i < walkerOffsets.Length; i++)
            {
                GameObject walker = PrefabUtility.InstantiatePrefab(batherPrefab, npcRoot.transform) as GameObject;
                if (walker == null) continue;
                walker.name = "CapsuleBather_Walker_" + (i + 1);
                SplineFollower sf = walker.GetComponent<SplineFollower>();
                AmbientBather ab = walker.GetComponent<AmbientBather>();
                Transform visual = walker.transform.Find("Visual");
                sf.Configure(npcSpline, moveSpeed: 1.15f, mode: SplineLoopMode.Loop, offset01: walkerOffsets[i], align: true, ease: false, autoPlay: true);
                ab.Configure(idleSec: 4.0f, praySec: 2.2f, dipSec: 1.8f, waitForConch: false, anim: null, visual: visual, follower: sf);
            }

            Vector3[] riversidePositions =
            {
                new Vector3(-4.2f, -0.28f, 7.6f),
                new Vector3(4.2f, -0.28f, 7.6f)
            };
            for (int i = 0; i < riversidePositions.Length; i++)
            {
                GameObject batherGo = PrefabUtility.InstantiatePrefab(batherPrefab, npcRoot.transform) as GameObject;
                if (batherGo == null) continue;
                batherGo.name = "CapsuleBather_Riverside_" + (i + 1);
                batherGo.transform.SetPositionAndRotation(riversidePositions[i], Quaternion.identity);
                SplineFollower sf = batherGo.GetComponent<SplineFollower>();
                AmbientBather ab = batherGo.GetComponent<AmbientBather>();
                Transform visual = batherGo.transform.Find("Visual");
                sf.Configure(null, moveSpeed: 0f, mode: SplineLoopMode.Once, offset01: 0f, align: false, ease: false, autoPlay: false);
                ab.Configure(idleSec: 2.0f, praySec: 2.0f, dipSec: 2.0f, waitForConch: true, anim: null, visual: visual, follower: sf);
            }
        }

        private static RitualAnchor BuildSandboxTestAnchor()
        {
            int interactableLayer = LayerMask.NameToLayer("Interactable");
            GameObject anchorGo = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            anchorGo.name = "SandboxRitualAnchor";
            anchorGo.transform.position = new Vector3(3.2f, 1.0f, 1.0f);
            if (interactableLayer >= 0) anchorGo.layer = interactableLayer;
            ApplyPrimitiveColor(anchorGo, Saffron);

            Collider defaultCol = anchorGo.GetComponent<Collider>();
            if (defaultCol != null) UnityEngine.Object.DestroyImmediate(defaultCol);
            SphereCollider triggerCol = anchorGo.AddComponent<SphereCollider>();
            triggerCol.isTrigger = true;
            triggerCol.radius = 1.6f;

            RitualAnchor anchor = anchorGo.AddComponent<RitualAnchor>();
            anchor.Configure("sandbox_test", "prompt.sandbox_test", 1.25f, 1.6f, mustBeInside: false);
            return anchor;
        }

        private static void BuildGate0Canvas(RitualAnchor anchor)
        {
            Canvas canvas = CreateScreenCanvas("Gate0Canvas", sortingOrder: 5);

            GameObject gate0Panel = CreatePanel("Gate0DevanagariPanel", canvas.transform, new Color(IndigoDawn.r, IndigoDawn.g, IndigoDawn.b, 0.88f), null);
            RectTransform gate0Rt = gate0Panel.GetComponent<RectTransform>();
            gate0Rt.anchorMin = new Vector2(0f, 1f);
            gate0Rt.anchorMax = new Vector2(0f, 1f);
            gate0Rt.pivot = new Vector2(0f, 1f);
            gate0Rt.anchoredPosition = new Vector2(20f, -20f);
            gate0Rt.sizeDelta = new Vector2(560f, 360f);

            CreateLocalizedTmp("Gate0Title", gate0Panel.transform, "sandbox.gate0_title", "Devanagari Shaping Verification (TMP vs Prebaked)", 19f, Sandalwood, FontStyles.Bold, new Vector2(0f, 146f), new Vector2(530f, 34f));
            TMP_Text line1 = CreateTmp("Gate0String1", gate0Panel.transform, Gate0SandboxController.Gate0String1, 21f, CreamText, FontStyles.Normal, new Vector2(0f, 102f), new Vector2(530f, 36f));
            TMP_Text line2 = CreateTmp("Gate0String2", gate0Panel.transform, Gate0SandboxController.Gate0String2, 21f, CreamText, FontStyles.Normal, new Vector2(0f, 66f), new Vector2(530f, 36f));
            TMP_Text line3 = CreateTmp("Gate0String3", gate0Panel.transform, Gate0SandboxController.Gate0String3, 21f, CreamText, FontStyles.Normal, new Vector2(0f, 30f), new Vector2(530f, 36f));

            CreateLocalizedTmp("LocalizedSampleTitle", gate0Panel.transform, "ui.title", "Amrit Snan — Nashik Simhastha", 18f, Sandalwood, FontStyles.Bold, new Vector2(0f, -12f), new Vector2(530f, 30f));
            CreateLocalizedTmp("DisclaimerSample", gate0Panel.transform, "legal.disclaimer", "Educational demo.", 14f, SaffronLight, FontStyles.Normal, new Vector2(0f, -46f), new Vector2(530f, 34f));
            TMP_Text backendLabel = CreateTmp("BackendLabel", gate0Panel.transform, "Renderer: TextMeshPro", 15f, CreamText, FontStyles.Normal, new Vector2(0f, -80f), new Vector2(530f, 26f));
            TMP_Text statusLine = CreateTmp("StatusLine", gate0Panel.transform, "Lang: EN | Backend: Tmp", 15f, Sandalwood, FontStyles.Bold, new Vector2(0f, -108f), new Vector2(530f, 26f));

            (Button enBtn, _) = CreateLocalizedButton("BtnEN", gate0Panel.transform, "ui.lang.en", "English", Sandalwood, InkText, new Vector2(-195f, -148f), new Vector2(96f, 38f), 15f, null);
            (Button hiBtn, _) = CreateLocalizedButton("BtnHI", gate0Panel.transform, "ui.lang.hi", "हिन्दी", Sandalwood, InkText, new Vector2(-90f, -148f), new Vector2(96f, 38f), 15f, null);
            (Button mrBtn, _) = CreateLocalizedButton("BtnMR", gate0Panel.transform, "ui.lang.mr", "मराठी", Sandalwood, InkText, new Vector2(15f, -148f), new Vector2(96f, 38f), 15f, null);
            (Button toggleBtn, _) = CreateLocalizedButton("BtnBackend", gate0Panel.transform, "sandbox.toggle_renderer", "Toggle Renderer (4)", Saffron, CreamText, new Vector2(165f, -148f), new Vector2(180f, 38f), 14f, null);

            CreateLocalizedTmp("ControlsHint", canvas.transform, "sandbox.controls_hint", "WASD: Move | Mouse/Tab: Look | E: Hold Interact | F: Dip | M: Mantra | F1: Menu", 16f, CreamText, FontStyles.Normal, new Vector2(0f, -512f), new Vector2(1400f, 32f));

            ThemeSO theme = AssetDatabase.LoadAssetAtPath<ThemeSO>(SnanUiSpriteGenerator.ThemeAssetPath)
                ?? SnanUiSpriteGenerator.GenerateUiSpritesAndTheme();
            if (theme != null && theme.mantraFont != null)
            {
                line1.font = theme.mantraFont;
                line2.font = theme.mantraFont;
                line3.font = theme.mantraFont;
            }

            Gate0SandboxController gate0Controller = gate0Panel.AddComponent<Gate0SandboxController>();
            gate0Controller.Configure(statusLine, backendLabel, line1, line2, line3, enBtn, hiBtn, mrBtn, toggleBtn);
            UnityEventTools.AddPersistentListener(anchor.OnInteracted, gate0Controller.NotifyAnchorInteracted);
        }

        private static GameObject CreateBootstrapRoot()
        {
            GameObject root = new GameObject("[SnanBootstrap]");
            root.AddComponent<GameBootstrap>();
            root.AddComponent<PlatformBootstrapModule>();
            root.AddComponent<SettingsBootstrapModule>();
            root.AddComponent<LocalizationBootstrapModule>();

            AudioService audioService = root.AddComponent<AudioService>();
            SubtitleSource subtitleSource = root.AddComponent<SubtitleSource>();
            _ = subtitleSource;

            AudioMixer mixer = AssetDatabase.LoadAssetAtPath<AudioMixer>(SnanAudioMixerCreator.MixerAssetPath);
            AudioSource musicSource = new GameObject("MusicSource").AddComponent<AudioSource>();
            musicSource.transform.SetParent(root.transform, false);
            musicSource.clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/Music/Tanpura_Drone.wav");
            musicSource.loop = true;
            musicSource.playOnAwake = false;
            musicSource.spatialBlend = 0f;

            AudioCueEntry[] cues =
            {
                new AudioCueEntry { id = "temple_bell", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/SFX/Temple_Bell.wav"), volume = 0.7f },
                new AudioCueEntry { id = "conch", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/SFX/Conch_Placeholder.wav"), volume = 0.75f },
                new AudioCueEntry { id = "splash_small", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/SFX/Splash_Small.wav"), volume = 0.7f },
                new AudioCueEntry { id = "splash_large", clip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/SFX/Splash_Large.wav"), volume = 0.85f }
            };

            audioService.Configure(
                mixer,
                FindGroup(mixer, "Master"),
                FindGroup(mixer, "Music"),
                FindGroup(mixer, "Ambience"),
                FindGroup(mixer, "SFX"),
                FindGroup(mixer, "Voice"),
                FindGroup(mixer, "UI"),
                AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/SFX/UI_Click.wav"),
                musicSource,
                cues);

            root.AddComponent<HapticsService>();

            InputRouter inputRouter = root.AddComponent<InputRouter>();
            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputAsset != null)
            {
                inputRouter.SetInputActionAsset(inputAsset);
            }

            root.AddComponent<QualityService>();
            root.AddComponent<SettingsApplier>();
            return root;
        }

        private static AudioMixerGroup FindGroup(AudioMixer mixer, string name)
        {
            if (mixer == null) return null;
            AudioMixerGroup[] groups = mixer.FindMatchingGroups(name);
            return groups != null && groups.Length > 0 ? groups[0] : null;
        }

        private static void CreateGroundBox(string name, Transform parent, Vector3 pos, Vector3 scale, int layer, Color color, bool markStatic = false)
        {
            GameObject box = GameObject.CreatePrimitive(PrimitiveType.Cube);
            box.name = name;
            box.transform.SetParent(parent, false);
            box.transform.position = pos;
            box.transform.localScale = scale;
            if (layer >= 0) box.layer = layer;
            if (markStatic)
            {
                GameObjectUtility.SetStaticEditorFlags(box, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
            }
#if SNAN_XR && !UNITY_WEBGL
            if (layer >= 0 && layer == LayerMask.NameToLayer("Ground"))
            {
                TeleportationArea tpArea = box.AddComponent<TeleportationArea>();
                tpArea.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
            }
#endif
            ApplyPrimitiveColor(box, color);
        }

        private static void CreateEventSystem()
        {
            GameObject esGo = new GameObject("EventSystem");
            esGo.AddComponent<EventSystem>();
            InputSystemUIInputModule uiModule = esGo.AddComponent<InputSystemUIInputModule>();

            InputActionAsset inputAsset = AssetDatabase.LoadAssetAtPath<InputActionAsset>(InputActionsPath);
            if (inputAsset != null)
            {
                uiModule.actionsAsset = inputAsset;
                UnityEngine.Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(InputActionsPath);
                Dictionary<string, InputActionReference> refs = new Dictionary<string, InputActionReference>(StringComparer.Ordinal);
                for (int i = 0; i < subAssets.Length; i++)
                {
                    if (subAssets[i] is InputActionReference actionRef && actionRef.action != null &&
                        actionRef.action.actionMap != null &&
                        string.Equals(actionRef.action.actionMap.name, "UI", StringComparison.Ordinal))
                    {
                        refs[actionRef.action.name] = actionRef;
                    }
                }

                if (refs.TryGetValue("Navigate", out InputActionReference nav)) uiModule.move = nav;
                if (refs.TryGetValue("Submit", out InputActionReference sub)) uiModule.submit = sub;
                if (refs.TryGetValue("Cancel", out InputActionReference can)) uiModule.cancel = can;
                if (refs.TryGetValue("Point", out InputActionReference pt)) uiModule.point = pt;
                if (refs.TryGetValue("Click", out InputActionReference clk)) uiModule.leftClick = clk;
                if (refs.TryGetValue("ScrollWheel", out InputActionReference scr)) uiModule.scrollWheel = scr;
            }
#if SNAN_XR && !UNITY_WEBGL
            XRUIInputModule xrUiModule = esGo.AddComponent<XRUIInputModule>();
            xrUiModule.enabled = false;
#endif
        }

        private static Canvas CreateScreenCanvas(string name, int sortingOrder)
        {
            GameObject canvasGo = new GameObject(name);
            Canvas canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.ScreenSpaceOverlay;
            canvas.sortingOrder = sortingOrder;

            CanvasScaler scaler = canvasGo.AddComponent<CanvasScaler>();
            scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
            scaler.referenceResolution = new Vector2(1920f, 1080f);
            scaler.matchWidthOrHeight = 0.5f;

            canvasGo.AddComponent<GraphicRaycaster>();
            return canvas;
        }

        private static GameObject CreatePanel(string name, Transform parent, Color color, Sprite sprite)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = Vector2.zero;
            Image img = go.AddComponent<Image>();
            img.color = color;
            img.sprite = sprite;
            return go;
        }

        private static TMP_Text CreateTmp(string name, Transform parent, string text, float fontSize, Color color, FontStyles style, Vector2 anchoredPos, Vector2 size)
        {
            GameObject go = new GameObject(name);
            go.transform.SetParent(parent, false);
            RectTransform rt = go.AddComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            TextMeshProUGUI tmp = go.AddComponent<TextMeshProUGUI>();
            ThemeSO theme = AssetDatabase.LoadAssetAtPath<ThemeSO>(SnanUiSpriteGenerator.ThemeAssetPath);
            if (theme != null && theme.bodyFont != null)
            {
                tmp.font = theme.bodyFont;
            }
            tmp.text = text;
            tmp.fontSize = fontSize;
            tmp.color = color;
            tmp.fontStyle = style;
            tmp.alignment = TextAlignmentOptions.Center;
            tmp.textWrappingMode = TextWrappingModes.Normal;
            return tmp;
        }

        private static LocalizedText CreateLocalizedTmp(string name, Transform parent, string key, string fallbackText, float fontSize, Color color, FontStyles style, Vector2 anchoredPos, Vector2 size)
        {
            TMP_Text tmp = CreateTmp(name, parent, fallbackText, fontSize, color, style, anchoredPos, size);
            TmpTextRenderer tmpRenderer = tmp.gameObject.AddComponent<TmpTextRenderer>();
            tmpRenderer.SetTarget(tmp);
            ThemeSO theme = AssetDatabase.LoadAssetAtPath<ThemeSO>(SnanUiSpriteGenerator.ThemeAssetPath);
            if (theme != null)
            {
                TMP_FontAsset latin = theme.bodyFont != null ? theme.bodyFont : theme.displayFont;
                TMP_FontAsset deva = theme.mantraFont != null ? theme.mantraFont : latin;
                tmpRenderer.SetFonts(latin, deva);
            }

            GameObject prebakedGo = new GameObject("PrebakedImage");
            prebakedGo.transform.SetParent(tmp.transform, false);
            StretchFull(prebakedGo.AddComponent<RectTransform>());
            Image spriteImg = prebakedGo.AddComponent<Image>();
            spriteImg.color = color;
            spriteImg.enabled = false;
            spriteImg.raycastTarget = false;

            PrebakedTextRenderer prebaked = tmp.gameObject.AddComponent<PrebakedTextRenderer>();
            prebaked.SetTargets(spriteImg, tmp);

            LocalizedText loc = tmp.gameObject.AddComponent<LocalizedText>();
            loc.Configure(key, tmpRenderer, prebaked);
            return loc;
        }

        private static (Button button, LocalizedText label) CreateLocalizedButton(string name, Transform parent, string key, string fallbackText, Color bgColor, Color textColor, Vector2 anchoredPos, Vector2 size, float fontSize, Sprite panelSprite)
        {
            GameObject btnGo = CreatePanel(name, parent, bgColor, panelSprite);
            if (panelSprite != null) btnGo.GetComponent<Image>().type = Image.Type.Sliced;
            RectTransform rt = btnGo.GetComponent<RectTransform>();
            rt.anchoredPosition = anchoredPos;
            rt.sizeDelta = size;

            Button btn = btnGo.AddComponent<Button>();
            btn.targetGraphic = btnGo.GetComponent<Image>();

            LocalizedText loc = CreateLocalizedTmp("Label", btnGo.transform, key, fallbackText, fontSize, textColor, FontStyles.Bold, Vector2.zero, size - new Vector2(12f, 6f));
            StretchFull(loc.GetComponent<RectTransform>());
            return (btn, loc);
        }

        private static void StretchFull(RectTransform rt)
        {
            rt.anchorMin = Vector2.zero;
            rt.anchorMax = Vector2.one;
            rt.offsetMin = Vector2.zero;
            rt.offsetMax = Vector2.zero;
        }

        private static void ApplyPrimitiveColor(GameObject go, Color color)
        {
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr == null) return;

            string matPath = "Assets/_Snan/Data/Themes/" + go.name + "_Mat.mat";
            EnsureParentDirectory(matPath);
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(matPath);
            if (mat == null)
            {
                Shader urpLit = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                if (urpLit == null) return;
                mat = new Material(urpLit);
                mat.color = color;
                AssetDatabase.CreateAsset(mat, matPath);
            }
            else
            {
                mat.color = color;
                EditorUtility.SetDirty(mat);
            }

            mr.sharedMaterial = mat;
        }

        private static void EnsureScenesInBuildSettings()
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>();
            scenes.Add(new EditorBuildSettingsScene(BootScenePath, true));
            if (File.Exists(ExperienceScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(ExperienceScenePath, true));
            }
            if (File.Exists(SandboxScenePath))
            {
                scenes.Add(new EditorBuildSettingsScene(SandboxScenePath, true));
            }

            EditorBuildSettings.scenes = scenes.ToArray();
        }

        private static void EnsureParentDirectory(string assetPath)
        {
            string dir = Path.GetDirectoryName(assetPath);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }
        }
    }
}
