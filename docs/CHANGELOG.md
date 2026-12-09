# Changelog (`docs/CHANGELOG.md`)

All notable changes to *Amrit Snan — Nashik Simhastha* will be documented in this file.

## [0.7.0-ramkund-docs] — 2026-12-09 (Ramkund Digital Twin Integration & Full Documentation Suite)

### Added & Updated
- **Blender-to-Unity Digital Twin Integration (`Ramkund_Blender_Master/`, `Assets/_Snan/Art/Environment/`, `Assets/_Snan/Editor/`, `Assets/_Snan/Scenes/Ram_kund1.unity`)**:
  - Imported all 9 modular, lighting-independent FBXs (`01_TERRAIN`..`10_STREET_PROPS`) from `Ramkund_Blender_Master/Unity_Exports/` into `Assets/_Snan/Art/Environment/Models/`.
  - Added `SnanRamkundImporter` (`Snan > Setup > Import Ramkund FBXs & Extract Materials`) extracting `.fbm` textures + `67` editable URP Lit `.mat` assets into `Models/Materials/`, configuring foliage Alpha Clipping (`Cutoff = 0.38`, double-sided) and GPU Instancing, and generating `Assets/_Snan/Art/Environment/Materials/Snan_GodavariWater.mat` (`Snan/Water`).
  - Added `SnanRamkundSceneBuilder` (`Snan > Setup > Build Ram_kund1 Scene`) creating `Assets/_Snan/Scenes/Ram_kund1.unity` (Build Settings index `3`) with completely unpacked `GODAVARI_ENVIRONMENT`, `Ground` layer + `MeshCollider` + `Static` + XR `TeleportationArea` on terrain/ghats/roads, trunk `CapsuleCollider`s on `VEG_TREE_*`, `5` `WaterZone` + `WaterSurfaceBinder` river zones, raycast `PlayerSpawn` + `6` `RitualAnchor`s around `Plaza_Ramghat_Main` and `Water_Ramkund_LaxmanKund`, daylight `Directional Light`, and `SnanSceneValidator` verification (`2,984` `MeshRenderer`s, `0` null materials, `0` errors, `0` warnings in `Logs/RamkundBuild5.log`).
  - Updated `SnanFlatPlayer.prefab` (`SnanPlayerPrefabCreator`) with `CharacterController.stepOffset = 0.48f` for effortless movement across real Ramkund stone ghat steps.
- **Comprehensive Onboarding & Architecture Documentation (`README.md`, `docs/`, `Ramkund_Blender_Master/Documentation/`, `Assets/_Snan/Fonts/`, `Tools/PrebakeText/`)**:
  - Created root `README.md` with quick-start playtesting, controls, Editor menu workflows, current status, and documentation map.
  - Created `docs/ARCHITECTURE.md` documenting the full `17`-assembly DAG, `20` `EventBus` events & `Services` contracts, subsystem summary, Blender-to-Unity pipeline, and complete live `cmd /c tree /f /a` listing with path-exact per-file/per-folder descriptions across all `215` directories and `1,245` non-`.meta` files.
  - Created/verified `docs/SCENES.md` covering all `12` `.unity` scenes (`4` build scenes + `SampleScene.unity` + `7` legacy reference scenes in `Imported_GodaAarti/`), including direct-Play `Boot` fallback behavior and `Ram_kund1` lighting/NPC notes.
  - Updated `docs/PROGRESS.md`, `docs/DECISIONS.md` (`D32–D36`), `docs/ENVIRONMENT_INTEGRATION.md`, `docs/MANUAL_STEPS.md`, `docs/CREDITS.md` (synced to `Assets/_Snan/Resources/CREDITS.txt`), `docs/L10N_REVIEW.md`, `Assets/_Snan/Fonts/README.md`, `Tools/PrebakeText/README.md`, `Ramkund_Blender_Master/Documentation/{Asset_Manifest,Hierarchy_And_Naming}.md`, and added an onboarding status header to `Shahi-Snan-XR_Master-Project-Document.md`.

