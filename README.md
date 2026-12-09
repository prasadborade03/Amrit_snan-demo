# Amrit Snan — Nashik Simhastha

An interactive Unity 6 (`6000.5.0f1`, URP `17.5.0`) simulation of the **Amrit (Shahi) Snan** ritual at **Ramkund, Panchavati, Nashik** during the Nashik–Trimbakeshwar Simhastha Kumbh Mela. Built for **WebGL 2 (desktop WASD + mouse / gamepad)** as the primary target and **Meta Quest 2 standalone OpenXR (6DoF)** as the secondary XR target, with complete localization in **English (`en`)**, **हिन्दी (`hi`)**, and **मराठी (`mr`)**.

---

## Quick Start (For New Users & Agents)

### 1. Opening & Playing in Unity Editor (`6000.5.0f1`)
1. Open this folder (`c:\Users\PRASAD BORADE\unity\Amrit_Snan`) in **Unity `6000.5.0f1`**.
2. Choose how you want to test:
   - **Full boot flow (Menus → Language → Mode → Dip Count → Experience):** Open `Assets/_Snan/Scenes/00_Boot.unity` and press **Play**, then click **Click to begin**. *(Note: `00_Boot.unity` currently points `GameBootstrap.experienceSceneName` to `01_Experience`; change that field on `[SnanBootstrap]` to `Ram_kund1` when testing boot-into-Ramkund flow.)*
   - **Direct Ramkund Digital Twin play-testing:** Open `Assets/_Snan/Scenes/Ram_kund1.unity` and press **Play** directly — embedded fallback `[SnanBootstrap]`, `[SnanPlayerRigSwitcher]`, and `SnanUIRoot` launch immediately into `ExperienceState.Boot` gameplay with HUD + `RitualDirector` active (press `F1` anytime to open `MainMenuScreen`).
   - **Devanagari / Localization / Sandbox QA:** Open `Assets/_Snan/Scenes/99_Sandbox_Test.unity` and press **Play** (press `1`/`2`/`3` for EN/HI/MR, `4` to toggle `Tmp` vs `Prebaked` rendering, `Tab` to toggle cursor lock).
3. **Key Controls (Flat Desktop):**
   - `W A S D` Move · `Mouse` Look (`Tab` unlocks/relocks cursor in sandbox) · `Left Shift` Sprint · `C` Crouch
   - `E` (Tap/Hold) Interact with Ritual Anchors · `F` Sacred Dip (in water depth `>= 0.5 m`)
   - `M` Toggle Mantra Panel · `Space` Skip Narration/Step · `Esc` / `F1` Pause & Menu
4. **Essential Unity Editor Menu Commands (`Snan > ...`):**
   - `Snan > Setup > Build Scenes` — regenerates audio placeholders, mixer, TMP SDF fonts, UI prefabs, ritual ScriptableObjects, markers, NPC/player prefabs, and rebuilds `00_Boot`, `01_Experience`, and `99_Sandbox_Test`. *(Rewrites `EditorBuildSettings` to those 3 scenes; run `Build Ram_kund1 Scene` afterward to keep `Ram_kund1` at index `3`.)*
   - `Snan > Setup > Import Ramkund FBXs & Extract Materials` — configures the 9 modular FBXs in `Assets/_Snan/Art/Environment/Models/` and extracts editable URP Lit + Alpha Clip foliage + `Snan_GodavariWater.mat` materials.
   - `Snan > Setup > Build Ram_kund1 Scene` — rebuilds `Assets/_Snan/Scenes/Ram_kund1.unity` with unpacked editable `GODAVARI_ENVIRONMENT`, colliders, 5 `WaterZone`s, raycast `PlayerSpawn`, 6 `RitualAnchor`s, and runs scene validation.
   - `Snan > Validate Scene` — runs `SnanSceneValidator` against the active gameplay scene (confirming `0` errors).
   - `Snan > Localization > Validate` — verifies 100% key and `{0}/{1}` placeholder parity across `en.json`, `hi.json`, `mr.json` (`147` keys).

---

## Project Architecture at a Glance

- **15 Runtime `.asmdef` Assemblies + Editor + Tests:** Strict zero-circularity DAG rooted at `Snan.Core` (`EventBus` zero-allocation pub/sub, `Services` O(1) locator, `ExperienceStateMachine`, `SaveSystem`, `GameBootstrap`).
- **Dual-Rig Single-Scene Pipeline:** `PlatformRigSwitcher` guarantees strictly one active rig (`SnanFlatPlayer` or `SnanXRRig`) and synchronizes `AudioListener`, `SubmersionDetector`, `UnderwaterEffect`, `LensDroplets`, `WadingController`, `InteractionProbe`, `IHapticsService`, `EventSystem`, and `CanvasModeSwitcher`.
- **Cross-Platform XR Guard:** `SNAN_XR` is defined whenever `com.unity.xr.interaction.toolkit` is installed (including WebGL); all XR-only APIs are guarded with `#if SNAN_XR && !UNITY_WEBGL`.
- **Blender Digital Twin Source:** `Ramkund_Blender_Master/Ramkund_Godavari_Master.blend` (original backup in `Backup/Ramkund_Original_Backup.blend`) exports 9 modular FBXs (`01_TERRAIN`..`10_STREET_PROPS`) that are unpacked cleanly inside `Ram_kund1.unity` under `GODAVARI_ENVIRONMENT`.
- **Test Coverage:** `61` EditMode NUnit tests in `Assets/_Snan/Tests/Editor/` covering Core, Input, Localization, Settings, Water, Audio/Haptics, Ritual/Atmosphere, VR Rig, and NPC/Procession/Deepdaan.

