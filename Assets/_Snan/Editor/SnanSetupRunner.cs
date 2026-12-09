using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using UnityEditor;
using UnityEditor.Compilation;
using UnityEditorInternal;
using UnityEngine;

namespace Snan.Editor
{
    /// <summary>
    /// Idempotent Phase 0 setup and validation menu commands under <c>Snan &gt; Setup</c>.
    /// </summary>
    public static class SnanSetupRunner
    {
        private const string LogPrefix = "[SnanSetup] ";
        private static readonly UTF8Encoding Utf8NoBom = new UTF8Encoding(false);

        /// <summary>
        /// Runs all Phase 0 setup steps (folders, layers/tags, assembly definitions) and validates the result.
        /// </summary>
        [MenuItem("Snan/Setup/Run All", priority = 100)]
        public static void RunAll()
        {
            CreateFoldersInternal(refreshAssetDatabase: false);
            ConfigureLayersAndTags();
            GenerateAsmdefsInternal(refreshAssetDatabase: false);
            SnanMarkerPrefabCreator.CreateAllMarkerPrefabs();
            AssetDatabase.Refresh();
            ValidateSetup();
        }

        /// <summary>
        /// Creates all Phase 0 project directories and default README placeholders if missing.
        /// </summary>
        [MenuItem("Snan/Setup/1. Create Folder Structure", priority = 110)]
        public static void CreateFolders()
        {
            CreateFoldersInternal(refreshAssetDatabase: true);
        }

        /// <summary>
        /// Preserves built-in layers 0..7 (including Water at 4), assigns custom layers into free slots 8..31,
        /// saves <c>ProjectSettings/TagManager.asset</c>, and verifies required built-in tags.
        /// </summary>
        [MenuItem("Snan/Setup/2. Configure Layers & Tags", priority = 111)]
        public static void ConfigureLayersAndTags()
        {
            UnityEngine.Object[] tagManagerAssets = AssetDatabase.LoadAllAssetsAtPath(SnanSetupPaths.TagManagerAssetPath);
            if (tagManagerAssets == null || tagManagerAssets.Length == 0)
            {
                Debug.LogError(LogPrefix + "Failed to load " + SnanSetupPaths.TagManagerAssetPath);
                return;
            }

            SerializedObject tagManager = new SerializedObject(tagManagerAssets[0]);
            SerializedProperty layersProp = tagManager.FindProperty("layers");
            if (layersProp == null || !layersProp.isArray || layersProp.arraySize < 32)
            {
                Debug.LogError(LogPrefix + "TagManager 'layers' property is missing or smaller than 32 slots.");
                return;
            }

            string builtInWater = layersProp.GetArrayElementAtIndex(4).stringValue;
            if (!string.Equals(builtInWater, SnanSetupPaths.BuiltInWaterLayer, StringComparison.Ordinal))
            {
                Debug.LogError(LogPrefix + "Expected built-in layer 4 to be 'Water', found '" + builtInWater + "'.");
                return;
            }

            bool modified = false;
            string[] customLayers = SnanSetupPaths.RequiredCustomLayers;
            for (int i = 0; i < customLayers.Length; i++)
            {
                string layerName = customLayers[i];
                int existingIndex = FindLayerIndex(layersProp, layerName);
                if (existingIndex >= 0)
                {
                    continue;
                }

                int freeSlot = FindFirstFreeUserLayerSlot(layersProp);
                if (freeSlot < 0)
                {
                    Debug.LogError(LogPrefix + "No free user layer slots (8..31) available for layer '" + layerName + "'.");
                    return;
                }

                layersProp.GetArrayElementAtIndex(freeSlot).stringValue = layerName;
                modified = true;
                Debug.Log(LogPrefix + "Assigned layer '" + layerName + "' to index " + freeSlot + ".");
            }

            if (modified)
            {
                tagManager.ApplyModifiedPropertiesWithoutUndo();
                AssetDatabase.SaveAssets();
            }
            else
            {
                Debug.Log(LogPrefix + "All required layers already configured (Water@4, Ground, Interactable, NPC, Player).");
            }

            string[] allTags = InternalEditorUtility.tags;
            for (int i = 0; i < SnanSetupPaths.RequiredTags.Length; i++)
            {
                string requiredTag = SnanSetupPaths.RequiredTags[i];
                if (!ContainsString(allTags, requiredTag))
                {
                    Debug.LogError(LogPrefix + "Required tag missing from TagManager: '" + requiredTag + "'.");
                }
            }
        }

