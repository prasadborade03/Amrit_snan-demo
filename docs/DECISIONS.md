# Architectural & Phase 0 Decisions (`docs/DECISIONS.md`)

**Project:** *Amrit Snan — Nashik Simhastha* (`c:\Users\PRASAD BORADE\unity\Amrit_Snan`)  
**Phase:** Phase 0 (Setup)  
**Authoritative Prompt:** `ORIGINAL_REQUEST.md` (overrides `Shahi-Snan-XR_Master-Project-Document.md` whenever they conflict)

---

## 1. Phase 0 Architectural & Tooling Decisions

### D1. Unity Engine Baseline (`6000.5.0f1`)
- **Decision:** Keep the project pinned to `6000.5.0f1 (88b47c5e7076)` as found in `ProjectSettings/ProjectVersion.txt`. Do not upgrade or downgrade the engine mid-build.
- **Rationale:** Matches R1 ("use whatever Unity version the project already has; do not upgrade") and Master Doc §7.1.

### D2. TextMeshPro Bundled Inside `com.unity.ugui@2.5.0`
- **Decision:** Do **not** add `com.unity.textmeshpro` separately to `Packages/manifest.json`. Rely on `com.unity.ugui@2.5.0`, which bundles `Unity.TextMeshPro.asmdef`, `Unity.TextMeshPro.Editor.asmdef`, `UnityEngine.UI.asmdef`, and `UnityEditor.UI.asmdef` in Unity `6000.5.0f1`.
- **Rationale:** Verified via Unity Package Manager registry query (`textmeshpro` has no standalone compatible version for `6000.5.0f1`) and `Library/PackageCache/com.unity.ugui@4f9b15fd1386/package.json`.

### D3. Verified Package Resolutions & Cache `.asmdef` Names
- **Decision:** Added the 6 missing R1 packages plus direct `com.unity.shadergraph` to `Packages/manifest.json` and resolved all packages in Unity before authoring `.asmdef` references:
  - `com.unity.cinemachine@3.1.8` → `Unity.Cinemachine`
  - `com.unity.shadergraph@17.5.0` → `Unity.ShaderGraph.Editor` (Editor only)
  - `com.unity.splines@2.9.2` → `Unity.Splines`
  - `com.unity.xr.interaction.toolkit@3.7.0` → `Unity.XR.Interaction.Toolkit` (pulls `com.unity.xr.core-utils@2.6.0` → `Unity.XR.CoreUtils`)
  - `com.unity.xr.management@4.7.0` → `Unity.XR.Management`
  - `com.unity.xr.openxr@1.19.0` → `Unity.XR.OpenXR`
  - `com.unity.xr.meta-openxr@2.7.0` → `Unity.XR.MetaOpenXR` *(Note: `includePlatforms` is `Android, Editor, macOSStandalone, WindowsStandalone64` — NOT WebGL; therefore `Unity.XR.MetaOpenXR` is never referenced by WebGL-compiled `.asmdef` files.)*
- **Rationale:** Prevents missing-assembly compile errors and follows Master Doc §17.3 Risk R9 (always inspect `Library/PackageCache/` before referencing package assemblies).

### D4. 16-Module Non-Circular `.asmdef` DAG & `AssemblyInfo.cs` Anchors
- **Decision:** Created 15 runtime `.asmdef` files (`Snan.Core` through `Snan.Debug`) plus `Snan.Editor` (`includePlatforms: ["Editor"]`) using `rootNamespace: "Snan.<Module>"`. `Snan.Core` has `references: []` and serves as the zero-dependency root (event bus, service interfaces, core lifecycle).
- **Minimal Anchors:** Because Phase 0 must NOT implement Phases 1–11 gameplay systems, each of the 15 runtime module folders contains a single minimal `AssemblyInfo.cs` (`[assembly: InternalsVisibleTo("Snan.Editor")]` + `internal static class AssemblyAnchor {}`) so Unity 6 compiles all 16 assemblies cleanly with zero empty-asmdef warnings.

### D5. `SNAN_XR` Version Define & Critical WebGL Caveat
- **Decision:** Defined `SNAN_XR` via `.asmdef` `versionDefines` on `"com.unity.xr.interaction.toolkit"` (`"expression": "3.0.0"`) in `Snan.Platform`, `Snan.Haptics`, `Snan.Player`, and `Snan.UI`.
- **Critical WebGL Caveat:** Unity `.asmdef` `versionDefines` evaluates **package presence** in `Packages/manifest.json`, **not** the active build target! Because `com.unity.xr.interaction.toolkit` is installed in the shared project, `SNAN_XR` will ALSO be defined when building for WebGL. Therefore, all XR-only APIs and components in `Snan.Player`, `Snan.Haptics`, `Snan.Platform`, and `Snan.UI` **MUST** guard against WebGL using `#if SNAN_XR && !UNITY_WEBGL` (or `#if SNAN_XR && (UNITY_ANDROID || UNITY_EDITOR)`).

