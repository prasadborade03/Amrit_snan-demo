# Manual Configuration & Pre-Release Steps (`docs/MANUAL_STEPS.md`)

This guide tracks Unity Editor (`6000.5.0f1`) configuration status and remaining **Phase 11 (Build + QA)** human tasks before public WebGL and Quest 2 release.

---

## 0. Current Workspace Status Snapshot (What Is Done vs Still Manual)

- **Already Complete in Repository:**
  - UPM packages installed (`Packages/manifest.json`: URP `17.5.0`, Shader Graph `17.5.0`, Input System `1.19.0`, uGUI/TMP `2.5.0`, Timeline `1.8.12`, Cinemachine `3.1.8`, Splines `2.9.2`, XRI `3.7.0`, XR Management `4.7.0`, OpenXR `1.19.0`, Meta OpenXR `2.7.0`, AI Navigation `2.0.13`, Test Framework `1.7.0`, `com.coplaydev.unity-mcp`).
  - `Linear` color space (`m_ActiveColorSpace: 1`), New Input System (`activeInputHandler: 1`), and Layers (`Water@4`, `Ground@8`, `Interactable@9`, `NPC@10`, `Player@11`) configured.
  - All 7 SIL OFL font families downloaded into `Assets/_Snan/Fonts/`, primary Dynamic `_SDF.asset` fonts generated, and `TMP Settings.asset` fallback chain populated.
  - `SnanMixer.mixer`, `SnanDefaultTheme.asset`, 14 marker prefabs, 2 player rig prefabs, 14 UI screens + `SnanUIRoot`, 10 `RitualStepSO` assets, and `Ram_kund1.unity` digital twin built and validated (`0` errors, `0` warnings).
- **Still Pending (Phase 11 Human / Pre-Release Actions):**
  1. Author `Snan_WebGL_URP` and `Snan_Quest_URP` pipeline assets in `Assets/Settings/` and configure `Low` / `Medium` / `High` in `ProjectSettings/QualitySettings.asset` (currently still template `Mobile` and `PC`).
  2. Apply release WebGL (`256 MB`, `None` exceptions, `High` stripping) and Android/Quest 2 (`API 29`, `Vulkan`, `Single-Pass Instanced`, OpenXR + Meta Quest FFR) PlayerSettings.
  3. Complete visual Gate-0 Devanagari TMP shaping inspection in `99_Sandbox_Test.unity` (or prebake sprites with `Tools/PrebakeText`).
  4. Replace the `12` DO-NOT-SHIP procedural placeholder `.wav` clips in `Assets/_Snan/Audio/`, add recorded `VO/{en,hi,mr}/` clips, and finalize mantra attribution in `docs/CREDITS.md` (then sync `CREDITS.txt`).
  5. Clean up stray non-image binaries in `Assets/refrence images/` (`ChatGPT Installer.exe`, `Microsoft.Services.Store.winmd`) before production packaging.
  6. Switch `GameBootstrap.experienceSceneName` on `[SnanBootstrap]` in `Assets/_Snan/Scenes/00_Boot.unity` from `01_Experience` to `Ram_kund1` when ready to ship the Ramkund digital twin as default launch scene.
  7. Execute WebGL browser matrix & Quest 2 72 FPS profiling (`FpsOverlay` + `OVR Metrics Tool`).

---

## 1. Verify Package Resolution (`Window > Package Manager`)
1. Open **Window > Package Manager** and filter by **Packages: In Project**.
2. Confirm zero error badges on `Universal RP (17.5.0)`, `Shader Graph (17.5.0)`, `Input System (1.19.0)`, `Unity UI / TextMeshPro (2.5.0)`, `Timeline (1.8.12)`, `Cinemachine (3.1.8)`, `Splines (2.9.2)`, `XR Plugin Management (4.7.0)`, `OpenXR Plugin (1.19.0)`, `Unity OpenXR Meta (2.7.0)`, `XR Interaction Toolkit (3.7.0)`, `AI Navigation (2.0.13)`, `Test Framework (1.7.0)`, and `MCPForUnity`.

---

## 2. Verify Color Space & Active Input Handling
Inspection of `ProjectSettings/ProjectSettings.asset` confirms both values are already configured (`m_ActiveColorSpace: 1` and `activeInputHandler: 1`). Visually confirm under **Edit > Project Settings > Player > Other Settings**:
- **Color Space**: **`Linear`**
- **Active Input Handling**: **`Input System Package (New)`**

---

## 3. Configure WebGL Player Settings (Primary P0 Target)
> Current baseline in `ProjectSettings/ProjectSettings.asset`: `webGLCompressionFormat: 0` (Brotli) and `webGLDataCaching: 1` (On) are set, while `webGLInitialMemorySize` is `32`, `webGLExceptionSupport` is `1` (`ExplicitlyThrown`), `webGLDecompressionFallback` is `0`, and `managedStrippingLevel` needs explicit `High`.