        /// <summary>
        /// Generates all 16 <c>.asmdef</c> files and minimal <c>AssemblyInfo.cs</c> anchors idempotently.
        /// </summary>
        [MenuItem("Snan/Setup/3. Generate Assembly Definitions", priority = 112)]
        public static void GenerateAsmdefs()
        {
            GenerateAsmdefsInternal(refreshAssetDatabase: true);
        }

        /// <summary>
        /// Validates Phase 0 folders, art ownership boundary, layers, tags, compiled assemblies, docs, and settings.
        /// </summary>
        [MenuItem("Snan/Setup/4. Validate Phase 0 Setup", priority = 130)]
        public static void ValidateSetup()
        {
            string projectRoot = GetProjectRoot();
            int failures = 0;

            // 1. Folders
            string[] dirs = SnanSetupPaths.RequiredDirectories;
            for (int i = 0; i < dirs.Length; i++)
            {
                string fullDir = Path.Combine(projectRoot, dirs[i]);
                if (!Directory.Exists(fullDir))
                {
                    Debug.LogError(LogPrefix + "[FAIL] Missing directory: " + dirs[i]);
                    failures++;
                }
            }

            // 2. Art ownership boundary (Art/ must be empty except README.txt and its .meta)
            string artDirFull = Path.Combine(projectRoot, SnanSetupPaths.ArtDirectory);
            if (Directory.Exists(artDirFull))
            {
                string[] subDirs = Directory.GetDirectories(artDirFull);
                if (subDirs.Length > 0)
                {
                    Debug.LogError(LogPrefix + "[FAIL] Assets/_Snan/Art/ must remain empty of subdirectories in Phase 0.");
                    failures++;
                }

                string[] artFiles = Directory.GetFiles(artDirFull);
                for (int i = 0; i < artFiles.Length; i++)
                {
                    string fileName = Path.GetFileName(artFiles[i]);
                    if (!string.Equals(fileName, "README.txt", StringComparison.OrdinalIgnoreCase) &&
                        !string.Equals(fileName, "README.txt.meta", StringComparison.OrdinalIgnoreCase))
                    {
                        Debug.LogError(LogPrefix + "[FAIL] Unexpected file in human-owned Art/: " + fileName);
                        failures++;
                    }
                }
            }

            if (!File.Exists(Path.Combine(projectRoot, SnanSetupPaths.ArtReadmePath)))
            {
                Debug.LogError(LogPrefix + "[FAIL] Missing " + SnanSetupPaths.ArtReadmePath);
                failures++;
            }

            if (!File.Exists(Path.Combine(projectRoot, SnanSetupPaths.FontsReadmePath)))
            {
                Debug.LogError(LogPrefix + "[FAIL] Missing " + SnanSetupPaths.FontsReadmePath);
                failures++;
            }

            // 3. Layers & Tags
            int waterLayer = LayerMask.NameToLayer(SnanSetupPaths.BuiltInWaterLayer);
            if (waterLayer != 4)
            {
                Debug.LogError(LogPrefix + "[FAIL] Expected 'Water' layer at index 4, got " + waterLayer);
                failures++;
            }

            for (int i = 0; i < SnanSetupPaths.RequiredCustomLayers.Length; i++)
            {
                string layerName = SnanSetupPaths.RequiredCustomLayers[i];
                int idx = LayerMask.NameToLayer(layerName);
                if (idx < 8)
                {
                    Debug.LogError(LogPrefix + "[FAIL] Layer '" + layerName + "' is not assigned to a user layer slot (8..31). Current=" + idx);
                    failures++;
                }
            }

            string[] existingTags = InternalEditorUtility.tags;
            for (int i = 0; i < SnanSetupPaths.RequiredTags.Length; i++)
            {
                if (!ContainsString(existingTags, SnanSetupPaths.RequiredTags[i]))
                {
                    Debug.LogError(LogPrefix + "[FAIL] Missing tag: " + SnanSetupPaths.RequiredTags[i]);
                    failures++;
                }
            }

            // 4. 16 .asmdef files & compiled assemblies
            Assembly[] compiledAssemblies = CompilationPipeline.GetAssemblies();
            HashSet<string> compiledNames = new HashSet<string>(StringComparer.Ordinal);
            for (int i = 0; i < compiledAssemblies.Length; i++)
            {
                compiledNames.Add(compiledAssemblies[i].name);
            }

            for (int i = 0; i < SnanSetupPaths.AssemblySpecs.Length; i++)
            {
                SnanAsmdefSpec spec = SnanSetupPaths.AssemblySpecs[i];
                string asmdefRel = Path.Combine(spec.DirectoryPath, spec.Name + ".asmdef");
                string asmdefFull = Path.Combine(projectRoot, asmdefRel);
                if (!File.Exists(asmdefFull))
                {
                    Debug.LogError(LogPrefix + "[FAIL] Missing asmdef: " + asmdefRel.Replace('\\', '/'));
                    failures++;
                }

                if (!compiledNames.Contains(spec.Name))
                {
                    Debug.LogError(LogPrefix + "[FAIL] Assembly not found in CompilationPipeline: " + spec.Name);
                    failures++;
                }
            }

            // 5. Phase 0 docs
            for (int i = 0; i < SnanSetupPaths.RequiredDocs.Length; i++)
            {
                string docRel = SnanSetupPaths.RequiredDocs[i];
                if (!File.Exists(Path.Combine(projectRoot, docRel)))
                {
                    Debug.LogError(LogPrefix + "[FAIL] Missing documentation file: " + docRel);
                    failures++;
                }
            }

            // 6. Manual configuration status (logged via Debug.Log so intentional manual tasks do not emit warnings)
            bool isLinear = PlayerSettings.colorSpace == ColorSpace.Linear;
            Debug.Log(LogPrefix + (isLinear ? "[PASS]" : "[MANUAL]") + " ColorSpace = " + PlayerSettings.colorSpace);

            bool hasWebGlUrp = File.Exists(Path.Combine(projectRoot, "Assets/Settings/Snan_WebGL_URP.asset"));
            bool hasQuestUrp = File.Exists(Path.Combine(projectRoot, "Assets/Settings/Snan_Quest_URP.asset"));
            Debug.Log(LogPrefix + (hasWebGlUrp ? "[PASS]" : "[MANUAL]") + " Assets/Settings/Snan_WebGL_URP.asset");
            Debug.Log(LogPrefix + (hasQuestUrp ? "[PASS]" : "[MANUAL]") + " Assets/Settings/Snan_Quest_URP.asset");

            if (failures == 0)
            {
                Debug.Log(LogPrefix + "[PASS] Phase 0 validation succeeded with 0 failures (44 dirs, 5 layers, 2 tags, 16 assemblies, 4 docs).");
            }
            else
            {
                Debug.LogError(LogPrefix + "[FAIL] Phase 0 validation completed with " + failures + " failure(s).");
            }
        }