---

## Current Project Status

- **Complete:** Phases `0–10` systems, `Ram_kund1.unity` Blender digital twin integration (`2,984` `MeshRenderer`s, `0` null materials, `0` validator errors/warnings per `Logs/RamkundBuild5.log`), and full project documentation.
- **Remaining (Phase 11 — Build + QA):**
  - Author `Snan_WebGL_URP` and `Snan_Quest_URP` pipeline assets (`Assets/Settings/`) and `Low`/`Medium`/`High` `QualitySettings`.
  - Apply release WebGL (`256 MB` memory, `None` exceptions, `High` stripping) and Android/Quest 2 (`API 29`, `Vulkan`, `Single-Pass Instanced`, OpenXR + Meta Quest FFR) settings.
  - Replace the `12` DO-NOT-SHIP procedural placeholder `.wav` clips in `Assets/_Snan/Audio/` and add recorded `VO/{en,hi,mr}/` narration + final mantra attribution.
  - Clean up stray files in `Assets/refrence images/` (`ChatGPT Installer.exe`, `Microsoft.Services.Store.winmd`), implement `FpsOverlay` in `Snan.Debug`, verify Gate-0 Devanagari TMP shaping visually, switch `00_Boot.unity` `experienceSceneName` to `Ram_kund1` when ready, and run WebGL + Quest 2 target builds.

---

## Complete Documentation Map

| Document | Purpose |
|---|---|
| [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) | System architecture, `.asmdef` DAG, EventBus/Services contracts, Blender-to-Unity pipeline, and **full annotated `tree /f /a`** of every file and folder |
| [`docs/SCENES.md`](docs/SCENES.md) | Detailed breakdown of all `12` `.unity` scenes (Build Settings order, root objects, coordinates, markers, legacy reference scenes) |
| [`docs/PROGRESS.md`](docs/PROGRESS.md) | Milestone status across Phases `0–11` + Ramkund digital twin integration |
| [`docs/DECISIONS.md`](docs/DECISIONS.md) | Architectural decisions (`D1–D36`) and Master Doc vs prompt conflict resolutions (`C1–C18`) |
| [`docs/ENVIRONMENT_INTEGRATION.md`](docs/ENVIRONMENT_INTEGRATION.md) | Environment Integration Contract (`14` markers, `Ground`/`Water`/`Interactable` layers, `01_Experience` & `Ram_kund1` setup, validator rules) |
| [`docs/MANUAL_STEPS.md`](docs/MANUAL_STEPS.md) | Unity Editor manual configuration & Phase 11 pre-release checklists |
| [`docs/CHANGELOG.md`](docs/CHANGELOG.md) | Chronological release and phase history |
| [`docs/CREDITS.md`](docs/CREDITS.md) | Cultural/educational disclaimer, SIL OFL fonts, CC0 Poly Haven assets, shader/audio ledger (synced to `Assets/_Snan/Resources/CREDITS.txt`) |
| [`docs/L10N_REVIEW.md`](docs/L10N_REVIEW.md) | English / Hindi / Marathi (`147` keys) translation parity & native review tracker |
| [`Assets/_Snan/Fonts/README.md`](Assets/_Snan/Fonts/README.md) | SIL OFL fonts, generated TMP `_SDF.asset` setup, fallback config & Gate-0 Devanagari spike |
| [`Tools/PrebakeText/README.md`](Tools/PrebakeText/README.md) | Offline Python + Pillow/`libraqm` Devanagari sprite generator (Gate-0 Fallback B) |
| [`Ramkund_Blender_Master/Documentation/Asset_Manifest.md`](Ramkund_Blender_Master/Documentation/Asset_Manifest.md) | Blender scene inventory, preserved temples, replaced urban/vegetation counts & Poly Haven CC0 manifest |
| [`Ramkund_Blender_Master/Documentation/Hierarchy_And_Naming.md`](Ramkund_Blender_Master/Documentation/Hierarchy_And_Naming.md) | Blender Outliner collections, naming prefixes & Unity import checklist |
| [`Shahi-Snan-XR_Master-Project-Document.md`](Shahi-Snan-XR_Master-Project-Document.md) | Original pre-production v1.0 specification (historical baseline with status banner at top) |
