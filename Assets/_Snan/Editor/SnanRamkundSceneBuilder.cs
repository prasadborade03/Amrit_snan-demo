using System;
using System.Collections.Generic;
using System.IO;
using Snan.Atmosphere;
using Snan.Audio;
using Snan.Interaction;
using Snan.NPC;
using Snan.Player;
using Snan.Ritual;
using Snan.Water;
using Unity.Mathematics;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.Splines;
using Object = UnityEngine.Object;
#if SNAN_XR && !UNITY_WEBGL
using UnityEngine.XR.Interaction.Toolkit.Locomotion.Teleportation;
#endif

namespace Snan.Editor
{
    /// <summary>
    /// Builds <c>Assets/_Snan/Scenes/Ram_kund1.unity</c> with the unpacked, fully editable Godavari Ghat environment,
    /// full MeshColliders, walkable ghat stairs & wading riverbed, Snan/Water river zones, player rigs, ritual anchors, and UI.
    /// </summary>
    public static class SnanRamkundSceneBuilder
    {
        private const string LogPrefix = "[SnanRamkundSceneBuilder] ";
        public const string RamKundScenePath = "Assets/_Snan/Scenes/Ram_kund1.unity";

        [MenuItem("Snan/Setup/Build Ram_kund1 Scene", priority = 145)]
        public static void BuildRamKund1Scene()
        {
            SnanRamkundImporter.ImportAllEnvironmentAssets();

            if (!File.Exists(SnanPlayerPrefabCreator.FlatPlayerPrefabPath) ||
                !File.Exists(SnanPlayerPrefabCreator.XrRigPrefabPath))
            {
                SnanPlayerPrefabCreator.CreateAllPlayerPrefabs();
            }
            else
            {
                // Refresh player prefabs so stepOffset 0.48f is applied
                SnanPlayerPrefabCreator.CreateAllPlayerPrefabs();
            }

            Scene scene = EditorSceneManager.NewScene(NewSceneSetup.DefaultGameObjects, NewSceneMode.Single);
            SnanSceneBuilder.BuildCoreExperienceIntoScene(scene);

            // Remove starter graybox environment
            GameObject starterEnv = GameObject.Find("StarterGhatEnvironment");
            if (starterEnv != null)
            {
                Object.DestroyImmediate(starterEnv);
            }

            // Instantiate & completely unpack all 9 FBX modules under GODAVARI_ENVIRONMENT so every tiny child is editable
            GameObject envRoot = new GameObject("GODAVARI_ENVIRONMENT");
            int groundLayer = LayerMask.NameToLayer("Ground");
            int waterLayer = LayerMask.NameToLayer("Water");

            Material waterMat = SnanRamkundImporter.EnsureGodavariWaterMaterial();
            Dictionary<string, GameObject> moduleRoots = new Dictionary<string, GameObject>(StringComparer.Ordinal);

            for (int i = 0; i < SnanRamkundImporter.ModelNames.Length; i++)
            {
                string modName = SnanRamkundImporter.ModelNames[i];
                string fbxPath = SnanRamkundImporter.ModelsDir + "/" + modName + ".fbx";
                GameObject asset = AssetDatabase.LoadAssetAtPath<GameObject>(fbxPath);
                if (asset == null)
                {
                    Debug.LogError(LogPrefix + "Failed to load FBX: " + fbxPath);
                    continue;
                }

                GameObject instance = PrefabUtility.InstantiatePrefab(asset, envRoot.transform) as GameObject;
                if (instance == null) continue;
                instance.name = modName;
                if (PrefabUtility.IsPartOfPrefabInstance(instance))
                {
                    PrefabUtility.UnpackPrefabInstance(instance, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
                }

                moduleRoots[modName] = instance;
            }

            // Configure layers, MeshColliders, static flags, and water binders
            ConfigureWalkableModule(moduleRoots, "01_TERRAIN", groundLayer, markStatic: true, addTeleportArea: true);
            ConfigureWalkableModule(moduleRoots, "03_GHATS", groundLayer, markStatic: true, addTeleportArea: true);
            ConfigureWalkableModule(moduleRoots, "07_ROADS_AND_PATHWAYS", groundLayer, markStatic: true, addTeleportArea: true);

            ConfigureSolidCollidableModule(moduleRoots, "04_TEMPLES_PRESERVED", markStatic: true);
            ConfigureSolidCollidableModule(moduleRoots, "05_RESIDENTIAL_BUILDINGS", markStatic: true);
            ConfigureSolidCollidableModule(moduleRoots, "06_COMMERCIAL_BUILDINGS", markStatic: true);
            ConfigureSolidCollidableModule(moduleRoots, "10_STREET_PROPS", markStatic: false);
            ConfigureVegetationModule(moduleRoots, "08_VEGETATION");

            List<WaterZone> allWaterZones = ConfigureRiverAndWaterZones(moduleRoots, waterLayer, waterMat);

            // Sync Physics transforms so raycasts against newly added MeshColliders hit accurately right now in EditMode!
            Physics.SyncTransforms();

            // Place Player, Markers, RitualAnchors, NPC paths, and PlayableBounds onto real Ramkund coordinates
            PlaceMarkersAndPlayerOnRamkund(moduleRoots, allWaterZones, groundLayer, waterMat);

            // Configure Directional Light for crisp outdoor daylight matching reference
            Light dirLight = Object.FindAnyObjectByType<Light>();
            if (dirLight != null && dirLight.type == LightType.Directional)
            {
                dirLight.transform.rotation = Quaternion.Euler(46f, -35f, 0f);
                dirLight.intensity = 1.25f;
                dirLight.color = new Color(1.0f, 0.96f, 0.89f);
                RenderSettings.sun = dirLight;
            }

            // Audit and patch any null material slots before saving
            int missingMats = 0;
            MeshRenderer[] allRends = Object.FindObjectsByType<MeshRenderer>(FindObjectsInactive.Include);
            Material fallbackMat = AssetDatabase.LoadAssetAtPath<Material>(SnanRamkundImporter.ModelsDir + "/Materials/Mat_Ghat_Basalt_Steps.mat");
            for (int i = 0; i < allRends.Length; i++)
            {
                Material[] mats = allRends[i].sharedMaterials;
                bool changed = false;
                for (int m = 0; m < mats.Length; m++)
                {
                    if (mats[m] == null)
                    {
                        Debug.LogWarning(LogPrefix + "Null material on renderer: " + allRends[i].gameObject.name + " slot " + m);
                        if (fallbackMat != null)
                        {
                            mats[m] = fallbackMat;
                            changed = true;
                        }
                        else
                        {
                            missingMats++;
                        }
                    }
                }
                if (changed) allRends[i].sharedMaterials = mats;
            }

            EditorSceneManager.SaveScene(scene, RamKundScenePath);
            AddSceneToBuildSettings(RamKundScenePath);
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();

            int errors = SnanSceneValidator.ValidateActiveScene(logWarningsAsErrors: false);

            PlayerSpawnPoint sp = Object.FindAnyObjectByType<PlayerSpawnPoint>();
            WaterZone[] wzs = Object.FindObjectsByType<WaterZone>(FindObjectsInactive.Include);
            RitualAnchor[] ras = Object.FindObjectsByType<RitualAnchor>(FindObjectsInactive.Include);
            Debug.Log(LogPrefix + $"Saved {RamKundScenePath} | Validation errors: {errors} | Renderers: {allRends.Length} | NullMatSlots: {missingMats} | PlayerSpawn: {(sp != null ? sp.transform.position.ToString("F2") : "none")} | WaterZones: {wzs.Length} | RitualAnchors: {ras.Length}");
            for (int i = 0; i < wzs.Length; i++) Debug.Log(LogPrefix + $"  WaterZone[{i}] {wzs[i].name} pos={wzs[i].transform.position:F2} size={wzs[i].GetComponent<BoxCollider>().size:F2}");
            for (int i = 0; i < ras.Length; i++) Debug.Log(LogPrefix + $"  Anchor[{i}] {ras[i].AnchorId} pos={ras[i].transform.position:F2}");
        }

        /// <summary>
        /// Batchmode entry point: builds and validates <c>Ram_kund1.unity</c>.
        /// </summary>
        public static void BuildAndValidateRamKund1()
        {
            BuildRamKund1Scene();
            int errors = SnanSceneValidator.ValidateActiveScene(logWarningsAsErrors: false);
            if (errors > 0)
            {
                throw new Exception($"Ram_kund1.unity failed SnanSceneValidator with {errors} error(s).");
            }
        }

        private static void ConfigureWalkableModule(Dictionary<string, GameObject> roots, string modName, int groundLayer, bool markStatic, bool addTeleportArea)
        {
            if (!roots.TryGetValue(modName, out GameObject root)) return;
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                GameObject go = renderers[i].gameObject;
                if (groundLayer >= 0) go.layer = groundLayer;

                MeshFilter mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && go.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.isTrigger = false;
                }

                if (markStatic)
                {
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
                }

#if SNAN_XR && !UNITY_WEBGL
                if (addTeleportArea && go.GetComponent<TeleportationArea>() == null)
                {
                    TeleportationArea tp = go.AddComponent<TeleportationArea>();
                    tp.teleportTrigger = BaseTeleportationInteractable.TeleportTrigger.OnSelectExited;
                }
#endif
            }
        }