## [0.6.0-phase10] — 2026-12-08 (Phase 10 NPC / Procession / Deepdaan — P1)

### Added & Updated
- **Phase 10 — NPCs, Procession & Deepdaan (`Snan.Core`, `Snan.NPC`, `Snan.Water`, `Snan.Ritual`, `Snan.Editor`, `Assets/_Snan/Prefabs/{NPC,Props,Markers}/`)**:
  - Added `SplineFollower` (`Snan.NPC`) supporting `Loop`, `PingPong`, and `Once` traversal along `UnityEngine.Splines.SplineContainer`, configurable `speed`, `easeInOut` / custom `AnimationCurve`, `initialOffset01` spacing, `alignRotation` with finite-difference fallback for zero-tangent endpoints, `PauseChanged` handling, and zero `Update()` allocations.
  - Added `AmbientBather` (`Snan.NPC`) driving an `Idle -> Pray -> Dip -> Idle` FSM with configurable durations, safe `Animator.StringToHash` parameter hooks (`Speed`, `IsPraying`, `IsDipping`), procedural `Visual` transform fallback when `Animator` is null, and optional `ProcessionConchTriggered` gating (`waitForProcessionConch`).
  - Added `ProcessionDirector` (`Snan.NPC`) pooling/spacing `N` procession groups along `ProcessionPath`, playing optional looping audio safely when clip is null, and triggering `Conch_Placeholder.wav` (`"conch"`) + `HapticPreset.Conch` + `EventBus.Publish(new ProcessionConchTriggered(...))` upon completion.
  - Added `FloatingOffering` and `FloatingOfferingPool` (`Snan.Water`) using `WaterZone`'s zero-GC static registry for wave bobbing (`IWaterSurface.GetHeight + sin`) and downstream drift (`IWaterSurface.GetFlow`), Perlin-noise flicker on optional `Light` with `shadows = LightShadows.None` forced in `Awake`/`OnValidate`/`Launch`, and automatic pool release on bounds exit or `maxLifetime`.
  - Added `DeepdaanStep` (`Snan.Ritual`) and wired `RitualDirector` for `Step_09_deepdaan`: interacting at `RitualAnchor_Deepdaan` launches a pooled `FloatingDiya` onto `WaterZone`, plays `Splash_Small` + haptic + SFX, and advances to `exit` (preserving `Skip` and optional timer fallback).
  - Created `SnanNpcAndPropCreator` (`Snan > Setup > Create NPC & Prop Prefabs`) generating `CapsuleBather.prefab`, `ProcessionGroupPlaceholder.prefab`, and `FloatingDiya.prefab`; updated `SnanMarkerPrefabCreator`, `SnanSceneBuilder`, and `SnanSceneValidator` across `01_Experience.unity` and `99_Sandbox_Test.unity`.
  - Added `Assets/_Snan/Tests/Editor/Phase10NpcAndDeepdaanTests.cs` (9 Phase 10 EditMode tests; **61/61** total EditMode tests passing), verified WebGL (`64` assemblies) & Android (`67` assemblies) player compilation, and ran live Play-Mode probes in `99_Sandbox_Test.unity` and `01_Experience.unity`.
  - Fixed `SplineFollower.ManualUpdate` for `ProcessionDirector` (eliminating Play-Mode 2x double-stepping), `OnEnable` pause-state sync across `SplineFollower`/`AmbientBather`/`ProcessionDirector`/`FloatingOffering`, `FloatingOfferingPool.ReleaseAll()` state reset, lazy `AmbientBather` `Animator` parameter probing & base-pose preservation, and `Ambience` mixer routing on `ProcessionPath`'s `AudioSource`.
  - Updated `docs/ENVIRONMENT_INTEGRATION.md`, `docs/PROGRESS.md`, `docs/DECISIONS.md`, and `docs/CHANGELOG.md`.

