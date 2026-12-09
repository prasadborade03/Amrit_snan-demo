using System;

namespace Snan.Editor
{
    /// <summary>
    /// Immutable specification describing a single Unity assembly definition (.asmdef) module.
    /// </summary>
    public sealed class SnanAsmdefSpec
    {
        /// <summary>
        /// Gets the assembly name (e.g., <c>Snan.Core</c>).
        /// </summary>
        public string Name { get; }

        /// <summary>
        /// Gets the root C# namespace for the assembly (e.g., <c>Snan.Core</c>).
        /// </summary>
        public string RootNamespace { get; }

        /// <summary>
        /// Gets the project-relative directory path where the <c>.asmdef</c> file resides.
        /// </summary>
        public string DirectoryPath { get; }

        /// <summary>
        /// Gets the ordered list of referenced assembly names.
        /// </summary>
        public string[] References { get; }

        /// <summary>
        /// Gets the platforms included for this assembly (e.g., <c>Editor</c>), or empty for all platforms.
        /// </summary>
        public string[] IncludePlatforms { get; }

        /// <summary>
        /// Gets the package version defines associated with this assembly (e.g., <c>SNAN_XR</c>).
        /// </summary>
        public SnanVersionDefineSpec[] VersionDefines { get; }

        /// <summary>
        /// Initializes a new <see cref="SnanAsmdefSpec"/> instance.
        /// </summary>
        /// <param name="name">Assembly definition name.</param>
        /// <param name="rootNamespace">Root C# namespace.</param>
        /// <param name="directoryPath">Project-relative directory path.</param>
        /// <param name="references">Referenced assembly names.</param>
        /// <param name="includePlatforms">Included platform names, or null/empty for all platforms.</param>
        /// <param name="versionDefines">Optional version define entries.</param>
        public SnanAsmdefSpec(
            string name,
            string rootNamespace,
            string directoryPath,
            string[] references,
            string[] includePlatforms = null,
            SnanVersionDefineSpec[] versionDefines = null)
        {
            Name = name;
            RootNamespace = rootNamespace;
            DirectoryPath = directoryPath;
            References = references ?? Array.Empty<string>();
            IncludePlatforms = includePlatforms ?? Array.Empty<string>();
            VersionDefines = versionDefines ?? Array.Empty<SnanVersionDefineSpec>();
        }
    }

    /// <summary>
    /// Immutable specification for a Unity assembly <c>versionDefines</c> entry.
    /// </summary>
    public sealed class SnanVersionDefineSpec
    {
        /// <summary>
        /// Gets the UPM package identifier (e.g., <c>com.unity.xr.interaction.toolkit</c>).
        /// </summary>
        public string PackageName { get; }

        /// <summary>
        /// Gets the SemVer expression evaluated against the installed package version.
        /// </summary>
        public string Expression { get; }

        /// <summary>
        /// Gets the scripting define symbol emitted when the expression matches.
        /// </summary>
        public string Define { get; }

        /// <summary>
        /// Initializes a new <see cref="SnanVersionDefineSpec"/> instance.
        /// </summary>
        /// <param name="packageName">UPM package identifier.</param>
        /// <param name="expression">Version expression string.</param>
        /// <param name="define">Scripting define symbol name.</param>
        public SnanVersionDefineSpec(string packageName, string expression, string define)
        {
            PackageName = packageName;
            Expression = expression;
            Define = define;
        }
    }

    /// <summary>
    /// Central Phase 0 path, layer, tag, and assembly definition constants for <em>Amrit Snan — Nashik Simhastha</em>.
    /// </summary>
    public static class SnanSetupPaths
    {
        /// <summary>
        /// Built-in Unity layer name expected at index 4.
        /// </summary>
        public const string BuiltInWaterLayer = "Water";

        /// <summary>
        /// Project-relative path to the human-owned art directory (must stay empty except <c>README.txt</c>).
        /// </summary>
        public const string ArtDirectory = "Assets/_Snan/Art";

        /// <summary>
        /// Project-relative path to the art ownership README file.
        /// </summary>
        public const string ArtReadmePath = "Assets/_Snan/Art/README.txt";

        /// <summary>
        /// Project-relative path to the fonts README file.
        /// </summary>
        public const string FontsReadmePath = "Assets/_Snan/Fonts/README.md";

        /// <summary>
        /// Project-relative path to <c>TagManager.asset</c>.
        /// </summary>
        public const string TagManagerAssetPath = "ProjectSettings/TagManager.asset";

        /// <summary>
        /// Shared <c>SNAN_XR</c> version define triggered when <c>com.unity.xr.interaction.toolkit</c> 3.x+ is installed.
        /// </summary>
        private static readonly SnanVersionDefineSpec[] XrVersionDefines =
        {
            new SnanVersionDefineSpec("com.unity.xr.interaction.toolkit", "3.0.0", "SNAN_XR")
        };

