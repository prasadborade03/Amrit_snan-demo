using System.IO;
using Snan.UI;
using UnityEditor;
using UnityEngine;

namespace Snan.Editor
{
    /// <summary>
    /// Generates procedural placeholder UI sprites and icons into <c>Assets/_Snan/UI/Sprites/</c>
    /// and <c>Assets/_Snan/UI/Icons/</c> with Sprite / 9-slice importer settings, and populates <c>SnanDefaultTheme.asset</c>.
    /// </summary>
    public static class SnanUiSpriteGenerator
    {
        private const string LogPrefix = "[SnanUiSprites] ";

        public const string ParchmentPath = "Assets/_Snan/UI/Sprites/Panel_Parchment.png";
        public const string BrassFramePath = "Assets/_Snan/UI/Sprites/Frame_BrassCorners.png";
        public const string ToranaArchPath = "Assets/_Snan/UI/Sprites/Motif_ToranaArch.png";
        public const string LotusRosettePath = "Assets/_Snan/UI/Sprites/Motif_LotusRosette.png";
        public const string HoldRingPath = "Assets/_Snan/UI/Sprites/SnanHoldRing.png";
        public const string DiyaUnlitPath = "Assets/_Snan/UI/Icons/Icon_Diya_Unlit.png";
        public const string DiyaLitPath = "Assets/_Snan/UI/Icons/Icon_Diya_Lit.png";
        public const string ThemeAssetPath = "Assets/_Snan/Data/Themes/SnanDefaultTheme.asset";

        /// <summary>
        /// Generates all procedural UI sprites, icons, and <c>SnanDefaultTheme.asset</c>.
        /// </summary>
        [MenuItem("Snan/Generate/UI Sprites", priority = 204)]
        public static ThemeSO GenerateUiSpritesAndTheme()
        {
            Directory.CreateDirectory("Assets/_Snan/UI/Sprites");
            Directory.CreateDirectory("Assets/_Snan/UI/Icons");
            Directory.CreateDirectory("Assets/_Snan/Data/Themes");

            GenerateRoundedParchment(ParchmentPath, 128);
            GenerateBrassCornerFrame(BrassFramePath, 128);
            GenerateToranaArch(ToranaArchPath, 512, 96);
            GenerateLotusRosette(LotusRosettePath, 128);
            GenerateHoldRing(HoldRingPath, 128);
            GenerateDiyaIcon(DiyaUnlitPath, 64, lit: false);
            GenerateDiyaIcon(DiyaLitPath, 64, lit: true);

            AssetDatabase.Refresh();

            ConfigureSpriteImporter(ParchmentPath, new Vector4(24f, 24f, 24f, 24f), SpriteMeshType.FullRect);
            ConfigureSpriteImporter(BrassFramePath, new Vector4(28f, 28f, 28f, 28f), SpriteMeshType.FullRect);
            ConfigureSpriteImporter(ToranaArchPath, Vector4.zero, SpriteMeshType.FullRect);
            ConfigureSpriteImporter(LotusRosettePath, Vector4.zero, SpriteMeshType.FullRect);
            ConfigureSpriteImporter(HoldRingPath, Vector4.zero, SpriteMeshType.FullRect);
            ConfigureSpriteImporter(DiyaUnlitPath, Vector4.zero, SpriteMeshType.FullRect);
            ConfigureSpriteImporter(DiyaLitPath, Vector4.zero, SpriteMeshType.FullRect);

            ThemeSO theme = EnsureThemeAsset();
            AssetDatabase.SaveAssets();
            AssetDatabase.Refresh();
            Debug.Log(LogPrefix + "[PASS] Generated 7 UI sprites/icons and SnanDefaultTheme.asset.");
            return theme;
        }