## [0.5.0-phase9] — 2026-12-08 (Phase 9 VR Rig — P1)

### Added & Updated
- **Phase 9 — VR Rig (`Snan.Player`, `Snan.Water`, `Snan.Interaction`, `Snan.UI`, `Snan.Editor`, `Assets/_Snan/Prefabs/Player/`)**:
  - Added `XRRigController` (`#if SNAN_XR && !UNITY_WEBGL`) wrapping XRI 3.7.0 `XROrigin`, `LocomotionMediator`, `ContinuousMoveProvider`, `GravityProvider`, `SnapTurnProvider` (30°), `ContinuousTurnProvider`, `TeleportationProvider`, dominant/off-hand `NearFarInteractor` + `TeleportRayInteractor`, `HapticImpulsePlayer`, and seated floor offset (`0.45 m`).
  - Added `PlatformRigSwitcher` (`IRigSwitcherService`) enforcing single-rig exclusivity (`FlatPlayer` vs `SnanXRRig`), clean `FlatPlayer` default fallback when no XR headset is connected, and synchronized handoff of `AudioListener`, `SubmersionDetector`, `WadingController`, `InteractionProbe`, `IHapticsService`, `EventSystem` (`InputSystemUIInputModule` vs `XRUIInputModule`), and `CanvasModeSwitcher` via `ActiveRigChanged`.
  - Added `VrComfortVignette` + stereo-safe `Snan/VrComfortVignette` URP unlit shader (`MaterialPropertyBlock`, zero post-processing, zero `Update` allocations, honoring `MoveVignette` and `ReduceMotion`).
  - Added `AssistedDip` (strictly optional on explicit `Dip` input; `FadeCanvas` fade-out -> instant `CameraOffset` Y-teleport -> `>= 0.65 s` hold -> instant Y-restore -> fade-in; never smooth vertical camera animation) while preserving automatic 6DoF physical head-lowering Snan (`SubmersionDetector` -> `SubmergedChanged` -> `DipCounter`) with zero button press required.
  - Added `HandWaterInteraction` tracking left/right VR hands crossing `WaterZone` (`RipplePool`, `SplashVFX`, `HapticPreset.SurfaceBreak`, and speed-scaled `IHapticsService.Continuous` up to `0.35`).
  - Fixed `InteractionProbe` XRI 3.7.0 `UnityEngine.XR.Interaction.Toolkit.Inputs.Readers` import, guarded against double tap-activation between `OnXrSelectEntered` and `StepProbe` on the same frame, and guarded all `SNAN_XR` Editor/Runtime blocks with `!UNITY_WEBGL`.
  - Hardened Phase 9 XR runtime edge cases: per-hand independent continuous haptic throttling in `HapticsService`, snap-turn pulse hold duration in `VrComfortVignette`, `LateUpdate`/`Start` seated floor-offset persistence in `XRRigController` against `XROrigin.MoveOffsetHeight` resets, 6DoF `ActiveHeadTransform` facing checks in `ArghyaStep` and `RitualAnchor`, `IRigSwitcherService` resolution in `PlayerSpawnPoint` and `BoundsGuard`, and explicit `sharedUnderwater`/`sharedDroplets` + per-rig water-stack enablement in `PlatformRigSwitcher`.
  - Generated `Assets/_Snan/Prefabs/Player/SnanFlatPlayer.prefab` and `SnanXRRig.prefab` via `SnanPlayerPrefabCreator` (`Snan > Setup > Create Player Prefabs`), and wired `PlatformRigSwitcher`, `SnanXRRig`, `XRInteractionManager`, `XRUIInputModule`, and `TeleportationArea` (on `Ground` colliders) into `01_Experience.unity` and `99_Sandbox_Test.unity`.
  - Added `Assets/_Snan/Tests/Editor/Phase9VrRigTests.cs` (13 Phase 9 EditMode tests; **52/52** total EditMode tests passing).

