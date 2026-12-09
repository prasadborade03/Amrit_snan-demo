# Unity Scenes Guide (`docs/SCENES.md`)

**Project:** *Amrit Snan — Nashik Simhastha* (`c:\Users\PRASAD BORADE\unity\Amrit_Snan`)  
**Unity Version:** `6000.5.0f1` (URP `17.5.0`)  
**Total `.unity` Scenes in Workspace:** `12` (`4` active build scenes under `Assets/_Snan/Scenes/`, `1` URP template scene, and `7` third-party/legacy reference scenes under `Assets/Imported_GodaAarti/`)

See [`docs/ARCHITECTURE.md`](ARCHITECTURE.md) for the code architecture and full annotated file tree, and [`docs/ENVIRONMENT_INTEGRATION.md`](ENVIRONMENT_INTEGRATION.md) for the marker/layer integration contract.

---

## 1. Build Settings & Active Scene Registry (`ProjectSettings/EditorBuildSettings.asset`)

| Build Index | Enabled | Scene Path | Exact File Size | Root Objects | Purpose | Generator / Owner |
|---|---|---|---|---|---|---|
| `0` | Yes (`1`) | `Assets/_Snan/Scenes/00_Boot.unity` | `67,818` B | `4` | Persistent bootstrap, mobile browser guard, user-gesture entry | `SnanSceneBuilder.BuildBootScene` |
| `1` | Yes (`1`) | `Assets/_Snan/Scenes/01_Experience.unity` | `167,315` B | `14` | Modular gameplay/ritual scene with starter graybox environment (`StarterGhatEnvironment`) | `SnanSceneBuilder.BuildExperienceScene` |
| `2` | Yes (`1`) | `Assets/_Snan/Scenes/99_Sandbox_Test.unity` | `273,980` B | `16` | Developer QA sandbox for Gate-0 Devanagari spike (`Tmp` vs `Prebaked`), input/water/ritual testing | `SnanSceneBuilder.BuildSandboxScene` |
| `3` | Yes (`1`) | `Assets/_Snan/Scenes/Ram_kund1.unity` | `11,546,918` B (`~11.01` MiB) | `14` | Production-integrated Godavari Ghat / Ramkund Panchavati digital twin (9 unpacked modular FBXs + full gameplay/VR/ritual stack) | `SnanRamkundSceneBuilder.BuildRamKund1Scene` |

> **Validator Contract:** Active gameplay scenes (`01_Experience.unity`, `99_Sandbox_Test.unity`, `Ram_kund1.unity`) are verified with **`Snan > Validate Scene`** (`SnanSceneValidator`), confirming required markers, layers (`Water = 4`, `Ground = 8`, `Interactable = 9`, `NPC = 10`, `Player = 11`), non-trigger walkable colliders, and core managers with `0` errors.

---

## 2. Core Playable Scenes (`Assets/_Snan/Scenes/`)

### 2.1 `Assets/_Snan/Scenes/00_Boot.unity` (Build Index `0`)
- **Role:** Application entry scene. Hosts the persistent `DontDestroyOnLoad` bootstrap object and satisfies WebGL browser autoplay/pointer-lock policies with a mandatory user-gesture button (**Click to begin**).
- **Root GameObjects (`4`):**
  1. `[SnanBootstrap]` — Runs `GameBootstrap` (`[DefaultExecutionOrder(-500)]`) and deterministic `IBootstrapModule` startup chain (`0 -> 10 -> 20 -> 30 -> 40 -> 50`):
     - `PlatformBootstrapModule` (detects desktop/WebGL browser/mobile/OpenXR runtime via `PlatformInfo` and `SnanPlatform.jslib`)
     - `SettingsBootstrapModule` (`SaveSystem` `snan.settings.v1`)
     - `LocalizationBootstrapModule` (`en`, `hi`, `mr` flat JSON loader)
     - `InputRouter` (`SnanInputActions.inputactions`)
     - `QualityService` + `SettingsApplier`
     - Persistent `AudioService` (`SnanMixer.mixer`), `SubtitleSource`, `HapticsService`, and child `MusicSource` (`Tanpura_Drone.wav`)
  2. `BootCanvas` — Driven by `BootScreenController`; displays title, provisional disclaimer, mobile browser notice (`MobileNoticeText`) when `PlatformInfo.IsMobileBrowser` triggers, and `BeginButton`.
  3. `EventSystem` — `EventSystem` + `InputSystemUIInputModule` (plus disabled `XRUIInputModule`) for UI event routing prior to loading gameplay scenes.
  4. `Main Camera` — Clean backdrop camera (`#2B0549` solid clear color) with `AudioListener` for initial boot UI.