### D6. Layer & Tag Allocation (`TagManager.asset`)
- **Decision:** Preserved built-in layers `0..7` (keeping `Water` at built-in index `4`) and assigned custom layers into the first free user layer slots (`8..31`):
  - `8`: `Ground` (required for Phase 3 `WadingController` raycasts)
  - `9`: `Interactable`
  - `10`: `NPC`
  - `11`: `Player`
- **Tags:** Kept built-in tags `Player` and `MainCamera` (`InternalEditorUtility.tags`).

### D7. `Shahi-Snan-XR_Master-Project-Document.md` Root Location
- **Decision:** Kept `Shahi-Snan-XR_Master-Project-Document.md` intact at the repository root (`c:\Users\PRASAD BORADE\unity\Amrit_Snan\Shahi-Snan-XR_Master-Project-Document.md`) without moving or deleting it, and documented its path here.

### D8. Template `Assets/Settings/` Preservation
- **Decision:** Left existing Unity URP Blank template assets (`Mobile_RPAsset`, `Mobile_Renderer`, `PC_RPAsset`, `PC_Renderer`, `SampleSceneProfile`, `DefaultVolumeProfile`, `UniversalRenderPipelineGlobalSettings`) intact during Phase 0 so `SampleScene` continues to render with zero broken references while human setup creates `Snan_WebGL_URP` and `Snan_Quest_URP` per `docs/MANUAL_STEPS.md`.

---

## 2. Conflict & Discrepancy Log (`ORIGINAL_REQUEST.md` vs `Shahi-Snan-XR_Master-Project-Document.md`)

Per `ORIGINAL_REQUEST.md`: *"if this prompt and the document conflict, follow this prompt and log the conflict in `docs/DECISIONS.md`."* All 18 identified discrepancies (`C1`–`C18`) are resolved in favor of `ORIGINAL_REQUEST.md`:

| ID | Topic | `ORIGINAL_REQUEST.md` (Authoritative) | `Shahi-Snan-XR_Master-Project-Document.md` / Workspace | Resolution Applied |
|---|---|---|---|---|
| **C1** | Master Doc Path | Expects `docs/Shahi-Snan-XR_Master-Project-Document.md` | Located at workspace root `Shahi-Snan-XR_Master-Project-Document.md`; `docs/` did not exist | Read from root; keep root file intact without moving/deleting it, and document location here. |
| **C2** | Companion Kickoff Prompt | Self-contained requirements R1–R4 | Line 9 references `Shahi-Snan-XR_Agent-Kickoff-Prompt.md` (not present in workspace) | Follow `ORIGINAL_REQUEST.md` exclusively; note missing companion file. |
| **C3** | URP Asset Naming | `Snan_WebGL_URP` and `Snan_Quest_URP` in `Assets/Settings/` | §7.4 & §16.1 call them `WebGL_Quality` and `Quest_Quality` (template has `Mobile_RPAsset`, `PC_RPAsset`) | Standardize target names to `Snan_WebGL_URP` and `Snan_Quest_URP` in `docs/MANUAL_STEPS.md` and `SnanSetupRunner`. |
| **C4** | Quality Levels vs URP Assets | Two URP assets (`Snan_WebGL_URP` / `Snan_Quest_URP`) with `Low` / `Medium` / `High` quality levels | §12 specifies `Low / Medium / High` runtime preset (Auto Medium); §13/§16.1 imply single URP asset per target | Configure `Low`, `Medium`, `High` in `QualitySettings` referencing `Snan_WebGL_URP` / `Snan_Quest_URP`, plus runtime `QualityService` scaling in Phase 4+. |
| **C5** | `Data/` Subfolders | `Assets/_Snan/Data/{Ritual,Themes,Atmosphere}/` | §7.4 lists `Ritual/`, `Themes/` (omits `Atmosphere/` despite §14.4 requiring an Atmosphere SO) | Created all three (`Ritual`, `Themes`, `Atmosphere`). |
| **C6** | `Prefabs/` Subfolders | `Assets/_Snan/Prefabs/{Markers,Player,Water,UI,VFX,Props,NPC}/` | §7.4 omits `NPC/` | Created all 7 including `NPC/`. |
| **C7** | `docs/` vs `Assets/Plugins/` | Requires `docs/`; does not list `Assets/Plugins/` | §7.4 lists `Assets/Plugins/` and omits `docs/` from directory tree (though §10.5/§15 reference `docs/`) | Created `docs/`; omitted `Assets/Plugins/` in Phase 0 (create later only if third-party plugins are added). |
| **C8** | `Assets/_Snan/Art/` Contents | Leave `Art/` **empty** except `README.txt` explaining human ownership | §7.4 lists subfolders (`Environment`, `Characters`, `Materials`, `Textures`, `VFXTextures`) | Kept `Assets/_Snan/Art/` empty except `README.txt`, listing those 5 recommended human subfolders inside `README.txt`. |
| **C9** | Fonts List (`Fonts/README.md`) | Lists Tiro Devanagari Hindi, Tiro Devanagari Marathi, Noto Sans Devanagari, Noto Sans, Eczar | §10.5 lists Tiro Devanagari Hindi/Marathi, Eczar or Rozha One, Noto Sans Devanagari + Noto Sans | Listed all 5 required fonts from R2 in `Assets/_Snan/Fonts/README.md`, with `Rozha One` noted as optional per §10.5. |
| **C10** | Scripting Defines (`SNAN_XR` vs `SNAN_WEBGL`) | Define `SNAN_XR` via asmdef `versionDefines` on XRI; use `#if UNITY_WEBGL`, `#if UNITY_ANDROID`, `SNAN_XR` | §7.2 says *"Use scripting define symbols (`SNAN_XR`, `SNAN_WEBGL`) via asmdefs"* | Do NOT create a custom `SNAN_WEBGL` asmdef define; use `SNAN_XR` versionDefine + Unity built-in `UNITY_WEBGL` / `UNITY_ANDROID` (and `#if SNAN_XR && !UNITY_WEBGL` for XR-only APIs). |
| **C11** | `SNAN_XR` Target Assemblies | Explicitly names `Snan.Player` and `Snan.Haptics` | §10.4 specifies `TrackedDeviceGraphicRaycaster` + XR UI Input Module in `Snan.UI` | Added `SNAN_XR` `versionDefines` to `Snan.Player`, `Snan.Haptics`, `Snan.Platform`, and `Snan.UI`. |
| **C12** | `Packages/manifest.json` Scope | Explicit R1 list (`ugui`/TMP bundled, `shadergraph`, `xr.meta-openxr`, optional `test-framework`); no P2 packages | §7.1 mentions TMP separately, omits explicit `shadergraph` & `test-framework` rows, calls Meta package "Unity OpenXR: Meta", mentions P2 `com.de-panther.webxr` / UI Extensions / PrimeTween | Followed R1 exact package list; kept bundled `ugui@2.5.0`; added direct `com.unity.shadergraph@17.5.0`; omitted P2/third-party packages in Phase 0. |
| **C13** | Layers & Tags | Layers: `Water`, `Ground`, `Interactable`, `NPC`, `Player`; built-in tags `Player`, `MainCamera` | §14.3 adds `Default`, `UI`, `Ignore Raycast`, and tag `Respawn` | Built-in layers (`Default`, `Ignore Raycast`, `Water`, `UI`) and built-in tags (`Player`, `MainCamera`, `Respawn`) already exist; `Snan > Setup` adds user layers `Ground`, `Interactable`, `NPC`, `Player` and preserves `Water` at index 4. |
| **C14** | WebGL Memory & Exceptions | Initial Memory **256 MB**, Exceptions **`None`** (release), Brotli + Decompression Fallback note, stripping `High`, Data caching `On` | §13/§16.1 specify Brotli/fallback, stripping High, disable exceptions, Data caching on, without stating 256 MB | Followed R4 (`256 MB` initial memory, `None` exceptions for release); documented baseline (`32 MB`, `ExplicitlyThrownExceptionsOnly`) in `docs/MANUAL_STEPS.md`. |
| **C15** | Quest 2 Shadow Setting | "Quest baked/none shadows" | §13 says "Prefer baked; optional 1 cascade 512 on hero only" | Specified baked/none shadows (realtime shadows disabled by default) for `Snan_Quest_URP` in `docs/MANUAL_STEPS.md`. |
| **C16** | Gate-0 Devanagari Spike Timing | Phase 0 stops after Setup; `Fonts/README.md` only lists fonts for human download | §17.1 Hour 0–1 schedules 15-min Devanagari spike before any UI work | Kept Phase 0 strictly to setup + `Fonts/README.md`; scheduled the Gate-0 Devanagari spike as an explicit Pre-Phase-1 human prerequisite in `docs/MANUAL_STEPS.md`. |
| **C17** | Required `docs/` Files | `DECISIONS.md`, `MANUAL_STEPS.md`, `CREDITS.md`, `CHANGELOG.md` | Master Doc explicitly names only `DECISIONS.md` (§10.5) and `CREDITS.md` (§15) | Created all 4 documentation files in `docs/`. |
| **C18** | Project & Tooling Naming | Title: *Amrit Snan — Nashik Simhastha*; `ProjectSettings`: `Amrit_Snan`; menu `Snan > Setup` | Master Doc uses *Shahi / Amrit Snan XR* and *Amrit Snan — A Nashik Simhastha Immersive Experience* | Standardized user-facing title to *Amrit Snan — Nashik Simhastha*, code namespace `Snan.*`, and tooling menu `Snan > Setup`. |