1. Open **File > Build Profiles** (or **Edit > Project Settings > Player**) and select the **Web** (`WebGL`) tab.
2. Under **Other Settings**:
   - **Scripting Backend**: **`IL2CPP`**
   - **Managed Stripping Level**: **`High`** (strips unused code to stay `<= 80 MB` initial download)
   - **WebGL 2** graphics API active (no compute shaders).
3. Under **Publishing Settings**:
   - **Compression Format**: **`Brotli`**
   - **Decompression Fallback**:
     - Enable (**Checked**) if hosting on **GitHub Pages** or hosts that do not send `Content-Encoding: br`.
     - Leave **Unchecked** on hosts serving native Brotli headers (itch.io, Cloudflare Pages, Netlify, Vercel).
   - **Data Caching**: **`Checked` (On)**
   - **Enable Exceptions**: **`None`** for release builds (`ExplicitlyThrownExceptionsOnly` during debugging).
   - **Initial Memory Size (MB)**: **`256`** *(update from `32`)*.
4. In **Build Profiles** (Web): ensure **Development Build** is **unchecked** for release.

---

## 4. Configure Android / Meta Quest 2 Player & XR Settings (Secondary P1 Target)
> Current baseline in `ProjectSettings/ProjectSettings.asset`: `IL2CPP` and `ARM64` are set, while `AndroidMinSdkVersion` is `26` and `m_StereoRenderingPath` is `0` (`MultiPass`).

### A. Android Player Settings
1. Open **Edit > Project Settings > Player** → **Android** tab → **Other Settings**:
   - **Color Space**: **`Linear`**
   - **Auto Graphics API**: **Unchecked**; prioritize **`Vulkan`** at the top (remove `OpenGLES3` if targeting Vulkan-only Quest 2).
   - **Minimum API Level**: **`Android 10.0 (API level 29)`** *(update from `26`)*.
   - **Scripting Backend**: **`IL2CPP`**
   - **Target Architectures**: **`ARM64`** only.
   - **Managed Stripping Level**: **`High`** (or `Medium` if needed after APK verification).

### B. XR Plug-in Management & OpenXR (Android)
1. Open **Edit > Project Settings > XR Plug-in Management** → **Android** tab and check **`OpenXR`**.
2. In **OpenXR** sub-panel:
   - **Render Mode**: **`Single-Pass Instanced`** *(critical for 72 FPS on Quest 2)*.
   - **Interaction Profiles**: add **`Oculus Touch Controller Profile`**.
   - **OpenXR Feature Groups**: enable **`Meta Quest`** (`com.unity.xr.meta-openxr`) with **Target Devices = Quest 2** and **Fixed Foveated Rendering (FFR) = On**.
3. *(Optional for PCVR Editor testing)*: Enable `OpenXR` + `Oculus Touch Controller Profile` under the **Windows, Mac, Linux** tab if testing via Quest Link.

---

## 5. Create URP Assets & Quality Levels (`Assets/Settings/`)
Template URP assets (`Mobile_RPAsset`, `PC_RPAsset`, `Mobile_Renderer`, `PC_Renderer`) remain in `Assets/Settings/` and `QualitySettings.asset` currently lists `['Mobile', 'PC']`. Create the two production URP pipelines:

### A. `Snan_WebGL_URP` (Primary WebGL 2 Pipeline)
1. Right-click inside `Assets/Settings/` → **Create > Rendering > URP Asset (with Universal Renderer)**.
2. Name them **`Snan_WebGL_URP`** and **`Snan_WebGL_Renderer`**.
3. Confirm **`Snan_WebGL_Renderer`** has **no SSAO** or heavy screen-space features.
4. Set **`Snan_WebGL_URP`**: MSAA `2x`, Render Scale `1.0`, Main Light `Cast Shadows` On (`1024`), Additional Lights Per Pixel `<= 4`, Shadow Distance `~50 m`, Cascade Count `1`, Soft Shadows Off, Post-processing enabled for Volume Vignette + Color Adjustments.

### B. `Snan_Quest_URP` (Secondary Meta Quest 2 Pipeline)
1. Create **`Snan_Quest_URP`** and **`Snan_Quest_Renderer`** (`0` renderer features).
2. Set **`Snan_Quest_URP`**: MSAA `4x`, Render Scale `1.0`, Main Light `Cast Shadows` Off *(baked/none)*, Cascade Count `1`, Soft Shadows Off, minimal/disabled post-processing (comfort vignette uses mesh `Snan_VrComfortVignette.shader`).

### C. Quality Levels (`Edit > Project Settings > Quality`)
1. Replace or configure levels **`Low`**, **`Medium`**, and **`High`** in **Edit > Project Settings > Quality**.
2. Assign **`Snan_WebGL_URP`** to WebGL quality levels (runtime `QualityService` adjusts render scale / shadow distance dynamically) and **`Snan_Quest_URP`** to Android/Quest.
3. Set fallback Scriptable Render Pipeline Settings in **Graphics** to `Snan_WebGL_URP`.