        /// <summary>
        /// Loads or creates <c>Assets/_Snan/Data/Themes/SnanDefaultTheme.asset</c> with sprites linked.
        /// </summary>
        public static ThemeSO EnsureThemeAsset()
        {
            ThemeSO theme = AssetDatabase.LoadAssetAtPath<ThemeSO>(ThemeAssetPath);
            if (theme == null)
            {
                theme = ScriptableObject.CreateInstance<ThemeSO>();
                AssetDatabase.CreateAsset(theme, ThemeAssetPath);
            }

            // Enforce updated Amrit Snan palette (#2B0549, #7B297D, #E87888, #EEC48B, #EAE8E5)
            theme.indigoDawn = new Color(0.169f, 0.020f, 0.286f, 1f);    // #2B0549
            theme.ink = new Color(0.169f, 0.020f, 0.286f, 1f);           // #2B0549
            theme.saffron = new Color(0.482f, 0.161f, 0.490f, 1f);       // #7B297D (primary)
            theme.saffronLight = new Color(0.910f, 0.471f, 0.533f, 1f);  // #E87888 (highlight/rose)
            theme.sandalwood = new Color(0.933f, 0.769f, 0.545f, 1f);    // #EEC48B (warm gold)
            theme.brass = new Color(0.933f, 0.769f, 0.545f, 1f);         // #EEC48B (borders/brass)
            theme.creamText = new Color(0.918f, 0.910f, 0.898f, 1f);     // #EAE8E5 (cream light)
            theme.kumkum = new Color(0.557f, 0.141f, 0.302f, 1f);        // #8E244D (wine-rose accent)
            theme.riverTeal = new Color(0.184f, 0.435f, 0.451f, 1f);     // #2F6F73

            theme.parchmentPanel = AssetDatabase.LoadAssetAtPath<Sprite>(ParchmentPath);
            theme.brassFrame = AssetDatabase.LoadAssetAtPath<Sprite>(BrassFramePath);
            theme.toranaArch = AssetDatabase.LoadAssetAtPath<Sprite>(ToranaArchPath);
            theme.lotusRosette = AssetDatabase.LoadAssetAtPath<Sprite>(LotusRosettePath);
            theme.diyaLit = AssetDatabase.LoadAssetAtPath<Sprite>(DiyaLitPath);
            theme.diyaUnlit = AssetDatabase.LoadAssetAtPath<Sprite>(DiyaUnlitPath);
            theme.holdRing = AssetDatabase.LoadAssetAtPath<Sprite>(HoldRingPath);
            EditorUtility.SetDirty(theme);
            return theme;
        }

        private static void GenerateRoundedParchment(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float radius = 18f;
            float half = (size - 1) * 0.5f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = Mathf.Max(0f, Mathf.Abs(x - half) - (half - radius - 2f));
                    float dy = Mathf.Max(0f, Mathf.Abs(y - half) - (half - radius - 2f));
                    float dist = Mathf.Sqrt(dx * dx + dy * dy) - radius;
                    float alpha = 1f - Mathf.SmoothStep(-1.5f, 1.0f, dist);

                    float edgeShade = Mathf.SmoothStep(-10f, 0f, dist) * 0.06f;
                    float grain = (Mathf.Sin(x * 0.35f) * Mathf.Cos(y * 0.41f)) * 0.01f;
                    float v = Mathf.Clamp01(1.0f - edgeShade + grain);

                    tex.SetPixel(x, y, new Color(v, v, v, alpha));
                }
            }