- **Scene Transitions:**
  - Clicking **Click to begin** unlocks WebGL `AudioContext` and calls `GameBootstrap.BeginFromUserGesture()`, transitioning to `GameBootstrap.experienceSceneName` (or `fallbackSandboxSceneName = "99_Sandbox_Test"` if missing from Build Settings) and setting `ExperienceState.LanguageSelect` -> `MainMenu` -> `DipCountPicker` -> `FreeRoam`/`Ritual`.
  - **Current Serialized Target:** On `[SnanBootstrap]` inside `00_Boot.unity`, `experienceSceneName` is currently serialized as **`01_Experience`**. Update this field to `Ram_kund1` when switching the default release entry flow to the Ramkund digital twin (tracked in [`docs/MANUAL_STEPS.md`](MANUAL_STEPS.md)).

---

### 2.2 `Assets/_Snan/Scenes/01_Experience.unity` (Build Index `1`)
- **Role:** Primary script-assembled modular experience scene featuring all runtime systems, 14 environment contract markers, dual Flat/VR player rigs, NPCs, rituals, and the starter graybox ghat (`StarterGhatEnvironment`) serving as a clean systems baseline alongside `Ram_kund1.unity`.
- **Root GameObjects (`14`):**
  1. `[SnanBootstrap]` — Fallback bootstrap instance (self-destructs cleanly if loaded after `00_Boot.unity`).
  2. `[SnanManagers]` — Hosts `RitualDirector` (wired to `Assets/_Snan/Data/Ritual/RitualSequence.asset`), `MantraPlayer`, and `AtmosphereController` (wired to `AtmosphereProfile.asset`). *(Note: `DipCounter` is an internal plain C# class instantiated by `RitualDirector` and registered in `Services` as `IDipCounter`.)*
  3. `[SnanMarkers]` — All 14 contract markers from `Assets/_Snan/Prefabs/Markers/`:
     - `PlayerSpawn` (`PlayerSpawnPoint` at `(0, 0.05, -3.5)`)
     - `WaterSurface` (`WaterSurfaceBinder` at `(0, -0.25, 13.0)`, scale `(2.4, 1, 1.8)`) & `WaterZone` (`Water` layer trigger, size `(24, 1.5, 18)`)
     - `RitualAnchor_Pranam` (`id="pranam"` at `(0, 0.8, 2.2)`)
     - `RitualAnchor_Sankalp` (`id="sankalp"` at `(0, 0.8, 3.6)`)
     - `RitualAnchor_Enter` (`id="enter"` at `(0, -0.1, 6.2)`)
     - `RitualAnchor_DipArea` (`id="dip"` at `(0, -0.1, 12.2)`, shared by `sprinkle` and `dips`)
     - `RitualAnchor_Arghya` (`id="arghya"`, `ArghyaStep` at `(0, -0.1, 9.8)` facing East `yaw = 90°`, `±35°` tolerance)
     - `RitualAnchor_Deepdaan` (`id="deepdaan"`, `DeepdaanStep` at `(2.6, -0.1, 8.2)`)
     - `RiverAmbientZone` (from `AudioZone.prefab`: `AmbientZone` + `StemPair` dry/muffled river audio at `(0, -0.25, 11)`)
     - `NPCPath` (`NpcPathMarker` + closed `SplineContainer`)
     - `ProcessionPath` (`ProcessionPathMarker` + `SplineContainer` + `ProcessionDirector` + `AudioSource`)
     - `SunDirection` (`AtmosphereAnchor` synced to `Directional Light`)
     - `PlayableBounds` (`BoundsGuard` trigger box covering starter ghat + kund)
  4. `[SnanPlayerRigSwitcher]` — Runs `PlatformRigSwitcher` (`[DefaultExecutionOrder(-350)]`) managing single-rig exclusivity between root `FlatPlayer` and root `SnanXRRig`.
  5. `FlatPlayer` — Instantiated `SnanFlatPlayer.prefab` (`FlatPlayerController`, `CharacterController.stepOffset = 0.48f`, `HeadBob`, `InteractionProbe`, `FootstepSurfaces`, `WadingController`, `DipSequence`, plus child `CameraRoot/PlayerCamera` with `SubmersionDetector`, `UnderwaterEffect`, `LensDropletsQuad`, `UnderwaterBubbles`).
  6. `SnanXRRig` — Instantiated `SnanXRRig.prefab` (disabled in EditMode by default; `XRRigController`, `XROrigin`, `GravityProvider`, `ContinuousMoveProvider`, `SnapTurnProvider`, `ContinuousTurnProvider`, `TeleportationProvider`, `LeftHand`/`RightHand` `NearFarInteractor` + `TeleportRayInteractor` + `HapticImpulsePlayer`, `VrComfortVignette`, `AssistedDip`, `HandWaterInteraction`).
  7. `[SnanNPCs]` — `CapsuleBather_Walker_1..2` (looping along `NPCPath`) and `CapsuleBather_Riverside_1..2` (waiting on `ProcessionConchTriggered`).
  8. `StarterGhatEnvironment` — Built-in graybox `GhatPlaza`, `GhatStep_1..6` (`-0.2 m` drops), and `KundFloor` (layer `Ground`, Static flags set, XR `TeleportationArea`).
  9. `WaterVFX` — `RipplePool` (`24` pooled quads), `SplashVFX` (`Splash_Small`, `Splash_Large`, `Droplets_Head`), and child `DeepdaanDiyaPool` (`FloatingOfferingPool` prewarmed with `FloatingDiya.prefab`).
  10. `UnderwaterAudioBlend` — Subscribes to `SubmergedChanged`, crossfades `RiverAmbientZone`'s `StemPair` dry/muffled stems over `0.15 s`, fades in `Underwater_Rumble`, and switches `SnanMixer.mixer` `Normal`/`Underwater` snapshots outside WebGL.
  11. `SnanUIRoot` — Instantiated `SnanUIRoot.prefab` (`UIManager`, `CanvasModeSwitcher`, `FadeCanvas`, notice toast, and all `14` `ScreenBase` panels). *(When pressing Play directly in a gameplay scene without `BootScreenController`, `GameBootstrap` initializes in `ExperienceState.Boot`, `UIManager` enables `HudController`, and `RitualDirector` auto-starts immediately; press `F1` to open `MainMenuScreen`.)*
  12. `EventSystem` — Switches between `InputSystemUIInputModule` (Flat) and `XRUIInputModule` (XR) via `PlatformRigSwitcher`.
  13. `XR Interaction Manager` — XRI `3.7.0` coordinator for `SnanXRRig` rays and teleportation interactors.
  14. `Directional Light` — Controlled dynamically by `AtmosphereController` across `DawnProgress` (`0 -> 1`).

---

### 2.3 `Assets/_Snan/Scenes/99_Sandbox_Test.unity` (Build Index `2`)
- **Role:** Full-featured QA, localization, and systems verification sandbox scene. Contains all 14 core hierarchies of `01_Experience.unity` plus 2 explicit developer test helpers.
- **Root GameObjects (`16`):**
  - All `14` core root hierarchies equivalent to `01_Experience.unity` (`[SnanBootstrap]`, `[SnanManagers]`, `[SnanMarkers]`, `[SnanPlayerRigSwitcher]`, `FlatPlayer`, `SnanXRRig`, `[SnanNPCs]`, `StarterGhatEnvironment`, `WaterVFX`, `UnderwaterAudioBlend`, `SnanUIRoot`, `EventSystem`, `XR Interaction Manager`, `Directional Light`), PLUS:
  15. `Gate0Canvas` (`Gate0SandboxController`) — Top-left overlay debug panel displaying the 3 canonical Devanagari test strings (`गङ्गे च यमुने चैव गोदावरि सरस्वति`, `क्षमा ज्ञान श्री कृष्ण`, `मराठी सेटिंग्ज उपशीर्षके`), hot-swap language buttons/keys (`1` EN / `2` HI / `3` MR), `Tmp` vs `Prebaked` renderer toggle (`4`), and cursor-lock toggle (`Tab`).
  16. `SandboxRitualAnchor` — Dedicated purple capsule `RitualAnchor` (`id="sandbox_test"`, `holdSeconds = 1.25`) at `(3.2, 1.0, 1.0)` next to spawn for isolated interaction testing.

---

### 2.4 `Assets/_Snan/Scenes/Ram_kund1.unity` (Build Index `3`)
- **Role:** Production reconstructed **Godavari Ghat — Panchavati & Ramkund, Nashik** digital twin scene integrating the custom Blender master (`Ramkund_Blender_Master/Ramkund_Godavari_Master.blend`) with all `Amrit Snan` gameplay, VR, water, audio, NPC, and ritual systems. Built cleanly by `SnanRamkundSceneBuilder.BuildRamKund1Scene()` (`Snan > Setup > Build Ram_kund1 Scene`) and validated with `0` errors and `0` warnings.
- **Root GameObjects (`14`):**
  1. `GODAVARI_ENVIRONMENT` — Completely unpacked, non-merged modular hierarchy (`PrefabUnpackMode.Completely`) imported from the 9 FBXs in `Assets/_Snan/Art/Environment/Models/`. Every building, sub-wall/roof/balcony/tank, temple, step, boat, barrier, shrub, and tree is an independent editable `GameObject`:
     - `01_TERRAIN`: `Terrain_Base`, `Terrain_Parks_Greenery`, `Terrain_BridgeBank_Grass` (Layer `Ground`, `MeshCollider`, `Static`, XR `TeleportationArea`).
     - `02_RIVER`: 5 water meshes (`Water_Ramkund_LaxmanKund`, `Water_Godavari_NorthWest`, `Water_UnderBridge_Channel`, `Water_GandhiTalav`, `Water_Godavari_East`) on `Water` layer with `Snan_GodavariWater.mat` (`Snan/Water` URP shader, olive-greenish-brown natural Godavari tone) and individual `WaterSurfaceBinder` components.
     - `03_GHATS`: Stepped ghats, plazas (`Plaza_Ramghat_Main`, `Ghat_Ramkund_Steps`, `Ghat_GandhiTalav_Steps`, `Ghat_TalavIsland_Steps`, `Ghat_GodavariEast_Steps`), weirs, `Footbridge_Godavari_South`, wet waterline trim, and underwater `Riverbed_Wading_Shelf` (Layer `Ground`, `MeshCollider`, `Static`, XR `TeleportationArea`).
     - `04_TEMPLES_PRESERVED`: All 15 original Nashik temples/landmarks preserved (`Landmark_Ramkund_Chakri`, `Landmark_Kapaleshwar_Mandir`, `Landmark_SundarNarayan_Mandir`, `Landmark_SitaKund_SilverMandir`, etc.; `MeshCollider`, `Static`).
     - `05_RESIDENTIAL_BUILDINGS`: Dense clustered 1–5 storey Maharashtrian wada and concrete/tin houses (`BLD_RES_*`) with separate child walls, roofs, sheds, shutters, balconies, and rooftop tanks (`MeshCollider`, `Static`).
     - `06_COMMERCIAL_BUILDINGS`: Mixed-use market shops (`BLD_COM_*`) with canvas awnings and upper floors (`MeshCollider`, `Static`).
     - `07_ROADS_AND_PATHWAYS`: `Road_Network_Asphalt`, `Bridge_Ahilyabai_Holkar`, `Ghat_Walkways_Stone`, `HolkarGhat_RiversideWhiteFence` (Layer `Ground`, `MeshCollider`, `Static`, XR `TeleportationArea`).
     - `08_VEGETATION`: 83 instanced Banyan/Peepal/Neem trees (`CapsuleCollider` trunk blockers, `Static`, URP Lit Alpha Clip `Cutoff = 0.38`, double-sided) + 200 shrubs (`shrub_02`, `wild_rooibos_bush`).
     - `10_STREET_PROPS`: 7 wooden boats (`PROP_BOAT_Wooden_001..007`), concrete barriers, Poly Haven benches, carts, brass pots/diyas (`MeshCollider`, non-static so props are freely movable).
  2. `[SnanMarkers]` — Placed/raycast onto live Ramkund geometry:
     - `PlayerSpawn`: `(-30.67, 0.80, -53.72)` on `Plaza_Ramghat_Main` facing the Kund steps.
     - **5 `WaterZone` Triggers (`Water` layer, `size.y = 2.20`):**
       - `WaterZone_Water_Ramkund_LaxmanKund` at `(-33.01, 0.00, -46.80)`, size `(77.24, 2.20, 36.81)`
       - `WaterZone_Water_Godavari_NorthWest` at `(103.18, 0.00, -98.67)`, size `(126.52, 2.20, 143.03)`
       - `WaterZone_Water_UnderBridge_Channel` at `(77.00, 0.00, -68.00)`, size `(71.50, 2.20, 61.50)`
       - `WaterZone_Water_GandhiTalav` at `(10.97, 0.00, -7.44)`, size `(139.68, 2.20, 138.60)`
       - `WaterZone_Water_Godavari_East` at `(-101.45, 0.00, 55.09)`, size `(66.25, 2.20, 215.22)`
     - **6 `RitualAnchor` Locations:**
       - `RitualAnchor_Pranam` (`pranam`): `(-31.26, 0.80, -52.61)`
       - `RitualAnchor_Sankalp` (`sankalp`): `(-31.96, 0.80, -51.29)`
       - `RitualAnchor_Enter` (`enter`): `(-33.01, -0.20, -49.30)`
       - `RitualAnchor_DipArea` (`dip`): `(-32.71, -0.61, -47.36)`
       - `RitualAnchor_Arghya` (`arghya`): `(-32.78, -0.61, -47.85)` (facing East `yaw = 90°`)
       - `RitualAnchor_Deepdaan` (`deepdaan`): `(-30.80, 0.80, -48.13)`
     - `RiverAmbientZone` (at `Water_Ramkund_LaxmanKund` center), `NPCPath` (over `Plaza_Ramghat_Main`), `ProcessionPath` (on far bank raycast to `Ground`), `SunDirection`, and `PlayableBounds` (automatically enveloping full `01_TERRAIN` bounds).
  3. `[SnanBootstrap]`, 4. `[SnanManagers]`, 5. `[SnanPlayerRigSwitcher]`, 6. `FlatPlayer` (`CharacterController.stepOffset = 0.48f` for stair climbing, spawned at `(-30.67, 0.80, -53.72)`), 7. `SnanXRRig` (disabled in EditMode by default, spawned at same plaza coordinate), 8. `[SnanNPCs]` (`CapsuleBather_Walker_1..2` traverse the repositioned `NPCPath` on `Plaza_Ramghat_Main`, while `CapsuleBather_Riverside_1..2` retain starter coordinates `(±4.2, -0.28, 7.6)` near Gandhi Talav), 9. `WaterVFX` (`RipplePool`, `SplashVFX`, `DeepdaanDiyaPool`), 10. `UnderwaterAudioBlend`, 11. `SnanUIRoot`, 12. `XR Interaction Manager`, 13. `EventSystem`, 14. `Directional Light` (EditMode daylight `rot=(46, -35, 0)`, `intensity=1.25`, `color=(1.0, 0.96, 0.89)` for scene editing; at PlayMode `Awake()`, `AtmosphereController` immediately applies `DawnProgress = 0` pre-dawn lighting/fog and lerps toward sunrise across ritual steps).
- **Verified Build Metrics (`Logs/RamkundBuild5.log`):** `2,984` `MeshRenderer`s (`2,973` serialized scene renderers + `11` prefab-nested renderers), `0` null material slots, `68` editable material assets (`67` extracted URP `.mat` assets in `Assets/_Snan/Art/Environment/Models/Materials/` + `1` `Snan_GodavariWater.mat` in `Assets/_Snan/Art/Environment/Materials/`), `SnanSceneValidator` passed with `0` errors and `0` warnings.

---

## 3. Template & Third-Party Reference Scenes (Not in BuildSettings)

| Scene Path | Size | Root Objects / Contents | Purpose & Status |
|---|---|---|---|
| `Assets/Scenes/SampleScene.unity` | `11,413` B | `3` roots (`Main Camera`, `Directional Light`, `Global Volume`) | Default Unity 6 URP blank template scene. Kept intact for template reference; not included in project builds. |
| `Assets/Imported_GodaAarti/_Scenes/AartiScene.unity` | `937,931` B | `46` roots (`17` scene objects: `Audio Source`, `aarti`, `Aartisetup`, `FrontCamera`, `bridge`, `Sideview`, `water`, `mainGate`, `XR`, `River`, `EventSystem`, `Audio Source (1)`, `Flowers`, `Fencing`, `StreetLight`, `Animations`, `Managers` + `29` prefab instances incl. `aarti area`, `BAHGAVA`, `SHIV JI`, `priest`, `thali`, `divliBig`, etc.) | Earlier prototype/reference Goda Aarti scene inside imported pack `Assets/Imported_GodaAarti/`. Kept purely for legacy asset reference; **not** part of the `_Snan` runtime pipeline. |
| `Assets/Imported_GodaAarti/Buildings/russian_buildings/scenes/demo_scene.unity` | `59,612` B | `30` roots (`Scene` + `29` `rus_build_*` building prefab instances) | Third-party asset pack demo scene bundled with `russian_buildings`. Unused at runtime. |
| `Assets/Imported_GodaAarti/AllSkyFree/Cartoon Base NightSky/Cartoon Base NightSky.unity` | `8,423` B | `2` roots (`Directional light` + `AllSkyFreeDemoEnvironment` prefab) | AllSkyFree asset-pack sample skybox scene. Unused at runtime. |
| `Assets/Imported_GodaAarti/AllSkyFree/Cold Night/Cold Night.unity` | `8,474` B | `2` roots (`Directional light` + `AllSkyFreeDemoEnvironment` prefab) | AllSkyFree asset-pack sample skybox scene. Unused at runtime. |
| `Assets/Imported_GodaAarti/AllSkyFree/Deep Dusk/Deep Dusk.unity` | `8,469` B | `2` roots (`Directional light` + `AllSkyFreeDemoEnvironment` prefab) | AllSkyFree asset-pack sample skybox scene. Unused at runtime. |
| `Assets/Imported_GodaAarti/AllSkyFree/Epic_GloriousPink/Epic_GloriousPink.unity` | `9,158` B | `2` roots (`Directional light` + `AllSkyFreeDemoEnvironment` prefab) | AllSkyFree asset-pack sample skybox scene. Unused at runtime. |
| `Assets/Imported_GodaAarti/AllSkyFree/Overcast Low/AllSky_Overcast4_Low.unity` | `8,616` B | `2` roots (`Directional light` + `AllSkyFreeDemoEnvironment` prefab) | AllSkyFree asset-pack sample skybox scene. Unused at runtime. |

---

## 4. Quick Developer How-To (Regenerating or Editing Scenes)

- **Rebuild Core Scenes (`00_Boot`, `01_Experience`, `99_Sandbox_Test`):** Run Unity Editor menu **`Snan > Setup > Build Scenes`** (`SnanSceneBuilder`). *(Note: `BuildScenes` rewrites `EditorBuildSettings.scenes` with those 3 scenes; run **`Snan > Setup > Build Ram_kund1 Scene`** afterward if you want `Ram_kund1.unity` kept at index `3`.)*
- **Re-import Ramkund Blender FBXs & Rebuild `Ram_kund1.unity`:**
  1. Replace or update `.fbx` files in `Assets/_Snan/Art/Environment/Models/`.
  2. Run **`Snan > Setup > Import Ramkund FBXs & Extract Materials`** (`SnanRamkundImporter`).
  3. Run **`Snan > Setup > Build Ram_kund1 Scene`** (`SnanRamkundSceneBuilder`).
- **Validate Active Scene:** Open any gameplay scene (`01_Experience`, `99_Sandbox_Test`, or `Ram_kund1`) and run **`Snan > Validate Scene`** (`SnanSceneValidator`).
- **Play-Testing Checklist:**
  - Launch full flow from `00_Boot.unity` (set `experienceSceneName = "Ram_kund1"` on `[SnanBootstrap]` if testing boot-to-Ramkund), or press Play directly inside `Ram_kund1.unity`, `01_Experience.unity`, or `99_Sandbox_Test.unity` thanks to embedded fallback `[SnanBootstrap]` + `[SnanPlayerRigSwitcher]`.
  - Inside `Ram_kund1.unity`, edit any building, step, tree, prop, or water mesh directly inside `GODAVARI_ENVIRONMENT` and tweak materials directly in `Assets/_Snan/Art/Environment/Models/Materials/*.mat` (or `Assets/_Snan/Art/Environment/Materials/Snan_GodavariWater.mat`).