---

## 3. Phases 1–3 Architectural & Implementation Decisions

### D9. `IBootstrapModule` Pattern Preserving Zero-Dependency `Snan.Core`
- **Decision:** Kept `Snan.Core` with zero assembly references (`references: []`), placing `LanguageId`, all core enums, `EventBus`, `Services`, `ExperienceStateMachine`, `SaveSystem`, `IBootstrapModule`, and `GameBootstrap` inside `Snan.Core`. Concrete modules (`PlatformBootstrapModule`, `SettingsBootstrapModule`, `LocalizationBootstrapModule`, `InputRouter`, `QualityService`, `SettingsApplier`) attach to `[SnanBootstrap]` and execute deterministically by ascending `InitOrder` (`0 → 10 → 20 → 30 → 40 → 50`).
- **Rationale:** Preserves the Phase 0 non-circular DAG while allowing `GameBootstrap` to orchestrate initialization cleanly without direct assembly coupling.

### D10. `FlatJsonParser` Supporting Clean Flat Localization JSONs
- **Decision:** Stored `Assets/_Snan/Resources/Localization/{en,hi,mr}.json` as clean flat `{ "key": "value" }` dictionaries (matching Master Doc §11 and `Tools/PrebakeText/prebake_strings.py`), and implemented `FlatJsonParser` (zero external dependencies) supporting both flat key-value objects and `{ "entries": [ { "key", "value" } ] }`.
- **Rationale:** Unity's `JsonUtility` cannot deserialize top-level JSON dictionaries directly; `FlatJsonParser` preserves human- and Python-readable flat JSON without adding Newtonsoft JSON runtime overhead to WebGL builds.

### D11. `ITextRenderer` Abstraction & Gate-0 Devanagari Fallback (`Tmp` vs `Prebaked`)
- **Decision:** Added `ITextRenderer` with `TmpTextRenderer` (default `TextBackend.Tmp`) and `PrebakedTextRenderer` (`TextBackend.Prebaked` loading sprites + `manifest.json` from `Resources/PrebakedText/` with TMP fallback for unbaked keys), controlled via `SettingsModel.textBackend` and toggled live in `99_Sandbox_Test` (`4` key or button).
- **UI Hierarchy Note:** In uGUI, `TextMeshProUGUI` and `Image` both inherit from `Graphic` and cannot coexist on the same `GameObject`. `SnanSceneBuilder` places the `PrebakedImage` `Image` on a stretched child `GameObject` under the `LocalizedText` `TMP_Text` object.

### D12. Pointer-Lock Loss Detection Guard (`InputRouter`)
- **Decision:** `InputRouter` tracks `_wasCursorActuallyLocked` before treating `Cursor.lockState != CursorLockMode.Locked` as an unexpected browser/Esc pointer-lock loss, preventing false-positive pauses on frame 1 before the user clicks the viewport in Editor/WebGL. Pressing `Tab` toggles mouse-look lock in `99_Sandbox_Test` so Gate-0 buttons remain clickable without trapping the cursor.

### D13. `InteractionProbe` Inside-Trigger Fallback
- **Decision:** `InteractionProbe` runs a center-screen `Physics.SphereCast` (`2.5 m`, `Interactable` layer, `QueryTriggerInteraction.Collide`) and falls back to `RitualAnchor.ActiveInsideAnchors` when no raycast hit occurs.
- **Rationale:** Unity physics `SphereCast` does not hit a trigger collider when the ray origin is already inside that trigger volume; the fallback ensures standing inside a `RitualAnchor` (`Pranam`, `Sankalp`, `Arghya`) still focuses reliably.