            SavePng(path, tex);
        }

        private static void GenerateBrassCornerFrame(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            int border = 4;
            int cornerSize = 24;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    int distEdge = Mathf.Min(Mathf.Min(x, size - 1 - x), Mathf.Min(y, size - 1 - y));
                    bool inOuterRim = distEdge >= 2 && distEdge < 2 + border;
                    bool inInnerLine = distEdge == 9;

                    bool nearCornerX = x < cornerSize || x >= size - cornerSize;
                    bool nearCornerY = y < cornerSize || y >= size - cornerSize;
                    bool inCornerBracket = nearCornerX && nearCornerY && distEdge < 12;

                    float alpha = (inOuterRim || inInnerLine || inCornerBracket) ? 1f : 0f;
                    float highlight = 1f - (distEdge / 14f) * 0.14f;
                    // #EEC48B warm gold
                    tex.SetPixel(x, y, new Color(0.933f * highlight, 0.769f * highlight, 0.545f * highlight, alpha));
                }
            }

            SavePng(path, tex);
        }

        private static void GenerateToranaArch(string path, int width, int height)
        {
            Texture2D tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            float midX = width * 0.5f;

            for (int y = 0; y < height; y++)
            {
                float ny = (float)y / height;
                for (int x = 0; x < width; x++)
                {
                    float nx = Mathf.Abs(x - midX) / midX; // 0 center .. 1 edge
                    float archBottom = 0.25f + 0.45f * Mathf.Pow(1f - nx, 1.8f);
                    float scallop = 0.05f * Mathf.Abs(Mathf.Sin(nx * Mathf.PI * 6f));
                    float archTop = 0.88f - 0.22f * nx * nx;

                    bool inside = ny >= (archBottom - scallop) && ny <= archTop;
                    bool topFinial = nx < 0.03f && ny >= archTop && ny <= 0.98f;
                    bool rim = inside && (Mathf.Abs(ny - (archBottom - scallop)) < 0.07f || Mathf.Abs(ny - archTop) < 0.07f);

                    float alpha = (inside || topFinial) ? 1f : 0f;
                    Color col = rim || topFinial
                        ? new Color(0.933f, 0.769f, 0.545f, alpha) // #EEC48B gold trim
                        : new Color(0.482f, 0.161f, 0.490f, alpha); // #7B297D primary plum body

                    tex.SetPixel(x, y, col);
                }
            }

            SavePng(path, tex);
        }

        private static void GenerateLotusRosette(string path, int size)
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
                    float theta = Mathf.Atan2(dy, dx);

                    float petals8 = 0.52f + 0.36f * Mathf.Pow(Mathf.Abs(Mathf.Cos(theta * 4f)), 0.75f);
                    float innerPetals = 0.28f + 0.16f * Mathf.Pow(Mathf.Abs(Mathf.Sin(theta * 4f)), 0.8f);
                    float core = 0.16f;

                    float alpha = 0f;
                    if (r <= petals8)
                    {
                        alpha = 1f - Mathf.SmoothStep(petals8 - 0.06f, petals8, r);
                        if (r > innerPetals - 0.03f && r < innerPetals + 0.02f) alpha *= 0.65f;
                    }

                    if (r <= core)
                    {
                        alpha = 1f;
                    }

                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, Mathf.Clamp01(alpha)));
                }
            }

            SavePng(path, tex);
        }

        private static void GenerateHoldRing(string path, int size)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            float center = (size - 1) * 0.5f;
            float outerR = size * 0.46f;
            float innerR = size * 0.32f;

            for (int y = 0; y < size; y++)
            {
                for (int x = 0; x < size; x++)
                {
                    float dx = x - center;
                    float dy = y - center;
                    float r = Mathf.Sqrt(dx * dx + dy * dy);
                    float outerEdge = 1f - Mathf.SmoothStep(outerR - 1.5f, outerR + 0.5f, r);
                    float innerEdge = Mathf.SmoothStep(innerR - 0.5f, innerR + 1.5f, r);
                    float alpha = outerEdge * innerEdge;
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, alpha));
                }
            }

            SavePng(path, tex);
        }

        private static void GenerateDiyaIcon(string path, int size, bool lit)
        {
            Texture2D tex = new Texture2D(size, size, TextureFormat.RGBA32, false);
            for (int y = 0; y < size; y++)
            {
                float ny = (float)y / (size - 1); // 0 bottom .. 1 top
                for (int x = 0; x < size; x++)
                {
                    float nx = ((float)x / (size - 1)) * 2f - 1f; // -1 .. 1

                    // Clay bowl (lower half)
                    float bowlWidth = Mathf.Lerp(0.32f, 0.78f, Mathf.Clamp01((ny - 0.12f) / 0.28f));
                    bool inBowl = ny >= 0.12f && ny <= 0.40f && Mathf.Abs(nx) <= bowlWidth;
                    bool bowlRim = ny >= 0.35f && ny <= 0.42f && Mathf.Abs(nx) <= 0.80f;

                    Color col = new Color(0f, 0f, 0f, 0f);
                    if (inBowl || bowlRim)
                    {
                        col = bowlRim
                            ? new Color(0.82f, 0.62f, 0.35f, 1f)
                            : new Color(0.69f, 0.43f, 0.21f, 1f);
                    }

                    if (lit && ny >= 0.40f && ny <= 0.90f)
                    {
                        float flameT = (ny - 0.40f) / 0.50f; // 0 base .. 1 tip
                        float flameHalfW = 0.24f * Mathf.Sin(flameT * Mathf.PI) * (1f - flameT * 0.45f);
                        float dist = Mathf.Abs(nx) / Mathf.Max(0.001f, flameHalfW);
                        if (dist <= 1f)
                        {
                            Color outerFlame = new Color(0.96f, 0.52f, 0.06f, 1f);
                            Color innerFlame = new Color(1.00f, 0.90f, 0.42f, 1f);
                            col = Color.Lerp(innerFlame, outerFlame, Mathf.Clamp01(dist * 1.1f));
                        }
                    }

                    tex.SetPixel(x, y, col);
                }
            }

            SavePng(path, tex);
        }

        private static void SavePng(string path, Texture2D tex)
        {
            tex.Apply();
            File.WriteAllBytes(path, tex.EncodeToPNG());
            Object.DestroyImmediate(tex);
        }

        private static void ConfigureSpriteImporter(string path, Vector4 border, SpriteMeshType meshType)
        {
            AssetDatabase.ImportAsset(path, ImportAssetOptions.ForceUpdate);
            TextureImporter importer = AssetImporter.GetAtPath(path) as TextureImporter;
            if (importer != null)
            {
                importer.textureType = TextureImporterType.Sprite;
                importer.spriteImportMode = SpriteImportMode.Single;
                importer.spriteBorder = border;
                importer.alphaIsTransparency = true;
                importer.mipmapEnabled = false;

                TextureImporterSettings settings = new TextureImporterSettings();
                importer.ReadTextureSettings(settings);
                settings.spriteMeshType = meshType;
                importer.SetTextureSettings(settings);

                importer.SaveAndReimport();
            }
        }
    }
}