---

## 6. Gate-0 Devanagari Visual Check (`99_Sandbox_Test.unity`)
TMP Dynamic `_SDF.asset` font files and `TMP Settings.asset` fallbacks are already generated in `Assets/_Snan/Fonts/` (`NotoSans`, `NotoSansDevanagari`, `TiroDevanagariHindi`, `TiroDevanagariMarathi`, `Eczar`, `RozhaOne`, `ABeeZee`). Before final release:
1. Open `Assets/_Snan/Scenes/99_Sandbox_Test.unity` and press **Play**.
2. Compare the three Gate-0 strings on-screen against a modern web browser displaying exact UTF-8 text:
   - [ ] `गङ्गे च यमुने चैव गोदावरि सरस्वति`
   - [ ] `क्षमा ज्ञान श्री कृष्ण`
   - [ ] `मराठी सेटिंग्ज उपशीर्षके`
3. Press **`1` / `2` / `3`** to verify EN/HI/MR hot-swap and **`4`** to compare `TmpTextRenderer` vs `PrebakedTextRenderer`.
4. **If any conjunct/matra/reph breaks in TMP (Fallback B):** Follow `Tools/PrebakeText/README.md` (`python Tools/PrebakeText/prebake_strings.py`), set generated sprites in `Assets/_Snan/Resources/PrebakedText/` to **Sprite (2D and UI)**, switch default `SettingsModel.textBackend` to `TextBackend.Prebaked`, and log the final choice in `docs/DECISIONS.md`.

---

## 7. Pre-Release Content, Boot Scene & Cleanup Checklist
1. **Switch Default Launch Scene in `00_Boot.unity`:**
   - Currently `[SnanBootstrap]` (`GameBootstrap`) inside `Assets/_Snan/Scenes/00_Boot.unity` has `experienceSceneName = "01_Experience"`.
   - When ready to ship `Ram_kund1.unity` as the primary playable experience, change `experienceSceneName` to **`Ram_kund1`** on `[SnanBootstrap]` and save `00_Boot.unity`.
   - *(Note: If you ever run `Snan > Setup > Build Scenes`, remember it rebuilds `00_Boot`, `01_Experience`, and `99_Sandbox_Test` only; re-run `Snan > Setup > Build Ram_kund1 Scene` afterward so `Ram_kund1.unity` remains at index `3`.)*
2. **Replace DO NOT SHIP Placeholder Audio (`Assets/_Snan/Audio/`):**
   - Replace the 12 synthesized `.wav` clips (`River_Dry`, `River_Muffled`, `Underwater_Rumble`, `Tanpura_Drone`, `Temple_Bell`, `Conch_Placeholder`, `Footstep_*`, `Splash_*`, `UI_Click`) with licensed CC0/CC-BY or recorded audio.
   - Add recorded/licensed `VO/{en,hi,mr}/` clips and complete the `Mantra` audio attribution row in `docs/CREDITS.md`, then run `Snan > Setup > Build UI` to sync `Assets/_Snan/Resources/CREDITS.txt`.
3. **Remove Stray Non-Image Files (`Assets/refrence images/`):**
   - `Assets/refrence images/` currently contains `ChatGPT Installer.exe` and `Microsoft.Services.Store.winmd` alongside reference photos; delete/move those binaries outside `Assets/` before final packaging.
4. **Phase 0 Validator & Ramkund NPC Note (`Assets/_Snan/Art/`, `Ram_kund1.unity`):**
   - Since `Ramkund` environment models now live in `Assets/_Snan/Art/Environment/`, `Snan > Setup > 4. Validate Phase 0 Setup` (`SnanSetupRunner`) will flag non-empty `Art/` by design. Use **`Snan > Validate Scene`** (`SnanSceneValidator`) to validate gameplay scenes.
   - In `Ram_kund1.unity`, `CapsuleBather_Walker_1..2` follow the repositioned `NPCPath` on `Plaza_Ramghat_Main`, while `CapsuleBather_Riverside_1..2` still sit at starter Gandhi Talav coords `(±4.2, -0.28, 7.6)`; relocate or duplicate them around `Water_Ramkund_LaxmanKund` when placing final pilgrim characters.
5. **Quest 2 / WebGL Hardware Profiling:**
   - Test WebGL build via local HTTP server (not `file://`) in Chrome, Edge, Firefox, Safari (`<= 80 MB` initial download, `60 FPS` target / `30 FPS` floor).
   - Test Quest 2 APK on device (6DoF physical head-lowering dip counting, `AssistedDip` blink, `VrComfortVignette`, `HandWaterInteraction`, `72 FPS` locked via OVR Metrics Tool).