### D14. `Snan.Editor` References & Edit-Mode Test Assembly
- **Decision:** Extended `Snan.Editor` references (both `.asmdef` and `SnanSetupPaths.cs`) with `Snan.Input`, `Snan.Player`, `Snan.Interaction`, `Unity.InputSystem`, and `UnityEngine.UI` for scene wiring, and added `Assets/_Snan/Tests/Editor/Snan.Tests.Editor.asmdef` (`UNITY_INCLUDE_TESTS` constraint) for Edit-mode NUnit tests.

---

## 4. Phases 4–6 Architectural & Implementation Decisions

### D15. WebGL-Safe Water Shader & Subdivided Vertex-Color Surface Mesh (`Snan_Water.shader`)
- **Decision:** Implemented `Snan/Water` directly in URP HLSL (`#pragma target 2.0`) with dual scrolling normal maps (`_NormalMapA`, `_NormalMapB`), Schlick-style fresnel opacity, sky cube reflection (`unity_SpecCube0` + `DecodeHDREnvironment`), vertex-color `R` shallow-to-deep tint, vertex-color `G` shoreline foam, `Cull Off` with distinct `_UndersideColor`, and zero `_CameraDepthTexture` or grab-pass usage.
- **Mesh Contract:** Built `Assets/_Snan/Prefabs/Water/WaterSurfaceMesh.asset` (16×16 subdivided 10×10 m plane with painted `R` depth and `G` shore-foam vertex colors) because Unity's default `PrimitiveType.Plane` has no vertex colors and defaults `COLOR` to `(1, 1, 1, 1)` (which would apply maximum foam everywhere).

### D16. `[ExecuteAlways]` Static Zone Registry & Exact Dip Submersion Sync (`WaterZone`, `WadingController`, `DipSequence`)
- **Decision:** Marked `WaterZone` with `[ExecuteAlways]` so `ActiveZones` registration runs consistently in both EditMode tests and PlayMode. Set `[DefaultExecutionOrder(-10)]` on `WadingController` and synced `SubmersionDetector.EvaluateAtPosition` inside `DipSequence.UpdateActiveDip` to eliminate 1-frame lag during shortened `ReduceMotion` dips.

### D17. Dual-Stem Underwater Audio & Exposed-Parameter Fallback (`SnanMixer.mixer`, `AudioService`, `UnderwaterAudioBlend`)
- **Decision:** Programmatically generated `Assets/_Snan/Audio/SnanMixer.mixer` with 6 groups (`Master`, `Music`, `Ambience`, `SFX`, `Voice`, `UI`), 6 exposed volume parameters (`MasterVol`..`UiVol`), and `Normal`/`Underwater` snapshots via `SnanAudioMixerCreator`. `UnderwaterAudioBlend` crossfades `StemPair` dry/muffled stems + underwater rumble loop as the primary WebGL-safe path, while gating `AudioMixerSnapshot.TransitionTo` behind `#if !UNITY_WEBGL`. `AudioService` also probes `mixer.GetFloat("MasterVol", out _)` and automatically falls back to direct `AudioSource.volume` scaling if exposed parameters are ever unavailable.

### D18. Pause Stack Guard & Same-Frame Escape Debounce (`UIManager`, `LanguageSelectScreen`)
- **Decision:** Guarded `UIManager.ClosePauseStack()` with `_screenStack.Contains(pauseScreen)` so `sm.Resume()` called from non-pause root screens never pops `MainMenuScreen`, transitioned `sm.GoTo(...)` before `sm.Resume()` to prevent 1-frame HUD/cursor-lock flicker, and debounced `Escape` in `UIManager.Update()` against `Time.frameCount == _lastPauseToggleFrame` because `InputRouter` (`-400`) and `UIManager` (`-300`) share the frame when `Player/Pause` fires. `LanguageSelectScreen` hides its Back button when `StackDepth <= 1` (initial launch) and allows back navigation only when pushed from `MainMenuScreen`.

### D19. TMP Essential Resources & Primary SDF Font Set (`SnanFontAssetGenerator`, `ThemeSO`)
- **Decision:** Imported Unity's `TMP Essential Resources.unitypackage` into `Assets/TextMesh Pro/` (required for `TMP_Settings.instance` and `TMP_Settings.defaultFontAsset`), filtered `SnanFontAssetGenerator` to the 7 primary `*-Regular.ttf` project fonts (avoiding 100+ Condensed/Weight variants), registered `NotoSansDevanagari-Regular_SDF` + `NotoSans-Regular_SDF` in `TMP_Settings.fallbackFontAssets`, and assigned `ThemeSO.{displayFont, bodyFont, mantraFont}` across `SnanUiBuilder` and `SnanSceneBuilder`. Note that Gate-0 human visual inspection of Devanagari conjuncts/matras (`Tmp` vs `Prebaked`) still governs final production text backend choice.

