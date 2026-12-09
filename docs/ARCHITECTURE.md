# System Architecture & Full Annotated Directory Tree (`docs/ARCHITECTURE.md`)

**Project:** *Amrit Snan — Nashik Simhastha* (`c:\Users\PRASAD BORADE\unity\Amrit_Snan`)  
**Engine:** Unity `6000.5.0f1` (`88b47c5e7076`) · **Render Pipeline:** Universal Render Pipeline (`17.5.0`, Linear Color Space)  
**Targets:** WebGL 2 (primary desktop browser WASD + Mouse / Gamepad) & Meta Quest 2 Standalone OpenXR (`#if SNAN_XR && !UNITY_WEBGL`)  
**Script Modules:** `15` runtime `.asmdef` assemblies + `1` Editor assembly (`Snan.Editor`) + `1` EditMode test assembly (`Snan.Tests.Editor`, `61/61` tests)  
**Localization:** `147` keys with `100%` parity across English (`en`), हिन्दी (`hi`), and मराठी (`mr`)

See [`README.md`](../README.md) for quick-start onboarding and [`docs/SCENES.md`](SCENES.md) for a complete breakdown of all `12` Unity scenes.

---

## 1. High-Level Runtime Architecture

The codebase enforces a **strict zero-circularity directed acyclic graph (DAG)** across `Assets/_Snan/Scripts/*`, anchored on a zero-dependency core assembly (`Snan.Core`).  
Every runtime system (UI, Audio, Water, Rituals, Atmosphere, NPCs, Flat Player, XR Rig) decouples through two primitives in `Snan.Core`:

1. **`Services` Locator (`O(1)` static `Dictionary<Type, object>`):**
   - Registered contracts: `ExperienceStateMachine` (`ExperienceStateMachine.cs`) plus the `11` service interfaces in `ServiceInterfaces.cs` (`ISettingsService`, `ILocalizationService`, `IInputRouter`, `IAudioService`, `IHapticsService`, `IUIService`, `IRitualDirector`, `IDipCounter`, `IAtmosphereService`, `IMantraService`, `IRigSwitcherService`), initialized via `IBootstrapModule` hooks.
2. **`EventBus` (Zero-Allocation Typed `readonly struct` Pub/Sub):**
   - All `20` events (`Events.cs`): `RitualStepChanged`, `DipCompleted`, `SubmergedChanged`, `LanguageChanged`, `SettingsChanged`, `PauseChanged`, `ExperienceStateChanged`, `InteractionFocusChanged`, `HoldProgressChanged`, `InputSchemeChanged`, `SubtitleChanged`, `MantraChanged`, `ScreenFadeRequested`, `MantraSkipRequested`, `MantraReciteRequested`, `MantraMusicStateChanged`, `ArghyaFacingStatusChanged`, `RitualStarted`, `ActiveRigChanged`, `ProcessionConchTriggered`.

### Runtime Boot, Rig Exclusivity & Ritual Flow
```text
00_Boot.unity  (or direct-Play fallback [SnanBootstrap] inside 01_Experience / 99_Sandbox_Test / Ram_kund1)
  └─ [SnanBootstrap] GameBootstrap.Awake() [DefaultExecutionOrder(-500), DontDestroyOnLoad]
       ├─ Initializes IBootstrapModule components by ascending InitOrder:
       │    0  -> PlatformBootstrapModule     (Desktop / WebGL .jslib / Mobile / OpenXR runtime detection)
       │    10 -> SettingsBootstrapModule     (SaveSystem JSON "snan.settings.v1" via PlayerPrefs)
       │    20 -> LocalizationBootstrapModule (Loads Resources/Localization/{en,hi,mr}.json)
       │    30 -> InputRouter                 (SnanInputActions, auto scheme detection, WebGL Esc pointer-lock guard)
       │    40 -> QualityService              (2s startup WebGL FPS probe + Low/Medium/High quality adjustment)
       │    50 -> SettingsApplier             (Applies mixer dB volumes, URP renderScale, FOV, quality & language)
       ├─ Direct Play inside gameplay scene (no BootScreenController):
       │    └─ Starts in ExperienceState.Boot -> UIManager enables HudController & RitualDirector auto-starts (press F1 for Main Menu)
       └─ 00_Boot.unity BootScreenController ("Click to begin" unlocks WebGL AudioContext)
            └─ Transitions to GameBootstrap.experienceSceneName (currently "01_Experience"; switch to "Ram_kund1" for release)
                 ├─ [SnanPlayerRigSwitcher] PlatformRigSwitcher [DefaultExecutionOrder(-350)]
                 │    └─ Guarantees strictly ONE active rig: FlatPlayer (SnanFlatPlayer) OR SnanXRRig (6DoF OpenXR)
                 │       & syncs AudioListener, SubmersionDetector, UnderwaterEffect, LensDroplets, WadingController,
                 │       InteractionProbe, IHapticsService, EventSystem UI module, and CanvasModeSwitcher
                 ├─ SnanUIRoot (UIManager [Order -300], 14 ScreenBase panels)
                 │    └─ LanguageSelect -> MainMenu (Flat/VR Mode) -> DipCountPicker (3/5/7) -> HUD / Mantra / Subtitle / Pause / Outro
                 └─ RitualDirector ([SnanManagers])
                      └─ 10 RitualStepSO steps: arrival -> pranam -> sankalp -> enter -> sprinkle -> mantra -> dips -> arghya -> deepdaan -> exit -> Outro
```

---

## 2. Assembly Definition (`.asmdef`) Module DAG (`17` Assemblies)

`SnanSetupPaths.cs` defines the `16` core assemblies (`Snan.Core`..`Snan.Debug` + `Snan.Editor`), and `Snan.Tests.Editor` is the `17`th EditMode test assembly:

| Assembly | Folder | Project Dependencies | Package / Define Constraints | Core Responsibility |
|---|---|---|---|---|
| `Snan.Core` | `Scripts/Core/` | *(none — `references: []`)* | None | `EventBus`, `Events` (`20`), `Enums` (`13`), `Services`, `ServiceInterfaces`, `ExperienceStateMachine`, `SaveSystem`, `GameBootstrap` |
| `Snan.Platform` | `Scripts/Platform/` | `Snan.Core` | `Unity.XR.Management`, `SNAN_XR` | `PlatformInfo`, `PlatformBootstrapModule`, `SnanPlatform.jslib` P/Invoke bridge |
| `Snan.Localization` | `Scripts/Localization/` | `Snan.Core` | None | `FlatJsonParser`, `LocalizationService` (`147` keys EN/HI/MR), `LocalizedAudioSet`, `LocalizedSpriteSet` |
| `Snan.Input` | `Scripts/Input/` | `Snan.Core` | `Unity.InputSystem` | `InputRouter` (KBM/Gamepad/XR actions, cached glyphs, WebGL focus & pointer-lock rules) |
| `Snan.Settings` | `Scripts/Settings/` | `Snan.Core`, `Snan.Platform` | `Unity.RenderPipelines.Universal.Runtime` | `SettingsModel`, `SettingsService`, `SettingsApplier`, `QualityService` |
| `Snan.Interaction` | `Scripts/Interaction/` | `Snan.Core`, `Snan.Input`, `Snan.Localization` | `Unity.XR.Interaction.Toolkit`, `SNAN_XR` | `IInteractable`, `RitualAnchor`, `HoldToConfirm`, center-screen `InteractionProbe` (+ XR & inside-trigger fallback) |
| `Snan.Audio` | `Scripts/Audio/` | `Snan.Core`, `Snan.Settings`, `Snan.Localization` | None | `AudioService` (12-source SFX pool, ducking, dB scaling), `StemPair`, `UnderwaterAudioBlend`, `AmbientZone`, `FootstepSurfaces`, `SubtitleSource` |
| `Snan.Haptics` | `Scripts/Haptics/` | `Snan.Core`, `Snan.Input`, `Snan.Settings` | `Unity.InputSystem`, `Unity.XR.Interaction.Toolkit`, `SNAN_XR` | `HapticsService` (XRI `HapticImpulsePlayer` per hand + `Gamepad.current` rumble) |
| `Snan.Water` | `Scripts/Water/` | `Snan.Core`, `Snan.Audio` | `URP`, `URP Core`, `SNAN_XR` (`XRI` versionDefine) | `IWaterSurface`, `WaterZone` static registry, `WaterSurfaceBinder`, `SubmersionDetector`, `UnderwaterEffect`, `LensDroplets`, `RipplePool`, `SplashVFX`, `FloatingOffering(Pool)`, `HandWaterInteraction` |
| `Snan.Player` | `Scripts/Player/` | `Core`, `Platform`, `Input`, `Settings`, `Water`, `Audio`, `Haptics`, `Interaction` | `InputSystem`, `XRI`, `XR.CoreUtils`, `Cinemachine`, `SNAN_XR` | `FlatPlayerController`, `XRRigController`, `PlatformRigSwitcher`, `HeadBob`, `WadingController`, `DipSequence`, `AssistedDip`, `VrComfortVignette` |
| `Snan.Ritual` | `Scripts/Ritual/` | `Core`, `Input`, `Interaction`, `Water`, `Audio`, `Haptics`, `Localization`, `Settings` | None | `RitualStepSO`, `RitualSequenceSO`, `RitualDirector`, `DipCounter`, `ArghyaStep`, `DeepdaanStep`, `MantraPlayer`, `BoundsGuard`, `PlayerSpawnPoint` |
| `Snan.Atmosphere` | `Scripts/Atmosphere/` | `Snan.Core`, `Snan.Ritual` | `Unity.RenderPipelines.Universal.Runtime` | `AtmosphereProfile`, `AtmosphereAnchor`, `AtmosphereController` (dawn progression preserving underwater fog) |
| `Snan.UI` | `Scripts/UI/` | `Core`, `Platform`, `Input`, `Localization`, `Settings`, `Ritual` | `UnityEngine.UI`, `TextMeshPro`, `InputSystem`, `XRI`, `SNAN_XR` | `UIManager`, `ScreenBase`, `14` Screen controllers, `ThemeSO`, `ITextRenderer` (`Tmp` vs `Prebaked`), `CanvasModeSwitcher`, `FadeCanvas`, `BootScreenController`, `Gate0SandboxController` |
| `Snan.NPC` | `Scripts/NPC/` | `Snan.Core`, `Snan.Ritual` | `Unity.Splines`, `Unity.Mathematics`, `Unity.AI.Navigation` | `SplineFollower`, `AmbientBather` FSM, `ProcessionDirector` + conch cue, `NpcPathMarker`, `ProcessionPathMarker` |
| `Snan.Debug` | `Scripts/Debug/` | `Core`, `Platform`, `Settings`, `Ritual`, `Water` | `Unity.InputSystem` | Assembly anchor reserved for Phase 11 runtime `FpsOverlay` / QA tooling |
| `Snan.Editor` | `Editor/` | `14` active runtime `Snan.*` (excl. `Debug`) | `Editor` only, `SNAN_XR` | `17` Editor scripts: scene builders (`SnanSceneBuilder`, `SnanRamkundSceneBuilder`), importers, generators & validators |
| `Snan.Tests.Editor` | `Tests/Editor/` | `14` active runtime `Snan.*` (excl. `Debug`) | `Editor` + `UNITY_INCLUDE_TESTS`, NUnit, `SNAN_XR` | `8` NUnit test files (`61` passing EditMode tests across Phases `1–10`) |

> **Critical Cross-Platform Compile Rule (`D5`):** Unity `.asmdef` `versionDefines` sets `SNAN_XR` whenever `com.unity.xr.interaction.toolkit` is present in `Packages/manifest.json` — **even during WebGL target builds**. Every XR-only symbol or API call MUST be wrapped in `#if SNAN_XR && !UNITY_WEBGL`.

---

## 3. Core Subsystem Architecture & Custom Shaders

- **Water & Shaders (`Assets/_Snan/Shaders/`):**
  - `Snan/Water` (`Snan_Water.shader`): URP `#pragma target 2.0`, dual scrolling normal maps (`WaterNormal_A/B.png`), vertex-color `R` shallow-to-deep gradient, vertex-color `G` shoreline foam, Schlick fresnel, sky reflection (`unity_SpecCube0`), `Cull Off` with distinct `_UndersideColor`, and **zero** `_CameraDepthTexture` or grab-pass usage (WebGL 2 & Quest 2 safe).
  - `Snan/Ripple` (`Snan_Ripple.shader`): Additive/alpha-blended concentric ripples pooled in `RipplePool` (`24` quads).
  - `Snan/Droplets` (`Snan_Droplets.shader`): Camera-attached emergence droplet overlay fading over `4 s`.
  - `Snan/UIOrnament` (`Snan_UI_Ornament.shader`): Polar UV rotation for `DipCountPickerScreen` lotus rosette.
  - `Snan/VrComfortVignette` (`Snan_VrComfortVignette.shader`): Stereo-instanced URP tunnel vignette driven by `VrComfortVignette` via `MaterialPropertyBlock` (zero post-processing).
- **Audio & Haptics (`Snan.Audio`, `Snan.Haptics`):**
  - `SnanMixer.mixer` (`Master`, `Music`, `Ambience`, `SFX`, `Voice`, `UI`) with 6 exposed parameters (`MasterVol`..`UiVol`) and `Normal`/`Underwater` snapshots (lowpass `500 Hz`).
  - `UnderwaterAudioBlend` crossfades `StemPair` dry/muffled river stems over `0.15 s` + `Underwater_Rumble` as the universal WebGL-safe path, adding mixer snapshots outside WebGL (`#if !UNITY_WEBGL`). `AudioService` automatically falls back to direct `AudioSource.volume` scaling if exposed params are unavailable.
- **UI & Devanagari Localization (`Snan.UI`, `Snan.Localization`, `Tools/PrebakeText/`):**
  - `ThemeSO` (`SnanDefaultTheme.asset` in `Data/Themes/`) enforces the **Royal Plum & Gold** palette (`#2B0549`, `#7B297D`, `#E87888`, `#EEC48B`, `#EAE8E5` + `#8E244D`).
  - `CanvasModeSwitcher` switches `SnanUIRoot` cleanly between `ScreenSpaceOverlay` (`1920x1080`) and XR `WorldSpace` (`1.6 m`, scale `0.001`, `TrackedDeviceGraphicRaycaster`).
  - `ITextRenderer` lets users/QA switch live between `TmpTextRenderer` (7 SIL OFL Dynamic `_SDF.asset` fonts) and `PrebakedTextRenderer` (Gate-0 Fallback B PNG sprite manifest generated by `Tools/PrebakeText/prebake_strings.py`).
- **6DoF VR & Flat Parity (`Snan.Player`, `Snan.Ritual`):**
  - `DipCounter` listens strictly to `SubmergedChanged` (`>= 0.6 s` submerged + emerge, `1.5 s` cooldown). Thus flat-screen `DipSequence` (`F` key) and 6DoF VR physical head-lowering (no button needed) share the exact same dip-counting pipeline; `AssistedDip` provides an optional fade-teleport blink dip for seated VR accessibility.

---

## 4. Blender -> Unity Digital Twin Pipeline (`Ram_kund1.unity`)

1. **Blender Master (`Ramkund_Blender_Master/Ramkund_Godavari_Master.blend`):**
   - Preserves original baseline in `Backup/Ramkund_Original_Backup.blend`.
   - Exports `9` modular, lighting-independent FBXs (`Unity_Exports/01_TERRAIN.fbx`..`10_STREET_PROPS.fbx`, `-Z` Forward, `Y` Up, `1 BU = 1 m`, `0` lights/cameras) containing `15` preserved Nashik temples, `405` reconstructed 1–5 storey buildings, `5` water surface meshes, `83` broadleaf trees, `200` shrubs, `7` wooden river boats, and ghats/bridges.
2. **Unity Importer (`SnanRamkundImporter.cs` — `Snan > Setup > Import Ramkund FBXs & Extract Materials`):**
   - Imports FBXs at `globalScale = 1` with `importCameras = false`, `importLights = false`, `addCollider = false`.
   - Extracts `.fbm` textures per FBX plus `100` unified texture files (`Assets/_Snan/Art/Environment/Textures/`), configures the `67` editable URP Lit `.mat` files (`Assets/_Snan/Art/Environment/Models/Materials/`) + `Materials/` with foliage Alpha Clipping (`Cutoff = 0.38`, double-sided) and GPU Instancing, and creates `Assets/_Snan/Art/Environment/Materials/Snan_GodavariWater.mat` (`Snan/Water`).
3. **Scene Builder (`SnanRamkundSceneBuilder.cs` — `Snan > Setup > Build Ram_kund1 Scene`):**
   - Unpacks all `9` FBXs completely (`PrefabUnpackMode.Completely`) under `GODAVARI_ENVIRONMENT` in `Assets/_Snan/Scenes/Ram_kund1.unity`.
   - Assigns `Ground` (`8`) + non-trigger `MeshCollider` + `Static` flags + XR `TeleportationArea` on `01_TERRAIN`, `03_GHATS`, `07_ROADS_AND_PATHWAYS`.
   - Assigns solid `MeshCollider`s to temples/buildings/props (`10_STREET_PROPS` non-static), trunk `CapsuleCollider`s to `VEG_TREE_*`, wraps all `5` river meshes in `WaterZone` + `WaterSurfaceBinder`, raycasts `PlayerSpawn` (`Plaza_Ramghat_Main`) and all `6` `RitualAnchor`s onto `Water_Ramkund_LaxmanKund`, sets `SnanFlatPlayer` `stepOffset = 0.48f`, and validates `Ram_kund1.unity` with `SnanSceneValidator` (`2,984` `MeshRenderer`s (`2,973` serialized + `11` prefab-nested), `0` null materials, `0` errors, `0` warnings per `Logs/RamkundBuild5.log`).

---

## 5. Top-Level Workspace Structure (`c:\Users\PRASAD BORADE\unity\Amrit_Snan`)

```text
c:\Users\PRASAD BORADE\unity\Amrit_Snan\
+---Assets\                                # Tracked Unity assets, _Snan runtime/editor/tests, URP settings, TMP, XR & legacy packs
+---docs\                                  # Project documentation: architecture, scenes, progress, decisions, changelog, credits, L10N & manual steps
+---Packages\                              # Unity Package Manager (UPM) manifest.json & packages-lock.json
+---ProjectSettings\                       # Unity project-wide configuration (scenes, layers, quality, graphics, XR, physics)
+---Ramkund_Blender_Master\                # Authoritative Blender source, CC0 texture library, docs & 9 modular FBX exports
+---Tools\                                 # Offline Python developer utilities (PrebakeText Devanagari rasterizer)
|-- README.md                              # Primary onboarding guide for new developers, users & agents
`-- Shahi-Snan-XR_Master-Project-Document.md # Original v1.0 pre-production specification (with updated top banner)

Generated / Git-Ignored Cache & IDE Files (auto-managed by Unity & Visual Studio):
- Library\                                 # Unity imported asset cache, shader cache, PackageCache & Bee build artifacts
- Logs\                                    # Unity Editor & batchmode logs (e.g., Logs\RamkundBuild5.log)
- Temp\                                    # Transient Unity Editor/Worker session & lock files
- obj\                                     # Intermediate C# compiler assemblies & debug symbols
- .vs\                                     # Visual Studio IDE IntelliSense & workspace state
- UserSettings\                            # Local developer Unity Editor window layouts & search preferences
- Amrit_Snan.sln & *.csproj                # Auto-regenerated Visual Studio solution and per-assembly C# project files
```

---

## 6. Complete Live Annotated `tree /f /a` Project Listing

> **Coverage Note:** Generated directly from live Windows `cmd /c tree /f /a` across every tracked non-cache folder in `c:\Users\PRASAD BORADE\unity\Amrit_Snan\` (`215` directories, `1,245` non-`.meta` files, plus root workspace & `Assets\` root files). Companion Unity `.meta` sidecar files (storing GUID and importer metadata beside every file/folder under `Assets/` and `Packages/`) are omitted solely for readability.

### 6.1 Root Files & `Assets\` Root Files

```text
=== Top-Level Root Files ===
c:\Users\PRASAD BORADE\unity\Amrit_Snan\                                  # Unity project root
|-- .vsconfig                                                             # Visual Studio workload/component configuration JSON for Unity C# development
|-- Amrit_Snan.sln                                                        # Auto-generated Visual Studio solution referencing all 18 C# projects
|-- Assembly-CSharp-Editor.csproj                                         # Unity-generated C# IDE project for default Editor scripts (auto-regenerated)
|-- Assembly-CSharp.csproj                                                # Unity-generated C# IDE project for default Runtime scripts (auto-regenerated)
|-- README.md                                                             # Primary repository onboarding README: quick start, controls, Editor menus, status & 14-doc index
|-- Shahi-Snan-XR_Master-Project-Document.md                              # Original v1.0 pre-production specification (with updated top implementation status banner)
|-- Snan.Atmosphere.csproj                                                # Unity-generated C# IDE project file for Snan.Atmosphere (auto-regenerated)
|-- Snan.Audio.csproj                                                     # Unity-generated C# IDE project file for Snan.Audio (auto-regenerated)
|-- Snan.Core.csproj                                                      # Unity-generated C# IDE project file for Snan.Core (auto-regenerated)
|-- Snan.Debug.csproj                                                     # Unity-generated C# IDE project file for Snan.Debug (auto-regenerated)
|-- Snan.Editor.csproj                                                    # Unity-generated C# IDE project file for Snan.Editor (auto-regenerated)
|-- Snan.Haptics.csproj                                                   # Unity-generated C# IDE project file for Snan.Haptics (auto-regenerated)
|-- Snan.Input.csproj                                                     # Unity-generated C# IDE project file for Snan.Input (auto-regenerated)
|-- Snan.Interaction.csproj                                               # Unity-generated C# IDE project file for Snan.Interaction (auto-regenerated)
|-- Snan.Localization.csproj                                              # Unity-generated C# IDE project file for Snan.Localization (auto-regenerated)
|-- Snan.NPC.csproj                                                       # Unity-generated C# IDE project file for Snan.NPC (auto-regenerated)
|-- Snan.Platform.csproj                                                  # Unity-generated C# IDE project file for Snan.Platform (auto-regenerated)
|-- Snan.Player.csproj                                                    # Unity-generated C# IDE project file for Snan.Player (auto-regenerated)
|-- Snan.Ritual.csproj                                                    # Unity-generated C# IDE project file for Snan.Ritual (auto-regenerated)
|-- Snan.Settings.csproj                                                  # Unity-generated C# IDE project file for Snan.Settings (auto-regenerated)
|-- Snan.Tests.Editor.csproj                                              # Unity-generated C# IDE project file for Snan.Tests.Editor (auto-regenerated)
|-- Snan.UI.csproj                                                        # Unity-generated C# IDE project file for Snan.UI (auto-regenerated)
`-- Snan.Water.csproj                                                     # Unity-generated C# IDE project file for Snan.Water (auto-regenerated)

=== Assets/ Root Files (excluding .meta) ===
Assets\|-- InputSystem_Actions.inputactions                               # Default Unity 6 URP template InputActionAsset (unused; _Snan uses Assets/_Snan/Input/SnanInputActions.inputactions)
Assets\`-- Readme.asset                                                   # Default Unity URP Empty Template ScriptableObject displayed by TutorialInfo ReadmeEditor
```

---

### 6.2 Core Project Folders (`docs`, `Tools`, `Packages`, `ProjectSettings`, `Ramkund_Blender_Master`, `Assets\_Snan`)