## [0.4.0-phases7-8] — 2026-12-08 (Phases 7–8 Ritual, Atmosphere, UI Palette/Mode/Mantra & Environment Contract)

### Added & Updated
- **UI Palette, Main Menu Modes & Mantra Audio (`Snan.UI`, `Snan.Settings`, `Snan.Platform`)**:
  - Updated `ThemeSO`, `SnanUiSpriteGenerator`, `SnanUiBuilder`, and `SnanSceneBuilder` to the user's `#2B0549 / #7B297D / #E87888 / #EEC48B / #EAE8E5` palette across all 14 UI screens, `00_Boot`, `01_Experience`, `99_Sandbox_Test`, and `SnanUIRoot.prefab` with WCAG-checked high-contrast text pairings.
  - Added `PlayModePreference { Flat, VR }` to `SettingsModel`/`ISettingsService`, `PlatformInfo.TryEnsureXRInitialized()`, and **Flat Mode** / **VR Mode** selector buttons on `MainMenuScreen` with graceful localized status messaging when no XR headset/runtime is active.
  - Wired `Assets/_Snan/Audio/Mantras/SNAAN_MANTRA_-_Gange_Cha_Yamune_Chaiva_-_Mantra_to_Chant_Before_Bathing_for_Good_Health_and_Purity.wav` into `Step_06_mantra.asset`, `MantraPlayer`, and `MantraPanel`, and added a **"Mantra Music: Play/Pause"** toggle button directly on `MantraPanel` (plus quick `Mantra (M)` access button on `HudController`).
- **Phase 7 — Ritual & Atmosphere (`Snan.Ritual`, `Snan.Atmosphere`, `Snan.Core`)**:
  - Added `RitualStepSO`, `RitualSequenceSO`, `DipCounter` (`ITimeProvider`-injectable, `>= 0.6 s` submerged + `1.5 s` cooldown, single authoritative `DipCompleted` source shared by flat-screen and VR 6DoF head-lowering), `RitualDirector`, `ArghyaStep` (`±35°` East facing check), `MantraPlayer` (`IMantraService`), and `SnanRitualDataCreator` (`Snan > Setup > Create Ritual Data`) creating all 10 steps + `RitualSequence.asset` + `AtmosphereProfile.asset`.
  - Added `AtmosphereProfile`, `AtmosphereAnchor`, and `AtmosphereController` (`IAtmosphereService`, zero-GC dawn lerp preserving `UnderwaterEffect` fog while submerged and restoring current dawn fog upon emerge).
- **Phase 8 — Environment Integration Contract (`Snan.Ritual`, `Snan.NPC`, `Snan.Editor`, `Assets/_Snan/Prefabs/Markers/`)**:
  - Added `PlayerSpawnPoint`, `BoundsGuard`, `NpcPathMarker`, `ProcessionPathMarker`, gizmos/`OnValidate()` across all marker components, `SnanMarkerPrefabCreator` (`Snan > Setup > Create Marker Prefabs` generating all 14 marker prefabs), `SnanSceneValidator` (`Snan > Validate Scene`), and `docs/ENVIRONMENT_INTEGRATION.md`.
  - Created `Assets/_Snan/Scenes/01_Experience.unity`, wired full ritual flow into `99_Sandbox_Test.unity`, and registered `00_Boot`, `01_Experience`, and `99_Sandbox_Test` in `EditorBuildSettings.scenes`.
  - Expanded `en/hi/mr.json` to **147 keys** with 100% parity and updated `docs/DECISIONS.md`, `docs/CREDITS.md`, `docs/L10N_REVIEW.md`, `docs/MANUAL_STEPS.md`, and `docs/PROGRESS.md`.

## [0.3.0-phases4-6] — 2026-12-08 (Phases 4–6 UI Shell, Water Systems, Audio & Haptics)

