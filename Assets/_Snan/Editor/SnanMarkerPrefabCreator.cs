using System.IO;
using Snan.Atmosphere;
using Snan.Audio;
using Snan.Interaction;
using Snan.NPC;
using Snan.Ritual;
using Snan.Water;
using Unity.Mathematics;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Splines;

namespace Snan.Editor
{
    /// <summary>
    /// Creates all 14 Environment Integration Contract marker prefabs under <c>Assets/_Snan/Prefabs/Markers/</c>
    /// (`Snan > Setup > Create Marker Prefabs`).
    /// </summary>
    public static class SnanMarkerPrefabCreator
    {
        private const string LogPrefix = "[SnanMarkers] ";
        public const string MarkersDir = "Assets/_Snan/Prefabs/Markers";

        /// <summary>
        /// Generates all 14 marker prefabs idempotently.
        /// </summary>
        [MenuItem("Snan/Setup/Create Marker Prefabs", priority = 137)]
        public static void CreateAllMarkerPrefabs()
        {
            Directory.CreateDirectory(MarkersDir);
            SnanWaterTextureGenerator.GenerateWaterTexturesAndMaterials();
            SnanNpcAndPropCreator.CreateAllNpcAndPropPrefabs();

            int waterLayer = LayerMask.NameToLayer("Water");
            int interactableLayer = LayerMask.NameToLayer("Interactable");

            // 1. PlayerSpawn
            SaveMarker("PlayerSpawn", go => go.AddComponent<PlayerSpawnPoint>());

            // 2. WaterSurface
            Material waterMat = AssetDatabase.LoadAssetAtPath<Material>(SnanWaterTextureGenerator.WaterMatPath);
            Mesh waterMesh = SnanUiBuilder.EnsureWaterSurfaceMesh();
            SaveMarker("WaterSurface", go =>
            {
                if (waterLayer >= 0) go.layer = waterLayer;
                MeshFilter mf = go.AddComponent<MeshFilter>();
                mf.sharedMesh = waterMesh;
                MeshRenderer mr = go.AddComponent<MeshRenderer>();
                mr.shadowCastingMode = ShadowCastingMode.Off;
                if (waterMat != null) mr.sharedMaterial = waterMat;
                go.AddComponent<WaterSurfaceBinder>();
            });

            // 3. WaterZone
            SaveMarker("WaterZone", go =>
            {
                if (waterLayer >= 0) go.layer = waterLayer;
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                WaterZone wz = go.AddComponent<WaterZone>();
                wz.Configure(new Vector3(0f, -0.6f, 0f), new Vector3(20f, 1.5f, 16f), true, 0f, new Vector2(1f, 0f), 0.25f, 0.5f);
            });

            // 4..9 Ritual Anchors
            SaveSphereAnchor("RitualAnchor_Pranam", "pranam", "prompt.pranam", 0f, 1.8f, false, interactableLayer);
            SaveSphereAnchor("RitualAnchor_Sankalp", "sankalp", "prompt.sankalp", 2.0f, 1.8f, false, interactableLayer);
            SaveBoxAnchor("RitualAnchor_Enter", "enter", "step.enter.title", 0f, new Vector3(12f, 2.2f, 2.5f), interactableLayer);
            SaveBoxAnchor("RitualAnchor_DipArea", "dip", "prompt.touch_water", 1.5f, new Vector3(12f, 2.2f, 6.0f), interactableLayer);

            SaveMarker("RitualAnchor_Arghya", go =>
            {
                if (interactableLayer >= 0) go.layer = interactableLayer;
                SphereCollider sc = go.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 2.0f;
                RitualAnchor anchor = go.AddComponent<RitualAnchor>();
                anchor.Configure("arghya", "prompt.arghya", 2.0f, 2.0f, false, AnchorFacingMode.MatchAnchorForward, 35.0f);
                ArghyaStep step = go.AddComponent<ArghyaStep>();
                step.Configure(anchor, 35.0f);
            });

            FloatingOffering diyaPrefab = AssetDatabase.LoadAssetAtPath<FloatingOffering>(SnanNpcAndPropCreator.FloatingDiyaPrefabPath);
            SaveMarker("RitualAnchor_Deepdaan", go =>
            {
                if (interactableLayer >= 0) go.layer = interactableLayer;
                SphereCollider sc = go.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = 2.0f;
                RitualAnchor anchor = go.AddComponent<RitualAnchor>();
                anchor.Configure("deepdaan", "prompt.deepdaan", 0f, 2.0f, false);
                DeepdaanStep deepdaan = go.AddComponent<DeepdaanStep>();
                deepdaan.Configure(anchor, prefab: diyaPrefab);
            });

            // 10. AudioZone
            SaveMarker("AudioZone", go =>
            {
                AmbientZone az = go.AddComponent<AmbientZone>();
                az.Configure(6f, 22f, 0);
            });

            // 11. NPCPath
            SaveMarker("NPCPath", go =>
            {
                SplineContainer sc = go.AddComponent<SplineContainer>();
                SeedDefaultSpline(sc, 10f);
                NpcPathMarker marker = go.AddComponent<NpcPathMarker>();
                marker.Configure(1.15f, true);
            });

            // 12. ProcessionPath
            GameObject processionGroupPrefab = AssetDatabase.LoadAssetAtPath<GameObject>(SnanNpcAndPropCreator.ProcessionGroupPrefabPath);
            AudioClip conchClip = AssetDatabase.LoadAssetAtPath<AudioClip>("Assets/_Snan/Audio/SFX/Conch_Placeholder.wav");
            SaveMarker("ProcessionPath", go =>
            {
                SplineContainer sc = go.AddComponent<SplineContainer>();
                SeedDefaultSpline(sc, 18f);
                GameObject[] prefabs = processionGroupPrefab != null ? new[] { processionGroupPrefab } : System.Array.Empty<GameObject>();
                ProcessionPathMarker marker = go.AddComponent<ProcessionPathMarker>();
                marker.Configure(1.5f, prefabs);

                AudioSource loopAudio = go.AddComponent<AudioSource>();
                loopAudio.playOnAwake = false;
                loopAudio.loop = true;
                loopAudio.spatialBlend = 0.65f;

                ProcessionDirector director = go.AddComponent<ProcessionDirector>();
                director.Configure(
                    path: sc,
                    prefabs: prefabs,
                    count: 3,
                    spacingMeters: 3.5f,
                    marchSpeed: 1.5f,
                    audioSource: loopAudio,
                    loopClip: null,
                    conchFallbackClip: conchClip,
                    startAutomatically: true,
                    poolOnComplete: true);
            });

            // 13. SunDirection
            SaveMarker("SunDirection", go =>
            {
                go.AddComponent<AtmosphereAnchor>();
            });

            // 14. PlayableBounds
            SaveMarker("PlayableBounds", go =>
            {
                BoxCollider box = go.AddComponent<BoxCollider>();
                box.isTrigger = true;
                BoundsGuard bg = go.AddComponent<BoundsGuard>();
                bg.Configure(new Vector3(0f, 1.5f, 4f), new Vector3(24f, 6f, 32f), 0.25f);
            });

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Created all 14 marker prefabs in " + MarkersDir + ".");
        }