        private static void CreateFoldersInternal(bool refreshAssetDatabase)
        {
            string projectRoot = GetProjectRoot();
            int createdCount = 0;

            string[] dirs = SnanSetupPaths.RequiredDirectories;
            for (int i = 0; i < dirs.Length; i++)
            {
                string fullPath = Path.Combine(projectRoot, dirs[i]);
                if (!Directory.Exists(fullPath))
                {
                    Directory.CreateDirectory(fullPath);
                    createdCount++;
                }
            }

            string artReadmeFull = Path.Combine(projectRoot, SnanSetupPaths.ArtReadmePath);
            if (!File.Exists(artReadmeFull))
            {
                File.WriteAllText(artReadmeFull, BuildDefaultArtReadme(), Utf8NoBom);
            }

            string fontsReadmeFull = Path.Combine(projectRoot, SnanSetupPaths.FontsReadmePath);
            if (!File.Exists(fontsReadmeFull))
            {
                File.WriteAllText(fontsReadmeFull, BuildDefaultFontsReadme(), Utf8NoBom);
            }

            Debug.Log(LogPrefix + "Folder check complete (" + dirs.Length + " verified, " + createdCount + " newly created).");

            if (refreshAssetDatabase)
            {
                AssetDatabase.Refresh();
            }
        }

