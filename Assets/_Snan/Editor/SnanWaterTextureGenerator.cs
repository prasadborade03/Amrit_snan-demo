using System.IO;
using UnityEditor;
using UnityEngine;

namespace Snan.Editor
{
    /// <summary>
    /// Generates seamless tileable water normal maps, radial ripple ring texture, and lens droplet texture
    /// under <c>Assets/_Snan/Shaders/Textures/</c> plus ready-to-use URP materials in <c>Assets/_Snan/Shaders/Materials/</c>.
    /// </summary>
    public static class SnanWaterTextureGenerator
    {
        private const string LogPrefix = "[SnanWaterGen] ";
        private const string TexDir = "Assets/_Snan/Shaders/Textures";
        private const string MatDir = "Assets/_Snan/Shaders/Materials";

        /// <summary>Path to generated WaterNormal_A texture.</summary>
        public const string NormalAPath = TexDir + "/WaterNormal_A.png";
        /// <summary>Path to generated WaterNormal_B texture.</summary>
        public const string NormalBPath = TexDir + "/WaterNormal_B.png";
        /// <summary>Path to generated WaterRippleRing texture.</summary>
        public const string RippleTexPath = TexDir + "/WaterRippleRing.png";
        /// <summary>Path to generated LensDroplets texture.</summary>
        public const string DropletsTexPath = TexDir + "/LensDroplets.png";

        /// <summary>Path to generated Snan_Water material.</summary>
        public const string WaterMatPath = MatDir + "/Snan_Water.mat";
        /// <summary>Path to generated Snan_Ripple material.</summary>
        public const string RippleMatPath = MatDir + "/Snan_Ripple.mat";
        /// <summary>Path to generated Snan_Droplets material.</summary>
        public const string DropletsMatPath = MatDir + "/Snan_Droplets.mat";
        /// <summary>Path to generated Snan_UI_Ornament material.</summary>
        public const string OrnamentMatPath = MatDir + "/Snan_UI_Ornament.mat";

        /// <summary>
        /// Generates all procedural water textures and creates/updates the water, ripple, droplet, and UI ornament materials.
        /// </summary>
        [MenuItem("Snan/Generate/Water Textures", priority = 205)]
        public static void GenerateWaterTexturesAndMaterials()
        {
            Directory.CreateDirectory(TexDir);
            Directory.CreateDirectory(MatDir);

            GenerateTileableNormalMap(NormalAPath, 256, freqA: 4, freqB: 8, seed: 17, strength: 2.8f);
            GenerateTileableNormalMap(NormalBPath, 256, freqA: 6, freqB: 12, seed: 53, strength: 2.4f);
            GenerateRippleTexture(RippleTexPath, 128);
            GenerateDropletsTexture(DropletsTexPath, 256);

            AssetDatabase.Refresh();

            ConfigureNormalImporter(NormalAPath);
            ConfigureNormalImporter(NormalBPath);
            ConfigureAlphaImporter(RippleTexPath, TextureWrapMode.Clamp);
            ConfigureAlphaImporter(DropletsTexPath, TextureWrapMode.Clamp);

            EnsureWaterMaterials();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Generated water textures and materials in Assets/_Snan/Shaders/.");
        }

        private static void EnsureWaterMaterials()
        {
            Texture2D normA = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalAPath);
            Texture2D normB = AssetDatabase.LoadAssetAtPath<Texture2D>(NormalBPath);
            Texture2D rippleTex = AssetDatabase.LoadAssetAtPath<Texture2D>(RippleTexPath);
            Texture2D dropletTex = AssetDatabase.LoadAssetAtPath<Texture2D>(DropletsTexPath);