        private static void SaveSphereAnchor(string prefabName, string anchorId, string promptKey, float holdSec, float radius, bool mustBeInside, int layer)
        {
            SaveMarker(prefabName, go =>
            {
                if (layer >= 0) go.layer = layer;
                SphereCollider sc = go.AddComponent<SphereCollider>();
                sc.isTrigger = true;
                sc.radius = radius;
                RitualAnchor anchor = go.AddComponent<RitualAnchor>();
                anchor.Configure(anchorId, promptKey, holdSec, radius, mustBeInside);
            });
        }

        private static void SaveBoxAnchor(string prefabName, string anchorId, string promptKey, float holdSec, Vector3 size, int layer)
        {
            SaveMarker(prefabName, go =>
            {
                if (layer >= 0) go.layer = layer;
                BoxCollider bc = go.AddComponent<BoxCollider>();
                bc.isTrigger = true;
                bc.size = size;
                RitualAnchor anchor = go.AddComponent<RitualAnchor>();
                anchor.Configure(anchorId, promptKey, holdSec, 0f, mustBeInside: false);
            });
        }

        private static void SaveMarker(string prefabName, System.Action<GameObject> setup)
        {
            GameObject go = new GameObject(prefabName);
            try
            {
                setup?.Invoke(go);
                string path = MarkersDir + "/" + prefabName + ".prefab";
                PrefabUtility.SaveAsPrefabAsset(go, path);
            }
            finally
            {
                Object.DestroyImmediate(go);
            }
        }

        private static void SeedDefaultSpline(SplineContainer container, float length)
        {
            if (container == null || container.Spline == null)
            {
                return;
            }

            Spline spline = container.Spline;
            spline.Clear();
            spline.Add(new BezierKnot(new float3(-length * 0.5f, 0f, 0f)));
            spline.Add(new BezierKnot(new float3(0f, 0f, 1.5f)));
            spline.Add(new BezierKnot(new float3(length * 0.5f, 0f, 0f)));
        }
    }
}