        private static void GenerateAsmdefsInternal(bool refreshAssetDatabase)
        {
            string projectRoot = GetProjectRoot();
            bool anyChanged = false;

            SnanAsmdefSpec[] specs = SnanSetupPaths.AssemblySpecs;
            for (int i = 0; i < specs.Length; i++)
            {
                SnanAsmdefSpec spec = specs[i];
                string dirFull = Path.Combine(projectRoot, spec.DirectoryPath);
                if (!Directory.Exists(dirFull))
                {
                    Directory.CreateDirectory(dirFull);
                    anyChanged = true;
                }

                string asmdefPath = Path.Combine(dirFull, spec.Name + ".asmdef");
                string expectedJson = BuildAsmdefJson(spec);
                if (WriteIfDifferent(asmdefPath, expectedJson))
                {
                    anyChanged = true;
                }

                bool isEditorOnly = spec.IncludePlatforms.Length == 1 &&
                                    string.Equals(spec.IncludePlatforms[0], "Editor", StringComparison.Ordinal);
                if (!isEditorOnly)
                {
                    string[] existingScripts = Directory.GetFiles(dirFull, "*.cs", SearchOption.AllDirectories);
                    if (existingScripts.Length == 0)
                    {
                        string anchorPath = Path.Combine(dirFull, "AssemblyInfo.cs");
                        if (WriteIfDifferent(anchorPath, BuildRuntimeAssemblyInfoContent(spec.RootNamespace)))
                        {
                            anyChanged = true;
                        }
                    }
                }
            }

            Debug.Log(LogPrefix + "Assembly definitions verified (" + specs.Length + " total, changed=" + anyChanged + ").");

            if (refreshAssetDatabase && anyChanged)
            {
                AssetDatabase.Refresh();
            }
        }

        private static string BuildAsmdefJson(SnanAsmdefSpec spec)
        {
            StringBuilder sb = new StringBuilder(512);
            sb.AppendLine("{");
            sb.Append("    \"name\": \"").Append(EscapeJson(spec.Name)).AppendLine("\",");
            sb.Append("    \"rootNamespace\": \"").Append(EscapeJson(spec.RootNamespace)).AppendLine("\",");
            AppendStringArray(sb, "references", spec.References);
            AppendStringArray(sb, "includePlatforms", spec.IncludePlatforms);
            AppendStringArray(sb, "excludePlatforms", Array.Empty<string>());
            sb.AppendLine("    \"allowUnsafeCode\": false,");
            sb.AppendLine("    \"overrideReferences\": false,");
            AppendStringArray(sb, "precompiledReferences", Array.Empty<string>());
            sb.AppendLine("    \"autoReferenced\": true,");
            AppendStringArray(sb, "defineConstraints", Array.Empty<string>());
            AppendVersionDefines(sb, spec.VersionDefines);
            sb.AppendLine("    \"noEngineReferences\": false");
            sb.Append("}");
            sb.AppendLine();
            return sb.ToString();
        }

        private static void AppendStringArray(StringBuilder sb, string key, string[] values)
        {
            sb.Append("    \"").Append(key).Append("\": ");
            if (values == null || values.Length == 0)
            {
                sb.AppendLine("[],");
                return;
            }

            sb.AppendLine("[");
            for (int i = 0; i < values.Length; i++)
            {
                sb.Append("        \"").Append(EscapeJson(values[i])).Append("\"");
                sb.AppendLine(i < values.Length - 1 ? "," : string.Empty);
            }

            sb.AppendLine("    ],");
        }