        /// <summary>
        /// All project-relative directories required by Phase 0 Requirement R2.
        /// </summary>
        public static readonly string[] RequiredDirectories =
        {
            "Assets/_Snan/Art",
            "Assets/_Snan/Audio/Ambience",
            "Assets/_Snan/Audio/Music",
            "Assets/_Snan/Audio/SFX",
            "Assets/_Snan/Audio/VO/en",
            "Assets/_Snan/Audio/VO/hi",
            "Assets/_Snan/Audio/VO/mr",
            "Assets/_Snan/Audio/Mantras",
            "Assets/_Snan/Data/Ritual",
            "Assets/_Snan/Data/Themes",
            "Assets/_Snan/Data/Atmosphere",
            "Assets/_Snan/Editor",
            "Assets/_Snan/Fonts",
            "Assets/_Snan/Input",
            "Assets/_Snan/Prefabs/Markers",
            "Assets/_Snan/Prefabs/Player",
            "Assets/_Snan/Prefabs/Water",
            "Assets/_Snan/Prefabs/UI",
            "Assets/_Snan/Prefabs/VFX",
            "Assets/_Snan/Prefabs/Props",
            "Assets/_Snan/Prefabs/NPC",
            "Assets/_Snan/Resources/Localization",
            "Assets/_Snan/Scenes",
            "Assets/_Snan/Scripts/Core",
            "Assets/_Snan/Scripts/Input",
            "Assets/_Snan/Scripts/Player",
            "Assets/_Snan/Scripts/Water",
            "Assets/_Snan/Scripts/Ritual",
            "Assets/_Snan/Scripts/Interaction",
            "Assets/_Snan/Scripts/Audio",
            "Assets/_Snan/Scripts/Haptics",
            "Assets/_Snan/Scripts/UI",
            "Assets/_Snan/Scripts/Localization",
            "Assets/_Snan/Scripts/Settings",
            "Assets/_Snan/Scripts/NPC",
            "Assets/_Snan/Scripts/Atmosphere",
            "Assets/_Snan/Scripts/Platform",
            "Assets/_Snan/Scripts/Debug",
            "Assets/_Snan/Shaders",
            "Assets/_Snan/UI/Sprites",
            "Assets/_Snan/UI/Icons",
            "Assets/_Snan/UI/Themes",
            "Assets/Settings",
            "docs"
        };

        /// <summary>
        /// User layers (indices 8..31) required by Phase 0 Requirement R3.
        /// </summary>
        public static readonly string[] RequiredCustomLayers =
        {
            "Ground",
            "Interactable",
            "NPC",
            "Player"
        };

        /// <summary>
        /// Built-in tags verified by Phase 0 Requirement R3.
        /// </summary>
        public static readonly string[] RequiredTags =
        {
            "Player",
            "MainCamera"
        };

        /// <summary>
        /// Required Phase 0 documentation files under <c>docs/</c>.
        /// </summary>
        public static readonly string[] RequiredDocs =
        {
            "docs/DECISIONS.md",
            "docs/MANUAL_STEPS.md",
            "docs/CREDITS.md",
            "docs/CHANGELOG.md"
        };

