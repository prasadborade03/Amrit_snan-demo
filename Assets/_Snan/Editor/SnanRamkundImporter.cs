using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

namespace Snan.Editor
{
    /// <summary>
    /// Configures FBX import settings for the Godavari Ghat / Ramkund environment,
    /// extracts independent editable Materials and Textures into <c>Assets/_Snan/Art/Environment/</c>,
    /// and configures URP Lit Alpha Clipping on foliage materials plus the <c>Snan/Water</c> river material.
    /// </summary>
    public static class SnanRamkundImporter
    {
        private const string LogPrefix = "[SnanRamkundImporter] ";
        public const string EnvRootDir = "Assets/_Snan/Art/Environment";
        public const string ModelsDir = EnvRootDir + "/Models";
        public const string MaterialsDir = EnvRootDir + "/Materials";
        public const string TexturesDir = EnvRootDir + "/Textures";
        public const string GodavariWaterMatPath = MaterialsDir + "/Snan_GodavariWater.mat";

        public static readonly string[] ModelNames =
        {
            "01_TERRAIN",
            "02_RIVER",
            "03_GHATS",
            "04_TEMPLES_PRESERVED",
            "05_RESIDENTIAL_BUILDINGS",
            "06_COMMERCIAL_BUILDINGS",
            "07_ROADS_AND_PATHWAYS",
            "08_VEGETATION",
            "10_STREET_PROPS"
        };

        private static readonly HashSet<string> AlphaClipMaterialNames = new HashSet<string>(System.StringComparer.OrdinalIgnoreCase)
        {
            "tree_small_02_leaves",
            "shrub_02",
            "wild_rooibos_bush_leaves",
            "flower_ursinia",
            "grass_bermuda_01"
        };

        [MenuItem("Snan/Setup/Import Ramkund FBXs & Extract Materials", priority = 144)]
        public static void ImportAllEnvironmentAssets()
        {
            Directory.CreateDirectory(ModelsDir);
            Directory.CreateDirectory(MaterialsDir);
            Directory.CreateDirectory(TexturesDir);
            AssetDatabase.Refresh();

            // 1. Configure FBX importers & extract textures/materials into editable project assets
            for (int i = 0; i < ModelNames.Length; i++)
            {
                string fbxPath = ModelsDir + "/" + ModelNames[i] + ".fbx";
                if (!File.Exists(fbxPath))
                {
                    Debug.LogWarning(LogPrefix + "Missing FBX at " + fbxPath);
                    continue;
                }

                ModelImporter importer = AssetImporter.GetAtPath(fbxPath) as ModelImporter;
                if (importer == null) continue;

                importer.globalScale = 1f;
                importer.useFileScale = true;
                importer.importNormals = ModelImporterNormals.Import;
                importer.importBlendShapes = false;
                importer.importCameras = false;
                importer.importLights = false;
                importer.addCollider = false;
                importer.materialImportMode = ModelImporterMaterialImportMode.ImportViaMaterialDescription;
                importer.materialLocation = ModelImporterMaterialLocation.External;
                importer.materialName = ModelImporterMaterialName.BasedOnMaterialName;
                importer.materialSearch = ModelImporterMaterialSearch.Everywhere;
                importer.SaveAndReimport();

                importer.ExtractTextures(TexturesDir);

                Object[] subAssets = AssetDatabase.LoadAllAssetsAtPath(fbxPath);
                bool remapped = false;
                for (int j = 0; j < subAssets.Length; j++)
                {
                    if (subAssets[j] is Material embeddedMat)
                    {
                        string safeName = SanitizeFileName(embeddedMat.name);
                        string targetMatPath = MaterialsDir + "/" + safeName + ".mat";
                        Material externalMat = AssetDatabase.LoadAssetAtPath<Material>(targetMatPath);
                        if (externalMat == null)
                        {
                            string err = AssetDatabase.ExtractAsset(embeddedMat, targetMatPath);
                            if (string.IsNullOrEmpty(err))
                            {
                                AssetDatabase.WriteImportSettingsIfDirty(fbxPath);
                                externalMat = AssetDatabase.LoadAssetAtPath<Material>(targetMatPath);
                            }
                            else
                            {
                                Debug.LogWarning(LogPrefix + "ExtractAsset note for " + safeName + ": " + err);
                            }
                        }

                        if (externalMat != null)
                        {
                            importer.AddRemap(new AssetImporter.SourceAssetIdentifier(typeof(Material), embeddedMat.name), externalMat);
                            remapped = true;
                        }
                    }
                }

                if (remapped)
                {
                    importer.SaveAndReimport();
                }
            }

            AssetDatabase.Refresh();
            ConfigureExtractedMaterials();
            EnsureGodavariWaterMaterial();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Imported FBXs, extracted editable materials/textures, and configured URP foliage & water.");
        }