### Added & Updated
- **Phase 4 — UI Shell (`Snan.UI`, `Snan.Editor`, `Assets/_Snan/UI/`, `Assets/_Snan/Prefabs/UI/`)**:
  - Added `ThemeSO`, `ScreenBase` (calm 150–250 ms ease-out fades honoring `ReduceMotion`), `UIManager` (`IUIService` stack + pause/Escape handling + notice toasts), `CanvasModeSwitcher` (1920×1080 Screen Space Overlay vs 1.6 m World Space XR canvas with `SNAN_XR && !UNITY_WEBGL`), `FadeCanvas`, and `Snan_UI_Ornament.shader` (polar-coordinate rotation).
  - Implemented all 14 UI screens (`ClickToBeginScreen`, `LanguageSelectScreen`, `MainMenuScreen`, `DipCountPickerScreen`, `HudController`, `MantraPanel`, `SubtitleBar`, `PauseScreen`, `SettingsScreen`, `ControlsHelpScreen`, `OutroScreen`, `CreditsScreen`, `LoadingScreen`, `MobileBlockedScreen`).
  - Added `SnanUiSpriteGenerator` (`Snan > Generate > UI Sprites`) and `SnanUiBuilder` (`Snan > Setup > Build UI`) generating 7 sprites/icons, `SnanDefaultTheme.asset`, 14 individual screen prefabs, `FadeCanvas.prefab`, `SnanUIRoot.prefab`, and synced `Assets/_Snan/Resources/CREDITS.txt`.
  - Expanded `en/hi/mr.json` from 63 to **127 keys** with 100% key and placeholder parity.
- **Phase 5 — Water Systems (`Snan.Water`, `Snan.Player`, `Assets/_Snan/Shaders/`, `Assets/_Snan/Prefabs/{Water,VFX}/`)**:
  - Added `Snan_Water.shader` (`Cull Off` two-sided underside tint, dual scrolling normals, fresnel opacity, sky reflection, vertex-color depth/foam, zero `_CameraDepthTexture` or grab pass), `Snan_Ripple.shader`, `Snan_Droplets.shader`, and `SnanWaterTextureGenerator` (`Snan > Generate > Water Textures`).
  - Added `IWaterSurface`, `WaterZone` (`[ExecuteAlways]` zero-alloc static registry), `WaterSurfaceBinder`, `SubmersionDetector` (±0.02 m hysteresis), `UnderwaterEffect` (exponential fog with exact `RenderSettings` capture/restore + URP `ColorAdjustments`/`Vignette` Volume + bubbles), `LensDroplets` (4 s emerge fade), `RipplePool` (24-quad pool), `SplashVFX` (pooled particles), `WadingController` (depth slowdown 1.0 → 0.55 + stride ripples), and `DipSequence` (lower/hold/rise + `ReduceMotion` shortening preserving ≥ 0.6 s submersion).
  - Generated `WaterSurfaceMesh.asset` (16×16 vertex-colored depth/foam mesh), `WaterZone.prefab`, `WaterSurface.prefab`, `RipplePool.prefab`, `Splash_Small.prefab`, `Splash_Large.prefab`, `Droplets_Head.prefab`, `UnderwaterBubbles.prefab`, and `LensDroplets.prefab`.
- **Phase 6 — Audio & Haptics (`Snan.Audio`, `Snan.Haptics`, `Assets/_Snan/Audio/`)**:
  - Added `AudioService` (`IAudioService`, `LinearToDecibels`, 12-source SFX pool, UI/Voice sources, Music −8 dB / Ambience −4 dB ducking, automatic fallback scaling if mixer params are unexposed), `StemPair`, `UnderwaterAudioBlend` (0.15 s WebGL-safe dry/muffled crossfade + rumble + `#if !UNITY_WEBGL` snapshots), `AmbientZone`, `FootstepSurfaces`, `SubtitleSource`, and `HapticsService` (`IHapticsService`, XRI 3.x `HapticImpulsePlayer` under `#if SNAN_XR && !UNITY_WEBGL` + `Gamepad.current` rumble + settings scaling).
  - Added `SnanAudioPlaceholderGenerator` (12 DO-NOT-SHIP procedural `.wav` clips) and `SnanAudioMixerCreator` (`SnanMixer.mixer` with 6 groups, 6 exposed params, `Normal`/`Underwater` snapshots).