        /// <summary>
        /// All 16 non-circular assembly definition specifications (<c>Snan.Core</c> through <c>Snan.Editor</c>).
        /// </summary>
        public static readonly SnanAsmdefSpec[] AssemblySpecs =
        {
            new SnanAsmdefSpec(
                name: "Snan.Core",
                rootNamespace: "Snan.Core",
                directoryPath: "Assets/_Snan/Scripts/Core",
                references: Array.Empty<string>()),

            new SnanAsmdefSpec(
                name: "Snan.Platform",
                rootNamespace: "Snan.Platform",
                directoryPath: "Assets/_Snan/Scripts/Platform",
                references: new[] { "Snan.Core", "Unity.XR.Management" },
                versionDefines: XrVersionDefines),

            new SnanAsmdefSpec(
                name: "Snan.Localization",
                rootNamespace: "Snan.Localization",
                directoryPath: "Assets/_Snan/Scripts/Localization",
                references: new[] { "Snan.Core" }),

            new SnanAsmdefSpec(
                name: "Snan.Input",
                rootNamespace: "Snan.Input",
                directoryPath: "Assets/_Snan/Scripts/Input",
                references: new[] { "Snan.Core", "Unity.InputSystem" }),

            new SnanAsmdefSpec(
                name: "Snan.Settings",
                rootNamespace: "Snan.Settings",
                directoryPath: "Assets/_Snan/Scripts/Settings",
                references: new[] { "Snan.Core", "Snan.Platform", "Unity.RenderPipelines.Universal.Runtime" }),

            new SnanAsmdefSpec(
                name: "Snan.Interaction",
                rootNamespace: "Snan.Interaction",
                directoryPath: "Assets/_Snan/Scripts/Interaction",
                references: new[] { "Snan.Core", "Snan.Input", "Snan.Localization", "Unity.XR.Interaction.Toolkit" },
                versionDefines: XrVersionDefines),

            new SnanAsmdefSpec(
                name: "Snan.Audio",
                rootNamespace: "Snan.Audio",
                directoryPath: "Assets/_Snan/Scripts/Audio",
                references: new[] { "Snan.Core", "Snan.Settings", "Snan.Localization" }),

            new SnanAsmdefSpec(
                name: "Snan.Haptics",
                rootNamespace: "Snan.Haptics",
                directoryPath: "Assets/_Snan/Scripts/Haptics",
                references: new[] { "Snan.Core", "Snan.Input", "Snan.Settings", "Unity.InputSystem", "Unity.XR.Interaction.Toolkit" },
                versionDefines: XrVersionDefines),

            new SnanAsmdefSpec(
                name: "Snan.Water",
                rootNamespace: "Snan.Water",
                directoryPath: "Assets/_Snan/Scripts/Water",
                references: new[] { "Snan.Core", "Snan.Audio", "Unity.RenderPipelines.Core.Runtime", "Unity.RenderPipelines.Universal.Runtime" },
                versionDefines: XrVersionDefines),

            new SnanAsmdefSpec(
                name: "Snan.Player",
                rootNamespace: "Snan.Player",
                directoryPath: "Assets/_Snan/Scripts/Player",
                references: new[]
                {
                    "Snan.Core", "Snan.Platform", "Snan.Input", "Snan.Settings",
                    "Snan.Water", "Snan.Audio", "Snan.Haptics", "Snan.Interaction",
                    "Unity.InputSystem", "Unity.XR.Interaction.Toolkit", "Unity.XR.CoreUtils", "Unity.Cinemachine"
                },
                versionDefines: XrVersionDefines),

            new SnanAsmdefSpec(
                name: "Snan.Ritual",
                rootNamespace: "Snan.Ritual",
                directoryPath: "Assets/_Snan/Scripts/Ritual",
                references: new[]
                {
                    "Snan.Core", "Snan.Input", "Snan.Interaction", "Snan.Water",
                    "Snan.Audio", "Snan.Haptics", "Snan.Localization", "Snan.Settings"
                }),

            new SnanAsmdefSpec(
                name: "Snan.UI",
                rootNamespace: "Snan.UI",
                directoryPath: "Assets/_Snan/Scripts/UI",
                references: new[]
                {
                    "Snan.Core", "Snan.Platform", "Snan.Input", "Snan.Localization",
                    "Snan.Settings", "Snan.Ritual",
                    "UnityEngine.UI", "Unity.TextMeshPro", "Unity.InputSystem", "Unity.XR.Interaction.Toolkit"
                },
                versionDefines: XrVersionDefines),

            new SnanAsmdefSpec(
                name: "Snan.NPC",
                rootNamespace: "Snan.NPC",
                directoryPath: "Assets/_Snan/Scripts/NPC",
                references: new[] { "Snan.Core", "Snan.Ritual", "Unity.Splines", "Unity.Mathematics", "Unity.AI.Navigation" }),

            new SnanAsmdefSpec(
                name: "Snan.Atmosphere",
                rootNamespace: "Snan.Atmosphere",
                directoryPath: "Assets/_Snan/Scripts/Atmosphere",
                references: new[] { "Snan.Core", "Snan.Ritual", "Unity.RenderPipelines.Universal.Runtime" }),

            new SnanAsmdefSpec(
                name: "Snan.Debug",
                rootNamespace: "Snan.Debug",
                directoryPath: "Assets/_Snan/Scripts/Debug",
                references: new[] { "Snan.Core", "Snan.Platform", "Snan.Settings", "Snan.Ritual", "Snan.Water", "Unity.InputSystem" }),

            new SnanAsmdefSpec(
                name: "Snan.Editor",
                rootNamespace: "Snan.Editor",
                directoryPath: "Assets/_Snan/Editor",
                references: new[]
                {
                    "Snan.Core", "Snan.Platform", "Snan.Input", "Snan.Player", "Snan.Interaction",
                    "Snan.Localization", "Snan.Settings", "Snan.Ritual", "Snan.Water", "Snan.Audio", "Snan.Haptics", "Snan.UI", "Snan.Atmosphere", "Snan.NPC",
                    "Unity.InputSystem", "UnityEngine.UI", "Unity.Splines",
                    "Unity.RenderPipelines.Core.Runtime",
                    "Unity.RenderPipelines.Universal.Runtime", "Unity.RenderPipelines.Universal.Editor",
                    "Unity.TextMeshPro", "Unity.TextMeshPro.Editor",
                    "Unity.XR.Interaction.Toolkit", "Unity.XR.CoreUtils"
                },
                includePlatforms: new[] { "Editor" },
                versionDefines: XrVersionDefines)
        };
    }
}