---

## 5. Phases 7–8 Architectural & Implementation Decisions

### D20. Cohesive Royal Plum & Gold UI Palette Override (`ThemeSO`, `SnanUiSpriteGenerator`, `SnanUiBuilder`)
- **Decision:** Replaced the initial Master Doc §10.3 orange/parchment palette with the user's exact 5-color palette: `#2B0549` (`indigoDawn` / dark ink on light surfaces), `#7B297D` (`saffron` / primary buttons & accent), `#E87888` (`saffronLight` / rose highlight), `#EEC48B` (`sandalwood` & `brass` / warm gold accents & borders), and `#EAE8E5` (`creamText` / light text & parchment-light card surface), plus `#8E244D` (`kumkum` wine-rose secondary accent) for high contrast across both light (`#EAE8E5`) and dark (`#2B0549`) surfaces.
- **Accessibility Mapping:** Primary `#7B297D` buttons always use light `#EAE8E5` text (`~6.7:1` contrast); secondary `#EEC48B` buttons and `#EAE8E5` cards always use `#2B0549` ink (`~9.5:1` / `~13.8:1` contrast); dark `#2B0549` HUD/boot cards use `#EEC48B`, `#E87888`, or `#EAE8E5` text—eliminating all dark-on-dark and light-on-light pairings.

### D21. VR 6DoF Physical Snan Rule (`DipCounter` & Phase 9 Contract)
- **Decision:** For VR (Phase 9), 6DoF physical head-lowering below the water surface triggers a sacred Snan dip automatically with **no button press required**. `DipCounter` in `Snan.Ritual` operates purely on `SubmergedChanged` events (`>= 0.6 s` submerged followed by re-emergence, `1.5 s` re-trigger cooldown), making flat-screen (`DipSequence`) and 6DoF VR physical crouching share the exact same dip-counting pipeline.

### D22. `DipCounter` Single Authoritative `DipCompleted` Source (`DipSequence` Coordination)
- **Decision:** `DipCounter` registers as `IDipCounter` in `Services` and is the single authoritative publisher of `DipCompleted(count, required)` when active. `DipSequence.CompleteDip()` checks `if (!Services.TryGet(out IDipCounter _))` before publishing directly, preventing duplicate `DipCompleted` events during flat-screen dips while preserving standalone `DipSequence` behavior in isolated test scenes.

### D23. Main Menu Play Mode Selector (`PlayModePreference`, `PlatformInfo.TryEnsureXRInitialized`)
- **Decision:** Added `PlayModePreference { Flat = 0, VR = 1 }` to `SettingsModel` / `ISettingsService` and exposed explicit **Flat Mode** and **VR Mode** buttons in `MainMenuScreen`. Flat Mode (default) enters `DipCountPicker` -> `01_Experience`/`99_Sandbox_Test`. Selecting VR Mode safely checks/initializes `XRGeneralSettings.Instance.Manager` under `#if SNAN_XR && !UNITY_WEBGL` and displays a clear localized notice (`ui.mode.vr_unavailable`) without throwing errors when running on WebGL or without a connected XR headset.

### D24. `AtmosphereController` Underwater Fog Isolation (`[DefaultExecutionOrder(50)]`)
- **Decision:** `AtmosphereController` subscribes to `SubmergedChanged`, skips writing `RenderSettings.fogColor` / `RenderSettings.fogDensity` while `_isSubmerged == true`, and schedules a `LateUpdate()` fog sync upon emergence (`[DefaultExecutionOrder(50)]`) so `UnderwaterEffect.RestoreOriginalFog()` never overwrites the updated `DawnProgress` fog after a dip.

### D25. `MantraPlayer` & Persistent "Mantra Music" Toggle (`IMantraService`)
- **Decision:** Wired `SNAAN_MANTRA_-_Gange_Cha_Yamune_Chaiva_-_Mantra_to_Chant_Before_Bathing_for_Good_Health_and_Purity.wav` into `Step_06_mantra.asset`, `MantraPlayer`, and `MantraPanel`. Added a dedicated **Mantra Music** play/pause toggle button on `MantraPanel` (plus quick `Mantra (M)` access button on `HudController`) backed by `IMantraService` (with standalone `AudioSource` fallback) so users can play/pause the mantra audio clip during or outside the mantra ritual step.

---

## 6. Phase 9 Architectural & Implementation Decisions