- **Scene Wiring, Verification & Docs**:
  - Imported TMP Essential Resources (`Assets/TextMesh Pro/`), generated 7 primary Dynamic SDF font assets (`Snan > Fonts > Generate TMP Font Assets`), registered Devanagari + Latin global fallbacks in `TMP Settings`, and wired `ThemeSO` display/body/mantra fonts across all UI prefabs, `00_Boot`, and `99_Sandbox_Test`.
  - Fixed `HudController` `"dips"` instruction formatting (`{0} / {1}`), `CreditsScreen` dynamic ScrollRect content sizing, `DipCountPickerScreen` `ReduceMotion` ornament guard, `AudioService` non-mixer `MasterVolume` fallback scaling, `FlatPlayerController` non-gameplay `Tab`/locomotion guard, and `UIManager` Gamepad `B`/`Start` + `F1` screen guard.
  - Updated `SnanSceneBuilder` (`Snan > Setup > Build Phase 1-6 Scenes`) wiring `00_Boot.unity` and `99_Sandbox_Test.unity` (6-step ghat into `GodavariWaterZone` + `WaterSurface`, full player water/audio/vfx stack, `RiverAmbientZone`, `UnderwaterAudioBlend`, `SnanUIRoot`).
  - Verified Editor/WebGL/Android compilation (0 errors), shader compilation (0 messages), **28/28** EditMode tests passing, and live Unity Play-Mode probes covering UI flow, settings sliders, wading, `ReduceMotion` dip submersion/fog restoration, emerge droplets, audio crossfade, and haptics.

## [0.2.0-phases1-3] — 2026-12-08 (Phases 1–3 Systems Layer)

### Added
- **Phase 1 — Core & Platform (`Snan.Core`, `Snan.Platform`, `Plugins/WebGL/`)**:
  - Added zero-allocation `EventBus`, O(1) `Services` locator, `ExperienceStateMachine` (9 states + `Paused` overlay flag), `SaveSystem` (`snan.settings.v1`), `GameBootstrap` (`DontDestroyOnLoad`), and core service contracts (`IAudioService`, `ILocalizationService`, `ISettingsService`, `IInputRouter`, `IHapticsService`, `IUIService`, `IBootstrapModule`).
  - Added `PlatformInfo` + `PlatformBootstrapModule` + `Assets/_Snan/Plugins/WebGL/SnanPlatform.jslib` (`Snan_IsMobileBrowser`, `Snan_GetBrowserLanguage`, `Snan_IsPointerLocked`).
  - Generated `Assets/_Snan/Scenes/00_Boot.unity` via `SnanSceneBuilder` with `[SnanBootstrap]` and "Click to Begin" user-gesture screen (`BootScreenController`).
- **Phase 2 — Input, Flat Player & Interaction (`Snan.Input`, `Snan.Player`, `Snan.Interaction`, `Snan.UI`)**:
  - Created `Assets/_Snan/Input/SnanInputActions.inputactions` (`Player` + `UI` maps, KBM/Gamepad/XR bindings + all XR hand actions).
  - Added `InputRouter` (auto scheme detection, zero-alloc cached glyph lookup, WebGL pointer-lock loss pause & focus mute).
  - Added `FlatPlayerController` (`CharacterController` walk/sprint/crouch, look sensitivity/invertY/FOV, `CameraRoot`) and `HeadBob` (`ReduceMotion`-aware).
  - Added `IInteractable`, `RitualAnchor`, `HoldToConfirm`, `InteractionProbe` (center-screen `SphereCast` + inside-trigger anchor fallback + `SNAN_XR` hook), and `InteractionPrompt` (radial hold ring + glyph).
  - Generated `Assets/_Snan/Scenes/99_Sandbox_Test.unity` with `Ground` plane, `FlatPlayer`, interactable `SandboxRitualAnchor`, radial hold prompt, and Gate-0 Devanagari panel.