        private static void ConfigureExtractedMaterials()
        {
            string modelsMaterialsDir = ModelsDir + "/Materials";
            List<string> searchDirs = new List<string>();
            if (Directory.Exists(MaterialsDir)) searchDirs.Add(MaterialsDir);
            if (Directory.Exists(modelsMaterialsDir)) searchDirs.Add(modelsMaterialsDir);

            string[] matGuids = AssetDatabase.FindAssets("t:Material", searchDirs.ToArray());
            Shader urpLit = Shader.Find("Universal Render Pipeline/Lit");
            int configuredCount = 0;

            for (int i = 0; i < matGuids.Length; i++)
            {
                string path = AssetDatabase.GUIDToAssetPath(matGuids[i]);
                if (path == GodavariWaterMatPath) continue;

                Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
                if (mat == null) continue;
                configuredCount++;

                if (urpLit != null && mat.shader != urpLit && !mat.shader.name.Contains("Snan/"))
                {
                    Texture mainTex = mat.HasProperty("_BaseMap") ? mat.GetTexture("_BaseMap") : (mat.HasProperty("_MainTex") ? mat.GetTexture("_MainTex") : null);
                    Color baseCol = mat.HasProperty("_BaseColor") ? mat.GetColor("_BaseColor") : (mat.HasProperty("_Color") ? mat.GetColor("_Color") : Color.white);
                    mat.shader = urpLit;
                    if (mainTex != null) mat.SetTexture("_BaseMap", mainTex);
                    mat.SetColor("_BaseColor", baseCol);
                }

                // Fallback texture binding if embedded extraction left _BaseMap unset
                if (mat.HasProperty("_BaseMap") && mat.GetTexture("_BaseMap") == null)
                {
                    Texture2D fallbackTex = FindTextureForMaterial(mat.name);
                    if (fallbackTex != null)
                    {
                        mat.SetTexture("_BaseMap", fallbackTex);
                        mat.SetColor("_BaseColor", Color.white);
                    }
                }

                if (AlphaClipMaterialNames.Contains(mat.name))
                {
                    mat.SetFloat("_AlphaClip", 1f);
                    mat.SetFloat("_Cutoff", 0.38f);
                    mat.SetFloat("_Cull", 0f); // Double-sided leaves
                    mat.EnableKeyword("_ALPHATEST_ON");
                    mat.SetOverrideTag("RenderType", "TransparentCutout");
                    mat.renderQueue = (int)RenderQueue.AlphaTest;
                }

                mat.enableInstancing = true;
                EditorUtility.SetDirty(mat);
            }
            Debug.Log(LogPrefix + $"Configured {configuredCount} extracted materials (URP Lit + AlphaClip foliage).");
        }

        private static Texture2D FindTextureForMaterial(string matName)
        {
            string[] candidates =
            {
                $"{TexturesDir}/T_{matName}_Diff.jpg",
                $"{TexturesDir}/T_{matName}_Diff.png",
                $"{TexturesDir}/T_{matName}.jpg",
                $"{TexturesDir}/T_{matName}.png"
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                Texture2D tex = AssetDatabase.LoadAssetAtPath<Texture2D>(candidates[i]);
                if (tex != null) return tex;
            }
            if (matName.Contains("Ghat_Sandstone_Plaza")) return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/T_Ghat_WarmSandstone_Diff.jpg");
            if (matName.Contains("Ghat_Basalt_Steps") || matName.Contains("Bridge_WeatheredMasonry")) return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/T_Ghat_Steps_Basalt_Diff.jpg");
            if (matName.Contains("Ghat_WetWaterline")) return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/T_Ghat_WetWaterline_Diff.jpg");
            if (matName.Contains("Terrain_UrbanStone")) return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/T_Urban_StonePaving_Diff.jpg");
            if (matName.Contains("Terrain_RiverGrass")) return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/T_Terrain_NaturalGrass_Diff.jpg");
            if (matName.Contains("Road_DustyAsphalt")) return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/T_Road_DustyAsphalt_Diff.jpg");
            if (matName.Contains("Boat_AgedWood")) return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/T_Boat_Wood_Diff.jpg");
            if (matName.Contains("tree_small_02_leaves")) return AssetDatabase.LoadAssetAtPath<Texture2D>($"{TexturesDir}/T_Tree_Nashik_Leaf_Diff.png");
            return null;
        }

        public static Material EnsureGodavariWaterMaterial()
        {
            Shader waterShader = Shader.Find("Snan/Water");
            if (waterShader == null)
            {
                Debug.LogWarning(LogPrefix + "Shader 'Snan/Water' not found.");
                return AssetDatabase.LoadAssetAtPath<Material>("Assets/_Snan/Shaders/Materials/Snan_Water.mat");
            }

            Material mat = AssetDatabase.LoadAssetAtPath<Material>(GodavariWaterMatPath);
            Material template = AssetDatabase.LoadAssetAtPath<Material>("Assets/_Snan/Shaders/Materials/Snan_Water.mat");
            if (mat == null)
            {
                mat = template != null ? new Material(template) : new Material(waterShader);
                AssetDatabase.CreateAsset(mat, GodavariWaterMatPath);
            }
            else if (mat.shader != waterShader)
            {
                mat.shader = waterShader;
            }

            if (template != null)
            {
                if (template.HasProperty("_NormalMapA")) mat.SetTexture("_NormalMapA", template.GetTexture("_NormalMapA"));
                if (template.HasProperty("_NormalMapB")) mat.SetTexture("_NormalMapB", template.GetTexture("_NormalMapB"));
            }

            // Natural olive-greenish-brown Godavari river palette matching reference photo
            mat.SetColor("_ShallowColor", new Color(0.24f, 0.30f, 0.21f, 0.78f));
            mat.SetColor("_DeepColor", new Color(0.11f, 0.16f, 0.10f, 0.92f));
            mat.SetColor("_UndersideColor", new Color(0.14f, 0.22f, 0.15f, 0.70f));
            mat.SetFloat("_NormalScale", 0.20f);
            mat.SetFloat("_NormalStrength", 0.42f);
            mat.SetFloat("_WaveAmp", 0.008f);
            mat.SetFloat("_WaveFreq", 1.5f);
            mat.SetFloat("_FoamStrength", 0.45f);
            mat.enableInstancing = true;
            EditorUtility.SetDirty(mat);
            return mat;
        }

        private static string SanitizeFileName(string name)
        {
            char[] invalid = Path.GetInvalidFileNameChars();
            for (int i = 0; i < invalid.Length; i++)
            {
                name = name.Replace(invalid[i], '_');
            }
            return name.Trim();
        }
    }
}