```text
=== tree /f /a docs ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\DOCS                              # Project documentation suite (architecture, scenes, progress, decisions, changelog, credits, L10N & manual steps)
    ARCHITECTURE.md                                                       # System architecture, 17-asmdef DAG, 20 EventBus events, Blender-to-Unity pipeline & full annotated tree /f /a
    CHANGELOG.md                                                          # Chronological phase & release changelog (Phase 0 through Ramkund integration & documentation suite)
    CREDITS.md                                                            # Cultural disclaimer, SIL OFL fonts, CC0 Poly Haven assets, shaders, placeholder audio & package ledger
    DECISIONS.md                                                          # Architectural decisions (D1-D36) & Master Doc conflict resolutions (C1-C18)
    ENVIRONMENT_INTEGRATION.md                                            # Environment Integration Contract (14 markers, layers, 01_Experience & Ram_kund1 workflows, validator rules)
    L10N_REVIEW.md                                                        # Native-speaker review tracker for all 147 localization keys across EN, HI & MR
    MANUAL_STEPS.md                                                       # Unity Editor manual setup & Phase 11 pre-release checklists (URP assets, WebGL/Quest settings, audio, QA)
    PROGRESS.md                                                           # Milestone status table across Phases 0-11 & Ramkund digital twin integration
    SCENES.md                                                             # Complete breakdown of all 12 Unity scenes (Build Settings order, root hierarchies, coordinates & markers)

=== tree /f /a Tools ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\TOOLS                             # Offline developer utilities outside Unity Assets (PrebakeText Devanagari sprite generator)
\---PrebakeText                                                           # Python + Pillow/libraqm Devanagari fallback PNG sprite generator (Gate-0 Fallback B)
    |   prebake_strings.py                                                # Python + Pillow/libraqm script baking HI/MR strings into RGBA PNG sprites & manifest.json (Fallback B)
    |   README.md                                                         # Setup & CLI guide for the PrebakeText Devanagari fallback sprite generator
    \---__pycache__                                                       # Local Python 3.13 compiled bytecode cache generated when running prebake_strings.py
            prebake_strings.cpython-313.pyc                               # Compiled Python 3.13 bytecode cache generated locally for prebake_strings.py

=== tree /f /a Packages ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\PACKAGES                          # Unity Package Manager (UPM) manifest.json & packages-lock.json
    manifest.json                                                         # UPM package dependencies (URP 17.5, XRI 3.7, OpenXR 1.19, Meta OpenXR 2.7, Cinemachine 3.1.8, Splines 2.9.2, Unity MCP)
    packages-lock.json                                                    # Pinned resolved UPM package versions, commits & transitive dependency graph

=== tree /f /a ProjectSettings ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\PROJECTSETTINGS                   # Unity project-wide configuration assets (BuildSettings, Layers, Quality, URP, XR & PlayerSettings)
    AudioManager.asset                                                    # Unity global Audio Settings (speaker mode, DSP buffer size, virtual/real voice limits)
    ClusterInputManager.asset                                             # Unity Cluster Input settings (unused default)
    DynamicsManager.asset                                                 # Unity 3D PhysX settings & Layer Collision Matrix
    EditorBuildSettings.asset                                             # Enabled Build Settings scenes: 0=00_Boot, 1=01_Experience, 2=99_Sandbox_Test, 3=Ram_kund1
    EditorSettings.asset                                                  # Unity Editor serialization mode, asset pipeline & enter-play-mode options
    GraphicsSettings.asset                                                # Unity Graphics settings, always-included shaders & render pipeline globals
    InputManager.asset                                                    # Legacy Input Manager axes (kept alongside activeInputHandler=1 New Input System)
    MemorySettings.asset                                                  # Platform memory allocator configuration asset
    MultiplayerManager.asset                                              # Unity Multiplayer/Network project settings (unused default)
    NavMeshAreas.asset                                                    # Unity AI Navigation area cost & layer definitions
    PackageManagerSettings.asset                                          # Project-scoped Package Manager registry & scoped settings
    Physics2DSettings.asset                                               # Unity 2D physics settings (unused default)
    PhysicsCoreProjectSettings2D.asset                                    # Unity 2D physics core project settings (unused default)
    PresetManager.asset                                                   # Default Unity importer Preset bindings
    ProjectSettings.asset                                                 # Core PlayerSettings (Amrit_Snan, Linear color space, Input System, WebGL & Android/Quest baseline flags)
    ProjectVersion.txt                                                    # Pinned Unity Editor version: 6000.5.0f1 (88b47c5e7076)
    QualitySettings.asset                                                 # Project Quality tiers (currently template Mobile/PC; awaiting Snan Low/Medium/High URP tiers in Phase 11)
    SceneTemplateSettings.json                                            # New-scene template defaults for Unity Editor
    ShaderGraphSettings.asset                                             # Shader Graph project-wide shader generation & target settings
    TagManager.asset                                                      # Custom layer definitions (4=Water, 8=Ground, 9=Interactable, 10=NPC, 11=Player) & tags
    TimeManager.asset                                                     # Unity Fixed Timestep (0.02 s) & time-scale settings
    UnityConnectSettings.asset                                            # Unity Cloud/Services connection toggles (disabled)
    URPProjectSettings.asset                                              # URP package-level project preferences
    VersionControlSettings.asset                                          # Unity Version Control / Plastic / Meta serialization settings
    VFXManager.asset                                                      # Unity Visual Effect Graph project settings (unused default)
    XRSettings.asset                                                      # Unity XR Plug-in Management project-level configuration flags

=== tree /f /a Ramkund_Blender_Master ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\RAMKUND_BLENDER_MASTER            # Authoritative Blender 3D source scene, CC0 Poly Haven source library, documentation & 9 modular FBX exports
|   Ramkund_Godavari_Master.blend                                         # Master editable Blender 3D scene for Panchavati, Ramkund & Godavari Ghat
|   Ramkund_Godavari_Master.blend1                                        # Blender automatic incremental backup of Ramkund_Godavari_Master.blend
+---Assets                                                                # Curated CC0 Poly Haven PBR texture packs, trees, shrubs & street props for Blender
|   +---Materials                                                         # CC0 Poly Haven PBR surface texture packs organized by architectural category
|   |   +---Concrete                                                      # Concrete surface PBR texture source pack
|   |   |   \---rough_concrete                                            # CC0 Poly Haven rough_concrete 1K maps (AO/Diff/Nor/Rough) for concrete terrace slabs
|   |   |           rough_concrete_ao_1k.jpg                              # CC0 Poly Haven 1K/2K PBR texture map (rough_concrete_ao_1k.jpg)
|   |   |           rough_concrete_diff_1k.jpg                            # CC0 Poly Haven 1K/2K PBR texture map (rough_concrete_diff_1k.jpg)
|   |   |           rough_concrete_nor_gl_1k.jpg                          # CC0 Poly Haven 1K/2K PBR texture map (rough_concrete_nor_gl_1k.jpg)
|   |   |           rough_concrete_rough_1k.jpg                           # CC0 Poly Haven 1K/2K PBR texture map (rough_concrete_rough_1k.jpg)
|   |   +---Ground                                                        # Ground and road surface PBR texture source packs
|   |   |   +---aerial_grass_rock                                         # CC0 Poly Haven aerial_grass_rock 1K maps for riverbank grass
|   |   |   |       aerial_grass_rock_ao_1k.jpg                           # CC0 Poly Haven 1K/2K PBR texture map (aerial_grass_rock_ao_1k.jpg)
|   |   |   |       aerial_grass_rock_diff_1k.jpg                         # CC0 Poly Haven 1K/2K PBR texture map (aerial_grass_rock_diff_1k.jpg)
|   |   |   |       aerial_grass_rock_nor_gl_1k.jpg                       # CC0 Poly Haven 1K/2K PBR texture map (aerial_grass_rock_nor_gl_1k.jpg)
|   |   |   |       aerial_grass_rock_rough_1k.jpg                        # CC0 Poly Haven 1K/2K PBR texture map (aerial_grass_rock_rough_1k.jpg)
|   |   |   +---stone_pavers                                              # CC0 Poly Haven stone_pavers 2K maps for urban stone ground
|   |   |   |       stone_pavers_ao_2k.jpg                                # CC0 Poly Haven 1K/2K PBR texture map (stone_pavers_ao_2k.jpg)
|   |   |   |       stone_pavers_diff_2k.jpg                              # CC0 Poly Haven 1K/2K PBR texture map (stone_pavers_diff_2k.jpg)
|   |   |   |       stone_pavers_nor_gl_2k.jpg                            # CC0 Poly Haven 1K/2K PBR texture map (stone_pavers_nor_gl_2k.jpg)
|   |   |   |       stone_pavers_rough_2k.jpg                             # CC0 Poly Haven 1K/2K PBR texture map (stone_pavers_rough_2k.jpg)
|   |   |   \---worn_asphalt                                              # CC0 Poly Haven worn_asphalt 2K maps for Nashik roads & parking
|   |   |           worn_asphalt_ao_2k.jpg                                # CC0 Poly Haven 1K/2K PBR texture map (worn_asphalt_ao_2k.jpg)
|   |   |           worn_asphalt_diff_2k.jpg                              # CC0 Poly Haven 1K/2K PBR texture map (worn_asphalt_diff_2k.jpg)
|   |   |           worn_asphalt_nor_gl_2k.jpg                            # CC0 Poly Haven 1K/2K PBR texture map (worn_asphalt_nor_gl_2k.jpg)
|   |   |           worn_asphalt_rough_2k.jpg                             # CC0 Poly Haven 1K/2K PBR texture map (worn_asphalt_rough_2k.jpg)
|   |   +---Plaster                                                       # Nashik architectural wall plaster PBR texture source packs
|   |   |   +---blue_plaster_weathered                                    # CC0 Poly Haven faded pastel blue weathered plaster 1K maps
|   |   |   |       blue_plaster_weathered_ao_1k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (blue_plaster_weathered_ao_1k.jpg)
|   |   |   |       blue_plaster_weathered_diff_1k.jpg                    # CC0 Poly Haven 1K/2K PBR texture map (blue_plaster_weathered_diff_1k.jpg)
|   |   |   |       blue_plaster_weathered_nor_gl_1k.jpg                  # CC0 Poly Haven 1K/2K PBR texture map (blue_plaster_weathered_nor_gl_1k.jpg)
|   |   |   |       blue_plaster_weathered_rough_1k.jpg                   # CC0 Poly Haven 1K/2K PBR texture map (blue_plaster_weathered_rough_1k.jpg)
|   |   |   +---grey_plaster_02                                           # CC0 Poly Haven weathered grey cement plaster 1K maps
|   |   |   |       grey_plaster_02_ao_1k.jpg                             # CC0 Poly Haven 1K/2K PBR texture map (grey_plaster_02_ao_1k.jpg)
|   |   |   |       grey_plaster_02_diff_1k.jpg                           # CC0 Poly Haven 1K/2K PBR texture map (grey_plaster_02_diff_1k.jpg)
|   |   |   |       grey_plaster_02_nor_gl_1k.jpg                         # CC0 Poly Haven 1K/2K PBR texture map (grey_plaster_02_nor_gl_1k.jpg)
|   |   |   |       grey_plaster_02_rough_1k.jpg                          # CC0 Poly Haven 1K/2K PBR texture map (grey_plaster_02_rough_1k.jpg)
|   |   |   +---plastered_stone_wall                                      # CC0 Poly Haven aged stone wada plaster wall 1K maps
|   |   |   |       plastered_stone_wall_ao_1k.jpg                        # CC0 Poly Haven 1K/2K PBR texture map (plastered_stone_wall_ao_1k.jpg)
|   |   |   |       plastered_stone_wall_diff_1k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (plastered_stone_wall_diff_1k.jpg)
|   |   |   |       plastered_stone_wall_nor_gl_1k.jpg                    # CC0 Poly Haven 1K/2K PBR texture map (plastered_stone_wall_nor_gl_1k.jpg)
|   |   |   |       plastered_stone_wall_rough_1k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (plastered_stone_wall_rough_1k.jpg)
|   |   |   +---red_plaster_weathered                                     # CC0 Poly Haven dusty pink/terracotta plaster 1K maps
|   |   |   |       red_plaster_weathered_ao_1k.jpg                       # CC0 Poly Haven 1K/2K PBR texture map (red_plaster_weathered_ao_1k.jpg)
|   |   |   |       red_plaster_weathered_diff_1k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (red_plaster_weathered_diff_1k.jpg)
|   |   |   |       red_plaster_weathered_nor_gl_1k.jpg                   # CC0 Poly Haven 1K/2K PBR texture map (red_plaster_weathered_nor_gl_1k.jpg)
|   |   |   |       red_plaster_weathered_rough_1k.jpg                    # CC0 Poly Haven 1K/2K PBR texture map (red_plaster_weathered_rough_1k.jpg)
|   |   |   +---rough_plaster_brick                                       # CC0 Poly Haven old brick & peeling plaster 1K maps
|   |   |   |       rough_plaster_brick_ao_1k.jpg                         # CC0 Poly Haven 1K/2K PBR texture map (rough_plaster_brick_ao_1k.jpg)
|   |   |   |       rough_plaster_brick_diff_1k.jpg                       # CC0 Poly Haven 1K/2K PBR texture map (rough_plaster_brick_diff_1k.jpg)
|   |   |   |       rough_plaster_brick_nor_gl_1k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (rough_plaster_brick_nor_gl_1k.jpg)
|   |   |   |       rough_plaster_brick_rough_1k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (rough_plaster_brick_rough_1k.jpg)
|   |   |   +---white_plaster_rough_01                                    # CC0 Poly Haven warm cream limewash plaster 1K maps
|   |   |   |       white_plaster_rough_01_ao_1k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (white_plaster_rough_01_ao_1k.jpg)
|   |   |   |       white_plaster_rough_01_diff_1k.jpg                    # CC0 Poly Haven 1K/2K PBR texture map (white_plaster_rough_01_diff_1k.jpg)
|   |   |   |       white_plaster_rough_01_nor_gl_1k.jpg                  # CC0 Poly Haven 1K/2K PBR texture map (white_plaster_rough_01_nor_gl_1k.jpg)
|   |   |   |       white_plaster_rough_01_rough_1k.jpg                   # CC0 Poly Haven 1K/2K PBR texture map (white_plaster_rough_01_rough_1k.jpg)
|   |   |   \---yellow_plaster_02                                         # CC0 Poly Haven butter-yellow/ochre plaster 1K maps
|   |   |           yellow_plaster_02_ao_1k.jpg                           # CC0 Poly Haven 1K/2K PBR texture map (yellow_plaster_02_ao_1k.jpg)
|   |   |           yellow_plaster_02_diff_1k.jpg                         # CC0 Poly Haven 1K/2K PBR texture map (yellow_plaster_02_diff_1k.jpg)
|   |   |           yellow_plaster_02_nor_gl_1k.jpg                       # CC0 Poly Haven 1K/2K PBR texture map (yellow_plaster_02_nor_gl_1k.jpg)
|   |   |           yellow_plaster_02_rough_1k.jpg                        # CC0 Poly Haven 1K/2K PBR texture map (yellow_plaster_02_rough_1k.jpg)
|   |   +---Roofs                                                         # Indian roof material PBR texture source packs
|   |   |   +---clay_roof_tiles_02                                        # CC0 Poly Haven terracotta wada roof tile 1K maps
|   |   |   |       clay_roof_tiles_02_ao_1k.jpg                          # CC0 Poly Haven 1K/2K PBR texture map (clay_roof_tiles_02_ao_1k.jpg)
|   |   |   |       clay_roof_tiles_02_diff_1k.jpg                        # CC0 Poly Haven 1K/2K PBR texture map (clay_roof_tiles_02_diff_1k.jpg)
|   |   |   |       clay_roof_tiles_02_nor_gl_1k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (clay_roof_tiles_02_nor_gl_1k.jpg)
|   |   |   |       clay_roof_tiles_02_rough_1k.jpg                       # CC0 Poly Haven 1K/2K PBR texture map (clay_roof_tiles_02_rough_1k.jpg)
|   |   |   +---grey_roof_01                                              # CC0 Poly Haven dark slate roof 1K maps
|   |   |   |       grey_roof_01_ao_1k.jpg                                # CC0 Poly Haven 1K/2K PBR texture map (grey_roof_01_ao_1k.jpg)
|   |   |   |       grey_roof_01_diff_1k.jpg                              # CC0 Poly Haven 1K/2K PBR texture map (grey_roof_01_diff_1k.jpg)
|   |   |   |       grey_roof_01_nor_gl_1k.jpg                            # CC0 Poly Haven 1K/2K PBR texture map (grey_roof_01_nor_gl_1k.jpg)
|   |   |   |       grey_roof_01_rough_1k.jpg                             # CC0 Poly Haven 1K/2K PBR texture map (grey_roof_01_rough_1k.jpg)
|   |   |   +---rusty_corrugated_iron                                     # CC0 Poly Haven rusted corrugated metal roof sheet 1K maps
|   |   |   |       rusty_corrugated_iron_ao_1k.jpg                       # CC0 Poly Haven 1K/2K PBR texture map (rusty_corrugated_iron_ao_1k.jpg)
|   |   |   |       rusty_corrugated_iron_diff_1k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (rusty_corrugated_iron_diff_1k.jpg)
|   |   |   |       rusty_corrugated_iron_nor_gl_1k.jpg                   # CC0 Poly Haven 1K/2K PBR texture map (rusty_corrugated_iron_nor_gl_1k.jpg)
|   |   |   |       rusty_corrugated_iron_rough_1k.jpg                    # CC0 Poly Haven 1K/2K PBR texture map (rusty_corrugated_iron_rough_1k.jpg)
|   |   |   \---worn_corrugated_iron                                      # CC0 Poly Haven galvanized/blue-grey corrugated metal roof sheet 1K maps
|   |   |           worn_corrugated_iron_ao_1k.jpg                        # CC0 Poly Haven 1K/2K PBR texture map (worn_corrugated_iron_ao_1k.jpg)
|   |   |           worn_corrugated_iron_diff_1k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (worn_corrugated_iron_diff_1k.jpg)
|   |   |           worn_corrugated_iron_nor_gl_1k.jpg                    # CC0 Poly Haven 1K/2K PBR texture map (worn_corrugated_iron_nor_gl_1k.jpg)
|   |   |           worn_corrugated_iron_rough_1k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (worn_corrugated_iron_rough_1k.jpg)
|   |   \---Stone                                                         # Ghat sandstone & wet basalt PBR texture source packs
|   |       +---sandstone_blocks_04                                       # CC0 Poly Haven warm ghat plaza sandstone block 2K maps
|   |       |       sandstone_blocks_04_ao_2k.jpg                         # CC0 Poly Haven 1K/2K PBR texture map (sandstone_blocks_04_ao_2k.jpg)
|   |       |       sandstone_blocks_04_diff_2k.jpg                       # CC0 Poly Haven 1K/2K PBR texture map (sandstone_blocks_04_diff_2k.jpg)
|   |       |       sandstone_blocks_04_nor_gl_2k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (sandstone_blocks_04_nor_gl_2k.jpg)
|   |       |       sandstone_blocks_04_rough_2k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (sandstone_blocks_04_rough_2k.jpg)
|   |       \---seaworn_sandstone_brick                                   # CC0 Poly Haven weathered ghat step, bridge & wet waterline 2K maps
|   |               seaworn_sandstone_brick_ao_2k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (seaworn_sandstone_brick_ao_2k.jpg)
|   |               seaworn_sandstone_brick_diff_2k.jpg                   # CC0 Poly Haven 1K/2K PBR texture map (seaworn_sandstone_brick_diff_2k.jpg)
|   |               seaworn_sandstone_brick_nor_gl_2k.jpg                 # CC0 Poly Haven 1K/2K PBR texture map (seaworn_sandstone_brick_nor_gl_2k.jpg)
|   |               seaworn_sandstone_brick_rough_2k.jpg                  # CC0 Poly Haven 1K/2K PBR texture map (seaworn_sandstone_brick_rough_2k.jpg)
|   +---Props                                                             # CC0 Poly Haven street furniture, shopfront & utility glTF prop assets for Blender
|   |   +---Boats                                                         # Empty reserved folder for boat prop sources (final 7 wooden boats are packed in Ramkund_Godavari_Master.blend)
|   |   +---Shopfronts                                                    # Commercial shopfront CC0 glTF prop assets
|   |   |   \---rollershutter_door                                        # CC0 Poly Haven rollershutter_door 1K glTF model & textures
|   |   |       |   rollershutter_door.bin                                # CC0 Poly Haven glTF binary geometry buffer (rollershutter_door.bin)
|   |   |       |   rollershutter_door_1k.gltf                            # CC0 Poly Haven 1K glTF 3D prop/shrub model (rollershutter_door_1k.gltf)
|   |   |       \---textures                                              # Source PBR texture maps belonging to rollershutter_door
|   |   |               rollershutter_door_arm_1k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (rollershutter_door_arm_1k.jpg)
|   |   |               rollershutter_door_diff_1k.jpg                    # CC0 Poly Haven 1K/2K PBR texture map (rollershutter_door_diff_1k.jpg)
|   |   |               rollershutter_door_graffiti_diff_1k.jpg           # CC0 Poly Haven 1K/2K PBR texture map (rollershutter_door_graffiti_diff_1k.jpg)
|   |   |               rollershutter_door_nor_gl_1k.jpg                  # CC0 Poly Haven 1K/2K PBR texture map (rollershutter_door_nor_gl_1k.jpg)
|   |   +---Street_Furniture                                              # Street & ghat roadside furniture CC0 glTF assets
|   |   |   +---concrete_road_barrier                                     # CC0 Poly Haven concrete_road_barrier 1K glTF model & textures
|   |   |   |   |   concrete_road_barrier.bin                             # CC0 Poly Haven glTF binary geometry buffer (concrete_road_barrier.bin)
|   |   |   |   |   concrete_road_barrier_1k.gltf                         # CC0 Poly Haven 1K glTF 3D prop/shrub model (concrete_road_barrier_1k.gltf)
|   |   |   |   \---textures                                              # Source PBR texture maps belonging to concrete_road_barrier
|   |   |   |           concrete_road_barrier_arm_1k.jpg                  # CC0 Poly Haven 1K/2K PBR texture map (concrete_road_barrier_arm_1k.jpg)
|   |   |   |           concrete_road_barrier_diff_1k.jpg                 # CC0 Poly Haven 1K/2K PBR texture map (concrete_road_barrier_diff_1k.jpg)
|   |   |   |           concrete_road_barrier_nor_gl_1k.jpg               # CC0 Poly Haven 1K/2K PBR texture map (concrete_road_barrier_nor_gl_1k.jpg)
|   |   |   \---planter_box_01                                            # CC0 Poly Haven planter_box_01 1K glTF model & textures
|   |   |       |   planter_box_01.bin                                    # CC0 Poly Haven glTF binary geometry buffer (planter_box_01.bin)
|   |   |       |   planter_box_01_1k.gltf                                # CC0 Poly Haven 1K glTF 3D prop/shrub model (planter_box_01_1k.gltf)
|   |   |       \---textures                                              # Source PBR texture maps belonging to planter_box_01
|   |   |               planter_box_01_arm_1k.jpg                         # CC0 Poly Haven 1K/2K PBR texture map (planter_box_01_arm_1k.jpg)
|   |   |               planter_box_01_diff_1k.jpg                        # CC0 Poly Haven 1K/2K PBR texture map (planter_box_01_diff_1k.jpg)
|   |   |               planter_box_01_nor_gl_1k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (planter_box_01_nor_gl_1k.jpg)
|   |   \---Utility_Objects                                               # Urban utility CC0 glTF prop assets
|   |       +---Barrel_01                                                 # CC0 Poly Haven Barrel_01 1K glTF model & textures
|   |       |   |   Barrel_01.bin                                         # CC0 Poly Haven glTF binary geometry buffer (Barrel_01.bin)
|   |       |   |   Barrel_01_1k.gltf                                     # CC0 Poly Haven 1K glTF 3D prop/shrub model (Barrel_01_1k.gltf)
|   |       |   \---textures                                              # Source PBR texture maps belonging to Barrel_01
|   |       |           Barrel_01_explosive_arm_1k.jpg                    # CC0 Poly Haven 1K/2K PBR texture map (Barrel_01_explosive_arm_1k.jpg)
|   |       |           Barrel_01_explosive_diff_1k.jpg                   # CC0 Poly Haven 1K/2K PBR texture map (Barrel_01_explosive_diff_1k.jpg)
|   |       |           Barrel_01_explosive_nor_gl_1k.jpg                 # CC0 Poly Haven 1K/2K PBR texture map (Barrel_01_explosive_nor_gl_1k.jpg)
|   |       \---modular_electricity_poles                                 # CC0 Poly Haven modular_electricity_poles 1K glTF model & textures
|   |           |   modular_electricity_poles.bin                         # CC0 Poly Haven glTF binary geometry buffer (modular_electricity_poles.bin)
|   |           |   modular_electricity_poles_1k.gltf                     # CC0 Poly Haven 1K glTF 3D prop/shrub model (modular_electricity_poles_1k.gltf)
|   |           \---textures                                              # Source PBR texture maps belonging to modular_electricity_poles
|   |                   modular_electricity_poles_arm_1k.jpg              # CC0 Poly Haven 1K/2K PBR texture map (modular_electricity_poles_arm_1k.jpg)
|   |                   modular_electricity_poles_diff_1k.jpg             # CC0 Poly Haven 1K/2K PBR texture map (modular_electricity_poles_diff_1k.jpg)
|   |                   modular_electricity_poles_nor_gl_1k.jpg           # CC0 Poly Haven 1K/2K PBR texture map (modular_electricity_poles_nor_gl_1k.jpg)
|   |                   modular_electricity_poles_pieces_arm_1k.jpg       # CC0 Poly Haven 1K/2K PBR texture map (modular_electricity_poles_pieces_arm_1k.jpg)
|   |                   modular_electricity_poles_pieces_diff_1k.jpg      # CC0 Poly Haven 1K/2K PBR texture map (modular_electricity_poles_pieces_diff_1k.jpg)
|   |                   modular_electricity_poles_pieces_nor_gl_1k.jpg    # CC0 Poly Haven 1K/2K PBR texture map (modular_electricity_poles_pieces_nor_gl_1k.jpg)
|   \---Vegetation                                                        # Regional tree & shrub CC0 source models and foliage textures
|       +---Shrubs                                                        # Bush, shrub & potted greenery CC0 glTF assets
|       |   +---potted_plant_02                                           # CC0 Poly Haven potted_plant_02 1K glTF model & textures
|       |   |   |   potted_plant_02.bin                                   # CC0 Poly Haven glTF binary geometry buffer (potted_plant_02.bin)
|       |   |   |   potted_plant_02_1k.gltf                               # CC0 Poly Haven 1K glTF 3D prop/shrub model (potted_plant_02_1k.gltf)
|       |   |   \---textures                                              # Source PBR texture maps belonging to potted_plant_02
|       |   |           potted_plant_02_leaves_diff_1k.jpg                # CC0 Poly Haven 1K/2K PBR texture map (potted_plant_02_leaves_diff_1k.jpg)
|       |   |           potted_plant_02_leaves_nor_gl_1k.jpg              # CC0 Poly Haven 1K/2K PBR texture map (potted_plant_02_leaves_nor_gl_1k.jpg)
|       |   |           potted_plant_02_leaves_rough_1k.jpg               # CC0 Poly Haven 1K/2K PBR texture map (potted_plant_02_leaves_rough_1k.jpg)
|       |   |           potted_plant_02_pot_diff_1k.jpg                   # CC0 Poly Haven 1K/2K PBR texture map (potted_plant_02_pot_diff_1k.jpg)
|       |   |           potted_plant_02_pot_nor_gl_1k.jpg                 # CC0 Poly Haven 1K/2K PBR texture map (potted_plant_02_pot_nor_gl_1k.jpg)
|       |   |           potted_plant_02_pot_rough_1k.jpg                  # CC0 Poly Haven 1K/2K PBR texture map (potted_plant_02_pot_rough_1k.jpg)
|       |   +---shrub_01                                                  # CC0 Poly Haven shrub_01 1K glTF model & textures
|       |   |   |   shrub_01.bin                                          # CC0 Poly Haven glTF binary geometry buffer (shrub_01.bin)
|       |   |   |   shrub_01_1k.gltf                                      # CC0 Poly Haven 1K glTF 3D prop/shrub model (shrub_01_1k.gltf)
|       |   |   \---textures                                              # Source PBR texture maps belonging to shrub_01
|       |   |           shrub_01_arm_1k.jpg                               # CC0 Poly Haven 1K/2K PBR texture map (shrub_01_arm_1k.jpg)
|       |   |           shrub_01_diff_1k.jpg                              # CC0 Poly Haven 1K/2K PBR texture map (shrub_01_diff_1k.jpg)
|       |   |           shrub_01_nor_gl_1k.jpg                            # CC0 Poly Haven 1K/2K PBR texture map (shrub_01_nor_gl_1k.jpg)
|       |   +---shrub_02                                                  # CC0 Poly Haven shrub_02 1K glTF model & textures
|       |   |   |   shrub_02.bin                                          # CC0 Poly Haven glTF binary geometry buffer (shrub_02.bin)
|       |   |   |   shrub_02_1k.gltf                                      # CC0 Poly Haven 1K glTF 3D prop/shrub model (shrub_02_1k.gltf)
|       |   |   \---textures                                              # Source PBR texture maps belonging to shrub_02
|       |   |           shrub_02_arm_1k.jpg                               # CC0 Poly Haven 1K/2K PBR texture map (shrub_02_arm_1k.jpg)
|       |   |           shrub_02_diff_1k.jpg                              # CC0 Poly Haven 1K/2K PBR texture map (shrub_02_diff_1k.jpg)
|       |   |           shrub_02_nor_gl_1k.jpg                            # CC0 Poly Haven 1K/2K PBR texture map (shrub_02_nor_gl_1k.jpg)
|       |   +---shrub_03                                                  # CC0 Poly Haven shrub_03 1K glTF model & textures
|       |   |   |   shrub_03.bin                                          # CC0 Poly Haven glTF binary geometry buffer (shrub_03.bin)
|       |   |   |   shrub_03_1k.gltf                                      # CC0 Poly Haven 1K glTF 3D prop/shrub model (shrub_03_1k.gltf)
|       |   |   \---textures                                              # Source PBR texture maps belonging to shrub_03
|       |   |           shrub_03_arm_1k.jpg                               # CC0 Poly Haven 1K/2K PBR texture map (shrub_03_arm_1k.jpg)
|       |   |           shrub_03_diff_1k.jpg                              # CC0 Poly Haven 1K/2K PBR texture map (shrub_03_diff_1k.jpg)
|       |   |           shrub_03_nor_gl_1k.jpg                            # CC0 Poly Haven 1K/2K PBR texture map (shrub_03_nor_gl_1k.jpg)
|       |   \---wild_rooibos_bush                                         # CC0 Poly Haven wild_rooibos_bush 1K glTF model & textures
|       |       |   wild_rooibos_bush.bin                                 # CC0 Poly Haven glTF binary geometry buffer (wild_rooibos_bush.bin)
|       |       |   wild_rooibos_bush_1k.gltf                             # CC0 Poly Haven 1K glTF 3D prop/shrub model (wild_rooibos_bush_1k.gltf)
|       |       \---textures                                              # Source PBR texture maps belonging to wild_rooibos_bush
|       |               wild_rooibos_bush_arm_1k.jpg                      # CC0 Poly Haven 1K/2K PBR texture map (wild_rooibos_bush_arm_1k.jpg)
|       |               wild_rooibos_bush_diff_1k.jpg                     # CC0 Poly Haven 1K/2K PBR texture map (wild_rooibos_bush_diff_1k.jpg)
|       |               wild_rooibos_bush_nor_gl_1k.jpg                   # CC0 Poly Haven 1K/2K PBR texture map (wild_rooibos_bush_nor_gl_1k.jpg)
|       \---Trees                                                         # Tree species source .blend & foliage alpha-cutout textures
|           \---tree_small_02                                             # CC0 Poly Haven broadleaf tree template used for Banyan, Peepal & Neem variations
|               |   tree_small_02_1k.blend                                # CC0 Poly Haven source Blender tree file (tree_small_02_1k.blend)
|               \---textures                                              # Source PBR texture maps belonging to tree_small_02
|                       tree_small_02_branch_diff_1k.png                  # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_branch_diff_1k.png)
|                       tree_small_02_branch_nor_gl_1k.png                # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_branch_nor_gl_1k.png)
|                       tree_small_02_branch_rough_1k.png                 # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_branch_rough_1k.png)
|                       tree_small_02_diff_1k.jpg                         # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_diff_1k.jpg)
|                       tree_small_02_leaves_alpha_1k.png                 # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_leaves_alpha_1k.png)
|                       tree_small_02_leaves_diff_1k.png                  # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_leaves_diff_1k.png)
|                       tree_small_02_leaves_nor_gl_1k.png                # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_leaves_nor_gl_1k.png)
|                       tree_small_02_leaves_rough_1k.png                 # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_leaves_rough_1k.png)
|                       tree_small_02_nor_gl_1k.exr                       # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_nor_gl_1k.exr)
|                       tree_small_02_rough_1k.exr                        # CC0 Poly Haven 1K/2K PBR texture map (tree_small_02_rough_1k.exr)
+---Backup                                                                # Untouched archive snapshot of original Ramkund.blend prior to urban reconstruction
|       Ramkund_Original_Backup.blend                                     # Untouched archive snapshot of original Ramkund scene before urban reconstruction
+---Documentation                                                         # Blender asset manifest, Outliner hierarchy/naming guide, Cycles renders & replacement audit logs
|       After_Final_Match.png                                             # Cycles verification render comparing reconstructed urban density against reference
|       After_Ghat_Closeup.png                                            # Close-up verification render checking stone ghat steps, materials & greenery
|       Asset_Manifest.md                                                 # Blender inventory of 15 preserved landmarks, 405 rebuilt buildings, 83 trees & CC0 Poly Haven sources
|       Before_Original_Ramkund.png                                       # Baseline render of sparse original Ramkund scene prior to reconstruction
|       Hierarchy_And_Naming.md                                           # Blender Outliner collections, naming prefixes & automated Unity import checklist
|       Replaced_Buildings_Audit.txt                                      # Coordinate audit log of the 164 original urban boxes replaced by 405 Nashik buildings
|       Replaced_Trees_Audit.txt                                          # Audit note recording replacement of 55 leafless trees with 83 broadleaf trees & shrubs
+---Textures                                                              # Blender-side consolidated diffuse & alpha-cutout textures used by Ramkund_Godavari_Master.blend
|       T_Boat_Wood_Diff.jpg                                              # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Boat_Wood_Diff.jpg)
|       T_Ghat_Steps_Basalt_Diff.jpg                                      # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Ghat_Steps_Basalt_Diff.jpg)
|       T_Ghat_WarmSandstone_Diff.jpg                                     # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Ghat_WarmSandstone_Diff.jpg)
|       T_Ghat_WetWaterline_Diff.jpg                                      # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Ghat_WetWaterline_Diff.jpg)
|       T_island_tree_01_leaves_Diff.png                                  # Blender master consolidated PBR diffuse/alpha-cutout texture (T_island_tree_01_leaves_Diff.png)
|       T_island_tree_02_leaves_Diff.png                                  # Blender master consolidated PBR diffuse/alpha-cutout texture (T_island_tree_02_leaves_Diff.png)
|       T_island_tree_03_leaves_Diff.png                                  # Blender master consolidated PBR diffuse/alpha-cutout texture (T_island_tree_03_leaves_Diff.png)
|       T_jacaranda_tree_leaves_Diff.png                                  # Blender master consolidated PBR diffuse/alpha-cutout texture (T_jacaranda_tree_leaves_Diff.png)
|       T_Mat_Roof_ConcreteTerrace_Diff.jpg                               # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Roof_ConcreteTerrace_Diff.jpg)
|       T_Mat_Roof_CorrugatedBlue_Diff.jpg                                # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Roof_CorrugatedBlue_Diff.jpg)
|       T_Mat_Roof_CorrugatedGalv_Diff.jpg                                # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Roof_CorrugatedGalv_Diff.jpg)
|       T_Mat_Roof_CorrugatedRust_Diff.jpg                                # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Roof_CorrugatedRust_Diff.jpg)
|       T_Mat_Roof_DarkSlate_Diff.jpg                                     # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Roof_DarkSlate_Diff.jpg)
|       T_Mat_Roof_TerracottaTile_Diff.jpg                                # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Roof_TerracottaTile_Diff.jpg)
|       T_Mat_Wall_AgedStoneWada_Diff.jpg                                 # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Wall_AgedStoneWada_Diff.jpg)
|       T_Mat_Wall_ButterYellow_Diff.jpg                                  # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Wall_ButterYellow_Diff.jpg)
|       T_Mat_Wall_DustyPink_Diff.jpg                                     # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Wall_DustyPink_Diff.jpg)
|       T_Mat_Wall_FadedBlue_Diff.jpg                                     # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Wall_FadedBlue_Diff.jpg)
|       T_Mat_Wall_Ochre_Diff.jpg                                         # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Wall_Ochre_Diff.jpg)
|       T_Mat_Wall_OldBrickPlaster_Diff.jpg                               # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Wall_OldBrickPlaster_Diff.jpg)
|       T_Mat_Wall_WarmCream_Diff.jpg                                     # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Wall_WarmCream_Diff.jpg)
|       T_Mat_Wall_WeatheredGrey_Diff.jpg                                 # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Mat_Wall_WeatheredGrey_Diff.jpg)
|       T_Road_DustyAsphalt_Diff.jpg                                      # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Road_DustyAsphalt_Diff.jpg)
|       T_searsia_burchellii_leaves_Diff.png                              # Blender master consolidated PBR diffuse/alpha-cutout texture (T_searsia_burchellii_leaves_Diff.png)
|       T_searsia_burchellii_twigs_Diff.png                               # Blender master consolidated PBR diffuse/alpha-cutout texture (T_searsia_burchellii_twigs_Diff.png)
|       T_Terrain_NaturalGrass_Diff.jpg                                   # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Terrain_NaturalGrass_Diff.jpg)
|       T_Tree_Leaf_Clean.png                                             # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Tree_Leaf_Clean.png)
|       T_Tree_Nashik_Leaf_Diff.png                                       # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Tree_Nashik_Leaf_Diff.png)
|       T_tree_small_02_leaves_Diff.png                                   # Blender master consolidated PBR diffuse/alpha-cutout texture (T_tree_small_02_leaves_Diff.png)
|       T_Urban_StonePaving_Diff.jpg                                      # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Urban_StonePaving_Diff.jpg)
|       T_Water_Godavari_Diff.jpg                                         # Blender master consolidated PBR diffuse/alpha-cutout texture (T_Water_Godavari_Diff.jpg)
\---Unity_Exports                                                         # 9 authoritative modular FBX exports (-Z Forward, Y Up, 1 BU = 1 m, 0 lights/cameras)
        01_TERRAIN.fbx                                                    # Blender modular FBX export: Terrain_Base, Terrain_Parks_Greenery & Terrain_BridgeBank_Grass
        02_RIVER.fbx                                                      # Blender modular FBX export: 5 Godavari/Ramkund/GandhiTalav water surface meshes
        03_GHATS.fbx                                                      # Blender modular FBX export: Plazas, ghat steps, terraces, weirs, underwater wading shelf & footbridge
        04_TEMPLES_PRESERVED.fbx                                          # Blender modular FBX export: All 15 preserved original Nashik temples/landmarks
        05_RESIDENTIAL_BUILDINGS.fbx                                      # Blender modular FBX export: 1-5 storey Nashik residential & wada house clusters
        06_COMMERCIAL_BUILDINGS.fbx                                       # Blender modular FBX export: Mixed-use market shops, awnings & upper floors
        07_ROADS_AND_PATHWAYS.fbx                                         # Blender modular FBX export: Asphalt roads, stone walkways, Ahilyabai Holkar bridge & white fence
        08_VEGETATION.fbx                                                 # Blender modular FBX export: 83 Banyan/Peepal/Neem trees & 200 regional shrubs
        10_STREET_PROPS.fbx                                               # Blender modular FBX export: 7 wooden river boats, barriers, benches, carts, brass pots & diyas

=== tree /f /a Assets\_Snan ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\_SNAN                      # Primary Amrit Snan project root (Art, Audio, Data, Editor, Fonts, Input, Plugins, Prefabs, Resources, Scenes, Scripts, Shaders, Tests, UI)
+---Art                                                                   # Environment art folder holding Phase 0 README.txt + imported Ramkund Godavari digital twin assets
|   |   README.txt                                                        # Phase 0 human-owned Art/ boundary notice (pre-Ramkund integration historical rule; see DECISIONS.md D36)
|   \---Environment                                                       # Imported Ramkund Godavari Ghat modular FBXs, extracted URP materials, textures & water material
|       +---Materials                                                     # Custom Snan/Water URP shader material folder holding Snan_GodavariWater.mat
|       |       Snan_GodavariWater.mat                                    # Custom olive-greenish-brown Snan/Water URP shader material assigned to all 5 Godavari river meshes
|       +---Models                                                        # 9 Unity-imported modular FBXs, per-FBX .fbm texture extractions & 67 extracted URP .mat files
|       |   |   01_TERRAIN.fbx                                            # Unity-imported modular FBX asset (from Unity_Exports): Terrain_Base, Terrain_Parks_Greenery & Terrain_BridgeBank_Grass
|       |   |   02_RIVER.fbx                                              # Unity-imported modular FBX asset (from Unity_Exports): 5 Godavari/Ramkund/GandhiTalav water surface meshes
|       |   |   03_GHATS.fbx                                              # Unity-imported modular FBX asset (from Unity_Exports): Plazas, ghat steps, terraces, weirs, underwater wading shelf & footbridge
|       |   |   04_TEMPLES_PRESERVED.fbx                                  # Unity-imported modular FBX asset (from Unity_Exports): All 15 preserved original Nashik temples/landmarks
|       |   |   05_RESIDENTIAL_BUILDINGS.fbx                              # Unity-imported modular FBX asset (from Unity_Exports): 1-5 storey Nashik residential & wada house clusters
|       |   |   06_COMMERCIAL_BUILDINGS.fbx                               # Unity-imported modular FBX asset (from Unity_Exports): Mixed-use market shops, awnings & upper floors
|       |   |   07_ROADS_AND_PATHWAYS.fbx                                 # Unity-imported modular FBX asset (from Unity_Exports): Asphalt roads, stone walkways, Ahilyabai Holkar bridge & white fence
|       |   |   08_VEGETATION.fbx                                         # Unity-imported modular FBX asset (from Unity_Exports): 83 Banyan/Peepal/Neem trees & 200 regional shrubs
|       |   |   10_STREET_PROPS.fbx                                       # Unity-imported modular FBX asset (from Unity_Exports): 7 wooden river boats, barriers, benches, carts, brass pots & diyas
|       |   +---01_TERRAIN.fbm                                            # Per-FBX embedded textures auto-extracted from 01_TERRAIN.fbx
|       |   |       aerial_grass_rock_nor_gl_1k.jpg                       # Embedded texture auto-extracted from 01_TERRAIN.fbx (aerial_grass_rock_nor_gl_1k.jpg)
|       |   |       aerial_grass_rock_rough_1k.jpg                        # Embedded texture auto-extracted from 01_TERRAIN.fbx (aerial_grass_rock_rough_1k.jpg)
|       |   |       seaworn_sandstone_brick_nor_gl_2k.jpg                 # Embedded texture auto-extracted from 01_TERRAIN.fbx (seaworn_sandstone_brick_nor_gl_2k.jpg)
|       |   |       stone_pavers_nor_gl_2k.jpg                            # Embedded texture auto-extracted from 01_TERRAIN.fbx (stone_pavers_nor_gl_2k.jpg)
|       |   |       stone_pavers_rough_2k.jpg                             # Embedded texture auto-extracted from 01_TERRAIN.fbx (stone_pavers_rough_2k.jpg)
|       |   |       T_Ghat_WetWaterline_Diff.jpg                          # Embedded texture auto-extracted from 01_TERRAIN.fbx (T_Ghat_WetWaterline_Diff.jpg)
|       |   |       T_Terrain_NaturalGrass_Diff.jpg                       # Embedded texture auto-extracted from 01_TERRAIN.fbx (T_Terrain_NaturalGrass_Diff.jpg)
|       |   |       T_Urban_StonePaving_Diff.jpg                          # Embedded texture auto-extracted from 01_TERRAIN.fbx (T_Urban_StonePaving_Diff.jpg)
|       |   +---02_RIVER.fbm                                              # Per-FBX embedded textures auto-extracted from 02_RIVER.fbx
|       |   |       T_Water_Godavari_Diff.jpg                             # Embedded texture auto-extracted from 02_RIVER.fbx (T_Water_Godavari_Diff.jpg)
|       |   +---03_GHATS.fbm                                              # Per-FBX embedded textures auto-extracted from 03_GHATS.fbx
|       |   |       sandstone_blocks_04_nor_gl_2k.jpg                     # Embedded texture auto-extracted from 03_GHATS.fbx (sandstone_blocks_04_nor_gl_2k.jpg)
|       |   |       sandstone_blocks_04_rough_2k.jpg                      # Embedded texture auto-extracted from 03_GHATS.fbx (sandstone_blocks_04_rough_2k.jpg)
|       |   |       seaworn_sandstone_brick_nor_gl_2k.jpg                 # Embedded texture auto-extracted from 03_GHATS.fbx (seaworn_sandstone_brick_nor_gl_2k.jpg)
|       |   |       seaworn_sandstone_brick_rough_2k.jpg                  # Embedded texture auto-extracted from 03_GHATS.fbx (seaworn_sandstone_brick_rough_2k.jpg)
|       |   |       T_Ghat_Steps_Basalt_Diff.jpg                          # Embedded texture auto-extracted from 03_GHATS.fbx (T_Ghat_Steps_Basalt_Diff.jpg)
|       |   |       T_Ghat_WarmSandstone_Diff.jpg                         # Embedded texture auto-extracted from 03_GHATS.fbx (T_Ghat_WarmSandstone_Diff.jpg)
|       |   |       T_Ghat_WetWaterline_Diff.jpg                          # Embedded texture auto-extracted from 03_GHATS.fbx (T_Ghat_WetWaterline_Diff.jpg)
|       |   |       T_Road_DustyAsphalt_Diff.jpg                          # Embedded texture auto-extracted from 03_GHATS.fbx (T_Road_DustyAsphalt_Diff.jpg)
|       |   |       worn_asphalt_nor_gl_2k.jpg                            # Embedded texture auto-extracted from 03_GHATS.fbx (worn_asphalt_nor_gl_2k.jpg)
|       |   |       worn_asphalt_rough_2k.jpg                             # Embedded texture auto-extracted from 03_GHATS.fbx (worn_asphalt_rough_2k.jpg)
|       |   +---04_TEMPLES_PRESERVED.fbm                                  # Per-FBX embedded textures auto-extracted from 04_TEMPLES_PRESERVED.fbx
|       |   |       Rock030_1K-JPG_Roughness.jpg                          # Embedded texture auto-extracted from 04_TEMPLES_PRESERVED.fbx (Rock030_1K-JPG_Roughness.jpg)
|       |   +---05_RESIDENTIAL_BUILDINGS.fbm                              # Per-FBX embedded textures auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx
|       |   |       blue_plaster_weathered_nor_gl_1k.jpg                  # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (blue_plaster_weathered_nor_gl_1k.jpg)
|       |   |       blue_plaster_weathered_rough_1k.jpg                   # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (blue_plaster_weathered_rough_1k.jpg)
|       |   |       clay_roof_tiles_02_nor_gl_1k.jpg                      # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (clay_roof_tiles_02_nor_gl_1k.jpg)
|       |   |       clay_roof_tiles_02_rough_1k.jpg                       # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (clay_roof_tiles_02_rough_1k.jpg)
|       |   |       grey_plaster_02_nor_gl_1k.jpg                         # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (grey_plaster_02_nor_gl_1k.jpg)
|       |   |       grey_plaster_02_rough_1k.jpg                          # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (grey_plaster_02_rough_1k.jpg)
|       |   |       grey_roof_01_nor_gl_1k.jpg                            # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (grey_roof_01_nor_gl_1k.jpg)
|       |   |       grey_roof_01_rough_1k.jpg                             # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (grey_roof_01_rough_1k.jpg)
|       |   |       plastered_stone_wall_nor_gl_1k.jpg                    # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (plastered_stone_wall_nor_gl_1k.jpg)
|       |   |       plastered_stone_wall_rough_1k.jpg                     # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (plastered_stone_wall_rough_1k.jpg)
|       |   |       red_plaster_weathered_nor_gl_1k.jpg                   # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (red_plaster_weathered_nor_gl_1k.jpg)
|       |   |       red_plaster_weathered_rough_1k.jpg                    # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (red_plaster_weathered_rough_1k.jpg)
|       |   |       rough_concrete_nor_gl_1k.jpg                          # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (rough_concrete_nor_gl_1k.jpg)
|       |   |       rough_concrete_rough_1k.jpg                           # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (rough_concrete_rough_1k.jpg)
|       |   |       rough_plaster_brick_nor_gl_1k.jpg                     # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (rough_plaster_brick_nor_gl_1k.jpg)
|       |   |       rough_plaster_brick_rough_1k.jpg                      # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (rough_plaster_brick_rough_1k.jpg)
|       |   |       rusty_corrugated_iron_nor_gl_1k.jpg                   # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (rusty_corrugated_iron_nor_gl_1k.jpg)
|       |   |       rusty_corrugated_iron_rough_1k.jpg                    # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (rusty_corrugated_iron_rough_1k.jpg)
|       |   |       T_Mat_Roof_ConcreteTerrace_Diff.jpg                   # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Roof_ConcreteTerrace_Diff.jpg)
|       |   |       T_Mat_Roof_CorrugatedBlue_Diff.jpg                    # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Roof_CorrugatedBlue_Diff.jpg)
|       |   |       T_Mat_Roof_CorrugatedGalv_Diff.jpg                    # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Roof_CorrugatedGalv_Diff.jpg)
|       |   |       T_Mat_Roof_CorrugatedRust_Diff.jpg                    # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Roof_CorrugatedRust_Diff.jpg)
|       |   |       T_Mat_Roof_DarkSlate_Diff.jpg                         # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Roof_DarkSlate_Diff.jpg)
|       |   |       T_Mat_Roof_TerracottaTile_Diff.jpg                    # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Roof_TerracottaTile_Diff.jpg)
|       |   |       T_Mat_Wall_AgedStoneWada_Diff.jpg                     # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Wall_AgedStoneWada_Diff.jpg)
|       |   |       T_Mat_Wall_ButterYellow_Diff.jpg                      # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Wall_ButterYellow_Diff.jpg)
|       |   |       T_Mat_Wall_DustyPink_Diff.jpg                         # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Wall_DustyPink_Diff.jpg)
|       |   |       T_Mat_Wall_FadedBlue_Diff.jpg                         # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Wall_FadedBlue_Diff.jpg)
|       |   |       T_Mat_Wall_Ochre_Diff.jpg                             # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Wall_Ochre_Diff.jpg)
|       |   |       T_Mat_Wall_OldBrickPlaster_Diff.jpg                   # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Wall_OldBrickPlaster_Diff.jpg)
|       |   |       T_Mat_Wall_WarmCream_Diff.jpg                         # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Wall_WarmCream_Diff.jpg)
|       |   |       T_Mat_Wall_WeatheredGrey_Diff.jpg                     # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (T_Mat_Wall_WeatheredGrey_Diff.jpg)
|       |   |       white_plaster_rough_01_rough_1k.jpg                   # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (white_plaster_rough_01_rough_1k.jpg)
|       |   |       worn_corrugated_iron_nor_gl_1k.jpg                    # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (worn_corrugated_iron_nor_gl_1k.jpg)
|       |   |       worn_corrugated_iron_rough_1k.jpg                     # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (worn_corrugated_iron_rough_1k.jpg)
|       |   |       yellow_plaster_02_nor_gl_1k.jpg                       # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (yellow_plaster_02_nor_gl_1k.jpg)
|       |   |       yellow_plaster_02_rough_1k.jpg                        # Embedded texture auto-extracted from 05_RESIDENTIAL_BUILDINGS.fbx (yellow_plaster_02_rough_1k.jpg)
|       |   +---06_COMMERCIAL_BUILDINGS.fbm                               # Per-FBX embedded textures auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx
|       |   |       blue_plaster_weathered_nor_gl_1k.jpg                  # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (blue_plaster_weathered_nor_gl_1k.jpg)
|       |   |       blue_plaster_weathered_rough_1k.jpg                   # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (blue_plaster_weathered_rough_1k.jpg)
|       |   |       clay_roof_tiles_02_nor_gl_1k.jpg                      # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (clay_roof_tiles_02_nor_gl_1k.jpg)
|       |   |       clay_roof_tiles_02_rough_1k.jpg                       # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (clay_roof_tiles_02_rough_1k.jpg)
|       |   |       grey_plaster_02_nor_gl_1k.jpg                         # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (grey_plaster_02_nor_gl_1k.jpg)
|       |   |       grey_plaster_02_rough_1k.jpg                          # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (grey_plaster_02_rough_1k.jpg)
|       |   |       grey_roof_01_nor_gl_1k.jpg                            # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (grey_roof_01_nor_gl_1k.jpg)
|       |   |       grey_roof_01_rough_1k.jpg                             # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (grey_roof_01_rough_1k.jpg)
|       |   |       plastered_stone_wall_nor_gl_1k.jpg                    # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (plastered_stone_wall_nor_gl_1k.jpg)
|       |   |       plastered_stone_wall_rough_1k.jpg                     # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (plastered_stone_wall_rough_1k.jpg)
|       |   |       red_plaster_weathered_nor_gl_1k.jpg                   # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (red_plaster_weathered_nor_gl_1k.jpg)
|       |   |       red_plaster_weathered_rough_1k.jpg                    # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (red_plaster_weathered_rough_1k.jpg)
|       |   |       rough_concrete_nor_gl_1k.jpg                          # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (rough_concrete_nor_gl_1k.jpg)
|       |   |       rough_concrete_rough_1k.jpg                           # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (rough_concrete_rough_1k.jpg)
|       |   |       rough_plaster_brick_nor_gl_1k.jpg                     # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (rough_plaster_brick_nor_gl_1k.jpg)
|       |   |       rough_plaster_brick_rough_1k.jpg                      # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (rough_plaster_brick_rough_1k.jpg)
|       |   |       rusty_corrugated_iron_nor_gl_1k.jpg                   # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (rusty_corrugated_iron_nor_gl_1k.jpg)
|       |   |       rusty_corrugated_iron_rough_1k.jpg                    # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (rusty_corrugated_iron_rough_1k.jpg)
|       |   |       T_Mat_Roof_ConcreteTerrace_Diff.jpg                   # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Roof_ConcreteTerrace_Diff.jpg)
|       |   |       T_Mat_Roof_CorrugatedBlue_Diff.jpg                    # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Roof_CorrugatedBlue_Diff.jpg)
|       |   |       T_Mat_Roof_CorrugatedGalv_Diff.jpg                    # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Roof_CorrugatedGalv_Diff.jpg)
|       |   |       T_Mat_Roof_CorrugatedRust_Diff.jpg                    # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Roof_CorrugatedRust_Diff.jpg)
|       |   |       T_Mat_Roof_DarkSlate_Diff.jpg                         # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Roof_DarkSlate_Diff.jpg)
|       |   |       T_Mat_Roof_TerracottaTile_Diff.jpg                    # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Roof_TerracottaTile_Diff.jpg)
|       |   |       T_Mat_Wall_AgedStoneWada_Diff.jpg                     # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Wall_AgedStoneWada_Diff.jpg)
|       |   |       T_Mat_Wall_ButterYellow_Diff.jpg                      # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Wall_ButterYellow_Diff.jpg)
|       |   |       T_Mat_Wall_DustyPink_Diff.jpg                         # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Wall_DustyPink_Diff.jpg)
|       |   |       T_Mat_Wall_FadedBlue_Diff.jpg                         # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Wall_FadedBlue_Diff.jpg)
|       |   |       T_Mat_Wall_Ochre_Diff.jpg                             # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Wall_Ochre_Diff.jpg)
|       |   |       T_Mat_Wall_OldBrickPlaster_Diff.jpg                   # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Wall_OldBrickPlaster_Diff.jpg)
|       |   |       T_Mat_Wall_WarmCream_Diff.jpg                         # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Wall_WarmCream_Diff.jpg)
|       |   |       T_Mat_Wall_WeatheredGrey_Diff.jpg                     # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (T_Mat_Wall_WeatheredGrey_Diff.jpg)
|       |   |       white_plaster_rough_01_rough_1k.jpg                   # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (white_plaster_rough_01_rough_1k.jpg)
|       |   |       worn_corrugated_iron_nor_gl_1k.jpg                    # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (worn_corrugated_iron_nor_gl_1k.jpg)
|       |   |       worn_corrugated_iron_rough_1k.jpg                     # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (worn_corrugated_iron_rough_1k.jpg)
|       |   |       yellow_plaster_02_nor_gl_1k.jpg                       # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (yellow_plaster_02_nor_gl_1k.jpg)
|       |   |       yellow_plaster_02_rough_1k.jpg                        # Embedded texture auto-extracted from 06_COMMERCIAL_BUILDINGS.fbx (yellow_plaster_02_rough_1k.jpg)
|       |   +---07_ROADS_AND_PATHWAYS.fbm                                 # Per-FBX embedded textures auto-extracted from 07_ROADS_AND_PATHWAYS.fbx
|       |   |       sandstone_blocks_04_nor_gl_2k.jpg                     # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (sandstone_blocks_04_nor_gl_2k.jpg)
|       |   |       sandstone_blocks_04_rough_2k.jpg                      # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (sandstone_blocks_04_rough_2k.jpg)
|       |   |       seaworn_sandstone_brick_nor_gl_2k.jpg                 # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (seaworn_sandstone_brick_nor_gl_2k.jpg)
|       |   |       seaworn_sandstone_brick_rough_2k.jpg                  # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (seaworn_sandstone_brick_rough_2k.jpg)
|       |   |       T_Ghat_Steps_Basalt_Diff.jpg                          # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (T_Ghat_Steps_Basalt_Diff.jpg)
|       |   |       T_Ghat_WarmSandstone_Diff.jpg                         # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (T_Ghat_WarmSandstone_Diff.jpg)
|       |   |       T_Road_DustyAsphalt_Diff.jpg                          # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (T_Road_DustyAsphalt_Diff.jpg)
|       |   |       worn_asphalt_nor_gl_2k.jpg                            # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (worn_asphalt_nor_gl_2k.jpg)
|       |   |       worn_asphalt_rough_2k.jpg                             # Embedded texture auto-extracted from 07_ROADS_AND_PATHWAYS.fbx (worn_asphalt_rough_2k.jpg)
|       |   +---08_VEGETATION.fbm                                         # Per-FBX embedded textures auto-extracted from 08_VEGETATION.fbx
|       |   |       shrub_02_diff_1k.jpg                                  # Embedded texture auto-extracted from 08_VEGETATION.fbx (shrub_02_diff_1k.jpg)
|       |   |       shrub_02_nor_gl_1k.jpg                                # Embedded texture auto-extracted from 08_VEGETATION.fbx (shrub_02_nor_gl_1k.jpg)
|       |   |       tree_small_02_diff_1k.jpg                             # Embedded texture auto-extracted from 08_VEGETATION.fbx (tree_small_02_diff_1k.jpg)
|       |   |       tree_small_02_nor_gl_1k.exr                           # Embedded texture auto-extracted from 08_VEGETATION.fbx (tree_small_02_nor_gl_1k.exr)
|       |   |       tree_small_02_rough_1k.exr                            # Embedded texture auto-extracted from 08_VEGETATION.fbx (tree_small_02_rough_1k.exr)
|       |   |       T_Tree_Nashik_Leaf_Diff.png                           # Embedded texture auto-extracted from 08_VEGETATION.fbx (T_Tree_Nashik_Leaf_Diff.png)
|       |   |       wild_rooibos_bush_diff_1k.jpg                         # Embedded texture auto-extracted from 08_VEGETATION.fbx (wild_rooibos_bush_diff_1k.jpg)
|       |   |       wild_rooibos_bush_nor_gl_1k.jpg                       # Embedded texture auto-extracted from 08_VEGETATION.fbx (wild_rooibos_bush_nor_gl_1k.jpg)
|       |   +---10_STREET_PROPS.fbm                                       # Per-FBX embedded textures auto-extracted from 10_STREET_PROPS.fbx
|       |   |       brass_diya_lantern_diff_1k.jpg                        # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (brass_diya_lantern_diff_1k.jpg)
|       |   |       brass_diya_lantern_nor_gl_1k.jpg                      # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (brass_diya_lantern_nor_gl_1k.jpg)
|       |   |       brass_pot_01_diff_1k.jpg                              # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (brass_pot_01_diff_1k.jpg)
|       |   |       brass_pot_01_nor_gl_1k.jpg                            # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (brass_pot_01_nor_gl_1k.jpg)
|       |   |       CoffeeCart_01_cart_diff_1k.jpg                        # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (CoffeeCart_01_cart_diff_1k.jpg)
|       |   |       CoffeeCart_01_cart_nor_gl_1k.jpg                      # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (CoffeeCart_01_cart_nor_gl_1k.jpg)
|       |   |       CoffeeCart_01_props_diff_1k.jpg                       # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (CoffeeCart_01_props_diff_1k.jpg)
|       |   |       CoffeeCart_01_props_nor_gl_1k.jpg                     # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (CoffeeCart_01_props_nor_gl_1k.jpg)
|       |   |       concrete_road_barrier_diff_1k.jpg                     # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (concrete_road_barrier_diff_1k.jpg)
|       |   |       concrete_road_barrier_nor_gl_1k.jpg                   # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (concrete_road_barrier_nor_gl_1k.jpg)
|       |   |       covered_car_diff_1k.jpg                               # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (covered_car_diff_1k.jpg)
|       |   |       covered_car_nor_gl_1k.jpg                             # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (covered_car_nor_gl_1k.jpg)
|       |   |       flower_gazania_nor_gl_1k.jpg                          # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (flower_gazania_nor_gl_1k.jpg)
|       |   |       flower_ursinia_diff_1k.jpg                            # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (flower_ursinia_diff_1k.jpg)
|       |   |       flower_ursinia_nor_gl_1k.jpg                          # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (flower_ursinia_nor_gl_1k.jpg)
|       |   |       grass_bermuda_01_diff_1k.jpg                          # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (grass_bermuda_01_diff_1k.jpg)
|       |   |       grass_bermuda_01_nor_gl_1k.jpg                        # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (grass_bermuda_01_nor_gl_1k.jpg)
|       |   |       Mat_Cloth_Cream_Albedo                                # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Cloth_Cream_Albedo)
|       |   |       Mat_Cloth_Cream_Normal                                # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Cloth_Cream_Normal)
|       |   |       Mat_Cloth_Cream_Roughness                             # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Cloth_Cream_Roughness)
|       |   |       Mat_Cloth_Saffron_Albedo                              # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Cloth_Saffron_Albedo)
|       |   |       Mat_Cloth_Saffron_Normal                              # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Cloth_Saffron_Normal)
|       |   |       Mat_Cloth_Saffron_Roughness                           # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Cloth_Saffron_Roughness)
|       |   |       Mat_Wood_Teak_Albedo                                  # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Wood_Teak_Albedo)
|       |   |       Mat_Wood_Teak_Normal                                  # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Wood_Teak_Normal)
|       |   |       Mat_Wood_Teak_Roughness                               # Embedded PNG texture (no extension) auto-extracted from 10_STREET_PROPS.fbx (Mat_Wood_Teak_Roughness)
|       |   |       painted_wooden_bench_diff_1k.jpg                      # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (painted_wooden_bench_diff_1k.jpg)
|       |   |       painted_wooden_bench_nor_gl_1k.jpg                    # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (painted_wooden_bench_nor_gl_1k.jpg)
|       |   |       T_Boat_Wood_Diff.jpg                                  # Embedded texture auto-extracted from 10_STREET_PROPS.fbx (T_Boat_Wood_Diff.jpg)
|       |   \---Materials                                                 # 67 extracted editable URP Lit .mat assets configured for Ramkund environment meshes
|       |           brass_diya_lantern.001.mat                            # Extracted Ramkund URP Lit environment/prop material (brass_diya_lantern.001)
|       |           brass_diya_lantern.mat                                # Extracted Ramkund URP Lit environment/prop material (brass_diya_lantern)
|       |           brass_diya_lantern_flame.mat                          # Extracted Ramkund URP Lit environment/prop material (brass_diya_lantern_flame)
|       |           brass_diya_lantern_glass.mat                          # Extracted Ramkund URP Lit environment/prop material (brass_diya_lantern_glass)
|       |           brass_pot_01.mat                                      # Extracted Ramkund URP Lit environment/prop material (brass_pot_01)
|       |           CoffeeCart_01_cart.mat                                # Extracted Ramkund URP Lit environment/prop material (CoffeeCart_01_cart)
|       |           CoffeeCart_01_mugs.mat                                # Extracted Ramkund URP Lit environment/prop material (CoffeeCart_01_mugs)
|       |           CoffeeCart_01_props.mat                               # Extracted Ramkund URP Lit environment/prop material (CoffeeCart_01_props)
|       |           concrete_road_barrier.mat                             # Extracted Ramkund URP Lit environment/prop material (concrete_road_barrier)
|       |           covered_car.001.mat                                   # Extracted Ramkund URP Lit environment/prop material (covered_car.001)
|       |           covered_car.mat                                       # Extracted Ramkund URP Lit environment/prop material (covered_car)
|       |           flower_gazania.mat                                    # Extracted Ramkund URP Lit vegetation bark/twig/flower material (flower_gazania)
|       |           flower_ursinia.mat                                    # Extracted Ramkund URP Lit Alpha-Clipped foliage material (Cutoff=0.38, double-sided: flower_ursinia)
|       |           grass_bermuda_01.mat                                  # Extracted Ramkund URP Lit Alpha-Clipped foliage material (Cutoff=0.38, double-sided: grass_bermuda_01)
|       |           Mat_Awning_BlueTarp.mat                               # Extracted Ramkund URP Lit building facade/awning/trim material (Mat_Awning_BlueTarp)
|       |           Mat_Awning_GreenTarp.mat                              # Extracted Ramkund URP Lit building facade/awning/trim material (Mat_Awning_GreenTarp)
|       |           Mat_Boat_AgedWood.mat                                 # Extracted Ramkund URP Lit environment/prop material (Mat_Boat_AgedWood)
|       |           Mat_Brass_Gold.mat                                    # Extracted Ramkund URP Lit preserved temple/landmark material (Mat_Brass_Gold)
|       |           Mat_Bridge_SteelFence.mat                             # Extracted Ramkund URP Lit Ahilyabai Holkar bridge material (Mat_Bridge_SteelFence)
|       |           Mat_Bridge_WeatheredMasonry.mat                       # Extracted Ramkund URP Lit Ahilyabai Holkar bridge material (Mat_Bridge_WeatheredMasonry)
|       |           Mat_Chakri_Marble.mat                                 # Extracted Ramkund URP Lit preserved temple/landmark material (Mat_Chakri_Marble)
|       |           Mat_City_Plaster_Cream.mat                            # Extracted Ramkund URP Lit building facade/awning/trim material (Mat_City_Plaster_Cream)
|       |           Mat_City_Plaster_WhiteGrey.mat                        # Extracted Ramkund URP Lit building facade/awning/trim material (Mat_City_Plaster_WhiteGrey)
|       |           Mat_Ghat_Basalt_Steps.mat                             # Extracted Ramkund URP Lit ghat stonework/waterline material (Mat_Ghat_Basalt_Steps)
|       |           Mat_Ghat_Sandstone_Plaza.mat                          # Extracted Ramkund URP Lit ghat stonework/waterline material (Mat_Ghat_Sandstone_Plaza)
|       |           Mat_Ghat_WetWaterline.mat                             # Extracted Ramkund URP Lit ghat stonework/waterline material (Mat_Ghat_WetWaterline)
|       |           Mat_Lamp_Glow.mat                                     # Extracted Ramkund URP Lit environment/prop material (Mat_Lamp_Glow)
|       |           Mat_Mamledar_CrimsonRed.mat                           # Extracted Ramkund URP Lit preserved temple/landmark material (Mat_Mamledar_CrimsonRed)
|       |           Mat_Mamledar_GoldenYellow.mat                         # Extracted Ramkund URP Lit preserved temple/landmark material (Mat_Mamledar_GoldenYellow)
|       |           Mat_Road_Asphalt013.mat                               # Extracted Ramkund URP Lit asphalt road material (Mat_Road_Asphalt013)
|       |           Mat_Road_DustyAsphalt.mat                             # Extracted Ramkund URP Lit asphalt road material (Mat_Road_DustyAsphalt)
|       |           Mat_Roof_ConcreteTerrace.mat                          # Extracted Ramkund URP Lit rooftop slab/tile/corrugated sheet material (Mat_Roof_ConcreteTerrace)
|       |           Mat_Roof_CorrugatedBlue.mat                           # Extracted Ramkund URP Lit rooftop slab/tile/corrugated sheet material (Mat_Roof_CorrugatedBlue)
|       |           Mat_Roof_CorrugatedGalv.mat                           # Extracted Ramkund URP Lit rooftop slab/tile/corrugated sheet material (Mat_Roof_CorrugatedGalv)
|       |           Mat_Roof_CorrugatedRust.mat                           # Extracted Ramkund URP Lit rooftop slab/tile/corrugated sheet material (Mat_Roof_CorrugatedRust)
|       |           Mat_Roof_DarkSlate.mat                                # Extracted Ramkund URP Lit rooftop slab/tile/corrugated sheet material (Mat_Roof_DarkSlate)
|       |           Mat_Roof_TerracottaTile.mat                           # Extracted Ramkund URP Lit rooftop slab/tile/corrugated sheet material (Mat_Roof_TerracottaTile)
|       |           Mat_Silver_Temple.mat                                 # Extracted Ramkund URP Lit preserved temple/landmark material (Mat_Silver_Temple)
|       |           Mat_Stone_BlackTempleCarved.mat                       # Extracted Ramkund URP Lit preserved temple/landmark material (Mat_Stone_BlackTempleCarved)
|       |           Mat_Stone_DarkBlackRough.mat                          # Extracted Ramkund URP Lit preserved temple/landmark material (Mat_Stone_DarkBlackRough)
|       |           Mat_Tank_Black.mat                                    # Extracted Ramkund URP Lit rooftop Sintex water tank material (Mat_Tank_Black)
|       |           Mat_Tank_White.mat                                    # Extracted Ramkund URP Lit rooftop Sintex water tank material (Mat_Tank_White)
|       |           Mat_Tank_Yellow.mat                                   # Extracted Ramkund URP Lit rooftop Sintex water tank material (Mat_Tank_Yellow)
|       |           Mat_Temple_GoldDome.mat                               # Extracted Ramkund URP Lit preserved temple/landmark material (Mat_Temple_GoldDome)
|       |           Mat_Terrain_RiverGrass.mat                            # Extracted Ramkund URP Lit terrain ground/grass material (Mat_Terrain_RiverGrass)
|       |           Mat_Terrain_UrbanStone.mat                            # Extracted Ramkund URP Lit terrain ground/grass material (Mat_Terrain_UrbanStone)
|       |           Mat_Trim_Concrete.mat                                 # Extracted Ramkund URP Lit building facade/awning/trim material (Mat_Trim_Concrete)
|       |           Mat_Wall_AgedStoneWada.mat                            # Extracted Ramkund URP Lit architectural wall plaster/brick material (Mat_Wall_AgedStoneWada)
|       |           Mat_Wall_ButterYellow.mat                             # Extracted Ramkund URP Lit architectural wall plaster/brick material (Mat_Wall_ButterYellow)
|       |           Mat_Wall_DustyPink.mat                                # Extracted Ramkund URP Lit architectural wall plaster/brick material (Mat_Wall_DustyPink)
|       |           Mat_Wall_FadedBlue.mat                                # Extracted Ramkund URP Lit architectural wall plaster/brick material (Mat_Wall_FadedBlue)
|       |           Mat_Wall_Ochre.mat                                    # Extracted Ramkund URP Lit architectural wall plaster/brick material (Mat_Wall_Ochre)
|       |           Mat_Wall_OldBrickPlaster.mat                          # Extracted Ramkund URP Lit architectural wall plaster/brick material (Mat_Wall_OldBrickPlaster)
|       |           Mat_Wall_WarmCream.mat                                # Extracted Ramkund URP Lit architectural wall plaster/brick material (Mat_Wall_WarmCream)
|       |           Mat_Wall_WeatheredGrey.mat                            # Extracted Ramkund URP Lit architectural wall plaster/brick material (Mat_Wall_WeatheredGrey)
|       |           Mat_Water_Godavari.mat                                # Extracted FBX water material slot (replaced at runtime/build by Snan_GodavariWater.mat)
|       |           Mat_Window_DarkRecess.mat                             # Extracted Ramkund URP Lit building facade/awning/trim material (Mat_Window_DarkRecess)
|       |           Mat_Window_ShutterBrown.mat                           # Extracted Ramkund URP Lit building facade/awning/trim material (Mat_Window_ShutterBrown)
|       |           Mat_Window_ShutterTeal.mat                            # Extracted Ramkund URP Lit building facade/awning/trim material (Mat_Window_ShutterTeal)
|       |           Mat_Wood_Teak.mat                                     # Extracted Ramkund URP Lit environment/prop material (Mat_Wood_Teak)
|       |           painted_wooden_bench.mat                              # Extracted Ramkund URP Lit environment/prop material (painted_wooden_bench)
|       |           shrub_02.mat                                          # Extracted Ramkund URP Lit Alpha-Clipped foliage material (Cutoff=0.38, double-sided: shrub_02)
|       |           tree_small_02_leaves.mat                              # Extracted Ramkund URP Lit Alpha-Clipped foliage material (Cutoff=0.38, double-sided: tree_small_02_leaves)
|       |           tree_small_02_trunk.mat                               # Extracted Ramkund URP Lit vegetation bark/twig/flower material (tree_small_02_trunk)
|       |           wild_rooibos_bush.mat                                 # Extracted Ramkund URP Lit vegetation bark/twig/flower material (wild_rooibos_bush)
|       |           wild_rooibos_bush_leaves.mat                          # Extracted Ramkund URP Lit Alpha-Clipped foliage material (Cutoff=0.38, double-sided: wild_rooibos_bush_leaves)
|       |           wild_rooibos_bush_twigs.mat                           # Extracted Ramkund URP Lit vegetation bark/twig/flower material (wild_rooibos_bush_twigs)
|       \---Textures                                                      # Unified 100-file extracted PBR diffuse, normal & roughness maps for Ramkund URP materials
|               aerial_grass_rock_nor_gl_1k.jpg                           # Unified extracted Ramkund PBR texture map used by editable URP materials (aerial_grass_rock_nor_gl_1k.jpg)
|               aerial_grass_rock_rough_1k.jpg                            # Unified extracted Ramkund PBR texture map used by editable URP materials (aerial_grass_rock_rough_1k.jpg)
|               blue_plaster_weathered_nor_gl_1k.jpg                      # Unified extracted Ramkund PBR texture map used by editable URP materials (blue_plaster_weathered_nor_gl_1k.jpg)
|               blue_plaster_weathered_rough_1k.jpg                       # Unified extracted Ramkund PBR texture map used by editable URP materials (blue_plaster_weathered_rough_1k.jpg)
|               brass_diya_lantern_diff_1k.jpg                            # Unified extracted Ramkund PBR texture map used by editable URP materials (brass_diya_lantern_diff_1k.jpg)
|               brass_diya_lantern_nor_gl_1k.jpg                          # Unified extracted Ramkund PBR texture map used by editable URP materials (brass_diya_lantern_nor_gl_1k.jpg)
|               brass_pot_01_diff_1k.jpg                                  # Unified extracted Ramkund PBR texture map used by editable URP materials (brass_pot_01_diff_1k.jpg)
|               brass_pot_01_nor_gl_1k.jpg                                # Unified extracted Ramkund PBR texture map used by editable URP materials (brass_pot_01_nor_gl_1k.jpg)
|               clay_roof_tiles_02_nor_gl_1k.jpg                          # Unified extracted Ramkund PBR texture map used by editable URP materials (clay_roof_tiles_02_nor_gl_1k.jpg)
|               clay_roof_tiles_02_rough_1k.jpg                           # Unified extracted Ramkund PBR texture map used by editable URP materials (clay_roof_tiles_02_rough_1k.jpg)
|               CoffeeCart_01_cart_diff_1k.jpg                            # Unified extracted Ramkund PBR texture map used by editable URP materials (CoffeeCart_01_cart_diff_1k.jpg)
|               CoffeeCart_01_cart_nor_gl_1k.jpg                          # Unified extracted Ramkund PBR texture map used by editable URP materials (CoffeeCart_01_cart_nor_gl_1k.jpg)
|               CoffeeCart_01_props_diff_1k.jpg                           # Unified extracted Ramkund PBR texture map used by editable URP materials (CoffeeCart_01_props_diff_1k.jpg)
|               CoffeeCart_01_props_nor_gl_1k.jpg                         # Unified extracted Ramkund PBR texture map used by editable URP materials (CoffeeCart_01_props_nor_gl_1k.jpg)
|               concrete_road_barrier_diff_1k.jpg                         # Unified extracted Ramkund PBR texture map used by editable URP materials (concrete_road_barrier_diff_1k.jpg)
|               concrete_road_barrier_nor_gl_1k.jpg                       # Unified extracted Ramkund PBR texture map used by editable URP materials (concrete_road_barrier_nor_gl_1k.jpg)
|               covered_car_diff_1k.jpg                                   # Unified extracted Ramkund PBR texture map used by editable URP materials (covered_car_diff_1k.jpg)
|               covered_car_nor_gl_1k.jpg                                 # Unified extracted Ramkund PBR texture map used by editable URP materials (covered_car_nor_gl_1k.jpg)
|               flower_gazania_nor_gl_1k.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (flower_gazania_nor_gl_1k.jpg)
|               flower_ursinia_diff_1k.jpg                                # Unified extracted Ramkund PBR texture map used by editable URP materials (flower_ursinia_diff_1k.jpg)
|               flower_ursinia_nor_gl_1k.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (flower_ursinia_nor_gl_1k.jpg)
|               grass_bermuda_01_diff_1k.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (grass_bermuda_01_diff_1k.jpg)
|               grass_bermuda_01_nor_gl_1k.jpg                            # Unified extracted Ramkund PBR texture map used by editable URP materials (grass_bermuda_01_nor_gl_1k.jpg)
|               grey_plaster_02_nor_gl_1k.jpg                             # Unified extracted Ramkund PBR texture map used by editable URP materials (grey_plaster_02_nor_gl_1k.jpg)
|               grey_plaster_02_rough_1k.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (grey_plaster_02_rough_1k.jpg)
|               grey_roof_01_nor_gl_1k.jpg                                # Unified extracted Ramkund PBR texture map used by editable URP materials (grey_roof_01_nor_gl_1k.jpg)
|               grey_roof_01_rough_1k.jpg                                 # Unified extracted Ramkund PBR texture map used by editable URP materials (grey_roof_01_rough_1k.jpg)
|               Mat_Cloth_Cream_Albedo                                    # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Cloth_Cream_Albedo)
|               Mat_Cloth_Cream_Normal                                    # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Cloth_Cream_Normal)
|               Mat_Cloth_Cream_Roughness                                 # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Cloth_Cream_Roughness)
|               Mat_Cloth_Saffron_Albedo                                  # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Cloth_Saffron_Albedo)
|               Mat_Cloth_Saffron_Normal                                  # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Cloth_Saffron_Normal)
|               Mat_Cloth_Saffron_Roughness                               # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Cloth_Saffron_Roughness)
|               Mat_Wood_Teak_Albedo                                      # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Wood_Teak_Albedo)
|               Mat_Wood_Teak_Normal                                      # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Wood_Teak_Normal)
|               Mat_Wood_Teak_Roughness                                   # Unified Ramkund PNG texture (no extension, from 10_STREET_PROPS.fbx) for URP mats (Mat_Wood_Teak_Roughness)
|               painted_wooden_bench_diff_1k.jpg                          # Unified extracted Ramkund PBR texture map used by editable URP materials (painted_wooden_bench_diff_1k.jpg)
|               painted_wooden_bench_nor_gl_1k.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (painted_wooden_bench_nor_gl_1k.jpg)
|               plastered_stone_wall_nor_gl_1k.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (plastered_stone_wall_nor_gl_1k.jpg)
|               plastered_stone_wall_rough_1k.jpg                         # Unified extracted Ramkund PBR texture map used by editable URP materials (plastered_stone_wall_rough_1k.jpg)
|               red_plaster_weathered_nor_gl_1k.jpg                       # Unified extracted Ramkund PBR texture map used by editable URP materials (red_plaster_weathered_nor_gl_1k.jpg)
|               red_plaster_weathered_rough_1k.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (red_plaster_weathered_rough_1k.jpg)
|               Rock030_1K-JPG_Roughness.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (Rock030_1K-JPG_Roughness.jpg)
|               rough_concrete_nor_gl_1k.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (rough_concrete_nor_gl_1k.jpg)
|               rough_concrete_rough_1k.jpg                               # Unified extracted Ramkund PBR texture map used by editable URP materials (rough_concrete_rough_1k.jpg)
|               rough_plaster_brick_nor_gl_1k.jpg                         # Unified extracted Ramkund PBR texture map used by editable URP materials (rough_plaster_brick_nor_gl_1k.jpg)
|               rough_plaster_brick_rough_1k.jpg                          # Unified extracted Ramkund PBR texture map used by editable URP materials (rough_plaster_brick_rough_1k.jpg)
|               rusty_corrugated_iron_nor_gl_1k.jpg                       # Unified extracted Ramkund PBR texture map used by editable URP materials (rusty_corrugated_iron_nor_gl_1k.jpg)
|               rusty_corrugated_iron_rough_1k.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (rusty_corrugated_iron_rough_1k.jpg)
|               sandstone_blocks_04_nor_gl_2k.jpg                         # Unified extracted Ramkund PBR texture map used by editable URP materials (sandstone_blocks_04_nor_gl_2k.jpg)
|               sandstone_blocks_04_rough_2k.jpg                          # Unified extracted Ramkund PBR texture map used by editable URP materials (sandstone_blocks_04_rough_2k.jpg)
|               seaworn_sandstone_brick_nor_gl_2k.jpg                     # Unified extracted Ramkund PBR texture map used by editable URP materials (seaworn_sandstone_brick_nor_gl_2k.jpg)
|               seaworn_sandstone_brick_rough_2k.jpg                      # Unified extracted Ramkund PBR texture map used by editable URP materials (seaworn_sandstone_brick_rough_2k.jpg)
|               shrub_02_diff_1k.jpg                                      # Unified extracted Ramkund PBR texture map used by editable URP materials (shrub_02_diff_1k.jpg)
|               shrub_02_nor_gl_1k.jpg                                    # Unified extracted Ramkund PBR texture map used by editable URP materials (shrub_02_nor_gl_1k.jpg)
|               stone_pavers_nor_gl_2k.jpg                                # Unified extracted Ramkund PBR texture map used by editable URP materials (stone_pavers_nor_gl_2k.jpg)
|               stone_pavers_rough_2k.jpg                                 # Unified extracted Ramkund PBR texture map used by editable URP materials (stone_pavers_rough_2k.jpg)
|               tree_small_02_diff_1k.jpg                                 # Unified extracted Ramkund PBR texture map used by editable URP materials (tree_small_02_diff_1k.jpg)
|               tree_small_02_nor_gl_1k.exr                               # Unified extracted Ramkund PBR texture map used by editable URP materials (tree_small_02_nor_gl_1k.exr)
|               tree_small_02_rough_1k.exr                                # Unified extracted Ramkund PBR texture map used by editable URP materials (tree_small_02_rough_1k.exr)
|               T_Boat_Wood_Diff.jpg                                      # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Boat_Wood_Diff.jpg)
|               T_Ghat_Steps_Basalt_Diff.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Ghat_Steps_Basalt_Diff.jpg)
|               T_Ghat_WarmSandstone_Diff.jpg                             # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Ghat_WarmSandstone_Diff.jpg)
|               T_Ghat_WetWaterline_Diff.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Ghat_WetWaterline_Diff.jpg)
|               T_island_tree_01_leaves_Diff.png                          # Unified extracted Ramkund PBR texture map used by editable URP materials (T_island_tree_01_leaves_Diff.png)
|               T_island_tree_02_leaves_Diff.png                          # Unified extracted Ramkund PBR texture map used by editable URP materials (T_island_tree_02_leaves_Diff.png)
|               T_island_tree_03_leaves_Diff.png                          # Unified extracted Ramkund PBR texture map used by editable URP materials (T_island_tree_03_leaves_Diff.png)
|               T_jacaranda_tree_leaves_Diff.png                          # Unified extracted Ramkund PBR texture map used by editable URP materials (T_jacaranda_tree_leaves_Diff.png)
|               T_Mat_Roof_ConcreteTerrace_Diff.jpg                       # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Roof_ConcreteTerrace_Diff.jpg)
|               T_Mat_Roof_CorrugatedBlue_Diff.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Roof_CorrugatedBlue_Diff.jpg)
|               T_Mat_Roof_CorrugatedGalv_Diff.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Roof_CorrugatedGalv_Diff.jpg)
|               T_Mat_Roof_CorrugatedRust_Diff.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Roof_CorrugatedRust_Diff.jpg)
|               T_Mat_Roof_DarkSlate_Diff.jpg                             # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Roof_DarkSlate_Diff.jpg)
|               T_Mat_Roof_TerracottaTile_Diff.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Roof_TerracottaTile_Diff.jpg)
|               T_Mat_Wall_AgedStoneWada_Diff.jpg                         # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Wall_AgedStoneWada_Diff.jpg)
|               T_Mat_Wall_ButterYellow_Diff.jpg                          # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Wall_ButterYellow_Diff.jpg)
|               T_Mat_Wall_DustyPink_Diff.jpg                             # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Wall_DustyPink_Diff.jpg)
|               T_Mat_Wall_FadedBlue_Diff.jpg                             # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Wall_FadedBlue_Diff.jpg)
|               T_Mat_Wall_Ochre_Diff.jpg                                 # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Wall_Ochre_Diff.jpg)
|               T_Mat_Wall_OldBrickPlaster_Diff.jpg                       # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Wall_OldBrickPlaster_Diff.jpg)
|               T_Mat_Wall_WarmCream_Diff.jpg                             # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Wall_WarmCream_Diff.jpg)
|               T_Mat_Wall_WeatheredGrey_Diff.jpg                         # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Mat_Wall_WeatheredGrey_Diff.jpg)
|               T_Road_DustyAsphalt_Diff.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Road_DustyAsphalt_Diff.jpg)
|               T_searsia_burchellii_leaves_Diff.png                      # Unified extracted Ramkund PBR texture map used by editable URP materials (T_searsia_burchellii_leaves_Diff.png)
|               T_searsia_burchellii_twigs_Diff.png                       # Unified extracted Ramkund PBR texture map used by editable URP materials (T_searsia_burchellii_twigs_Diff.png)
|               T_Terrain_NaturalGrass_Diff.jpg                           # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Terrain_NaturalGrass_Diff.jpg)
|               T_Tree_Leaf_Clean.png                                     # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Tree_Leaf_Clean.png)
|               T_Tree_Nashik_Leaf_Diff.png                               # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Tree_Nashik_Leaf_Diff.png)
|               T_tree_small_02_leaves_Diff.png                           # Unified extracted Ramkund PBR texture map used by editable URP materials (T_tree_small_02_leaves_Diff.png)
|               T_Urban_StonePaving_Diff.jpg                              # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Urban_StonePaving_Diff.jpg)
|               T_Water_Godavari_Diff.jpg                                 # Unified extracted Ramkund PBR texture map used by editable URP materials (T_Water_Godavari_Diff.jpg)
|               white_plaster_rough_01_rough_1k.jpg                       # Unified extracted Ramkund PBR texture map used by editable URP materials (white_plaster_rough_01_rough_1k.jpg)
|               wild_rooibos_bush_diff_1k.jpg                             # Unified extracted Ramkund PBR texture map used by editable URP materials (wild_rooibos_bush_diff_1k.jpg)
|               wild_rooibos_bush_nor_gl_1k.jpg                           # Unified extracted Ramkund PBR texture map used by editable URP materials (wild_rooibos_bush_nor_gl_1k.jpg)
|               worn_asphalt_nor_gl_2k.jpg                                # Unified extracted Ramkund PBR texture map used by editable URP materials (worn_asphalt_nor_gl_2k.jpg)
|               worn_asphalt_rough_2k.jpg                                 # Unified extracted Ramkund PBR texture map used by editable URP materials (worn_asphalt_rough_2k.jpg)
|               worn_corrugated_iron_nor_gl_1k.jpg                        # Unified extracted Ramkund PBR texture map used by editable URP materials (worn_corrugated_iron_nor_gl_1k.jpg)
|               worn_corrugated_iron_rough_1k.jpg                         # Unified extracted Ramkund PBR texture map used by editable URP materials (worn_corrugated_iron_rough_1k.jpg)
|               yellow_plaster_02_nor_gl_1k.jpg                           # Unified extracted Ramkund PBR texture map used by editable URP materials (yellow_plaster_02_nor_gl_1k.jpg)
|               yellow_plaster_02_rough_1k.jpg                            # Unified extracted Ramkund PBR texture map used by editable URP materials (yellow_plaster_02_rough_1k.jpg)
+---Audio                                                                 # AudioMixer, 12 procedural placeholder WAVs (DO NOT SHIP), Mantra WAV & reserved VO folders
|   |   SnanMixer.mixer                                                   # Unity AudioMixer (Master/Music/Ambience/SFX/Voice/UI groups, 6 exposed params, Normal/Underwater snapshots)
|   +---Ambience                                                          # River dry/muffled dual stems & underwater rumble loop (DO NOT SHIP placeholders)
|   |       River_Dry.wav                                                 # DO NOT SHIP placeholder: synthesized above-water flowing Godavari river ambience loop (22050 Hz mono, 4.00 s)
|   |       River_Muffled.wav                                             # DO NOT SHIP placeholder: synthesized low-pass muffled river stem for underwater crossfading (22050 Hz mono, 4.00 s)
|   |       Underwater_Rumble.wav                                         # DO NOT SHIP placeholder: synthesized sub-bass underwater rumble loop (22050 Hz mono, 3.00 s)
|   +---Mantras                                                           # Sacred Snan mantra audio clip(s)
|   |       SNAAN_MANTRA_-_Gange_Cha_Yamune_Chaiva_-_Mantra_to_Chant_Before_Bathing_for_Good_Health_and_Purity.wav# User-provided 60.07 s stereo Snan mantra WAV wired to Step_06_mantra & MantraPanel
|   +---Music                                                             # Background devotional music loop (Tanpura drone placeholder)
|   |       Tanpura_Drone.wav                                             # DO NOT SHIP placeholder: synthesized C#3 tanpura drone loop for background music (22050 Hz mono, 4.00 s)
|   +---SFX                                                               # Footstep, splash, temple bell, conch & UI click sound effects (DO NOT SHIP placeholders)
|   |       Conch_Placeholder.wav                                         # DO NOT SHIP placeholder: synthesized shankh/conch swell SFX for arrival & procession cue (2.50 s)
|   |       Footstep_DryStone.wav                                         # DO NOT SHIP placeholder: synthesized dry stone ghat footstep SFX (0.16 s)
|   |       Footstep_Wade.wav                                             # DO NOT SHIP placeholder: synthesized deep-water wading splash footstep SFX (0.34 s)
|   |       Footstep_WetStone.wav                                         # DO NOT SHIP placeholder: synthesized wet waterline stone footstep SFX (0.22 s)
|   |       Splash_Large.wav                                              # DO NOT SHIP placeholder: synthesized heavy dip entry/exit water splash SFX (0.85 s)
|   |       Splash_Small.wav                                              # DO NOT SHIP placeholder: synthesized light hand/head-sprinkle/diya water splash SFX (0.45 s)
|   |       Temple_Bell.wav                                               # DO NOT SHIP placeholder: synthesized brass temple bell (ghanta) chime SFX (2.00 s)
|   |       UI_Click.wav                                                  # DO NOT SHIP placeholder: synthesized gentle brass UI click SFX (0.08 s)
|   \---VO                                                                # Voice-over narration root organized per language (en/hi/mr)
|       +---en                                                            # Reserved folder for recorded English voice-over clips (Phase 11)
|       +---hi                                                            # Reserved folder for recorded Hindi voice-over clips (Phase 11)
|       \---mr                                                            # Reserved folder for recorded Marathi voice-over clips (Phase 11)
+---Data                                                                  # ScriptableObject assets (Atmosphere, Ritual) plus UI ThemeSO & starter/placeholder materials
|   +---Atmosphere                                                        # Brahma Muhurat sky/sun/fog/water gradient profile ScriptableObject folder
|   |       AtmosphereProfile.asset                                       # ScriptableObject driving DawnProgress (0..1) sun rotation, skybox exposure, fog & water tint shifts
|   +---Ritual                                                            # 10-step RitualStepSO & RitualSequenceSO ScriptableObject assets
|   |       RitualSequence.asset                                          # Ordered ScriptableObject sequence containing all 10 Amrit Snan RitualStepSO steps & dip-complete cue
|   |       Step_01_arrival.asset                                         # RitualStepSO 1 ('arrival', Timer 4.0s, optional, dawn 0.08, conch cue)
|   |       Step_02_pranam.asset                                          # RitualStepSO 2 ('pranam', Anchor 'pranam', tap interact, dawn 0.16)
|   |       Step_03_sankalp.asset                                         # RitualStepSO 3 ('sankalp', HoldAnchor 'sankalp' 2.0s, temple_bell cue, dawn 0.25)
|   |       Step_04_enter.asset                                           # RitualStepSO 4 ('enter', EnterWater at 'enter', dawn 0.36)
|   |       Step_05_sprinkle.asset                                        # RitualStepSO 5 ('sprinkle', HoldAnchor 'dip' 1.5s touch-water-to-head, dawn 0.48)
|   |       Step_06_mantra.asset                                          # RitualStepSO 6 ('mantra', MantraFinished 8.0s with Snan mantra clip & 3-tier text, dawn 0.58)
|   |       Step_07_dips.asset                                            # RitualStepSO 7 ('dips', DipCount 3/5/7 at 'dip' via F key / 6DoF head submersion, dawn 0.72)
|   |       Step_08_arghya.asset                                          # RitualStepSO 8 ('arghya', HoldAnchor 'arghya' 2.0s facing East +/-35 deg, Om Suryaya Namah, dawn 0.85)
|   |       Step_09_deepdaan.asset                                        # RitualStepSO 9 ('deepdaan', Anchor 'deepdaan', optional floating diya release, dawn 0.94)
|   |       Step_10_exit.asset                                            # RitualStepSO 10 ('exit', ExitWater 3.0s ascend ghat steps -> OutroScreen, temple_bell cue, dawn 1.00)
|   \---Themes                                                            # UI ThemeSO (SnanDefaultTheme.asset) plus StarterGhatEnvironment, Sandbox & Phase 10 placeholder URP materials
|           GhatPlaza_Mat.mat                                             # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (GhatPlaza_Mat)
|           GhatStep_1_Mat.mat                                            # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (GhatStep_1_Mat)
|           GhatStep_2_Mat.mat                                            # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (GhatStep_2_Mat)
|           GhatStep_3_Mat.mat                                            # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (GhatStep_3_Mat)
|           GhatStep_4_Mat.mat                                            # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (GhatStep_4_Mat)
|           GhatStep_5_Mat.mat                                            # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (GhatStep_5_Mat)
|           GhatStep_6_Mat.mat                                            # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (GhatStep_6_Mat)
|           Ground_Mat.mat                                                # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (Ground_Mat)
|           KundFloor_Mat.mat                                             # StarterGhatEnvironment graybox URP material used in 01_Experience & 99_Sandbox_Test (KundFloor_Mat)
|           Placeholder_BatherHead_Mat.mat                                # Phase 10 placeholder URP material for NPC/Diya/Procession prefabs (Placeholder_BatherHead_Mat)
|           Placeholder_BatherRobe_Mat.mat                                # Phase 10 placeholder URP material for NPC/Diya/Procession prefabs (Placeholder_BatherRobe_Mat)
|           Placeholder_DiyaBowl_Mat.mat                                  # Phase 10 placeholder URP material for NPC/Diya/Procession prefabs (Placeholder_DiyaBowl_Mat)
|           Placeholder_DiyaFlame_Mat.mat                                 # Phase 10 placeholder URP material for NPC/Diya/Procession prefabs (Placeholder_DiyaFlame_Mat)
|           Placeholder_DiyaOil_Mat.mat                                   # Phase 10 placeholder URP material for NPC/Diya/Procession prefabs (Placeholder_DiyaOil_Mat)
|           Placeholder_ProcessionBanner_Mat.mat                          # Phase 10 placeholder URP material for NPC/Diya/Procession prefabs (Placeholder_ProcessionBanner_Mat)
|           Placeholder_ProcessionLeader_Mat.mat                          # Phase 10 placeholder URP material for NPC/Diya/Procession prefabs (Placeholder_ProcessionLeader_Mat)
|           Placeholder_ProcessionMember_Mat.mat                          # Phase 10 placeholder URP material for NPC/Diya/Procession prefabs (Placeholder_ProcessionMember_Mat)
|           SandboxRitualAnchor_Mat.mat                                   # 99_Sandbox_Test purple URP Lit material applied to SandboxRitualAnchor test capsule
|           SnanDefaultTheme.asset                                        # Project ThemeSO storing Royal Plum & Gold palette, 9-slice sprites, diya icons & EN/HI/MR TMP fonts
+---Editor                                                                # 17 Unity Editor automation scripts under Snan.* menu (Snan.Editor.asmdef)
|       Snan.Editor.asmdef                                                # Unity Editor assembly definition referencing 14 runtime Snan.* modules + XR/URP/TMP/Splines (SNAN_XR)
|       SnanAudioMixerCreator.cs                                          # Generates Assets/_Snan/Audio/SnanMixer.mixer with 6 groups, 6 exposed params & Normal/Underwater snapshots
|       SnanAudioPlaceholderGenerator.cs                                  # Synthesizes the 12 DO-NOT-SHIP mono PCM-16 WAV placeholder clips under Assets/_Snan/Audio/
|       SnanFontAssetGenerator.cs                                         # Generates 7 Dynamic TMP SDF font assets, seeds Devanagari/Latin ranges & registers global fallbacks
|       SnanLocalizationValidator.cs                                      # Validates 100% key & {0}/{1} placeholder parity across en/hi/mr JSON tables (Snan > Localization > Validate)
|       SnanMarkerPrefabCreator.cs                                        # Generates all 14 Phase 8 Environment Integration Contract marker prefabs
|       SnanNpcAndPropCreator.cs                                          # Generates placeholder CapsuleBather, ProcessionGroupPlaceholder & FloatingDiya prefabs
|       SnanPlayerPrefabCreator.cs                                        # Generates SnanFlatPlayer.prefab (stepOffset=0.48) and SnanXRRig.prefab (XRI 3.7.0 + water stack)
|       SnanRamkundImporter.cs                                            # Imports 9 Ramkund FBXs, configures extracted URP Lit mats + foliage Alpha Clip & Snan_GodavariWater.mat
|       SnanRamkundSceneBuilder.cs                                        # Builds Ram_kund1.unity with unpacked GODAVARI_ENVIRONMENT, colliders, 5 WaterZones & raycast markers
|       SnanRitualDataCreator.cs                                          # Generates 10 RitualStepSO assets, RitualSequence.asset & AtmosphereProfile.asset
|       SnanSceneBuilder.cs                                               # Builds 00_Boot.unity, 01_Experience.unity & 99_Sandbox_Test.unity with full runtime systems
|       SnanSceneValidator.cs                                             # Validates active scene contract (markers, layers, Ground colliders, static flags, managers, NPC/Deepdaan)
|       SnanSetupPaths.cs                                                 # Central constants for Phase 0 directories, layers, tags & 16 core .asmdef specifications
|       SnanSetupRunner.cs                                                # Executes Phase 0 folder, layer/tag, asmdef creation & validation menu commands
|       SnanUiBuilder.cs                                                  # Builds all 14 UI screen prefabs, SnanUIRoot.prefab, FadeCanvas.prefab, Water/VFX prefabs & syncs CREDITS.txt
|       SnanUiSpriteGenerator.cs                                          # Generates 7 procedural UI sprites/icons & populates SnanDefaultTheme.asset with Royal Plum & Gold palette
|       SnanWaterTextureGenerator.cs                                      # Generates procedural normal maps, ripple/droplet textures & default Snan shader materials
+---Fonts                                                                 # 7 SIL OFL 1.1 Google Font families (.ttf) & generated Dynamic TMP _SDF.asset files
|   |   README.md                                                         # SIL OFL font inventory, generated TMP SDF asset map & Gate-0 Devanagari verification guide
|   +---ABeeZee                                                           # SIL OFL Latin clean readable font family (ABeeZee) & TMP SDF asset
|   |       ABeeZee-Italic.ttf                                            # SIL OFL TrueType font face (ABeeZee-Italic)
|   |       ABeeZee-Regular.ttf                                           # SIL OFL TrueType font face (ABeeZee-Regular)
|   |       ABeeZee-Regular_SDF.asset                                     # Generated Dynamic TextMeshPro SDF Font Asset (ABeeZee-Regular) with Devanagari/Latin coverage
|   |       OFL.txt                                                       # SIL Open Font License 1.1 legal text for ABeeZee
|   +---Eczar                                                             # SIL OFL heritage Devanagari/Latin display font family (Eczar) & TMP SDF asset
|   |   |   Eczar-VariableFont_wght.ttf                                   # SIL OFL TrueType font face (Eczar-VariableFont_wght)
|   |   |   OFL.txt                                                       # SIL Open Font License 1.1 legal text for Eczar
|   |   |   README.txt                                                    # Google Fonts distribution readme for Eczar
|   |   \---static                                                        # Static weight/width .ttf font variants for Eczar
|   |           Eczar-Bold.ttf                                            # SIL OFL TrueType font face (Eczar-Bold)
|   |           Eczar-ExtraBold.ttf                                       # SIL OFL TrueType font face (Eczar-ExtraBold)
|   |           Eczar-Medium.ttf                                          # SIL OFL TrueType font face (Eczar-Medium)
|   |           Eczar-Regular.ttf                                         # SIL OFL TrueType font face (Eczar-Regular)
|   |           Eczar-Regular_SDF.asset                                   # Generated Dynamic TextMeshPro SDF Font Asset (Eczar-Regular) with Devanagari/Latin coverage
|   |           Eczar-SemiBold.ttf                                        # SIL OFL TrueType font face (Eczar-SemiBold)
|   +---Noto_Sans                                                         # SIL OFL primary English/Latin UI font family (Noto Sans) & TMP SDF asset
|   |   |   NotoSans-Italic-VariableFont_wdth,wght.ttf                    # SIL OFL TrueType font face (NotoSans-Italic-VariableFont_wdth,wght)
|   |   |   NotoSans-VariableFont_wdth,wght.ttf                           # SIL OFL TrueType font face (NotoSans-VariableFont_wdth,wght)
|   |   |   OFL.txt                                                       # SIL Open Font License 1.1 legal text for Noto_Sans
|   |   |   README.txt                                                    # Google Fonts distribution readme for Noto_Sans
|   |   \---static                                                        # Static weight/width .ttf font variants for Noto_Sans
|   |           NotoSans-Black.ttf                                        # SIL OFL TrueType font face (NotoSans-Black)
|   |           NotoSans-BlackItalic.ttf                                  # SIL OFL TrueType font face (NotoSans-BlackItalic)
|   |           NotoSans-Bold.ttf                                         # SIL OFL TrueType font face (NotoSans-Bold)
|   |           NotoSans-BoldItalic.ttf                                   # SIL OFL TrueType font face (NotoSans-BoldItalic)
|   |           NotoSans-ExtraBold.ttf                                    # SIL OFL TrueType font face (NotoSans-ExtraBold)
|   |           NotoSans-ExtraBoldItalic.ttf                              # SIL OFL TrueType font face (NotoSans-ExtraBoldItalic)
|   |           NotoSans-ExtraLight.ttf                                   # SIL OFL TrueType font face (NotoSans-ExtraLight)
|   |           NotoSans-ExtraLightItalic.ttf                             # SIL OFL TrueType font face (NotoSans-ExtraLightItalic)
|   |           NotoSans-Italic.ttf                                       # SIL OFL TrueType font face (NotoSans-Italic)
|   |           NotoSans-Light.ttf                                        # SIL OFL TrueType font face (NotoSans-Light)
|   |           NotoSans-LightItalic.ttf                                  # SIL OFL TrueType font face (NotoSans-LightItalic)
|   |           NotoSans-Medium.ttf                                       # SIL OFL TrueType font face (NotoSans-Medium)
|   |           NotoSans-MediumItalic.ttf                                 # SIL OFL TrueType font face (NotoSans-MediumItalic)
|   |           NotoSans-Regular.ttf                                      # SIL OFL TrueType font face (NotoSans-Regular)
|   |           NotoSans-Regular_SDF.asset                                # Generated Dynamic TextMeshPro SDF Font Asset (NotoSans-Regular) with Devanagari/Latin coverage
|   |           NotoSans-SemiBold.ttf                                     # SIL OFL TrueType font face (NotoSans-SemiBold)
|   |           NotoSans-SemiBoldItalic.ttf                               # SIL OFL TrueType font face (NotoSans-SemiBoldItalic)
|   |           NotoSans-Thin.ttf                                         # SIL OFL TrueType font face (NotoSans-Thin)
|   |           NotoSans-ThinItalic.ttf                                   # SIL OFL TrueType font face (NotoSans-ThinItalic)
|   |           NotoSans_Condensed-Black.ttf                              # SIL OFL TrueType font face (NotoSans_Condensed-Black)
|   |           NotoSans_Condensed-BlackItalic.ttf                        # SIL OFL TrueType font face (NotoSans_Condensed-BlackItalic)
|   |           NotoSans_Condensed-Bold.ttf                               # SIL OFL TrueType font face (NotoSans_Condensed-Bold)
|   |           NotoSans_Condensed-BoldItalic.ttf                         # SIL OFL TrueType font face (NotoSans_Condensed-BoldItalic)
|   |           NotoSans_Condensed-ExtraBold.ttf                          # SIL OFL TrueType font face (NotoSans_Condensed-ExtraBold)
|   |           NotoSans_Condensed-ExtraBoldItalic.ttf                    # SIL OFL TrueType font face (NotoSans_Condensed-ExtraBoldItalic)
|   |           NotoSans_Condensed-ExtraLight.ttf                         # SIL OFL TrueType font face (NotoSans_Condensed-ExtraLight)
|   |           NotoSans_Condensed-ExtraLightItalic.ttf                   # SIL OFL TrueType font face (NotoSans_Condensed-ExtraLightItalic)
|   |           NotoSans_Condensed-Italic.ttf                             # SIL OFL TrueType font face (NotoSans_Condensed-Italic)
|   |           NotoSans_Condensed-Light.ttf                              # SIL OFL TrueType font face (NotoSans_Condensed-Light)
|   |           NotoSans_Condensed-LightItalic.ttf                        # SIL OFL TrueType font face (NotoSans_Condensed-LightItalic)
|   |           NotoSans_Condensed-Medium.ttf                             # SIL OFL TrueType font face (NotoSans_Condensed-Medium)
|   |           NotoSans_Condensed-MediumItalic.ttf                       # SIL OFL TrueType font face (NotoSans_Condensed-MediumItalic)
|   |           NotoSans_Condensed-Regular.ttf                            # SIL OFL TrueType font face (NotoSans_Condensed-Regular)
|   |           NotoSans_Condensed-SemiBold.ttf                           # SIL OFL TrueType font face (NotoSans_Condensed-SemiBold)
|   |           NotoSans_Condensed-SemiBoldItalic.ttf                     # SIL OFL TrueType font face (NotoSans_Condensed-SemiBoldItalic)
|   |           NotoSans_Condensed-Thin.ttf                               # SIL OFL TrueType font face (NotoSans_Condensed-Thin)
|   |           NotoSans_Condensed-ThinItalic.ttf                         # SIL OFL TrueType font face (NotoSans_Condensed-ThinItalic)
|   |           NotoSans_ExtraCondensed-Black.ttf                         # SIL OFL TrueType font face (NotoSans_ExtraCondensed-Black)
|   |           NotoSans_ExtraCondensed-BlackItalic.ttf                   # SIL OFL TrueType font face (NotoSans_ExtraCondensed-BlackItalic)
|   |           NotoSans_ExtraCondensed-Bold.ttf                          # SIL OFL TrueType font face (NotoSans_ExtraCondensed-Bold)
|   |           NotoSans_ExtraCondensed-BoldItalic.ttf                    # SIL OFL TrueType font face (NotoSans_ExtraCondensed-BoldItalic)
|   |           NotoSans_ExtraCondensed-ExtraBold.ttf                     # SIL OFL TrueType font face (NotoSans_ExtraCondensed-ExtraBold)
|   |           NotoSans_ExtraCondensed-ExtraBoldItalic.ttf               # SIL OFL TrueType font face (NotoSans_ExtraCondensed-ExtraBoldItalic)
|   |           NotoSans_ExtraCondensed-ExtraLight.ttf                    # SIL OFL TrueType font face (NotoSans_ExtraCondensed-ExtraLight)
|   |           NotoSans_ExtraCondensed-ExtraLightItalic.ttf              # SIL OFL TrueType font face (NotoSans_ExtraCondensed-ExtraLightItalic)
|   |           NotoSans_ExtraCondensed-Italic.ttf                        # SIL OFL TrueType font face (NotoSans_ExtraCondensed-Italic)
|   |           NotoSans_ExtraCondensed-Light.ttf                         # SIL OFL TrueType font face (NotoSans_ExtraCondensed-Light)
|   |           NotoSans_ExtraCondensed-LightItalic.ttf                   # SIL OFL TrueType font face (NotoSans_ExtraCondensed-LightItalic)
|   |           NotoSans_ExtraCondensed-Medium.ttf                        # SIL OFL TrueType font face (NotoSans_ExtraCondensed-Medium)
|   |           NotoSans_ExtraCondensed-MediumItalic.ttf                  # SIL OFL TrueType font face (NotoSans_ExtraCondensed-MediumItalic)
|   |           NotoSans_ExtraCondensed-Regular.ttf                       # SIL OFL TrueType font face (NotoSans_ExtraCondensed-Regular)
|   |           NotoSans_ExtraCondensed-SemiBold.ttf                      # SIL OFL TrueType font face (NotoSans_ExtraCondensed-SemiBold)
|   |           NotoSans_ExtraCondensed-SemiBoldItalic.ttf                # SIL OFL TrueType font face (NotoSans_ExtraCondensed-SemiBoldItalic)
|   |           NotoSans_ExtraCondensed-Thin.ttf                          # SIL OFL TrueType font face (NotoSans_ExtraCondensed-Thin)
|   |           NotoSans_ExtraCondensed-ThinItalic.ttf                    # SIL OFL TrueType font face (NotoSans_ExtraCondensed-ThinItalic)
|   |           NotoSans_SemiCondensed-Black.ttf                          # SIL OFL TrueType font face (NotoSans_SemiCondensed-Black)
|   |           NotoSans_SemiCondensed-BlackItalic.ttf                    # SIL OFL TrueType font face (NotoSans_SemiCondensed-BlackItalic)
|   |           NotoSans_SemiCondensed-Bold.ttf                           # SIL OFL TrueType font face (NotoSans_SemiCondensed-Bold)
|   |           NotoSans_SemiCondensed-BoldItalic.ttf                     # SIL OFL TrueType font face (NotoSans_SemiCondensed-BoldItalic)
|   |           NotoSans_SemiCondensed-ExtraBold.ttf                      # SIL OFL TrueType font face (NotoSans_SemiCondensed-ExtraBold)
|   |           NotoSans_SemiCondensed-ExtraBoldItalic.ttf                # SIL OFL TrueType font face (NotoSans_SemiCondensed-ExtraBoldItalic)
|   |           NotoSans_SemiCondensed-ExtraLight.ttf                     # SIL OFL TrueType font face (NotoSans_SemiCondensed-ExtraLight)
|   |           NotoSans_SemiCondensed-ExtraLightItalic.ttf               # SIL OFL TrueType font face (NotoSans_SemiCondensed-ExtraLightItalic)
|   |           NotoSans_SemiCondensed-Italic.ttf                         # SIL OFL TrueType font face (NotoSans_SemiCondensed-Italic)
|   |           NotoSans_SemiCondensed-Light.ttf                          # SIL OFL TrueType font face (NotoSans_SemiCondensed-Light)
|   |           NotoSans_SemiCondensed-LightItalic.ttf                    # SIL OFL TrueType font face (NotoSans_SemiCondensed-LightItalic)
|   |           NotoSans_SemiCondensed-Medium.ttf                         # SIL OFL TrueType font face (NotoSans_SemiCondensed-Medium)
|   |           NotoSans_SemiCondensed-MediumItalic.ttf                   # SIL OFL TrueType font face (NotoSans_SemiCondensed-MediumItalic)
|   |           NotoSans_SemiCondensed-Regular.ttf                        # SIL OFL TrueType font face (NotoSans_SemiCondensed-Regular)
|   |           NotoSans_SemiCondensed-SemiBold.ttf                       # SIL OFL TrueType font face (NotoSans_SemiCondensed-SemiBold)
|   |           NotoSans_SemiCondensed-SemiBoldItalic.ttf                 # SIL OFL TrueType font face (NotoSans_SemiCondensed-SemiBoldItalic)
|   |           NotoSans_SemiCondensed-Thin.ttf                           # SIL OFL TrueType font face (NotoSans_SemiCondensed-Thin)
|   |           NotoSans_SemiCondensed-ThinItalic.ttf                     # SIL OFL TrueType font face (NotoSans_SemiCondensed-ThinItalic)
|   +---Noto_Sans_Devanagari                                              # SIL OFL primary Hindi/Marathi UI body font family (Noto Sans Devanagari) & TMP SDF asset
|   |   |   NotoSansDevanagari-VariableFont_wdth,wght.ttf                 # SIL OFL TrueType font face (NotoSansDevanagari-VariableFont_wdth,wght)
|   |   |   OFL.txt                                                       # SIL Open Font License 1.1 legal text for Noto_Sans_Devanagari
|   |   |   README.txt                                                    # Google Fonts distribution readme for Noto_Sans_Devanagari
|   |   \---static                                                        # Static weight/width .ttf font variants for Noto_Sans_Devanagari
|   |           NotoSansDevanagari-Black.ttf                              # SIL OFL TrueType font face (NotoSansDevanagari-Black)
|   |           NotoSansDevanagari-Bold.ttf                               # SIL OFL TrueType font face (NotoSansDevanagari-Bold)
|   |           NotoSansDevanagari-ExtraBold.ttf                          # SIL OFL TrueType font face (NotoSansDevanagari-ExtraBold)
|   |           NotoSansDevanagari-ExtraLight.ttf                         # SIL OFL TrueType font face (NotoSansDevanagari-ExtraLight)
|   |           NotoSansDevanagari-Light.ttf                              # SIL OFL TrueType font face (NotoSansDevanagari-Light)
|   |           NotoSansDevanagari-Medium.ttf                             # SIL OFL TrueType font face (NotoSansDevanagari-Medium)
|   |           NotoSansDevanagari-Regular.ttf                            # SIL OFL TrueType font face (NotoSansDevanagari-Regular)
|   |           NotoSansDevanagari-Regular_SDF.asset                      # Generated Dynamic TextMeshPro SDF Font Asset (NotoSansDevanagari-Regular) with Devanagari/Latin coverage
|   |           NotoSansDevanagari-SemiBold.ttf                           # SIL OFL TrueType font face (NotoSansDevanagari-SemiBold)
|   |           NotoSansDevanagari-Thin.ttf                               # SIL OFL TrueType font face (NotoSansDevanagari-Thin)
|   |           NotoSansDevanagari_Condensed-Black.ttf                    # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-Black)
|   |           NotoSansDevanagari_Condensed-Bold.ttf                     # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-Bold)
|   |           NotoSansDevanagari_Condensed-ExtraBold.ttf                # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-ExtraBold)
|   |           NotoSansDevanagari_Condensed-ExtraLight.ttf               # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-ExtraLight)
|   |           NotoSansDevanagari_Condensed-Light.ttf                    # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-Light)
|   |           NotoSansDevanagari_Condensed-Medium.ttf                   # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-Medium)
|   |           NotoSansDevanagari_Condensed-Regular.ttf                  # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-Regular)
|   |           NotoSansDevanagari_Condensed-SemiBold.ttf                 # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-SemiBold)
|   |           NotoSansDevanagari_Condensed-Thin.ttf                     # SIL OFL TrueType font face (NotoSansDevanagari_Condensed-Thin)
|   |           NotoSansDevanagari_ExtraCondensed-Black.ttf               # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-Black)
|   |           NotoSansDevanagari_ExtraCondensed-Bold.ttf                # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-Bold)
|   |           NotoSansDevanagari_ExtraCondensed-ExtraBold.ttf           # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-ExtraBold)
|   |           NotoSansDevanagari_ExtraCondensed-ExtraLight.ttf          # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-ExtraLight)
|   |           NotoSansDevanagari_ExtraCondensed-Light.ttf               # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-Light)
|   |           NotoSansDevanagari_ExtraCondensed-Medium.ttf              # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-Medium)
|   |           NotoSansDevanagari_ExtraCondensed-Regular.ttf             # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-Regular)
|   |           NotoSansDevanagari_ExtraCondensed-SemiBold.ttf            # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-SemiBold)
|   |           NotoSansDevanagari_ExtraCondensed-Thin.ttf                # SIL OFL TrueType font face (NotoSansDevanagari_ExtraCondensed-Thin)
|   |           NotoSansDevanagari_SemiCondensed-Black.ttf                # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-Black)
|   |           NotoSansDevanagari_SemiCondensed-Bold.ttf                 # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-Bold)
|   |           NotoSansDevanagari_SemiCondensed-ExtraBold.ttf            # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-ExtraBold)
|   |           NotoSansDevanagari_SemiCondensed-ExtraLight.ttf           # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-ExtraLight)
|   |           NotoSansDevanagari_SemiCondensed-Light.ttf                # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-Light)
|   |           NotoSansDevanagari_SemiCondensed-Medium.ttf               # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-Medium)
|   |           NotoSansDevanagari_SemiCondensed-Regular.ttf              # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-Regular)
|   |           NotoSansDevanagari_SemiCondensed-SemiBold.ttf             # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-SemiBold)
|   |           NotoSansDevanagari_SemiCondensed-Thin.ttf                 # SIL OFL TrueType font face (NotoSansDevanagari_SemiCondensed-Thin)
|   +---Rozha_One                                                         # SIL OFL decorative Devanagari display font family (Rozha One) & TMP SDF asset
|   |       OFL.txt                                                       # SIL Open Font License 1.1 legal text for Rozha_One
|   |       RozhaOne-Regular.ttf                                          # SIL OFL TrueType font face (RozhaOne-Regular)
|   |       RozhaOne-Regular_SDF.asset                                    # Generated Dynamic TextMeshPro SDF Font Asset (RozhaOne-Regular) with Devanagari/Latin coverage
|   +---Tiro_Devanagari_Hindi                                             # SIL OFL Hindi display/mantra serif font family (Tiro Devanagari Hindi) & TMP SDF asset
|   |       OFL.txt                                                       # SIL Open Font License 1.1 legal text for Tiro_Devanagari_Hindi
|   |       TiroDevanagariHindi-Italic.ttf                                # SIL OFL TrueType font face (TiroDevanagariHindi-Italic)
|   |       TiroDevanagariHindi-Regular.ttf                               # SIL OFL TrueType font face (TiroDevanagariHindi-Regular)
|   |       TiroDevanagariHindi-Regular_SDF.asset                         # Generated Dynamic TextMeshPro SDF Font Asset (TiroDevanagariHindi-Regular) with Devanagari/Latin coverage
|   \---Tiro_Devanagari_Marathi                                           # SIL OFL Marathi display/mantra serif font family (Tiro Devanagari Marathi) & TMP SDF asset
|           OFL.txt                                                       # SIL Open Font License 1.1 legal text for Tiro_Devanagari_Marathi
|           TiroDevanagariMarathi-Italic.ttf                              # SIL OFL TrueType font face (TiroDevanagariMarathi-Italic)
|           TiroDevanagariMarathi-Regular.ttf                             # SIL OFL TrueType font face (TiroDevanagariMarathi-Regular)
|           TiroDevanagariMarathi-Regular_SDF.asset                       # Generated Dynamic TextMeshPro SDF Font Asset (TiroDevanagariMarathi-Regular) with Devanagari/Latin coverage
+---Input                                                                 # Unity New Input System InputActionAsset folder (SnanInputActions.inputactions)
|       SnanInputActions.inputactions                                     # Unity New Input System asset defining Player & UI action maps for KBM, Gamepad & XR controllers
+---Plugins                                                               # Native platform plugin bridges
|   \---WebGL                                                             # WebGL JavaScript browser interop plugin (.jslib)
|           SnanPlatform.jslib                                            # WebGL JavaScript interop bridge (Snan_IsMobileBrowser, Snan_GetBrowserLanguage, Snan_IsPointerLocked)
+---Prefabs                                                               # Reusable Unity prefabs across Markers, NPCs, Player rigs, Props, UI, VFX & Water
|   +---Markers                                                           # 14 Phase 8 Environment Integration Contract marker prefabs
|   |       AudioZone.prefab                                              # Phase 8 marker prefab with AmbientZone spatial audio trigger component
|   |       NPCPath.prefab                                                # Phase 8 marker prefab with SplineContainer + NpcPathMarker for ambient pilgrim walkers
|   |       PlayableBounds.prefab                                         # Phase 8 marker prefab with BoundsGuard + trigger BoxCollider keeping player in walkable bounds
|   |       PlayerSpawn.prefab                                            # Phase 8 marker prefab with PlayerSpawnPoint marking player start transform & forward yaw
|   |       ProcessionPath.prefab                                         # Phase 8 marker prefab with SplineContainer + ProcessionPathMarker for far-bank Akhara Peshwai
|   |       RitualAnchor_Arghya.prefab                                    # Phase 8 marker prefab (id='arghya') with RitualAnchor + ArghyaStep East-facing check
|   |       RitualAnchor_Deepdaan.prefab                                  # Phase 8 marker prefab (id='deepdaan') with RitualAnchor + DeepdaanStep floating diya launcher
|   |       RitualAnchor_DipArea.prefab                                   # Phase 8 marker prefab (id='dip') marking deep bathing zone for sprinkle & dip steps
|   |       RitualAnchor_Enter.prefab                                     # Phase 8 marker prefab (id='enter') marking ankle-deep ghat shoreline entry trigger
|   |       RitualAnchor_Pranam.prefab                                    # Phase 8 marker prefab (id='pranam') marking top-of-ghat reverent bow tap anchor
|   |       RitualAnchor_Sankalp.prefab                                   # Phase 8 marker prefab (id='sankalp') marking 2s hold sacred vow anchor
|   |       SunDirection.prefab                                           # Phase 8 marker prefab with AtmosphereAnchor mapping pre-dawn to sunrise Directional Light arc
|   |       WaterSurface.prefab                                           # Phase 8 marker prefab wrapping 16x16 vertex-colored WaterSurfaceMesh + Snan_Water.mat + WaterSurfaceBinder
|   |       WaterZone.prefab                                              # Phase 8 marker prefab with Water-layer trigger BoxCollider + WaterZone surface/flow configuration
|   +---NPC                                                               # Phase 10 placeholder NPC pilgrim & procession group prefabs
|   |       CapsuleBather.prefab                                          # Phase 10 placeholder pilgrim prefab (SplineFollower + AmbientBather FSM on NPC layer)
|   |       ProcessionGroupPlaceholder.prefab                             # Phase 10 placeholder Akhara Peshwai procession group prefab with saffron banner & SplineFollower
|   +---Player                                                            # Configured SnanFlatPlayer & SnanXRRig player rig prefabs
|   |       SnanFlatPlayer.prefab                                         # Configured first-person CharacterController rig prefab (stepOffset=0.48) managed by PlatformRigSwitcher
|   |       SnanXRRig.prefab                                              # Configured XRI 3.7.0 6DoF XR rig prefab (NearFarInteractors, teleport ray, AssistedDip, VrComfortVignette)
|   +---Props                                                             # Phase 10 pooled Deepdaan prop prefab folder (FloatingDiya.prefab)
|   |       FloatingDiya.prefab                                           # Phase 10 pooled Deepdaan earthen diya prefab with shadowless Perlin-flicker Point Light
|   +---UI                                                                # SnanUIRoot, FadeCanvas & all 14 individual ScreenBase UI screen prefabs
|   |       ClickToBeginScreen.prefab                                     # UI screen prefab: initial WebGL user-gesture entry card
|   |       ControlsHelpScreen.prefab                                     # UI screen prefab: platform-tabbed KBM/Gamepad/Quest 2 controls reference
|   |       CreditsScreen.prefab                                          # UI screen prefab: scrollable attribution & disclaimer view (CreditsScreen)
|   |       DipCountPickerScreen.prefab                                   # UI screen prefab: odd dip-count selector (3 / 5 / 7) with animated lotus rosette
|   |       FadeCanvas.prefab                                             # Global screen-fade overlay prefab used for transitions & VR AssistedDip blink
|   |       HudController.prefab                                          # Gameplay HUD prefab: ritual instruction bar, 3-7 diya counters & Mantra/Menu buttons
|   |       LanguageSelectScreen.prefab                                   # UI screen prefab: English / हिन्दी / मराठी selector
|   |       LoadingScreen.prefab                                          # Overlay screen prefab: lotus rosette loading progress view
|   |       MainMenuScreen.prefab                                         # UI screen prefab: title screen with Flat/VR mode selector & navigation
|   |       MantraPanel.prefab                                            # Overlay panel prefab: 3-tier mantra card with Recite, Mantra Music toggle & Skip
|   |       MobileBlockedScreen.prefab                                    # UI screen prefab: desktop-browser recommendation banner for mobile WebGL
|   |       OutroScreen.prefab                                            # UI screen prefab: closing dip summary & 3 swipeable Nashik cultural cards
|   |       PauseScreen.prefab                                            # UI overlay prefab: pause menu with Resume, Settings, Controls & Main Menu
|   |       SettingsScreen.prefab                                         # UI screen prefab: 6-tab Settings menu bound to ISettingsService
|   |       SnanUIRoot.prefab                                             # Top-level UI shell prefab aggregating UIManager, CanvasModeSwitcher & all 14 screens
|   |       SubtitleBar.prefab                                            # Persistent HUD overlay prefab rendering S/M/L narration subtitles
|   +---VFX                                                               # Water VFX prefabs: pooled ParticleSystems, RipplePool quad manager & LensDroplets camera quad
|   |       Droplets_Head.prefab                                          # Pooled ParticleSystem prefab emitting water droplets above player head during sprinkle/dip
|   |       LensDroplets.prefab                                           # Camera-attached Quad MeshRenderer + Snan_Droplets.mat emergence droplet overlay (no ParticleSystem)
|   |       RipplePool.prefab                                             # RipplePool MonoBehaviour pool manager spawning 24 animated Snan/Ripple quads (no ParticleSystem)
|   |       Splash_Large.prefab                                           # Pooled ParticleSystem prefab for heavy sacred dip entry & emergence water bursts
|   |       Splash_Small.prefab                                           # Pooled ParticleSystem prefab for light hand-entry, foot-wade & diya release splashes
|   |       UnderwaterBubbles.prefab                                      # Camera-attached ParticleSystem prefab emitting rising bubbles while camera is submerged
|   \---Water                                                             # Modular starter WaterZone, WaterSurface prefabs & 16x16 vertex-colored WaterSurfaceMesh
|           WaterSurface.prefab                                           # Modular starter water surface prefab (WaterSurfaceMesh + Snan_Water.mat + WaterSurfaceBinder)
|           WaterSurfaceMesh.asset                                        # 16x16 subdivided 10x10 m water mesh with R=depth and G=shoreline foam vertex colors
|           WaterZone.prefab                                              # Modular starter Water-layer trigger BoxCollider + WaterZone component prefab
+---Resources                                                             # Runtime Resources.Load assets (en/hi/mr JSON tables & synced CREDITS.txt)
|   |   CREDITS.txt                                                       # Runtime-loaded plain-text mirror of docs/CREDITS.md rendered by CreditsScreen
|   \---Localization                                                      # English, Hindi & Marathi flat JSON string tables (147 keys each)
|           en.json                                                       # English UI, ritual, mantra, control & narration string table (147 keys)
|           hi.json                                                       # Hindi (Devanagari) UI, ritual, mantra, control & narration string table (147 keys)
|           mr.json                                                       # Marathi (Devanagari) UI, ritual, mantra, control & narration string table (147 keys)
+---Scenes                                                                # All 4 active Amrit Snan build scenes (00_Boot, 01_Experience, 99_Sandbox_Test, Ram_kund1)
|       00_Boot.unity                                                     # Build index 0: entry boot scene hosting [SnanBootstrap] & WebGL Click-to-Begin user-gesture screen
|       01_Experience.unity                                               # Build index 1: modular starter gameplay scene with StarterGhatEnvironment & all 14 contract markers
|       99_Sandbox_Test.unity                                             # Build index 2: QA sandbox scene with Gate-0 Devanagari panel & isolated SandboxRitualAnchor
|       Ram_kund1.unity                                                   # Build index 3: production Godavari Ghat digital twin integrating unpacked GODAVARI_ENVIRONMENT + full gameplay
+---Scripts                                                               # 15 modular C# runtime assemblies forming a zero-circularity DAG rooted at Snan.Core
|   +---Atmosphere                                                        # Atmosphere runtime module: AtmosphereProfile, AtmosphereAnchor & AtmosphereController (Snan.Atmosphere)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Atmosphere internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       AtmosphereAnchor.cs                                           # Environment marker defining pre-dawn to sunrise Directional Light rotation arc over East Ramkund
|   |       AtmosphereController.cs                                       # Drives Brahma Muhurat dawn light/ambient/fog/skybox along DawnProgress (0..1) while preserving underwater fog
|   |       AtmosphereProfile.cs                                          # ScriptableObject storing dawn lighting, skybox exposure, fog & water tint curves
|   |       Snan.Atmosphere.asmdef                                        # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Atmosphere
|   +---Audio                                                             # Audio runtime module: AudioService (12-source pool, ducking), StemPair, UnderwaterAudioBlend, AmbientZone & Footsteps
|   |       AmbientZone.cs                                                # Distance-weighted spatial ambient audio zone driving StemPair dry/muffled weights (0 Update allocs)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Audio internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       AudioService.cs                                               # Central IAudioService: 12-source SFX pool, Music/Ambience voice ducking, dB conversion & non-mixer fallback
|   |       FootstepSurfaces.cs                                           # Distance-triggered dry stone, wet stone & wading footstep audio selector based on WaterZone depth
|   |       Snan.Audio.asmdef                                             # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Audio
|   |       StemPair.cs                                                   # Synchronized dry + pre-muffled AudioSource stem pair for WebGL-safe underwater crossfading
|   |       SubtitleSource.cs                                             # Tracks timed narration/mantra cues and publishes SubtitleChanged events to SubtitleBar
|   |       UnderwaterAudioBlend.cs                                       # Subscribes to SubmergedChanged to crossfade StemPairs (0.15 s), fade rumble & switch mixer snapshots
|   +---Core                                                              # Zero-dependency root module: EventBus (20 events), Services locator, ExperienceStateMachine, SaveSystem & GameBootstrap
|   |       AssemblyInfo.cs                                               # Exposes Snan.Core internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       Enums.cs                                                      # 13 core enums (LanguageId..PlayModePreference) plus LanguageIdExtensions code helpers
|   |       EventBus.cs                                                   # Static zero-allocation typed struct pub/sub bus decoupling all 15 runtime modules
|   |       Events.cs                                                     # All 20 readonly struct domain events (RitualStepChanged..ProcessionConchTriggered)
|   |       ExperienceStateMachine.cs                                     # 9-state application flow controller (Boot..Credits) plus orthogonal IsPaused overlay flag
|   |       GameBootstrap.cs                                              # Persistent DontDestroyOnLoad root (-500) executing IBootstrapModules (0..50) & transitioning out of 00_Boot
|   |       SaveSystem.cs                                                 # PlayerPrefs single-JSON blob persistence under key 'snan.settings.v1' (with WebGL Save flush)
|   |       ServiceInterfaces.cs                                          # IBootstrapModule hook + 11 service interfaces (IAudioService..IRigSwitcherService) registered in Services
|   |       Services.cs                                                   # O(1) generic service locator registry avoiding scattered singletons
|   |       Snan.Core.asmdef                                              # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Core
|   +---Debug                                                             # Phase 11 runtime QA/profiling assembly anchor (Snan.Debug — FpsOverlay pending)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Debug internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       Snan.Debug.asmdef                                             # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Debug
|   +---Haptics                                                           # Dual XR HapticImpulsePlayer + Gamepad rumble service (Snan.Haptics)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Haptics internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       HapticsService.cs                                             # Platform-safe IHapticsService routing XRI 3.x HapticImpulsePlayer impulses + Gamepad rumble scaled by settings
|   |       Snan.Haptics.asmdef                                           # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Haptics
|   +---Input                                                             # New Input System router module (InputRouter, glyph cache & WebGL pointer-lock guard — Snan.Input)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Input internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       InputRouter.cs                                                # New Input System IInputRouter with auto scheme switching, cached glyphs & WebGL pointer-lock loss guard
|   |       Snan.Input.asmdef                                             # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Input
|   +---Interaction                                                       # IInteractable, RitualAnchor, HoldToConfirm & InteractionProbe (Snan.Interaction)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Interaction internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       HoldToConfirm.cs                                              # Zero-allocation stateful radial hold-progress timer for vows, touch-water & Surya Arghya
|   |       IInteractable.cs                                              # Contract for focusable world objects/anchors exposing PromptKey, HoldSeconds, CanInteract & Interact
|   |       InteractionProbe.cs                                           # Center-screen SphereCast + inside-trigger RitualAnchor fallback + XRI hover/select adapter
|   |       RitualAnchor.cs                                               # Interactive ritual trigger zone implementing IInteractable with optional East-facing check & gizmos
|   |       Snan.Interaction.asmdef                                       # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Interaction
|   +---Localization                                                      # Localization runtime module: FlatJsonParser, LocalizationService & localized asset sets (Snan.Localization)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Localization internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       FlatJsonParser.cs                                             # Zero-dependency UTF-8 flat JSON string-table parser avoiding Newtonsoft WebGL overhead
|   |       LocalizationBootstrapModule.cs                                # IBootstrapModule (order 20) initializing & registering LocalizationService
|   |       LocalizationService.cs                                        # Loads Resources/Localization/{en,hi,mr}.json with cached English fallback & formatting
|   |       LocalizedAudioSet.cs                                          # ScriptableObject mapping a single logical audio asset across EN, HI & MR clips
|   |       LocalizedSpriteSet.cs                                         # ScriptableObject mapping a single logical sprite across EN, HI & MR variants
|   |       Snan.Localization.asmdef                                      # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Localization
|   +---NPC                                                               # NPC & Procession runtime module: SplineFollower, AmbientBather FSM, ProcessionDirector & path markers (Snan.NPC)
|   |       AmbientBather.cs                                              # NPC pilgrim Idle -> Pray -> Dip FSM with optional Animator hashes, procedural fallback & conch gating
|   |       AssemblyInfo.cs                                               # Exposes Snan.NPC internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       NpcPathMarker.cs                                              # Environment marker tagging NPCPath splines for ambient pilgrim walkers
|   |       ProcessionDirector.cs                                         # Spawns/spaces Akhara Peshwai groups on ProcessionPath, triggers conch cue & publishes ProcessionConchTriggered
|   |       ProcessionPathMarker.cs                                       # Environment marker tagging far-bank ProcessionPath splines
|   |       Snan.NPC.asmdef                                               # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.NPC
|   |       SplineFollower.cs                                             # Zero-allocation Loop/PingPong/Once SplineContainer mover with finite-difference tangent fallback
|   +---Platform                                                          # PlatformInfo, OpenXR check & WebGL .jslib P/Invoke bridge (Snan.Platform)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Platform internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       PlatformBootstrapModule.cs                                    # IBootstrapModule (order 0) probing & logging runtime platform/WebGL/XR capabilities
|   |       PlatformInfo.cs                                               # Static runtime queries for WebGL, mobile browser, Android/Quest, OpenXR active state & browser locale
|   |       Snan.Platform.asmdef                                          # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Platform
|   +---Player                                                            # Player runtime module: FlatPlayerController, XRRigController, PlatformRigSwitcher, Wading, Dip & Comfort Vignette
|   |       AssemblyInfo.cs                                               # Exposes Snan.Player internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       AssistedDip.cs                                                # Optional VR comfort blink-dip on Dip button (FadeCanvas -> instant Y-teleport -> hold -> restore)
|   |       DipSequence.cs                                                # Flat-screen animated sacred dip (lower -> hold -> rise, ReduceMotion-aware preserving >= 0.6 s submersion)
|   |       FlatPlayerController.cs                                       # First-person CharacterController walk/sprint/crouch & look controller (stepOffset=0.48, 0 Update allocs)
|   |       HeadBob.cs                                                    # Subtle sinusoidal walking camera-root bob honoring HeadBob & ReduceMotion settings
|   |       PlatformRigSwitcher.cs                                        # Enforces single-rig exclusivity (FlatPlayer vs SnanXRRig) & syncs water/audio/haptics/UI on ActiveRigChanged
|   |       Snan.Player.asmdef                                            # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Player
|   |       VrComfortVignette.cs                                          # Camera-attached quad MaterialPropertyBlock vignette reacting to VR motion & snap turns
|   |       WadingController.cs                                           # Raycasts Ground layer for depth slowdown (1.0 -> 0.55) & stride water ripples every 0.4 m
|   |       XRRigController.cs                                            # Manages XRI 3.7.0 XROrigin, smooth/teleport locomotion, 30-deg snap/smooth turn, seated offset & dominant hand
|   +---Ritual                                                            # Ritual runtime module: RitualDirector, DipCounter, ArghyaStep, DeepdaanStep, MantraPlayer & BoundsGuard
|   |       ArghyaStep.cs                                                 # Validates player facing East (+/-35 deg) at RitualAnchor_Arghya and emits ArghyaFacingStatusChanged guidance
|   |       AssemblyInfo.cs                                               # Exposes Snan.Ritual internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       BoundsGuard.cs                                                # Clamps player cleanly inside union of PlayableBounds BoxColliders if player steps out of bounds
|   |       DeepdaanStep.cs                                               # Handles Step_09_deepdaan interaction, launching a pooled FloatingDiya onto WaterZone & advancing ritual
|   |       DipCounter.cs                                                 # Shared flat/VR dip counter requiring >= 0.6 s submersion + emergence with 1.5 s cooldown
|   |       MantraPlayer.cs                                               # Manages mantra step narration/timer, MantraPanel 3-tier content & persistent Mantra Music toggle
|   |       PlayerSpawnPoint.cs                                           # Environment marker placing the active Player-tagged rig at scene start & ritual replay
|   |       RitualDirector.cs                                             # 10-step Amrit Snan state machine driving anchors, DipCounter, MantraPlayer, Atmosphere & Outro
|   |       RitualSequenceSO.cs                                           # Ordered RitualStepSO sequence asset + dip-completion closing cue configuration
|   |       RitualStepSO.cs                                               # ScriptableObject defining step ID, L10N keys, completion type, timings, dawn target & mantra/VO assets
|   |       Snan.Ritual.asmdef                                            # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Ritual
|   +---Settings                                                          # Settings runtime module: SettingsModel, SettingsService, SettingsApplier & QualityService (Snan.Settings)
|   |       AssemblyInfo.cs                                               # Exposes Snan.Settings internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |       QualityService.cs                                             # IBootstrapModule (order 40) running 2 s WebGL startup frame-time probe for automatic Low/Med/High preset
|   |       SettingsApplier.cs                                            # IBootstrapModule (order 50) applying SettingsChanged across Audio, URP render scale, FOV & quality
|   |       SettingsBootstrapModule.cs                                    # IBootstrapModule (order 10) initializing SettingsService from SaveSystem
|   |       SettingsModel.cs                                              # Serializable user settings schema ('snan.settings.v1') with defaults & domain clamping
|   |       SettingsService.cs                                            # ISettingsService managing settings state, clamping, persistence & SettingsChanged broadcasts
|   |       Snan.Settings.asmdef                                          # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Settings
|   +---UI                                                                # UI runtime module: UIManager, ScreenBase, 14 Screen controllers, ThemeSO, ITextRenderer & CanvasModeSwitcher
|   |   |   AssemblyInfo.cs                                               # Exposes Snan.UI internals to Snan.Editor and anchors non-empty .asmdef compilation
|   |   |   BootScreenController.cs                                       # 00_Boot Click-to-Begin UI controller with WebGL mobile browser notice & legal disclaimer
|   |   |   CanvasModeSwitcher.cs                                         # Switches SnanUIRoot between Screen Space Overlay (Flat) and 1.6 m World Space (XR) with lazy-follow HUD
|   |   |   FadeCanvas.cs                                                 # Global full-screen unscaled-time fade overlay used by transitions & VR AssistedDip blink
|   |   |   Gate0SandboxController.cs                                     # 99_Sandbox_Test controller driving Gate-0 Devanagari strings, 1/2/3/4 hotkeys & anchor test readout
|   |   |   InteractionPrompt.cs                                          # HUD prompt bar showing input glyph, localized action label & radial 360 hold fill ring
|   |   |   ITextRenderer.cs                                              # Interface decoupling localized text display between TmpTextRenderer and PrebakedTextRenderer
|   |   |   LocalizedText.cs                                              # Component resolving localization keys via active ITextRenderer & refreshing on LanguageChanged
|   |   |   PrebakedTextRenderer.cs                                       # Gate-0 Fallback B text renderer displaying prebaked PNG sprites from Resources/PrebakedText/
|   |   |   ScreenBase.cs                                                 # Base UI panel class providing calm ease-out CanvasGroup fades (ReduceMotion-aware) & back handling
|   |   |   Snan.UI.asmdef                                                # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.UI
|   |   |   ThemeSO.cs                                                    # Design-system ScriptableObject holding Royal Plum & Gold palette, sprites, icons & fonts
|   |   |   TmpTextRenderer.cs                                            # Primary ITextRenderer driving TextMeshProUGUI with Latin/Devanagari font switching
|   |   |   UIManager.cs                                                  # Top-level IUIService stack coordinator (-300) managing 14 screens, HUD, Mantra, Subtitles, Pause & F1/Esc
|   |   \---Screens                                                       # 14 individual screen controller classes extending ScreenBase
|   |           ClickToBeginScreen.cs                                     # In-shell browser user-gesture entry screen with mobile notice & legal disclaimer
|   |           ControlsHelpScreen.cs                                     # Platform-tabbed controls reference screen (Keyboard & Mouse, Gamepad, Quest 2 Controller)
|   |           CreditsScreen.cs                                          # Scrollable attribution & cultural disclaimer screen loaded from Resources/CREDITS.txt
|   |           DipCountPickerScreen.cs                                   # Odd dip-count selector (3 / 5 / 7) with animated lotus rosette highlight
|   |           HudController.cs                                          # Gameplay HUD displaying active step title/instruction, 3-7 lit/unlit diyas, prompt & quick Menu/Mantra buttons
|   |           LanguageSelectScreen.cs                                   # EN / हिन्दी / मराठी language selector screen with stack-aware Back button
|   |           LoadingScreen.cs                                          # Lotus rosette loading overlay honoring ReduceMotion settings
|   |           MainMenuScreen.cs                                         # Title screen with Flat Mode / VR Mode selector, Begin Snan, Language, Settings, Controls, Credits & Quit
|   |           MantraPanel.cs                                            # 3-tier mantra card (Devanagari / transliteration / meaning) with Recite, Mantra Music toggle & Skip controls
|   |           MobileBlockedScreen.cs                                    # Desktop-browser recommendation screen shown when WebGL detects mobile/tablet UAs
|   |           OutroScreen.cs                                            # Closing reflection screen showing dips taken, 3 swipeable Nashik cultural cards, Replay, Credits & disclaimer
|   |           PauseScreen.cs                                            # Pause overlay with Resume, Settings, Controls, Main Menu & WebGL 'Click to resume' hint
|   |           SettingsScreen.cs                                         # 6-tab settings UI (Audio, Language, Graphics, Controls, Comfort/VR, Accessibility) bound to ISettingsService
|   |           SubtitleBar.cs                                            # Accessibility-sized (S/M/L) narration subtitle bar driven by SubtitleChanged events
|   \---Water                                                             # Water runtime module: WaterZone registry, SubmersionDetector, UnderwaterEffect, FloatingOffering & Splash/Ripple VFX
|           AssemblyInfo.cs                                               # Exposes Snan.Water internals to Snan.Editor and anchors non-empty .asmdef compilation
|           FloatingOffering.cs                                           # Analytic-bobbing & downstream-drifting diya/flower offering with shadowless Perlin-flicker Light
|           FloatingOfferingPool.cs                                       # Zero-allocation object pool for FloatingOffering diyas/flowers during Deepdaan
|           HandWaterInteraction.cs                                       # Tracks VR Left/Right hand entry into WaterZone for ripples, splashes & speed-scaled continuous haptics
|           IWaterSurface.cs                                              # Contract exposing GetHeight, Contains & GetFlow queries for CPU water interactions
|           LensDroplets.cs                                               # Camera-parented emergence droplet quad fading alpha smoothly over 4 s (Flat & VR)
|           RipplePool.cs                                                 # Object pool of 24 animated Snan/Ripple quads spawned by footsteps, hands & splashes
|           Snan.Water.asmdef                                             # Unity assembly definition configuring module DAG references & SNAN_XR defines for Snan.Water
|           SplashVFX.cs                                                  # Object pool dispatching Splash_Small, Splash_Large & Droplets_Head ParticleSystem bursts
|           SubmersionDetector.cs                                         # Tracks camera crossing WaterZone surface with +/-0.02 m hysteresis & publishes SubmergedChanged
|           UnderwaterEffect.cs                                           # Applies teal exponential fog, URP Volume ColorAdjustments/Vignette & bubbles while preserving dawn fog
|           WaterSurfaceBinder.cs                                         # Syncs WaterZone flowDir/speed/wave/tint properties onto a river mesh MaterialPropertyBlock
|           WaterZone.cs                                                  # Trigger volume implementing IWaterSurface with [ExecuteAlways] zero-GC static registry
+---Shaders                                                               # Custom WebGL 2 + Quest URP HLSL shaders, default materials & procedural water maps
|   |   Snan_Droplets.shader                                              # Snan/Droplets: camera-quad emergence droplet refraction overlay shader fading over 4 s
|   |   Snan_Ripple.shader                                                # Snan/Ripple: URP additive/alpha-blended concentric ring shader for stride & hand water ripples
|   |   Snan_UI_Ornament.shader                                           # Snan/UIOrnament: polar-coordinate slowly rotating UI lotus/mandala ornament shader
|   |   Snan_VrComfortVignette.shader                                     # Snan/VrComfortVignette: stereo-instanced URP comfort tunnel vignette driven via MaterialPropertyBlock
|   |   Snan_Water.shader                                                 # Snan/Water: URP HLSL river shader (Cull Off underside, dual normals, vertex depth/foam, zero depth-tex)
|   +---Materials                                                         # Default runtime materials driving the 5 custom Snan shaders + URP Particle material
|   |       Snan_Droplets.mat                                             # Material using Snan/Droplets shader + LensDroplets.png for emergence droplet quad
|   |       Snan_Particle.mat                                             # URP Particles/Unlit material shared by Splash_Small, Splash_Large, Droplets_Head & UnderwaterBubbles
|   |       Snan_Ripple.mat                                               # Material using Snan/Ripple shader + WaterRippleRing.png for pooled water ripples
|   |       Snan_UI_Ornament.mat                                          # Material using Snan/UIOrnament shader for DipCountPickerScreen lotus rosette highlight
|   |       Snan_VrComfortVignette.mat                                    # Material using Snan/VrComfortVignette shader attached to VrComfortVignetteQuad
|   |       Snan_Water.mat                                                # Default teal Snan/Water material used by starter WaterSurface.prefab
|   \---Textures                                                          # Procedural water normal maps, ripple ring & lens droplet textures
|           LensDroplets.png                                              # Procedural 256x256 alpha-masked water droplets texture for emergence camera overlay
|           WaterNormal_A.png                                             # Procedural 256x256 tileable water normal map layer A
|           WaterNormal_B.png                                             # Procedural 256x256 tileable water normal map layer B (scrolled cross-flow)
|           WaterRippleRing.png                                           # Procedural 128x128 concentric water ripple ring alpha texture
+---Tests                                                                 # NUnit EditMode test suite root
|   \---Editor                                                            # 8 EditMode NUnit test files (61 passing tests across Phases 1-10, Snan.Tests.Editor)
|           EventBusTests.cs                                              # 5 EditMode NUnit tests verifying EventBus pub/sub, reentrant safety, Services & ExperienceStateMachine
|           HoldToConfirmTests.cs                                         # 2 EditMode NUnit tests verifying HoldToConfirm tap completion, progress tracking & release reset
|           LocalizationServiceTests.cs                                   # 4 EditMode NUnit tests verifying EN/HI/MR JSON loading, formatting, browser locale & English fallback
|           Phase10NpcAndDeepdaanTests.cs                                 # 9 EditMode NUnit tests verifying SplineFollower, AmbientBather FSM, ProcessionDirector, FloatingOfferingPool & DeepdaanStep
|           Phase4To6SystemsTests.cs                                      # 14 EditMode NUnit tests verifying AudioService, HapticsService, WaterZone, SubmersionDetector, Wading, DipSequence & UIManager
|           Phase7And8SystemsTests.cs                                     # 11 EditMode NUnit tests verifying DipCounter, AtmosphereController, BoundsGuard, ArghyaStep, MantraPlayer & RitualDirector
|           Phase9VrRigTests.cs                                           # 13 EditMode NUnit tests verifying PlatformRigSwitcher exclusivity, 6DoF dips, AssistedDip, HandWaterInteraction & XRRigController
|           SettingsModelTests.cs                                         # 3 EditMode NUnit tests verifying SettingsModel defaults, SaveSystem JSON round-trip & domain clamping
|           Snan.Tests.Editor.asmdef                                      # EditMode test assembly definition (UNITY_INCLUDE_TESTS, NUnit, all 14 active Snan.* modules, SNAN_XR)
\---UI                                                                    # Procedural UI sprites (9-slice frames, motifs), diya HUD icons & empty Themes placeholder folder
    +---Icons                                                             # Lit & unlit procedural earthen diya HUD icon sprites
    |       Icon_Diya_Lit.png                                             # Procedural 64x64 lit earthen diya HUD icon indicating completed dips
    |       Icon_Diya_Unlit.png                                           # Procedural 64x64 unlit earthen diya HUD icon indicating remaining dips
    +---Sprites                                                           # Procedural 9-slice parchment/brass frames, hold ring & lotus/torana UI motifs
    |       Frame_BrassCorners.png                                        # Procedural 128x128 9-sliced warm gold (#EEC48B) corner border frame sprite
    |       Motif_LotusRosette.png                                        # Procedural 128x128 8-petal lotus rosette UI ornament & toggle checkmark sprite
    |       Motif_ToranaArch.png                                          # Procedural 512x96 Indian temple-arch torana header motif sprite
    |       Panel_Parchment.png                                           # Procedural 128x128 9-sliced rounded UI panel/button base sprite
    |       SnanHoldRing.png                                              # Procedural 128x128 radial fill ring sprite for InteractionPrompt hold progress
    \---Themes                                                            # Empty Phase 0 reserved directory (actual SnanDefaultTheme.asset lives in Assets/_Snan/Data/Themes/)
```