### D26. `PlatformRigSwitcher` Single-Rig Exclusivity & Full `#if SNAN_XR && !UNITY_WEBGL` Guarding
- **Decision:** `PlatformRigSwitcher` (`[DefaultExecutionOrder(-350)]`) resolves `PlayModePreference` + `PlatformInfo.IsXRActive` at startup and on `SettingsChanged`, guarantees strictly one active rig (`FlatPlayer` or `SnanXRRig`), defaults cleanly to `FlatPlayer` whenever no XR device is active, and synchronizes `AudioListener`, `SubmersionDetector`, `WadingController`, `InteractionProbe`, `IHapticsService`, `EventSystem` UI input module, and `CanvasModeSwitcher` (`ActiveRigChanged`).
- **WebGL Guarding:** Guarded all XR runtime and editor prefab/scene/validation hooks (`XRRigController`, `AssistedDip`, `VrComfortVignette`, `HandWaterInteraction`, `SnanPlayerPrefabCreator`, `SnanSceneBuilder`, `SnanSceneValidator`, `Phase9VrRigTests`) with `#if SNAN_XR && !UNITY_WEBGL` so WebGL player builds and WebGL-targeted Editor sessions compile with 0 errors.

### D27. `AssistedDip` Comfort Blink-Dip vs Automatic 6DoF Physical Snan
- **Decision:** Physical head-lowering below `WaterZone` automatically drives `SubmersionDetector` -> `SubmergedChanged` -> `DipCounter` (`>= 0.6 s` submerged + `1.5 s` cooldown) with zero button press required. `AssistedDip` is strictly optional on explicit `Dip` button press and executes `FadeCanvas` fade-out -> instant `CameraOffset` Y-teleport -> `>= 0.65 s` hold -> instant Y-restore -> fade-in, never animating vertical camera movement in VR.

### D28. `VrComfortVignette` Stereo URP Quad (`MaterialPropertyBlock`) & `GravityProvider`
- **Decision:** Implemented `VrComfortVignette` as a camera-attached quad using `Snan/VrComfortVignette` (`UNITY_VERTEX_OUTPUT_STEREO`, `MaterialPropertyBlock`, zero post-processing, zero `Update` allocations) that honors `MoveVignette` and snaps immediately when `ReduceMotion` is enabled. Added XRI 3.7.0 `GravityProvider` (masked to `Ground`, ignoring triggers) to `SnanXRRig` so smooth VR locomotion descends the ghat steps cleanly into the Kund.

---

## 7. Phase 10 Architectural & Implementation Decisions

### D29. `SplineFollower` Finite-Difference Tangent Fallback & Cached Length
- **Decision:** `SplineFollower` caches `SplineContainer.CalculateLength` outside `Update` and falls back to a tiny finite-difference position sample (`t ± 0.01`) whenever `SplineContainer.Evaluate` returns a zero tangent (which occurs at `t = 0` or `t = 1` on linear/zero-tangent `BezierKnot` splines), keeping `Update()` strictly zero-GC while guaranteeing clean tangent alignment from frame 1.

### D30. `ProcessionConchTriggered` Event & Safe `Animator` Parameter Probing
- **Decision:** Added `ProcessionConchTriggered` as a zero-allocation `readonly struct` in `Snan.Core/Events.cs` so `ProcessionDirector` (`Snan.NPC`) notifies `AmbientBather` instances (`waitForProcessionConch = true`) without introducing circular `.asmdef` dependencies. `AmbientBather` caches `Animator` parameter availability (`Speed`, `IsPraying`, `IsDipping`) once during initialization and uses a procedural `Visual` child transform fallback whenever `Animator` or its `runtimeAnimatorController` is unassigned.

### D31. Shadowless Pooled `FloatingOffering` & Idempotent `DeepdaanStep`
- **Decision:** `FloatingOffering` enforces `LightShadows.None` on its optional `Light` in `Awake`, `OnValidate`, `OnEnable`, and `Launch`, queries `WaterZone` via its static zero-GC registry (`TryFindColumnAt` / `ContainsXZ`), and auto-releases to `FloatingOfferingPool` upon leaving water bounds or exceeding `maxLifetime`. `DeepdaanStep` (`Snan.Ritual`) hooks `RitualAnchor_Deepdaan.Interacted` idempotently (avoiding double-advance alongside `RitualDirector.OnAnchorInteracted`) while supporting `Skip` and optional `RitualStepSO.Duration` timer fallback.

---

## 8. Ramkund Digital Twin Integration & Documentation Decisions (`D32–D36`)