        private static void AppendVersionDefines(StringBuilder sb, SnanVersionDefineSpec[] defines)
        {
            sb.Append("    \"versionDefines\": ");
            if (defines == null || defines.Length == 0)
            {
                sb.AppendLine("[],");
                return;
            }

            sb.AppendLine("[");
            for (int i = 0; i < defines.Length; i++)
            {
                SnanVersionDefineSpec entry = defines[i];
                sb.AppendLine("        {");
                sb.Append("            \"name\": \"").Append(EscapeJson(entry.PackageName)).AppendLine("\",");
                sb.Append("            \"expression\": \"").Append(EscapeJson(entry.Expression)).AppendLine("\",");
                sb.Append("            \"define\": \"").Append(EscapeJson(entry.Define)).AppendLine("\"");
                sb.Append("        }");
                sb.AppendLine(i < defines.Length - 1 ? "," : string.Empty);
            }

            sb.AppendLine("    ],");
        }

        private static string BuildRuntimeAssemblyInfoContent(string rootNamespace)
        {
            StringBuilder sb = new StringBuilder(256);
            sb.AppendLine("using System.Runtime.CompilerServices;");
            sb.AppendLine();
            sb.AppendLine("[assembly: InternalsVisibleTo(\"Snan.Editor\")]");
            sb.AppendLine();
            sb.Append("namespace ").AppendLine(rootNamespace);
            sb.AppendLine("{");
            sb.AppendLine("    /// <summary>");
            sb.AppendLine("    /// Phase 0 minimal assembly anchor so Unity compiles this module with zero empty-asmdef warnings.");
            sb.AppendLine("    /// </summary>");
            sb.AppendLine("    internal static class AssemblyAnchor");
            sb.AppendLine("    {");
            sb.AppendLine("    }");
            sb.AppendLine("}");
            return sb.ToString();
        }

        private static string BuildDefaultArtReadme()
        {
            return "HUMAN-OWNED ART DIRECTORY — Amrit Snan (Nashik Simhastha)\n" +
                   "============================================================\n\n" +
                   "This folder (Assets/_Snan/Art/) is strictly human-owned.\n" +
                   "Do not place environment art, terrain, buildings, props, sky art, lighting bakes, or character models via automated setup.\n\n" +
                   "Recommended Human Subfolders:\n" +
                   "- Environment/\n- Characters/\n- Materials/\n- Textures/\n- VFXTextures/\n";
        }

        private static string BuildDefaultFontsReadme()
        {
            return "# Fonts (`Assets/_Snan/Fonts/`)\n\n" +
                   "Download SIL OFL fonts from Google Fonts:\n" +
                   "- Tiro Devanagari Hindi\n" +
                   "- Tiro Devanagari Marathi\n" +
                   "- Noto Sans Devanagari\n" +
                   "- Noto Sans\n" +
                   "- Eczar\n" +
                   "- Rozha One (optional)\n";
        }

        private static bool WriteIfDifferent(string fullPath, string content)
        {
            string normalizedNew = content.Replace("\r\n", "\n");
            if (File.Exists(fullPath))
            {
                string existing = File.ReadAllText(fullPath, Utf8NoBom).Replace("\r\n", "\n");
                if (string.Equals(existing, normalizedNew, StringComparison.Ordinal))
                {
                    return false;
                }
            }

            File.WriteAllText(fullPath, normalizedNew, Utf8NoBom);
            return true;
        }

        private static int FindLayerIndex(SerializedProperty layersProp, string layerName)
        {
            for (int i = 0; i < layersProp.arraySize; i++)
            {
                if (string.Equals(layersProp.GetArrayElementAtIndex(i).stringValue, layerName, StringComparison.Ordinal))
                {
                    return i;
                }
            }

            return -1;
        }

        private static int FindFirstFreeUserLayerSlot(SerializedProperty layersProp)
        {
            for (int i = 8; i < layersProp.arraySize; i++)
            {
                if (string.IsNullOrEmpty(layersProp.GetArrayElementAtIndex(i).stringValue))
                {
                    return i;
                }
            }

            return -1;
        }

        private static bool ContainsString(string[] items, string target)
        {
            if (items == null)
            {
                return false;
            }

            for (int i = 0; i < items.Length; i++)
            {
                if (string.Equals(items[i], target, StringComparison.Ordinal))
                {
                    return true;
                }
            }

            return false;
        }

        private static string EscapeJson(string value)
        {
            return value.Replace("\\", "\\\\").Replace("\"", "\\\"");
        }

        private static string GetProjectRoot()
        {
            return Directory.GetParent(Application.dataPath).FullName;
        }
    }
}