            Shader waterShader = Shader.Find("Snan/Water");
            if (waterShader != null)
            {
                Material mat = LoadOrCreateMaterial(WaterMatPath, waterShader);
                mat.SetTexture("_NormalMapA", normA);
                mat.SetTexture("_NormalMapB", normB);
                mat.SetColor("_ShallowColor", new Color(0.184f, 0.435f, 0.451f, 0.72f));
                mat.SetColor("_DeepColor", new Color(0.067f, 0.235f, 0.278f, 0.90f));
                mat.SetColor("_UndersideColor", new Color(0.10f, 0.34f, 0.38f, 0.65f));
                EditorUtility.SetDirty(mat);
            }

            Shader rippleShader = Shader.Find("Snan/Ripple");
            if (rippleShader != null)
            {
                Material mat = LoadOrCreateMaterial(RippleMatPath, rippleShader);
                mat.SetTexture("_MainTex", rippleTex);
                mat.SetColor("_Color", new Color(0.95f, 0.98f, 1.0f, 0.75f));
                EditorUtility.SetDirty(mat);
            }

            Shader dropletShader = Shader.Find("Snan/Droplets");
            if (dropletShader != null)
            {
                Material mat = LoadOrCreateMaterial(DropletsMatPath, dropletShader);
                mat.SetTexture("_MainTex", dropletTex);
                mat.SetColor("_Color", new Color(0.90f, 0.97f, 1.0f, 0.0f));
                EditorUtility.SetDirty(mat);
            }

            Shader ornamentShader = Shader.Find("Snan/UIOrnament");
            if (ornamentShader != null)
            {
                Material mat = LoadOrCreateMaterial(OrnamentMatPath, ornamentShader);
                mat.SetColor("_Color", new Color(1.0f, 1.0f, 1.0f, 0.85f));
                mat.SetFloat("_RotationSpeed", 0.18f);
                EditorUtility.SetDirty(mat);
            }
        }

        private static Material LoadOrCreateMaterial(string path, Shader shader)
        {
            Material mat = AssetDatabase.LoadAssetAtPath<Material>(path);
            if (mat == null)
            {
                mat = new Material(shader);
                AssetDatabase.CreateAsset(mat, path);
            }
            else if (mat.shader != shader)
            {
                mat.shader = shader;
            }

            return mat;
        }