---

### 6.3 Remaining `Assets\` Folders (`CompositionLayers`, Legacy `Imported_GodaAarti`, `refrence images`, `Scenes`, `Settings`, `TextMesh Pro`, `TutorialInfo`, `XR`, `XRI`)

```text
=== tree /f /a Assets\CompositionLayers ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\COMPOSITIONLAYERS          # Unity OpenXR Composition Layers package settings root
\---UserSettings                                                          # OpenXR Composition Layers local editor & runtime configuration
    |   CompositionLayersPreferences.asset                                # Editor preferences for Unity OpenXR Composition Layers package
    \---Resources                                                         # Runtime Resources folder for OpenXR Composition Layers settings asset
            CompositionLayersRuntimeSettings.asset                        # Runtime settings for Unity OpenXR Composition Layers package

=== tree /f /a Assets\Imported_GodaAarti ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\IMPORTED_GODAAARTI         # Legacy third-party GodaAarti reference & asset packs (unused by _Snan runtime builds)
|   BAHGAVA .blend                                                        # Legacy Blender saffron flag asset inside Imported_GodaAarti (unused by _Snan)
|   New Terrain 1.asset                                                   # Legacy Unity TerrainData asset ('New Terrain 1') inside Imported_GodaAarti (unused by _Snan)
|   New Terrain.asset                                                     # Legacy Unity TerrainData asset ('New Terrain') inside Imported_GodaAarti (unused by _Snan)
+---AllSkyFree                                                            # Third-party AllSkyFree skybox pack (textures, materials & 5 sample scenes, unused at runtime)
|   |   _AllSkyFree_Documentation.pdf                                     # Third-party AllSkyFree asset pack PDF manual
|   +---Cartoon Base BlueSky                                              # AllSkyFree 'Cartoon Base BlueSky' skybox materials, lighting & cubemap textures
|   |       Day_BlueSky_Nothing Equirect.mat                              # AllSkyFree third-party skybox material (Day_BlueSky_Nothing Equirect)
|   |       Day_BlueSky_Nothing.mat                                       # AllSkyFree third-party skybox material (Day_BlueSky_Nothing)
|   |       Sky_Day_BlueSky_Equirect.png                                  # AllSkyFree skybox cubemap/equirectangular texture (Sky_Day_BlueSky_Equirect.png)
|   |       Sky_Day_BlueSky_Nothing_Cam_2_Left+X.png                      # AllSkyFree skybox cubemap/equirectangular texture (Sky_Day_BlueSky_Nothing_Cam_2_Left+X.png)
|   |       Sky_Day_BlueSky_Nothing_Cam_4_Up+Y.png                        # AllSkyFree skybox cubemap/equirectangular texture (Sky_Day_BlueSky_Nothing_Cam_4_Up+Y.png)
|   |       Sky_Day_BlueSky_Nothing_Cam_5_Down-Y.png                      # AllSkyFree skybox cubemap/equirectangular texture (Sky_Day_BlueSky_Nothing_Cam_5_Down-Y.png)
|   +---Cartoon Base NightSky                                             # AllSkyFree 'Cartoon Base NightSky' skybox materials, lighting & cubemap textures
|   |       Cartoon Base NightSky Equirect.png                            # AllSkyFree skybox cubemap/equirectangular texture (Cartoon Base NightSky Equirect.png)
|   |       Cartoon Base NightSky.unity                                   # AllSkyFree sample skybox showcase scene (Cartoon Base NightSky.unity, unused at runtime)
|   |       Cartoon Base NightSky_Cam_0_Front+Z.png                       # AllSkyFree skybox cubemap/equirectangular texture (Cartoon Base NightSky_Cam_0_Front+Z.png)
|   |       Cartoon Base NightSky_Cam_1_Back-Z.png                        # AllSkyFree skybox cubemap/equirectangular texture (Cartoon Base NightSky_Cam_1_Back-Z.png)
|   |       Cartoon Base NightSky_Cam_5_Down-Y.png                        # AllSkyFree skybox cubemap/equirectangular texture (Cartoon Base NightSky_Cam_5_Down-Y.png)
|   +---Cold Night                                                        # AllSkyFree 'Cold Night' skybox materials, lighting & cubemap textures
|   |       Cold Night Equirect.png                                       # AllSkyFree skybox cubemap/equirectangular texture (Cold Night Equirect.png)
|   |       Cold Night.unity                                              # AllSkyFree sample skybox showcase scene (Cold Night.unity, unused at runtime)
|   |       Cold Night__Cam_0_Front+Z.png                                 # AllSkyFree skybox cubemap/equirectangular texture (Cold Night__Cam_0_Front+Z.png)
|   |       Cold Night__Cam_1_Back-Z.png                                  # AllSkyFree skybox cubemap/equirectangular texture (Cold Night__Cam_1_Back-Z.png)
|   |       Cold Night__Cam_2_Left+X.png                                  # AllSkyFree skybox cubemap/equirectangular texture (Cold Night__Cam_2_Left+X.png)
|   |       Cold Night__Cam_3_Right-X.png                                 # AllSkyFree skybox cubemap/equirectangular texture (Cold Night__Cam_3_Right-X.png)
|   +---Cold Sunset                                                       # AllSkyFree 'Cold Sunset' skybox materials, lighting & cubemap textures
|   |       Cold Sunset Equirect.mat                                      # AllSkyFree third-party skybox material (Cold Sunset Equirect)
|   |       Cold Sunset Equirect.png                                      # AllSkyFree skybox cubemap/equirectangular texture (Cold Sunset Equirect.png)
|   |       Cold Sunset.mat                                               # AllSkyFree third-party skybox material (Cold Sunset)
|   |       Cold SunsetSettings.lighting                                  # AllSkyFree sample scene LightingSettings asset (Cold SunsetSettings.lighting)
|   |       Cold Sunset__Cam_0_Front+Z.png                                # AllSkyFree skybox cubemap/equirectangular texture (Cold Sunset__Cam_0_Front+Z.png)
|   |       Cold Sunset__Cam_1_Back-Z.png                                 # AllSkyFree skybox cubemap/equirectangular texture (Cold Sunset__Cam_1_Back-Z.png)
|   |       Cold Sunset__Cam_2_Left+X.png                                 # AllSkyFree skybox cubemap/equirectangular texture (Cold Sunset__Cam_2_Left+X.png)
|   |       Cold Sunset__Cam_4_Up+Y.png                                   # AllSkyFree skybox cubemap/equirectangular texture (Cold Sunset__Cam_4_Up+Y.png)
|   +---Deep Dusk                                                         # AllSkyFree 'Deep Dusk' skybox materials, lighting & cubemap textures
|   |       Deep Dusk Equirect.png                                        # AllSkyFree skybox cubemap/equirectangular texture (Deep Dusk Equirect.png)
|   |       Deep Dusk.mat                                                 # AllSkyFree third-party skybox material (Deep Dusk)
|   |       Deep Dusk.unity                                               # AllSkyFree sample skybox showcase scene (Deep Dusk.unity, unused at runtime)
|   |       Deep DuskSettings.lighting                                    # AllSkyFree sample scene LightingSettings asset (Deep DuskSettings.lighting)
|   |       Deep Dusk__Cam_0_Front+Z.png                                  # AllSkyFree skybox cubemap/equirectangular texture (Deep Dusk__Cam_0_Front+Z.png)
|   |       Deep Dusk__Cam_2_Left+X.png                                   # AllSkyFree skybox cubemap/equirectangular texture (Deep Dusk__Cam_2_Left+X.png)
|   |       Deep Dusk__Cam_4_Up+Y.png                                     # AllSkyFree skybox cubemap/equirectangular texture (Deep Dusk__Cam_4_Up+Y.png)
|   +---Epic_BlueSunset                                                   # AllSkyFree 'Epic_BlueSunset' skybox materials, lighting & cubemap textures
|   |       Epic_BlueSunset Equirect.mat                                  # AllSkyFree third-party skybox material (Epic_BlueSunset Equirect)
|   |       Epic_BlueSunset_Cam_0_Front+Z.png                             # AllSkyFree skybox cubemap/equirectangular texture (Epic_BlueSunset_Cam_0_Front+Z.png)
|   |       Epic_BlueSunset_Cam_4_Up+Y.png                                # AllSkyFree skybox cubemap/equirectangular texture (Epic_BlueSunset_Cam_4_Up+Y.png)
|   |       Epic_BlueSunset_Cam_5_Down-Y.png                              # AllSkyFree skybox cubemap/equirectangular texture (Epic_BlueSunset_Cam_5_Down-Y.png)
|   |       Epic_BlueSunset_EquiRect_flat.png                             # AllSkyFree skybox cubemap/equirectangular texture (Epic_BlueSunset_EquiRect_flat.png)
|   +---Epic_GloriousPink                                                 # AllSkyFree 'Epic_GloriousPink' skybox materials, lighting & cubemap textures
|   |       Epic_GloriousPink.mat                                         # AllSkyFree third-party skybox material (Epic_GloriousPink)
|   |       Epic_GloriousPink.unity                                       # AllSkyFree sample skybox showcase scene (Epic_GloriousPink.unity, unused at runtime)
|   |       Epic_GloriousPinkSettings.lighting                            # AllSkyFree sample scene LightingSettings asset (Epic_GloriousPinkSettings.lighting)
|   |       Epic_GloriousPink_Cam_0_Front+Z.png                           # AllSkyFree skybox cubemap/equirectangular texture (Epic_GloriousPink_Cam_0_Front+Z.png)
|   |       Epic_GloriousPink_Cam_3_Right-X.png                           # AllSkyFree skybox cubemap/equirectangular texture (Epic_GloriousPink_Cam_3_Right-X.png)
|   |       Epic_GloriousPink_Cam_4_Up+Y.png                              # AllSkyFree skybox cubemap/equirectangular texture (Epic_GloriousPink_Cam_4_Up+Y.png)
|   |       Epic_GloriousPink_Cam_5_Down-Y.png                            # AllSkyFree skybox cubemap/equirectangular texture (Epic_GloriousPink_Cam_5_Down-Y.png)
|   +---Overcast Low                                                      # AllSkyFree 'Overcast Low' skybox materials, lighting & cubemap textures
|   |       AllSky_Overcast4_Low.mat                                      # AllSkyFree third-party skybox material (AllSky_Overcast4_Low)
|   |       AllSky_Overcast4_Low.png                                      # AllSkyFree skybox cubemap/equirectangular texture (AllSky_Overcast4_Low.png)
|   |       AllSky_Overcast4_Low.unity                                    # AllSkyFree sample skybox showcase scene (AllSky_Overcast4_Low.unity, unused at runtime)
|   |       AllSky_Overcast4_LowSettings.lighting                         # AllSkyFree sample scene LightingSettings asset (AllSky_Overcast4_LowSettings.lighting)
|   +---Space_AnotherPlanet                                               # AllSkyFree 'Space_AnotherPlanet' skybox materials, lighting & cubemap textures
|   |       AllSky_Space_AnotherPlanet.mat                                # AllSkyFree third-party skybox material (AllSky_Space_AnotherPlanet)
|   |       AllSky_Space_AnotherPlanetSettings.lighting                   # AllSkyFree sample scene LightingSettings asset (AllSky_Space_AnotherPlanetSettings.lighting)
|   |       AllSky_Space_AnotherPlanet_Cam_0_Front+Z.png                  # AllSkyFree skybox cubemap/equirectangular texture (AllSky_Space_AnotherPlanet_Cam_0_Front+Z.png)
|   |       AllSky_Space_AnotherPlanet_Cam_4_Up+Y.png                     # AllSkyFree skybox cubemap/equirectangular texture (AllSky_Space_AnotherPlanet_Cam_4_Up+Y.png)
|   |       AllSky_Space_AnotherPlanet_Cam_5_Down-Y.png                   # AllSkyFree skybox cubemap/equirectangular texture (AllSky_Space_AnotherPlanet_Cam_5_Down-Y.png)
|   \---_AllSkyFreeDemoEnvironment                                        # Shared demo rock/tree/flag environment prefab & meshes for AllSkyFree sample scenes
|       |   AllSkyFreeDemoEnvironment.prefab                              # AllSkyFree sample foreground terrain/prop showcase prefab
|       |   AllSky_DemoEnvironment02.fbx                                  # AllSkyFree demo environment rock/ground FBX mesh
|       |   AllSky_DemoEnvironment_Light.fbx                              # AllSkyFree demo environment spotlight pole FBX mesh
|       \---Materials                                                     # Materials for AllSkyFree shared demo environment prefab
|               AllSkyDemoEnv_FlagGreen.mat                               # AllSkyFree third-party skybox material (AllSkyDemoEnv_FlagGreen)
|               AllSkyDemoEnv_LightIllum.mat                              # AllSkyFree third-party skybox material (AllSkyDemoEnv_LightIllum)
|               AllSkyDemoEnv_LightMetal.mat                              # AllSkyFree third-party skybox material (AllSkyDemoEnv_LightMetal)
|               AllSkyDemoEnv_Rock.mat                                    # AllSkyFree third-party skybox material (AllSkyDemoEnv_Rock)
|               AllSkyDemoEnv_TreeTrunk.mat                               # AllSkyFree third-party skybox material (AllSkyDemoEnv_TreeTrunk)
|               TreeTrunk.mat                                             # AllSkyFree third-party skybox material (TreeTrunk)
+---Audio                                                                 # Legacy reference MP3 clips inside Imported_GodaAarti (unused by _Snan)
|       Ramayana.mp3                                                      # Legacy reference audio clip inside Imported_GodaAarti (unused by _Snan)
|       river-stream-moderate-flow-2-24370.mp3                            # Legacy reference river MP3 inside Imported_GodaAarti (unused by _Snan)
|       shallow-river-28466.mp3                                           # Legacy reference shallow river MP3 inside Imported_GodaAarti (unused by _Snan)
+---Buildings                                                             # Third-party Russian apartment building pack inside Imported_GodaAarti (unused by _Snan)
|   |   Home2_LODGroup.fbx                                                # Legacy building LODGroup FBX inside Imported_GodaAarti (unused by _Snan)
|   \---russian_buildings                                                 # Third-party Russian multi-storey building meshes, LODs, materials & demo scene
|       +---materials                                                     # Legacy Russian building URP/Standard materials
|       |       rus_build_01.mat                                          # Third-party Russian building material (rus_build_01, unused by _Snan)
|       |       rus_build_07.mat                                          # Third-party Russian building material (rus_build_07, unused by _Snan)
|       |       rus_build_08.mat                                          # Third-party Russian building material (rus_build_08, unused by _Snan)
|       |       rus_build_09.mat                                          # Third-party Russian building material (rus_build_09, unused by _Snan)
|       |       rus_build_10.mat                                          # Third-party Russian building material (rus_build_10, unused by _Snan)
|       |       rus_build_11.mat                                          # Third-party Russian building material (rus_build_11, unused by _Snan)
|       |       rus_build_12.mat                                          # Third-party Russian building material (rus_build_12, unused by _Snan)
|       |       rus_build_13.mat                                          # Third-party Russian building material (rus_build_13, unused by _Snan)
|       |       rus_build_14.mat                                          # Third-party Russian building material (rus_build_14, unused by _Snan)
|       |       rus_build_16.mat                                          # Third-party Russian building material (rus_build_16, unused by _Snan)
|       |       rus_build_17.mat                                          # Third-party Russian building material (rus_build_17, unused by _Snan)
|       +---meshes                                                        # Legacy Russian building .obj mesh categories
|       |   +---buildings                                                 # High-detail Russian building .obj meshes
|       |   |       rus_build_2et_01.obj                                  # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_01.obj, unused by _Snan)
|       |   |       rus_build_2et_01a.obj                                 # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_01a.obj, unused by _Snan)
|       |   |       rus_build_2et_01b.obj                                 # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_01b.obj, unused by _Snan)
|       |   |       rus_build_4et_01.obj                                  # Third-party Russian building .obj mesh/LOD asset (rus_build_4et_01.obj, unused by _Snan)
|       |   |       rus_build_5et_01.obj                                  # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_01.obj, unused by _Snan)
|       |   |       rus_build_5et_02.obj                                  # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_02.obj, unused by _Snan)
|       |   |       rus_build_5et_03.obj                                  # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_03.obj, unused by _Snan)
|       |   |       rus_build_5et_05.obj                                  # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_05.obj, unused by _Snan)
|       |   |       rus_build_9et_01.obj                                  # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_01.obj, unused by _Snan)
|       |   |       rus_build_9et_03.obj                                  # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_03.obj, unused by _Snan)
|       |   +---buildings_col                                             # Russian building roof collision .obj mesh
|       |   |       rus_build_2et_roof_col.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_roof_col.obj, unused by _Snan)
|       |   +---buildings_low                                             # Russian building LOD1/LOD2 .obj meshes
|       |   |       rus_build_2et_01b_LOD1.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_01b_LOD1.obj, unused by _Snan)
|       |   |       rus_build_2et_01b_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_01b_LOD2.obj, unused by _Snan)
|       |   |       rus_build_2et_01c_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_01c_LOD2.obj, unused by _Snan)
|       |   |       rus_build_2et_01_LOD1.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_01_LOD1.obj, unused by _Snan)
|       |   |       rus_build_2et_01_LOD2.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_2et_01_LOD2.obj, unused by _Snan)
|       |   |       rus_build_4et_01a_LOD1.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_4et_01a_LOD1.obj, unused by _Snan)
|       |   |       rus_build_4et_01_LOD1.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_4et_01_LOD1.obj, unused by _Snan)
|       |   |       rus_build_5et_01a_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_01a_LOD2.obj, unused by _Snan)
|       |   |       rus_build_5et_01_LOD1.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_01_LOD1.obj, unused by _Snan)
|       |   |       rus_build_5et_01_LOD2.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_01_LOD2.obj, unused by _Snan)
|       |   |       rus_build_5et_02a_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_02a_LOD2.obj, unused by _Snan)
|       |   |       rus_build_5et_03b_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_03b_LOD2.obj, unused by _Snan)
|       |   |       rus_build_5et_03c_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_03c_LOD2.obj, unused by _Snan)
|       |   |       rus_build_5et_03f_LOD1.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_03f_LOD1.obj, unused by _Snan)
|       |   |       rus_build_5et_03f_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_03f_LOD2.obj, unused by _Snan)
|       |   |       rus_build_5et_03_LOD2.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_03_LOD2.obj, unused by _Snan)
|       |   |       rus_build_5et_04_LOD1.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_04_LOD1.obj, unused by _Snan)
|       |   |       rus_build_5et_05_LOD1.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_5et_05_LOD1.obj, unused by _Snan)
|       |   |       rus_build_9et_01a_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_01a_LOD2.obj, unused by _Snan)
|       |   |       rus_build_9et_01_LOD2.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_01_LOD2.obj, unused by _Snan)
|       |   |       rus_build_9et_02a_LOD1.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_02a_LOD1.obj, unused by _Snan)
|       |   |       rus_build_9et_02b_LOD1.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_02b_LOD1.obj, unused by _Snan)
|       |   |       rus_build_9et_02b_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_02b_LOD2.obj, unused by _Snan)
|       |   |       rus_build_9et_02_LOD1.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_02_LOD1.obj, unused by _Snan)
|       |   |       rus_build_9et_03a_LOD1.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_03a_LOD1.obj, unused by _Snan)
|       |   |       rus_build_9et_03a_LOD2.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_03a_LOD2.obj, unused by _Snan)
|       |   |       rus_build_9et_03b_LOD1.obj                            # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_03b_LOD1.obj, unused by _Snan)
|       |   |       rus_build_9et_03_LOD1.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_9et_03_LOD1.obj, unused by _Snan)
|       |   \---decorations                                               # Russian building rooftop decoration .obj meshes
|       |           rus_build_dec_roof_01.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_dec_roof_01.obj, unused by _Snan)
|       |           rus_build_dec_roof_03.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_dec_roof_03.obj, unused by _Snan)
|       |           rus_build_dec_roof_05.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_dec_roof_05.obj, unused by _Snan)
|       |           rus_build_dec_roof_06.obj                             # Third-party Russian building .obj mesh/LOD asset (rus_build_dec_roof_06.obj, unused by _Snan)
|       +---prefabs                                                       # Empty prefab folder hierarchy inside third-party russian_buildings pack
|       |   \---buildings                                                 # Empty buildings prefab subfolder inside third-party russian_buildings pack
|       +---scenes                                                        # Showcase demo scene folder inside third-party russian_buildings pack
|       |       betontexture.jpg                                          # Legacy concrete ground texture for Russian buildings demo_scene.unity
|       |       demo_scene.unity                                          # Third-party Russian buildings pack showcase scene (30 roots, not in BuildSettings)
|       \---textures                                                      # Facade & detail texture maps belonging to russian_buildings
|               rus_build_01_h.png                                        # Third-party Russian building facade/detail texture (rus_build_01_h.png, unused by _Snan)
|               rus_build_03.png                                          # Third-party Russian building facade/detail texture (rus_build_03.png, unused by _Snan)
|               rus_build_04.png                                          # Third-party Russian building facade/detail texture (rus_build_04.png, unused by _Snan)
|               rus_build_05.png                                          # Third-party Russian building facade/detail texture (rus_build_05.png, unused by _Snan)
|               rus_build_08_h.png                                        # Third-party Russian building facade/detail texture (rus_build_08_h.png, unused by _Snan)
|               rus_build_08_s.png                                        # Third-party Russian building facade/detail texture (rus_build_08_s.png, unused by _Snan)
|               rus_build_09.png                                          # Third-party Russian building facade/detail texture (rus_build_09.png, unused by _Snan)
|               rus_build_10.png                                          # Third-party Russian building facade/detail texture (rus_build_10.png, unused by _Snan)
|               rus_build_11_n.png                                        # Third-party Russian building facade/detail texture (rus_build_11_n.png, unused by _Snan)
|               rus_build_11_s.png                                        # Third-party Russian building facade/detail texture (rus_build_11_s.png, unused by _Snan)
|               rus_build_12.png                                          # Third-party Russian building facade/detail texture (rus_build_12.png, unused by _Snan)
|               rus_build_13.png                                          # Third-party Russian building facade/detail texture (rus_build_13.png, unused by _Snan)
|               rus_build_14.png                                          # Third-party Russian building facade/detail texture (rus_build_14.png, unused by _Snan)
|               rus_build_15_n.png                                        # Third-party Russian building facade/detail texture (rus_build_15_n.png, unused by _Snan)
|               rus_build_15_s.png                                        # Third-party Russian building facade/detail texture (rus_build_15_s.png, unused by _Snan)
|               rus_build_16.png                                          # Third-party Russian building facade/detail texture (rus_build_16.png, unused by _Snan)
|               rus_build_dec_01.png                                      # Third-party Russian building facade/detail texture (rus_build_dec_01.png, unused by _Snan)
|               rus_build_LOD_01_s.png                                    # Third-party Russian building facade/detail texture (rus_build_LOD_01_s.png, unused by _Snan)
|               rus_build_LOD_02_s.png                                    # Third-party Russian building facade/detail texture (rus_build_LOD_02_s.png, unused by _Snan)
|               rus_build_LOD_03.png                                      # Third-party Russian building facade/detail texture (rus_build_LOD_03.png, unused by _Snan)
+---fencing                                                               # Legacy metal gate FBX, textures & materials inside Imported_GodaAarti
|   |   Metal_gate.fbx                                                    # Legacy metal gate FBX inside Imported_GodaAarti (unused by _Snan)
|   |   Metal_gate_standardSurface1_BaseColor.png                         # BaseColor texture for legacy Metal_gate.fbx
|   |   Metal_gate_standardSurface1_Normal.png                            # Normal map texture for legacy Metal_gate.fbx
|   \---Materials                                                         # Legacy materials for Imported_GodaAarti Metal_gate.fbx
|           fence_color.mat                                               # Legacy Imported_GodaAarti asset material (fence_color, unused by _Snan)
|           fence_metalness.mat                                           # Legacy Imported_GodaAarti asset material (fence_metalness, unused by _Snan)
+---Models                                                                # Legacy prototype FBX/blend props & abhi-pandit priest avatar inside Imported_GodaAarti
|   |   bridge.fbx                                                        # Legacy Imported_GodaAarti 3D source/mesh asset (bridge.fbx, unused by _Snan)
|   |   centerTable_lo.fbx                                                # Legacy Imported_GodaAarti 3D source/mesh asset (centerTable_lo.fbx, unused by _Snan)
|   |   divliBig.fbx                                                      # Legacy Imported_GodaAarti 3D source/mesh asset (divliBig.fbx, unused by _Snan)
|   |   FabConvert.com_AartiThali.fbx                                     # Legacy Imported_GodaAarti 3D source/mesh asset (FabConvert.com_AartiThali.fbx, unused by _Snan)
|   |   GM-Beam.fbx                                                       # Legacy Imported_GodaAarti 3D source/mesh asset (GM-Beam.fbx, unused by _Snan)
|   |   GM-Stairs.fbx                                                     # Legacy Imported_GodaAarti 3D source/mesh asset (GM-Stairs.fbx, unused by _Snan)
|   |   Shiva.fbx                                                         # Legacy Imported_GodaAarti 3D source/mesh asset (Shiva.fbx, unused by _Snan)
|   |   square.blend                                                      # Legacy Imported_GodaAarti 3D source/mesh asset (square.blend, unused by _Snan)
|   |   steps.fbx                                                         # Legacy Imported_GodaAarti 3D source/mesh asset (steps.fbx, unused by _Snan)
|   |   table_b.fbx                                                       # Legacy Imported_GodaAarti 3D source/mesh asset (table_b.fbx, unused by _Snan)
|   |   Temple_at_Sunset_0801085509_texture.fbx                           # Legacy Imported_GodaAarti 3D source/mesh asset (Temple_at_Sunset_0801085509_texture.fbx, unused by _Snan)
|   |   upperstair.blend                                                  # Legacy Imported_GodaAarti 3D source/mesh asset (upperstair.blend, unused by _Snan)
|   \---abhi-pandit                                                       # Legacy priest character FBX, materials & textures inside Imported_GodaAarti
|       +---Materials                                                     # Legacy priest character (abhi-pandit) materials inside Imported_GodaAarti (unused by _Snan)
|       |       AvatarBodyMale_Color_1K.mat                               # Legacy priest character (abhi-pandit) material inside Imported_GodaAarti (AvatarBodyMale_Color_1K)
|       |       AvatarBodyMale_Normal1_1K.mat                             # Legacy priest character (abhi-pandit) material inside Imported_GodaAarti (AvatarBodyMale_Normal1_1K)
|       |       AvatarHeadMale_Normal1_1K.mat                             # Legacy priest character (abhi-pandit) material inside Imported_GodaAarti (AvatarHeadMale_Normal1_1K)
|       |       AvatarTeeth_Color_1K.mat                                  # Legacy priest character (abhi-pandit) material inside Imported_GodaAarti (AvatarTeeth_Color_1K)
|       |       dhoti_Tandzut_Normal_1K.mat                               # Legacy priest character (abhi-pandit) material inside Imported_GodaAarti (dhoti_Tandzut_Normal_1K)
|       |       sandals_Parz_Color_1K.mat                                 # Legacy priest character (abhi-pandit) material inside Imported_GodaAarti (sandals_Parz_Color_1K)
|       |       sandals_Parz_Normal_1K.mat                                # Legacy priest character (abhi-pandit) material inside Imported_GodaAarti (sandals_Parz_Normal_1K)
|       +---source                                                        # Source model container for legacy abhi-pandit priest avatar
|       |   \---avatar                                                    # Outer avatar directory inside abhi-pandit source folder
|       |       \---avatar                                                # Inner avatar directory containing abhi-pandit model.fbx
|       |               model.fbx                                         # Legacy third-party priest character (abhi-pandit) FBX inside Imported_GodaAarti
|       \---textures                                                      # Character texture maps belonging to legacy abhi-pandit avatar
|               AvatarEyes_Color_512.jpeg                                 # Legacy priest character (abhi-pandit) texture map inside Imported_GodaAarti (AvatarEyes_Color_512.jpeg)
|               AvatarEyes_Normal_512.jpeg                                # Legacy priest character (abhi-pandit) texture map inside Imported_GodaAarti (AvatarEyes_Normal_512.jpeg)
|               AvatarHeadMale_Color_1K.jpeg                              # Legacy priest character (abhi-pandit) texture map inside Imported_GodaAarti (AvatarHeadMale_Color_1K.jpeg)
|               AvatarRightCornea_Color_512.jpeg                          # Legacy priest character (abhi-pandit) texture map inside Imported_GodaAarti (AvatarRightCornea_Color_512.jpeg)
|               dhoti_Tandzut_Color_1K.jpeg                               # Legacy priest character (abhi-pandit) texture map inside Imported_GodaAarti (dhoti_Tandzut_Color_1K.jpeg)
|               dhoti_Tandzut_Normal_1K.jpeg                              # Legacy priest character (abhi-pandit) texture map inside Imported_GodaAarti (dhoti_Tandzut_Normal_1K.jpeg)
|               HairCard1_Normal_1K.jpeg                                  # Legacy priest character (abhi-pandit) texture map inside Imported_GodaAarti (HairCard1_Normal_1K.jpeg)
|               sandals_Parz_Color_1K.jpeg                                # Legacy priest character (abhi-pandit) texture map inside Imported_GodaAarti (sandals_Parz_Color_1K.jpeg)
+---sideitems                                                             # Legacy ghat cart, flower, woven basket & copper glass props inside Imported_GodaAarti
|   |   CART_DIF.png                                                      # Legacy Imported_GodaAarti texture asset (CART_DIF.png, unused by _Snan)
|   |   CLOTH_DIFF.png                                                    # Legacy Imported_GodaAarti texture asset (CLOTH_DIFF.png, unused by _Snan)
|   |   flowers.blend                                                     # Legacy Imported_GodaAarti 3D source/mesh asset (flowers.blend, unused by _Snan)
|   |   flo_diffuse_red.jpeg                                              # Legacy Imported_GodaAarti texture asset (flo_diffuse_red.jpeg, unused by _Snan)
|   |   Melon Cart.fbx                                                    # Legacy Imported_GodaAarti 3D source/mesh asset (Melon Cart.fbx, unused by _Snan)
|   |   MELON_DIF.png                                                     # Legacy Imported_GodaAarti texture asset (MELON_DIF.png, unused by _Snan)
|   +---baslet                                                            # Legacy woven basket FBX & reed textures (spelled 'baslet' in imported pack)
|   |       Basket.fbx                                                    # Legacy Imported_GodaAarti 3D source/mesh asset (Basket.fbx, unused by _Snan)
|   |       Brown_Basket_Weave_Pattern_normal.jpg                         # Legacy Imported_GodaAarti texture asset (Brown_Basket_Weave_Pattern_normal.jpg, unused by _Snan)
|   |       weaving_reed_06_color.jpg                                     # Legacy Imported_GodaAarti texture asset (weaving_reed_06_color.jpg, unused by _Snan)
|   +---copperglass                                                       # Legacy copper glass glTF-embedded textures
|   |       gltf_embedded_0.jpeg                                          # Legacy Imported_GodaAarti texture asset (gltf_embedded_0.jpeg, unused by _Snan)
|   |       gltf_embedded_1@channels=B.jpeg                               # Legacy Imported_GodaAarti texture asset (gltf_embedded_1@channels=B.jpeg, unused by _Snan)
|   |       gltf_embedded_2.jpeg                                          # Legacy Imported_GodaAarti texture asset (gltf_embedded_2.jpeg, unused by _Snan)
|   \---Materials                                                         # Legacy flower materials inside Imported_GodaAarti/sideitems
|           flo_diffuse_magnetta.mat                                      # Legacy Imported_GodaAarti asset material (flo_diffuse_magnetta, unused by _Snan)
|           flo_diffuse_yellow 2.mat                                      # Legacy Imported_GodaAarti asset material (flo_diffuse_yellow 2, unused by _Snan)
+---Water                                                                 # Legacy prototype water plane FBX & material inside Imported_GodaAarti (unused by _Snan)
|   |   WaterPlane.fbx                                                    # Legacy prototype water plane FBX inside Imported_GodaAarti (unused by _Snan)
|   |   __Water_Deep_1.jpg                                                # Legacy prototype water texture inside Imported_GodaAarti
|   \---Materials                                                         # Legacy water plane material inside Imported_GodaAarti/Water
|           __Water_Deep_1.mat                                            # Legacy Imported_GodaAarti asset material (__Water_Deep_1, unused by _Snan)
\---_Scenes                                                               # Legacy GodaAarti prototype AartiScene.unity & baked reflection probe
    |   AartiScene.unity                                                  # Legacy third-party GodaAarti prototype scene (46 roots, not in BuildSettings)
    \---AartiScene                                                        # Baked HDR reflection probe folder for legacy AartiScene.unity
            ReflectionProbe-1.exr                                         # Baked HDR reflection cubemap for legacy AartiScene.unity

=== tree /f /a Assets\refrence images ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\REFRENCE IMAGES            # Reference Ramkund photos plus 2 stray Windows binary files flagged for Phase 11 cleanup
    1-ramkund-nashik-maharashtra-attr-hero.jpg                            # Real-world Ramkund Nashik reference photograph
    ChatGPT Installer.exe                                                 # Stray desktop installer binary inside Assets/refrence images/ (flagged for Phase 11 removal)
    images (1).jpg                                                        # Real-world Ramkund / Godavari Ghat reference photograph
    images.jpg                                                            # Real-world Panchavati / Ramkund reference photograph
    Microsoft.Services.Store.winmd                                        # Stray Windows Store metadata binary inside Assets/refrence images/ (flagged for Phase 11 removal)
    tools.png                                                             # Reference screenshot/diagram saved during early prototyping

=== tree /f /a Assets\Scenes ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\SCENES                     # Default Unity 6 URP template scenes folder (SampleScene.unity, not in BuildSettings)
    SampleScene.unity                                                     # Default Unity 6 URP blank template scene (3 roots, not in BuildSettings)

=== tree /f /a Assets\Settings ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\SETTINGS                   # Default Unity 6 URP template pipeline, renderer & volume assets (pre-Phase 11 Snan_WebGL_URP/Snan_Quest_URP)
    DefaultVolumeProfile.asset                                            # Unity URP template default global Volume post-processing profile
    Mobile_Renderer.asset                                                 # Unity URP template Mobile Universal Renderer asset (used until Snan_Quest_Renderer is created)
    Mobile_RPAsset.asset                                                  # Unity URP template Mobile Render Pipeline asset (currently bound to Mobile quality tier)
    PC_Renderer.asset                                                     # Unity URP template PC Universal Renderer asset (used until Snan_WebGL_Renderer is created)
    PC_RPAsset.asset                                                      # Unity URP template PC Render Pipeline asset (currently bound to PC quality tier)
    SampleSceneProfile.asset                                              # Volume profile referenced by template SampleScene.unity
    UniversalRenderPipelineGlobalSettings.asset                           # Global URP graphics, shader stripping & default render pipeline settings asset

=== tree /f /a Assets\TextMesh Pro ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\TEXTMESH PRO               # Imported TMP Essential Resources (default LiberationSans font, TMP Settings, style sheet & shaders)
+---Fonts                                                                 # TMP bundled default LiberationSans TrueType font & SIL OFL license
|       LiberationSans - OFL.txt                                          # SIL Open Font License 1.1 text for TMP default LiberationSans font
|       LiberationSans.ttf                                                # TMP bundled default Latin TrueType font
+---Resources                                                             # Bundled TMP Settings.asset (with Devanagari/Latin fallbacks), line-breaking rules & style sheets
|   |   LineBreaking Following Characters.txt                             # TMP CJK/punctuation line-breaking rules (following characters)
|   |   LineBreaking Leading Characters.txt                               # TMP CJK/punctuation line-breaking rules (leading characters)
|   |   TMP Settings.asset                                                # Global TextMeshPro settings (configured with NotoSansDevanagari & NotoSans fallback assets)
|   +---Fonts & Materials                                                 # Default TMP LiberationSans SDF asset & drop-shadow/outline material presets
|   |       LiberationSans SDF - Drop Shadow.mat                          # TMP LiberationSans SDF drop-shadow preset material
|   |       LiberationSans SDF - Fallback.asset                           # TMP default LiberationSans fallback SDF font asset
|   |       LiberationSans SDF - Outline.mat                              # TMP LiberationSans SDF outline preset material
|   |       LiberationSans SDF.asset                                      # TMP default LiberationSans SDF font asset
|   \---Style Sheets                                                      # Default TextMeshPro rich-text style sheet asset
|           Default Style Sheet.asset                                     # TMP default rich-text style sheet asset
\---Shaders                                                               # Bundled TextMeshPro SDF/Bitmap URP shaders & HLSL/CGINC shader includes
        SDFFunctions.hlsl                                                 # Bundled TextMeshPro shader include file (SDFFunctions.hlsl)
        TMPro.cginc                                                       # Bundled TextMeshPro shader include file (TMPro.cginc)
        TMPro_Mobile.cginc                                                # Bundled TextMeshPro shader include file (TMPro_Mobile.cginc)
        TMPro_Properties.cginc                                            # Bundled TextMeshPro shader include file (TMPro_Properties.cginc)
        TMPro_Surface.cginc                                               # Bundled TextMeshPro shader include file (TMPro_Surface.cginc)
        TMP_Bitmap-Custom-Atlas.shader                                    # Bundled TextMeshPro SDF/Bitmap shader (TMP_Bitmap-Custom-Atlas.shader)
        TMP_Bitmap-Mobile.shader                                          # Bundled TextMeshPro SDF/Bitmap shader (TMP_Bitmap-Mobile.shader)
        TMP_Bitmap.shader                                                 # Bundled TextMeshPro SDF/Bitmap shader (TMP_Bitmap.shader)
        TMP_SDF Overlay.shader                                            # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF Overlay.shader)
        TMP_SDF SSD.shader                                                # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF SSD.shader)
        TMP_SDF-HDRP LIT.shadergraph                                      # Bundled TextMeshPro URP/HDRP Shader Graph (TMP_SDF-HDRP LIT.shadergraph)
        TMP_SDF-HDRP UNLIT.shadergraph                                    # Bundled TextMeshPro URP/HDRP Shader Graph (TMP_SDF-HDRP UNLIT.shadergraph)
        TMP_SDF-Mobile Masking.shader                                     # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF-Mobile Masking.shader)
        TMP_SDF-Mobile Overlay.shader                                     # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF-Mobile Overlay.shader)
        TMP_SDF-Mobile SSD.shader                                         # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF-Mobile SSD.shader)
        TMP_SDF-Mobile-2-Pass.shader                                      # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF-Mobile-2-Pass.shader)
        TMP_SDF-Mobile.shader                                             # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF-Mobile.shader)
        TMP_SDF-Surface-Mobile.shader                                     # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF-Surface-Mobile.shader)
        TMP_SDF-Surface.shader                                            # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF-Surface.shader)
        TMP_SDF-URP Lit.shadergraph                                       # Bundled TextMeshPro URP/HDRP Shader Graph (TMP_SDF-URP Lit.shadergraph)
        TMP_SDF-URP Unlit.shadergraph                                     # Bundled TextMeshPro URP/HDRP Shader Graph (TMP_SDF-URP Unlit.shadergraph)
        TMP_SDF.shader                                                    # Bundled TextMeshPro SDF/Bitmap shader (TMP_SDF.shader)
        TMP_Sprite.shader                                                 # Bundled TextMeshPro SDF/Bitmap shader (TMP_Sprite.shader)

=== tree /f /a Assets\TutorialInfo ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\TUTORIALINFO               # Default Unity URP Empty Template welcome/readme scripts, layout & icon
|   Layout.wlt                                                            # Default URP template Unity Editor window layout file
+---Icons                                                                 # Unity URP logo icon rendered by TutorialInfo ReadmeEditor inspector
|       URP.png                                                           # Unity URP icon displayed in Readme.asset inspector
\---Scripts                                                               # Unity URP template Readme ScriptableObject definition
    |   Readme.cs                                                         # Unity URP template Readme ScriptableObject class
    \---Editor                                                            # Unity URP template ReadmeEditor custom inspector
            ReadmeEditor.cs                                               # Custom Unity Editor inspector rendering Readme.asset tutorial cards

=== tree /f /a Assets\XR ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\XR                         # Unity XR Plug-in Management loaders, OpenXR settings & XR Simulation configuration assets
+---Loaders                                                               # OpenXR & XR Simulation XR Plug-in Management loader assets
|       OpenXRLoader.asset                                                # Unity XR Plug-in Management OpenXR loader asset
|       SimulationLoader.asset                                            # Unity XR Plug-in Management XR Simulation loader asset
+---Resources                                                             # XR Simulation runtime environment settings asset folder
|       XRSimulationRuntimeSettings.asset                                 # XR Simulation runtime environment configuration asset
+---Settings                                                              # OpenXR package Editor & Runtime feature/interaction profile settings
|       OpenXR Editor Settings.asset                                      # OpenXR package Editor-side build/validation settings
|       OpenXR Package Settings.asset                                     # OpenXR package interaction profiles, Meta Quest & Single-Pass Instanced settings
\---UserSimulationSettings                                                # XR Device Simulator room/environment registry & preferences
    |   SimulationEnvironmentAssetsManager.asset                          # XR Device Simulator room/environment asset registry
    \---Resources                                                         # Local XR Simulation preferences asset folder
            XRSimulationPreferences.asset                                 # Local XR Simulation preferences asset

=== tree /f /a Assets\XRI ===
C:\USERS\PRASAD BORADE\UNITY\AMRIT_SNAN\ASSETS\XRI                        # XR Interaction Toolkit (XRI 3.7.0) package configuration & Device Simulator assets
\---Settings                                                              # XRI Editor & Runtime interaction settings
    |   XRInteractionEditorSettings.asset                                 # XRI 3.7.0 Editor package settings
    \---Resources                                                         # XRI interaction layer masks, Device Simulator bindings & runtime settings
            InteractionLayerSettings.asset                                # XRI 3.7.0 named interaction layer mask definitions
            XRDeviceSimulatorSettings.asset                               # XRI 3.7.0 Device Simulator keyboard/mouse control bindings
            XRInteractionRuntimeSettings.asset                            # XRI 3.7.0 runtime interaction system configuration
```