### D32. Lighting-Independent Modular Blender Exports (`9` FBXs, `0` Blender Lights/Cameras)
- **Decision:** Exported `Ramkund_Blender_Master/Ramkund_Godavari_Master.blend` into 9 modular FBX groups (`01_TERRAIN` through `10_STREET_PROPS` in `Ramkund_Blender_Master/Unity_Exports/`) with `0` Blender lights, `0` cameras, and `0` fog/sun/HDRI nodes, preserving untouched original geometry in `Ramkund_Blender_Master/Backup/Ramkund_Original_Backup.blend`.
- **Rationale:** Ensures Unity URP (`Snan_WebGL_URP` / `Snan_Quest_URP`) and `AtmosphereController` retain sole runtime ownership over Brahma Muhurat lighting, directional shadows, fog, and underwater fog isolation.

### D33. Completely Unpacked `GODAVARI_ENVIRONMENT` & External URP/Water Materials (`SnanRamkundImporter`, `SnanRamkundSceneBuilder`)
- **Decision:** `SnanRamkundImporter` extracts textures into `Assets/_Snan/Art/Environment/Textures/`, targets `Assets/_Snan/Art/Environment/Materials/` for newly extracted embedded materials while configuring all `67` extracted editable URP Lit `.mat` assets in `Assets/_Snan/Art/Environment/Models/Materials/` + `Materials/`, sets foliage alpha clipping (`Cutoff = 0.38`, double-sided `_Cull = 0`) and GPU instancing, and creates `Assets/_Snan/Art/Environment/Materials/Snan_GodavariWater.mat` using `Snan/Water`. `SnanRamkundSceneBuilder` unpacks all 9 FBXs with `PrefabUnpackMode.Completely` under `GODAVARI_ENVIRONMENT` and patches any null material slots before saving `Assets/_Snan/Scenes/Ram_kund1.unity`.
- **Rationale:** Allows environment artists and developers to move, re-texture, or adjust individual buildings, walls, roofs, balconies, ghat steps, temples, boats, or vegetation directly inside Unity without re-exporting merged blobs.

### D34. Multi-Zone Godavari River Mapping (`5` `WaterZone`s + `WaterSurfaceBinder`s)
- **Decision:** Wrapped all 5 river/kund meshes in `02_RIVER` (`Water_Ramkund_LaxmanKund`, `Water_Godavari_NorthWest`, `Water_UnderBridge_Channel`, `Water_GandhiTalav`, `Water_Godavari_East`) with independent `WaterSurfaceBinder` components and `Water`-layer trigger `WaterZone` volumes (`size.y = 2.20`, `minDipDepth = 0.50 m`), while anchoring `PlayerSpawn` (`Plaza_Ramghat_Main`) and the 6 `RitualAnchor`s onto `Water_Ramkund_LaxmanKund` via live physics raycasts.
- **Rationale:** Supports wading, ripples, splashes, submersion, and floating offerings anywhere along the connected Godavari riverfront while keeping the guided ritual centered at Ramkund.

### D35. `SnanFlatPlayer` `CharacterController.stepOffset = 0.48f` for Real Ghat Steps
- **Decision:** Updated `SnanFlatPlayer.prefab` (`SnanPlayerPrefabCreator`) to `CharacterController.stepOffset = 0.48f` (up from `0.30f`) while keeping `SnanXRRig.prefab` at `stepOffset = 0.30f` backed by XRI `3.7.0` `GravityProvider` and `TeleportationArea` on all `Ground` meshes (`01_TERRAIN`, `03_GHATS`, `07_ROADS_AND_PATHWAYS`).
- **Rationale:** Reconstructed Blender ghat steps and masonry curbs around Ramkund occasionally exceed `0.30 m` local step verticality; `0.48f` ensures smooth flat-screen ascent/descent without catching on step risers.

### D36. Post-Phase-0 `Assets/_Snan/Art/` Boundary & Boot Target Notes
- **Decision:** Documented two deliberate state transitions that affect legacy Phase 0 tooling:
  1. `Assets/_Snan/Art/Environment/` now contains the imported Ramkund digital twin assets, so `Snan > Setup > 4. Validate Phase 0 Setup` (`SnanSetupRunner.ValidateSetup()`) will report the pre-art Phase 0 empty-`Art/` guard as an expected post-integration delta; use **`Snan > Validate Scene`** (`SnanSceneValidator`) to validate active gameplay scenes (`01_Experience`, `99_Sandbox_Test`, `Ram_kund1`).
  2. `Assets/_Snan/Scenes/00_Boot.unity` still serializes `GameBootstrap.experienceSceneName = "01_Experience"` while `Ram_kund1.unity` sits at Build Settings index `3`; flipping `00_Boot.unity` to launch `Ram_kund1` is deferred cleanly as a Phase 11 release switch in `docs/MANUAL_STEPS.md`.