        private static void GenerateTileableNormalMap(string path, int size, int freqA, int freqB, int seed, float strength)
        {
            float[,] height = new float[size, size];
            for (int y = 0; y < size; y++)
            {
                float v = (float)y / size;
                for (int x = 0; x < size; x++)
                {
                    float u = (float)x / size;
                    float h = SamplePeriodicNoise(u, v, freqA, seed) * 0.65f
                            + SamplePeriodicNoise(u, v, freqB, seed + 31) * 0.35f;
                    height[x, y] = h;
                }
            }

            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false, linear: true);
            for (int y = 0; y < size; y++)
            {
                int ym = (y - 1 + size) % size;
                int yp = (y + 1) % size;
                for (int x = 0; x < size; x++)
                {
                    int xm = (x - 1 + size) % size;
                    int xp = (x + 1) % size;

                    float dx = (height[xp, y] - height[xm, y]) * strength;
                    float dy = (height[x, yp] - height[x, ym]) * strength;
                    Vector3 n = new Vector3(-dx, -dy, 1f).normalized;
                    tex.SetPixel(x, y, new Color(n.x * 0.5f + 0.5f, n.y * 0.5f + 0.5f, n.z * 0.5f + 0.5f, 1f));
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static float SamplePeriodicNoise(float u, float v, int period, int seed)
        {
            float x = u * period;
            float y = v * period;
            int x0 = Mathf.FloorToInt(x) % period;
            int y0 = Mathf.FloorToInt(y) % period;
            int x1 = (x0 + 1) % period;
            int y1 = (y0 + 1) % period;

            float tx = x - Mathf.Floor(x);
            float ty = y - Mathf.Floor(y);
            float sx = tx * tx * (3f - 2f * tx);
            float sy = ty * ty * (3f - 2f * ty);

            float v00 = Hash2D(x0, y0, seed);
            float v10 = Hash2D(x1, y0, seed);
            float v01 = Hash2D(x0, y1, seed);
            float v11 = Hash2D(x1, y1, seed);

            float nx0 = Mathf.Lerp(v00, v10, sx);
            float nx1 = Mathf.Lerp(v01, v11, sx);
            return Mathf.Lerp(nx0, nx1, sy);
        }

        private static float Hash2D(int x, int y, int seed)
        {
            unchecked
            {
                int h = x * 374761393 + y * 668265263 + seed * 1442695041;
                h = (h ^ (h >> 13)) * 1274126177;
                h ^= h >> 16;
                return (h & 0x7fffffff) / (float)0x7fffffff;
            }
        }

        private static void GenerateRippleTexture(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = (x - half) / half;
                    float dy = (y - half) / half;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);

                    // Primary outer ring + softer inner echo ring
                    float outer = Mathf.Exp(-Mathf.Pow((r - 0.78f) / 0.08f, 2f));
                    float inner = Mathf.Exp(-Mathf.Pow((r - 0.48f) / 0.07f, 2f)) * 0.45f;
                    float fadeEdge = 1f - Mathf.SmoothStep(0.92f, 1.0f, r);
                    float alpha = Mathf.Clamp01((outer + inner) * fadeEdge);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void GenerateDropletsTexture(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            Color[] pixels = new Color[size * size];
            for (int i = 0; i < pixels.Length; i++)
            {
                pixels[i] = new Color(0.92f, 0.97f, 1f, 0f);
            }

            System.Random rng = new System.Random(707);
            const int dropletCount = 44;
            for (int d = 0; d < dropletCount; d++)
            {
                float cx = (float)(0.08 + rng.NextDouble() * 0.84) * size;
                float cy = (float)(0.08 + rng.NextDouble() * 0.84) * size;
                float radius = (float)(0.025 + rng.NextDouble() * 0.055) * size;
                float stretchY = 1.0f + (float)rng.NextDouble() * 0.55f;

                int minX = Mathf.Max(0, Mathf.FloorToInt(cx - radius - 2));
                int maxX = Mathf.Min(size - 1, Mathf.CeilToInt(cx + radius + 2));
                int minY = Mathf.Max(0, Mathf.FloorToInt(cy - radius * stretchY - 2));
                int maxY = Mathf.Min(size - 1, Mathf.CeilToInt(cy + radius * stretchY + 2));

                for (int y = minY; y <= maxY; y++)
                {
                    for (int x = minX; x <= maxX; x++)
                    {
                        float nx = (x - cx) / radius;
                        float ny = (y - cy) / (radius * stretchY);
                        float dist = Mathf.Sqrt(nx * nx + ny * ny);
                        if (dist <= 1f)
                        {
                            float rim = Mathf.SmoothStep(0.55f, 0.95f, dist) * (1f - Mathf.SmoothStep(0.92f, 1.0f, dist));
                            float highlight = Mathf.Exp(-Mathf.Pow(nx + 0.3f, 2f) * 8f - Mathf.Pow(ny - 0.35f, 2f) * 8f);
                            float alpha = Mathf.Clamp01(0.18f * (1f - dist) + rim * 0.55f + highlight * 0.45f);
                            float lum = Mathf.Clamp01(0.75f + highlight * 0.25f);

                            int idx = y * size + x;
                            if (alpha > pixels[idx].a)
                            {
                                pixels[idx] = new Color(lum * 0.92f, lum * 0.98f, 1f, alpha);
                            }
                        }
                    }
                }
            }

            tex.SetPixels(pixels);
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureNormalImporter(string path)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.NormalMap;
                importer.wrapMode = TextureWrapMode.Repeat;
                importer.filterMode = FilterMode.Bilinear;
                importer.SaveAndReimport();
            }
        }

        private static void ConfigureAlphaImporter(string path, TextureWrapMode wrap)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Default;
                importer.alphaIsTransparency = true;
                importer.wrapMode = wrap;
                importer.mipmapEnabled = false;
                importer.SaveAndReimport();
            }
        }
    }
}