- **Phase 3 — Localization, Settings & Gate-0 Spike (`Snan.Localization`, `Snan.Settings`, `Snan.UI`, `Tools/PrebakeText/`)**:
  - Seeded `Assets/_Snan/Resources/Localization/{en,hi,mr}.json` (63 keys with 100% parity) + `FlatJsonParser`, `LocalizationService`, `LocalizedAudioSet`, `LocalizedSpriteSet`, and `Snan > Localization > Validate`.
  - Added `ITextRenderer`, `TmpTextRenderer`, `PrebakedTextRenderer`, `LocalizedText`, `Gate0SandboxController`, `Snan > Fonts > Generate TMP Font Assets`, and `Tools/PrebakeText/prebake_strings.py` + `README.md`.
  - Added `SettingsModel`, `SettingsService`, `SettingsApplier`, and `QualityService` (2s startup WebGL frame-time sampler).
- **Verification & Docs**:
  - Added 13 Edit-mode NUnit tests (`Assets/_Snan/Tests/Editor/`); all 13 passed in Unity Test Runner.
  - Added `docs/L10N_REVIEW.md` and updated `docs/PROGRESS.md`, `docs/DECISIONS.md`, and `docs/MANUAL_STEPS.md`.

## [0.1.0-phase0] — 2026-12-07 (Phase 0 Setup)

### Added
- **Packages (`Packages/manifest.json`)**: Added and resolved `com.unity.cinemachine` (`3.1.8`), `com.unity.shadergraph` (`17.5.0`), `com.unity.splines` (`2.9.2`), `com.unity.xr.interaction.toolkit` (`3.7.0`), `com.unity.xr.management` (`4.7.0`), `com.unity.xr.meta-openxr` (`2.7.0`), and `com.unity.xr.openxr` (`1.19.0`) on Unity `6000.5.0f1 (88b47c5e7076)` (with TextMeshPro bundled via `com.unity.ugui@2.5.0`).
- **Folder Structure (`Assets/_Snan/`, `Assets/Settings/`, `docs/`)**: Created the full Phase 0 folder layout, keeping `Assets/_Snan/Art/` empty except `Assets/_Snan/Art/README.txt` (human-owned boundary) and adding `Assets/_Snan/Fonts/README.md`.
- **Assembly Definitions (16 `.asmdef` files)**: Created non-circular module DAG (`Snan.Core` through `Snan.Debug` + Editor-only `Snan.Editor`) with `SNAN_XR` `versionDefines` on `com.unity.xr.interaction.toolkit` (`3.0.0`) and minimal `AssemblyInfo.cs` anchors for zero-warning compilation.
- **Editor Tooling (`Assets/_Snan/Editor/`)**: Added `SnanSetupPaths.cs` and `SnanSetupRunner.cs` exposing `Snan > Setup > Run All`, `1. Create Folder Structure`, `2. Configure Layers & Tags`, `3. Generate Assembly Definitions`, and `4. Validate Phase 0 Setup`.
- **Layers & Tags (`ProjectSettings/TagManager.asset`)**: Preserved built-in `Water` at layer 4, assigned user layers `Ground`, `Interactable`, `NPC`, and `Player`, and verified built-in tags `Player` and `MainCamera`.
- **Documentation (`docs/`)**: Initialized `docs/DECISIONS.md` (Phase 0 decisions + C1–C18 conflict log), `docs/MANUAL_STEPS.md`, `docs/CREDITS.md`, and `docs/CHANGELOG.md`.
