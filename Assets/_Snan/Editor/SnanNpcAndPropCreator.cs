using System.IO;
using Snan.NPC;
using Snan.Water;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Snan.Editor
{
    /// <summary>
    /// Creates placeholder NPC and prop prefabs under <c>Assets/_Snan/Prefabs/NPC/</c>
    /// and <c>Assets/_Snan/Prefabs/Props/</c> (`Snan > Setup > Create NPC & Prop Prefabs`)
    /// so Phase 10 systems run out-of-the-box and human artists can swap models without code changes.
    /// </summary>
    public static class SnanNpcAndPropCreator
    {
        private const string LogPrefix = "[SnanNpcAndProps] ";
        public const string NpcPrefabsDir = "Assets/_Snan/Prefabs/NPC";
        public const string PropsPrefabsDir = "Assets/_Snan/Prefabs/Props";
        public const string MaterialsDir = "Assets/_Snan/Data/Themes";

        public const string CapsuleBatherPrefabPath = NpcPrefabsDir + "/CapsuleBather.prefab";
        public const string ProcessionGroupPrefabPath = NpcPrefabsDir + "/ProcessionGroupPlaceholder.prefab";
        public const string FloatingDiyaPrefabPath = PropsPrefabsDir + "/FloatingDiya.prefab";

        /// <summary>
        /// Creates or updates <c>CapsuleBather.prefab</c>, <c>ProcessionGroupPlaceholder.prefab</c>,
        /// and <c>FloatingDiya.prefab</c> idempotently.
        /// </summary>
        [MenuItem("Snan/Setup/Create NPC & Prop Prefabs", priority = 138)]
        public static void CreateAllNpcAndPropPrefabs()
        {
            Directory.CreateDirectory(NpcPrefabsDir);
            Directory.CreateDirectory(PropsPrefabsDir);
            Directory.CreateDirectory(MaterialsDir);

            CreateCapsuleBatherPrefab();
            CreateProcessionGroupPrefab();
            CreateFloatingDiyaPrefab();

            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Created/updated CapsuleBather, ProcessionGroupPlaceholder, and FloatingDiya prefabs.");
        }

        private static void CreateCapsuleBatherPrefab()
        {
            int npcLayer = LayerMask.NameToLayer("NPC");
            Material robeMat = EnsureLitMaterial("Placeholder_BatherRobe_Mat", new Color(0.85f, 0.56f, 0.25f, 1f));
            Material headMat = EnsureLitMaterial("Placeholder_BatherHead_Mat", new Color(0.92f, 0.85f, 0.76f, 1f));

            GameObject root = new GameObject("CapsuleBather");
            try
            {
                if (npcLayer >= 0) root.layer = npcLayer;

                GameObject visual = new GameObject("Visual");
                visual.transform.SetParent(root.transform, false);
                if (npcLayer >= 0) visual.layer = npcLayer;

                GameObject body = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                body.name = "BodyCapsule";
                body.transform.SetParent(visual.transform, false);
                body.transform.localPosition = new Vector3(0f, 0.85f, 0f);
                body.transform.localScale = new Vector3(0.45f, 0.85f, 0.45f);
                if (npcLayer >= 0) body.layer = npcLayer;
                RemoveCollider(body);
                ApplyMaterial(body, robeMat);

                GameObject head = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                head.name = "HeadHint";
                head.transform.SetParent(visual.transform, false);
                head.transform.localPosition = new Vector3(0f, 1.68f, 0.08f);
                head.transform.localScale = new Vector3(0.28f, 0.28f, 0.28f);
                if (npcLayer >= 0) head.layer = npcLayer;
                RemoveCollider(head);
                ApplyMaterial(head, headMat);

                SplineFollower follower = root.AddComponent<SplineFollower>();
                follower.Configure(null, moveSpeed: 1.15f, mode: SplineLoopMode.Loop, offset01: 0f, align: true, ease: false, autoPlay: false);

                AmbientBather bather = root.AddComponent<AmbientBather>();
                bather.Configure(
                    idleSec: 3.5f,
                    praySec: 2.5f,
                    dipSec: 2.0f,
                    waitForConch: false,
                    anim: null,
                    visual: visual.transform,
                    follower: follower);

                PrefabUtility.SaveAsPrefabAsset(root, CapsuleBatherPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void CreateProcessionGroupPrefab()
        {
            int npcLayer = LayerMask.NameToLayer("NPC");
            Material leaderMat = EnsureLitMaterial("Placeholder_ProcessionLeader_Mat", new Color(0.92f, 0.43f, 0.14f, 1f));
            Material companionMat = EnsureLitMaterial("Placeholder_ProcessionMember_Mat", new Color(0.93f, 0.77f, 0.55f, 1f));
            Material bannerMat = EnsureLitMaterial("Placeholder_ProcessionBanner_Mat", new Color(0.76f, 0.18f, 0.18f, 1f));

            GameObject root = new GameObject("ProcessionGroupPlaceholder");
            try
            {
                if (npcLayer >= 0) root.layer = npcLayer;

                Vector3[] offsets =
                {
                    new Vector3(0f, 0.9f, 0.55f),
                    new Vector3(-0.55f, 0.85f, -0.35f),
                    new Vector3(0.55f, 0.85f, -0.35f)
                };

                for (int i = 0; i < offsets.Length; i++)
                {
                    GameObject cap = GameObject.CreatePrimitive(PrimitiveType.Capsule);
                    cap.name = i == 0 ? "AkharaLeadCapsule" : "AkharaMemberCapsule_" + i;
                    cap.transform.SetParent(root.transform, false);
                    cap.transform.localPosition = offsets[i];
                    cap.transform.localScale = i == 0 ? new Vector3(0.48f, 0.92f, 0.48f) : new Vector3(0.44f, 0.86f, 0.44f);
                    if (npcLayer >= 0) cap.layer = npcLayer;
                    RemoveCollider(cap);
                    ApplyMaterial(cap, i == 0 ? leaderMat : companionMat);
                }

                // Simple saffron dhwaja / standard silhouette above leader
                GameObject pole = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                pole.name = "DhwajaPole";
                pole.transform.SetParent(root.transform, false);
                pole.transform.localPosition = new Vector3(0.28f, 1.55f, 0.55f);
                pole.transform.localScale = new Vector3(0.04f, 0.95f, 0.04f);
                if (npcLayer >= 0) pole.layer = npcLayer;
                RemoveCollider(pole);
                ApplyMaterial(pole, companionMat);

                GameObject flag = GameObject.CreatePrimitive(PrimitiveType.Cube);
                flag.name = "DhwajaFlag";
                flag.transform.SetParent(root.transform, false);
                flag.transform.localPosition = new Vector3(0.28f, 2.35f, 0.35f);
                flag.transform.localScale = new Vector3(0.04f, 0.35f, 0.45f);
                if (npcLayer >= 0) flag.layer = npcLayer;
                RemoveCollider(flag);
                ApplyMaterial(flag, bannerMat);

                SplineFollower follower = root.AddComponent<SplineFollower>();
                follower.Configure(null, moveSpeed: 1.4f, mode: SplineLoopMode.Once, offset01: 0f, align: true, ease: false, autoPlay: false);

                PrefabUtility.SaveAsPrefabAsset(root, ProcessionGroupPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static void CreateFloatingDiyaPrefab()
        {
            Material bowlMat = EnsureLitMaterial("Placeholder_DiyaBowl_Mat", new Color(0.58f, 0.25f, 0.14f, 1f));
            Material oilMat = EnsureLitMaterial("Placeholder_DiyaOil_Mat", new Color(0.86f, 0.68f, 0.24f, 1f));
            Material flameMat = EnsureFlameMaterial("Placeholder_DiyaFlame_Mat", new Color(1.0f, 0.72f, 0.22f, 1f));

            GameObject root = new GameObject("FloatingDiya");
            try
            {
                GameObject bowl = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                bowl.name = "DiyaBowl";
                bowl.transform.SetParent(root.transform, false);
                bowl.transform.localPosition = Vector3.zero;
                bowl.transform.localScale = new Vector3(0.24f, 0.032f, 0.24f);
                RemoveCollider(bowl);
                ApplyMaterial(bowl, bowlMat);

                GameObject oil = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
                oil.name = "DiyaGhee";
                oil.transform.SetParent(root.transform, false);
                oil.transform.localPosition = new Vector3(0f, 0.022f, 0f);
                oil.transform.localScale = new Vector3(0.18f, 0.012f, 0.18f);
                RemoveCollider(oil);
                ApplyMaterial(oil, oilMat);

                GameObject flame = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                flame.name = "DiyaFlame";
                flame.transform.SetParent(root.transform, false);
                flame.transform.localPosition = new Vector3(0f, 0.068f, 0f);
                flame.transform.localScale = new Vector3(0.048f, 0.088f, 0.048f);
                RemoveCollider(flame);
                ApplyMaterial(flame, flameMat);
                MeshRenderer flameMr = flame.GetComponent<MeshRenderer>();
                if (flameMr != null)
                {
                    flameMr.shadowCastingMode = ShadowCastingMode.Off;
                    flameMr.receiveShadows = false;
                }

                GameObject lightGo = new GameObject("FlameLight");
                lightGo.transform.SetParent(root.transform, false);
                lightGo.transform.localPosition = new Vector3(0f, 0.13f, 0f);
                Light flameLight = lightGo.AddComponent<Light>();
                flameLight.type = LightType.Point;
                flameLight.range = 2.6f;
                flameLight.intensity = 1.4f;
                flameLight.color = new Color(1.0f, 0.68f, 0.25f, 1f);
                flameLight.shadows = LightShadows.None;

                FloatingOffering offering = root.AddComponent<FloatingOffering>();
                offering.Configure(flameLight, intensity: 1.4f, flickerAmp: 0.32f, waveFrequency: 2.2f, waveAmplitude: 0.015f, lifetime: 45f);

                PrefabUtility.SaveAsPrefabAsset(root, FloatingDiyaPrefabPath);
            }
            finally
            {
                Object.DestroyImmediate(root);
            }
        }

        private static Material EnsureLitMaterial(string matName, Color color)
        {
            string path = MaterialsDir + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.color = color;
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.color = color;
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static Material EnsureFlameMaterial(string matName, Color color)
        {
            string path = MaterialsDir + "/" + matName + ".mat";
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                Shader shader = Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color") ?? Shader.Find("Standard");
                mat = new Material(shader);
                mat.color = color;
                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", color);
                }
                AssetDatabase.CreateAsset(mat, path);
            }
            else
            {
                mat.color = color;
                if (mat.HasProperty("_BaseColor"))
                {
                    mat.SetColor("_BaseColor", color);
                }
                EditorUtility.SetDirty(mat);
            }

            return mat;
        }

        private static void RemoveCollider(GameObject go)
        {
            Collider col = go.GetComponent<Collider>();
            if (col != null)
            {
                Object.DestroyImmediate(col);
            }
        }

        private static void ApplyMaterial(GameObject go, Material mat)
        {
            if (mat == null) return;
            MeshRenderer mr = go.GetComponent<MeshRenderer>();
            if (mr != null)
            {
                mr.sharedMaterial = mat;
            }
        }
    }
}