        private static void ConfigureSolidCollidableModule(Dictionary<string, GameObject> roots, string modName, bool markStatic)
        {
            if (!roots.TryGetValue(modName, out GameObject root)) return;
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                GameObject go = renderers[i].gameObject;
                MeshFilter mf = go.GetComponent<MeshFilter>();
                if (mf != null && mf.sharedMesh != null && go.GetComponent<Collider>() == null)
                {
                    MeshCollider mc = go.AddComponent<MeshCollider>();
                    mc.sharedMesh = mf.sharedMesh;
                    mc.isTrigger = false;
                }

                if (markStatic)
                {
                    GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic | StaticEditorFlags.OccluderStatic);
                }
            }
        }

        private static void ConfigureVegetationModule(Dictionary<string, GameObject> roots, string modName)
        {
            if (!roots.TryGetValue(modName, out GameObject root)) return;
            MeshRenderer[] renderers = root.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < renderers.Length; i++)
            {
                GameObject go = renderers[i].gameObject;
                GameObjectUtility.SetStaticEditorFlags(go, StaticEditorFlags.ContributeGI | StaticEditorFlags.BatchingStatic);
                // Add clean trunk CapsuleCollider on Trees (not heavy MeshColliders on leaf cards!)
                if (go.name.StartsWith("VEG_TREE_", StringComparison.OrdinalIgnoreCase) && go.GetComponent<Collider>() == null)
                {
                    CapsuleCollider cap = go.AddComponent<CapsuleCollider>();
                    cap.center = new Vector3(0f, 1.5f, 0f);
                    cap.radius = 0.35f;
                    cap.height = 3.0f;
                }
            }
        }

        private static List<WaterZone> ConfigureRiverAndWaterZones(Dictionary<string, GameObject> roots, int waterLayer, Material waterMat)
        {
            List<WaterZone> zones = new List<WaterZone>();
            GameObject markersRoot = GameObject.Find("[SnanMarkers]");
            WaterZone primaryZone = Object.FindAnyObjectByType<WaterZone>();

            // Remove starter dummy WaterSurface quad so our real river meshes own WaterSurfaceBinder
            WaterSurfaceBinder starterSurf = Object.FindAnyObjectByType<WaterSurfaceBinder>();
            if (starterSurf != null && starterSurf.gameObject.name == "WaterSurface")
            {
                Object.DestroyImmediate(starterSurf.gameObject);
            }

            if (!roots.TryGetValue("02_RIVER", out GameObject riverRoot))
            {
                if (primaryZone != null) zones.Add(primaryZone);
                return zones;
            }

            MeshRenderer[] waterMeshes = riverRoot.GetComponentsInChildren<MeshRenderer>(true);
            for (int i = 0; i < waterMeshes.Length; i++)
            {
                MeshRenderer mr = waterMeshes[i];
                GameObject go = mr.gameObject;
                if (waterLayer >= 0) go.layer = waterLayer;
                if (waterMat != null) mr.sharedMaterial = waterMat;

                Bounds b = mr.bounds;
                WaterZone zone;
                if (i == 0 && primaryZone != null)
                {
                    zone = primaryZone;
                    zone.name = "WaterZone_" + go.name;
                }
                else
                {
                    GameObject zGo = new GameObject("WaterZone_" + go.name);
                    if (markersRoot != null) zGo.transform.SetParent(markersRoot.transform, false);
                    if (waterLayer >= 0) zGo.layer = waterLayer;
                    zone = zGo.AddComponent<WaterZone>();
                }

                float surfY = b.center.y;
                zone.transform.position = new Vector3(b.center.x, surfY, b.center.z);
                zone.Configure(
                    boxCenter: new Vector3(0f, -0.75f, 0f),
                    boxSize: new Vector3(b.size.x + 1.5f, 2.2f, b.size.z + 1.5f),
                    useTransformY: true,
                    explicitSurfaceY: surfY,
                    direction: new Vector2(0.8f, -0.6f),
                    speed: 0.22f,
                    requiredDipDepth: 0.50f,
                    amplitude: 0.008f,
                    frequency: 1.5f);

                WaterSurfaceBinder binder = go.GetComponent<WaterSurfaceBinder>() ?? go.AddComponent<WaterSurfaceBinder>();
                binder.Configure(zone, mr);
                zones.Add(zone);
            }

            return zones;
        }

        private static void PlaceMarkersAndPlayerOnRamkund(Dictionary<string, GameObject> roots, List<WaterZone> zones, int groundLayer, Material waterMat)
        {
            int groundMask = groundLayer >= 0 ? (1 << groundLayer) : ~0;

            // Find Water_Ramkund_LaxmanKund (primary ritual bathing kund) or fallback to first river mesh
            GameObject ramkundWater = GameObject.Find("Water_Ramkund_LaxmanKund") ?? GameObject.Find("Water_GandhiTalav");
            Bounds kundBounds = ramkundWater != null && ramkundWater.TryGetComponent<Renderer>(out Renderer r)
                ? r.bounds
                : new Bounds(Vector3.zero, new Vector3(40f, 0.1f, 30f));

            float waterY = kundBounds.center.y;

            // Sample ground around Water_Ramkund_LaxmanKund to find dry ghat plaza vs actual shoreline & deep wading zone
            Vector3 kundCenter = new Vector3(kundBounds.center.x, waterY, kundBounds.center.z);
            Vector3 dryPlazaPos = FindDryPlazaNear(kundCenter, kundBounds, waterY, groundMask);

            // Walk raycast line from dryPlazaPos to kundCenter to find exact ankle-deep shoreline & chest-deep wading spot!
            Vector3 enterPos = Vector3.Lerp(dryPlazaPos, kundCenter, 0.5f);
            Vector3 dipPos = kundCenter;
            bool foundEnter = false;
            bool foundDip = false;
            int steps = 60;
            for (int s = 0; s <= steps; s++)
            {
                float t = s / (float)steps;
                Vector3 probe = Vector3.Lerp(dryPlazaPos, kundCenter, t);
                if (Physics.Raycast(new Vector3(probe.x, waterY + 10f, probe.z), Vector3.down, out RaycastHit hit, 25f, groundMask))
                {
                    float depth = waterY - hit.point.y;
                    if (!foundEnter && depth >= 0.08f && depth <= 0.45f)
                    {
                        enterPos = hit.point + Vector3.up * 0.05f;
                        foundEnter = true;
                    }
                    if (!foundDip && depth >= 0.60f)
                    {
                        dipPos = hit.point + Vector3.up * 0.05f;
                        foundDip = true;
                        break;
                    }
                }
            }
            if (!foundEnter) enterPos = new Vector3(kundCenter.x, waterY - 0.20f, kundCenter.z - 2.5f);
            if (!foundDip) dipPos = new Vector3(kundCenter.x, waterY - 1.00f, kundCenter.z);

            // Update dryPlazaPos to a dry point ~4m back from enterPos along the approach direction so Pranam/Sankalp/Enter form a clean natural sequence
            Vector3 toWaterDir = (dipPos - dryPlazaPos);
            toWaterDir.y = 0f;
            Vector3 dirNorm = toWaterDir.sqrMagnitude > 0.01f ? toWaterDir.normalized : Vector3.forward;
            Quaternion faceWater = Quaternion.LookRotation(dirNorm, Vector3.up);
            Vector3 stepTopProbe = enterPos - dirNorm * 5.0f;
            if (Physics.Raycast(new Vector3(stepTopProbe.x, waterY + 15f, stepTopProbe.z), Vector3.down, out RaycastHit topHit, 30f, groundMask) &&
                topHit.point.y > waterY + 0.15f &&
                !Physics.CheckCapsule(topHit.point + Vector3.up * 0.45f, topHit.point + Vector3.up * 1.75f, 0.35f, ~groundMask))
            {
                dryPlazaPos = topHit.point + Vector3.up * 0.05f;
            }

            // Position PlayerSpawn & Player rigs
            PlayerSpawnPoint spawn = Object.FindAnyObjectByType<PlayerSpawnPoint>();
            if (spawn != null)
            {
                spawn.transform.SetPositionAndRotation(dryPlazaPos, faceWater);
            }

            FlatPlayerController flatPlayer = Object.FindAnyObjectByType<FlatPlayerController>();
            if (flatPlayer != null)
            {
                flatPlayer.transform.SetPositionAndRotation(dryPlazaPos, faceWater);
            }

#if SNAN_XR && !UNITY_WEBGL
            XRRigController xrRig = Object.FindAnyObjectByType<XRRigController>(FindObjectsInactive.Include);
            if (xrRig != null)
            {
                xrRig.transform.SetPositionAndRotation(dryPlazaPos, faceWater);
            }
#endif

            // Position RitualAnchors along the plaza -> steps -> bathing kund
            SetAnchorPos("RitualAnchor_Pranam", Vector3.Lerp(dryPlazaPos, enterPos, 0.25f), faceWater, groundMask, waterY + 0.4f);
            SetAnchorPos("RitualAnchor_Sankalp", Vector3.Lerp(dryPlazaPos, enterPos, 0.55f), faceWater, groundMask, waterY + 0.3f);
            SetAnchorPos("RitualAnchor_Enter", enterPos, faceWater, -1, enterPos.y);
            SetAnchorPos("RitualAnchor_DipArea", dipPos, faceWater, -1, dipPos.y);
            Vector3 arghyaPos = Vector3.Lerp(enterPos, dipPos, 0.75f);
            SetAnchorPos("RitualAnchor_Arghya", arghyaPos, Quaternion.Euler(0f, 90f, 0f), -1, dipPos.y);
            Vector3 deepdaanPos = enterPos + Vector3.Cross(Vector3.up, dirNorm) * 2.5f;
            SetAnchorPos("RitualAnchor_Deepdaan", deepdaanPos, faceWater, groundMask, enterPos.y);

            // AudioZone over Ramkund
            AmbientZone audioZone = Object.FindAnyObjectByType<AmbientZone>();
            if (audioZone != null)
            {
                audioZone.transform.position = kundCenter;
            }

            // PlayableBounds covering full terrain footprint
            BoundsGuard boundsGuard = Object.FindAnyObjectByType<BoundsGuard>();
            if (boundsGuard != null && roots.TryGetValue("01_TERRAIN", out GameObject tRoot))
            {
                Bounds totalTerrain = new Bounds(Vector3.zero, Vector3.zero);
                Renderer[] tRends = tRoot.GetComponentsInChildren<Renderer>(true);
                for (int i = 0; i < tRends.Length; i++)
                {
                    if (i == 0) totalTerrain = tRends[i].bounds;
                    else totalTerrain.Encapsulate(tRends[i].bounds);
                }
                if (totalTerrain.size.sqrMagnitude > 1f)
                {
                    boundsGuard.transform.position = Vector3.zero;
                    boundsGuard.Configure(totalTerrain.center + new Vector3(0f, 15f, 0f), totalTerrain.size + new Vector3(4f, 60f, 4f), 0.25f);
                }
            }

            // Reposition NPCPath & ProcessionPath onto real ghat walkways
            NpcPathMarker npcMarker = Object.FindAnyObjectByType<NpcPathMarker>();
            if (npcMarker != null && npcMarker.TryGetComponent<SplineContainer>(out SplineContainer npcSpline) && npcSpline.Spline != null)
            {
                npcMarker.transform.position = dryPlazaPos;
                Vector3 right = Vector3.Cross(Vector3.up, dirNorm).normalized;
                npcSpline.Spline.Clear();
                npcSpline.Spline.Add(new BezierKnot(new float3(-right.x * 6f, 0.05f, -right.z * 6f)));
                npcSpline.Spline.Add(new BezierKnot(new float3(0f, 0.05f, 0f)));
                npcSpline.Spline.Add(new BezierKnot(new float3(right.x * 6f, 0.05f, right.z * 6f)));
                npcSpline.Spline.Closed = true;
            }

            ProcessionPathMarker procMarker = Object.FindAnyObjectByType<ProcessionPathMarker>();
            if (procMarker != null && procMarker.TryGetComponent<SplineContainer>(out SplineContainer procSpline) && procSpline.Spline != null)
            {
                Vector3 farBank = kundCenter + dirNorm * (kundBounds.extents.magnitude * 0.8f);
                if (Physics.Raycast(farBank + Vector3.up * 30f, Vector3.down, out RaycastHit hit, 80f, groundMask))
                {
                    farBank.y = hit.point.y + 0.05f;
                }
                procMarker.transform.position = farBank;
                Vector3 right = Vector3.Cross(Vector3.up, dirNorm).normalized;
                procSpline.Spline.Clear();
                procSpline.Spline.Add(new BezierKnot(new float3(-right.x * 10f, 0f, -right.z * 10f)));
                procSpline.Spline.Add(new BezierKnot(new float3(0f, 0f, 0f)));
                procSpline.Spline.Add(new BezierKnot(new float3(right.x * 10f, 0f, right.z * 10f)));
                procSpline.Spline.Closed = false;
            }

            // Wire AtmosphereController to Godavari water renderer
            AtmosphereController atmo = Object.FindAnyObjectByType<AtmosphereController>();
            AtmosphereAnchor atmoAnchor = Object.FindAnyObjectByType<AtmosphereAnchor>();
            Light sun = Object.FindAnyObjectByType<Light>();
            Renderer waterRend = ramkundWater != null ? ramkundWater.GetComponent<Renderer>() : null;
            if (atmo != null)
            {
                atmo.Configure(SnanRitualDataCreator.EnsureAtmosphereProfile(), atmoAnchor, sun, RenderSettings.skybox, waterRend, enableFog: true);
            }
        }

        private static Vector3 FindDryPlazaNear(Vector3 kundCenter, Bounds kundBounds, float waterY, int groundMask)
        {
            // Try Plaza_Ramghat_Main first (directly adjacent to Ramkund!)
            GameObject plaza = GameObject.Find("Plaza_Ramghat_Main") ?? GameObject.Find("Plaza_Ghat_21_-14");
            if (plaza != null && plaza.TryGetComponent<Renderer>(out Renderer pr))
            {
                Vector3 candidate = new Vector3(pr.bounds.center.x, waterY + 25f, pr.bounds.center.z);
                if (Physics.Raycast(candidate, Vector3.down, out RaycastHit hit, 60f, groundMask) && hit.point.y > waterY + 0.4f)
                {
                    return hit.point + Vector3.up * 0.05f;
                }
            }

            // Radial scan around kundBounds to find nearest unobstructed dry ghat plaza
            float baseRadius = Mathf.Max(kundBounds.extents.x, kundBounds.extents.z);
            for (float offset = 2f; offset <= 16f; offset += 3.5f)
            {
                float radius = baseRadius + offset;
                for (int deg = 0; deg < 360; deg += 20)
                {
                    float rad = deg * Mathf.Deg2Rad;
                    Vector3 probe = kundCenter + new Vector3(Mathf.Cos(rad) * radius, 25f, Mathf.Sin(rad) * radius);
                    if (Physics.Raycast(probe, Vector3.down, out RaycastHit hit, 60f, groundMask) &&
                        hit.point.y > waterY + 0.45f && hit.point.y < waterY + 3.0f)
                    {
                        Vector3 candidate = hit.point + Vector3.up * 0.05f;
                        if (!Physics.CheckCapsule(candidate + Vector3.up * 0.4f, candidate + Vector3.up * 1.7f, 0.4f, ~groundMask))
                        {
                            return candidate;
                        }
                    }
                }
            }

            return kundCenter + new Vector3(0f, 1.2f, -(baseRadius + 4f));
        }

        private static void SetAnchorPos(string name, Vector3 pos, Quaternion rot, int groundMask, float fallbackY)
        {
            GameObject go = GameObject.Find(name);
            if (go == null) return;
            if (groundMask != -1 && Physics.Raycast(new Vector3(pos.x, pos.y + 15f, pos.z), Vector3.down, out RaycastHit hit, 40f, groundMask))
            {
                pos.y = hit.point.y + 0.05f;
            }
            else
            {
                pos.y = fallbackY;
            }
            go.transform.SetPositionAndRotation(pos, rot);
        }

        private static void AddSceneToBuildSettings(string scenePath)
        {
            List<EditorBuildSettingsScene> scenes = new List<EditorBuildSettingsScene>(EditorBuildSettings.scenes);
            for (int i = 0; i < scenes.Count; i++)
            {
                if (scenes[i].path == scenePath)
                {
                    scenes[i].enabled = true;
                    EditorBuildSettings.scenes = scenes.ToArray();
                    return;
                }
            }
            scenes.Add(new EditorBuildSettingsScene(scenePath, true));
            EditorBuildSettings.scenes = scenes.ToArray();
        }
    }
}
