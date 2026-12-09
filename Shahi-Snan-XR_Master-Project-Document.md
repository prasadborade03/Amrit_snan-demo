> [!NOTE]
> **Implementation Status & Onboarding Guide (Updated 2026-12-09):**
> This file is the **original v1.0 pre-production specification**. Phases `0–10` and the **Ramkund Digital Twin integration (`Ram_kund1.unity`)** are now implemented in Unity `6000.5.0f1` (URP `17.5.0`); only **Phase 11 (Build + QA)** remains.
>
> **For current implemented reality, start with:**
> - [`README.md`](README.md) — Quick start, controls, Editor menus, and project overview
> - [`docs/ARCHITECTURE.md`](docs/ARCHITECTURE.md) — `.asmdef` DAG, EventBus/Services contracts, Blender-to-Unity pipeline, and **full annotated `tree /f /a`** of every file and folder
> - [`docs/SCENES.md`](docs/SCENES.md) — Complete guide to all `12` `.unity` scenes (`00_Boot`, `01_Experience`, `99_Sandbox_Test`, `Ram_kund1`, plus template/reference scenes)
> - [`docs/DECISIONS.md`](docs/DECISIONS.md) — Architectural decisions (`D1–D36`) and Master Doc conflict resolutions (`C1–C18`, including UI palette `#2B0549/#7B297D/#E87888/#EEC48B/#EAE8E5` and `SNAN_XR && !UNITY_WEBGL`)
> - [`docs/PROGRESS.md`](docs/PROGRESS.md) & [`docs/MANUAL_STEPS.md`](docs/MANUAL_STEPS.md) — Current progress (`61/61` EditMode tests, `147` L10N keys) and remaining Phase 11 human release checklists

# Shahi / Amrit Snan XR — Master Project Document

**Working title:** *Amrit Snan — A Nashik Simhastha Immersive Experience*
**Engine:** Unity 6 (URP) · **Targets:** WebGL (primary) · Meta Quest 2 standalone (secondary) · WebXR (stretch)
**Languages:** English · हिन्दी · मराठी
**Document version:** 1.0 · **Status:** Pre-production (research + planning complete)
**Owner:** Prasad Borade · **Build window:** ~1 day (demo)

> This file is the single source of truth for the project. Its companion file, `Shahi-Snan-XR_Agent-Kickoff-Prompt.md`, is the prompt you hand to a coding agent to scaffold the project. **Environment design and level design are owned by you (human) and are described here as a brief + an integration contract only.**

---

## Table of contents

0. [How to use this document](#0-how-to-use-this-document)
1. [Executive summary and reality check](#1-executive-summary-and-reality-check)
2. [Vision, goals, non-goals](#2-vision-goals-non-goals)
3. [Cultural and ethical guidelines](#3-cultural-and-ethical-guidelines)
4. [Research summary](#4-research-summary)
5. [Experience design](#5-experience-design)
6. [Controls and input spec](#6-controls-and-input-spec)
7. [Technical architecture](#7-technical-architecture)
8. [Water, physics and VFX stack (adapted from research)](#8-water-physics-and-vfx-stack-adapted-from-research)
9. [Sensory layer: audio and haptics](#9-sensory-layer-audio-and-haptics)
10. [UI / UX specification](#10-ui--ux-specification)
11. [Localization](#11-localization)
12. [Settings specification](#12-settings-specification)
13. [Performance budgets](#13-performance-budgets)
14. [Environment and level design brief (human-owned)](#14-environment-and-level-design-brief-human-owned)
15. [Assets, sourcing and licensing](#15-assets-sourcing-and-licensing)
16. [Build, deployment and QA](#16-build-deployment-and-qa)
17. [One-day plan, scope tiers, risks](#17-one-day-plan-scope-tiers-risks)
18. [Post-demo roadmap](#18-post-demo-roadmap)
19. [Appendices](#19-appendices)

---

## 0. How to use this document

| Reader | Read these sections |
|---|---|
| You (producer / designer) | 1, 2, 3, 5, 14, 17 |
| Coding agent | 5–13, 16 (plus the kickoff prompt) |
| Environment/level work (you) | 3, 5.2, 8.4, 14, 15 |
| QA / testers | 6, 12, 13, 16 |

Conventions: **P0** = must ship in the demo, **P1** = should ship if time allows, **P2** = nice to have. `Snan.*` is the C# root namespace. Anything marked **VERIFY** is an assumption that must be checked in the real Unity project before relying on it.

---

## 1. Executive summary and reality check

### 1.1 What we are building
A first-person, walkable, interactive simulation of the **Amrit (Shahi) Snan** ritual at **Ramkund, Panchavati, Nashik**, during the Nashik–Trimbakeshwar Simhastha Kumbh Mela. The user arrives at the ghat at Brahma Muhurat, witnesses the akhara procession and first dip, then takes the snan themselves: pranam, sankalp, entering the Godavari, touching water to the head, an odd number of dips (3/5/7) with mantras, Surya Arghya, and optionally Deepdaan.

It runs as a **WebGL build on flat screen (WASD + mouse)** first and a **Quest 2 6DoF build** second, with a complete UI, settings, and English/Hindi/Marathi language support.

### 1.2 Reality check (read this before planning)
A one-day build of "everything" is not realistic without strict prioritization. The plan therefore rests on these decisions:

1. **One platform-agnostic gameplay layer.** All ritual logic reads from an `InputRouter` and writes through events, so flat-screen and VR share ~90% of the code.
2. **Flat-screen WebGL is the P0 deliverable.** Quest 2 is P1 and uses the same scene with a different rig. WebXR in the browser is P2.
3. **Stylized, cheap water.** The source research suggested Crest, SPH compute fluids and mesh-volume buoyancy. Those are great references but **do not fit WebGL 2 (no compute shaders) or Quest 2's budget** (see §8). The demo uses a custom flat-plane water shader, pooled ripple quads, particle splashes and analytic floating.
4. **Ramkund is a bounded stepped tank**, so a flat water plane is also *historically and visually appropriate*, not just a cheat.
5. **Devanagari text rendering is the #1 technical risk** (TextMeshPro does not perform complex-script shaping). A 15-minute spike gates the UI work (§10.5).
6. **Two tracks run in parallel:** Track A = systems (agent-built), Track B = environment/level (you). They meet at an *Environment Integration Contract* (§14.3).

### 1.3 Definition of "demo done"
A visitor opens a URL, clicks Begin, chooses a language, walks to the ghat, completes the ritual including 3 dips with underwater visuals/audio, sees the closing screen, and can open Settings at any time. The same scene runs on Quest 2 at a steady 72 FPS with controller locomotion.

---

## 2. Vision, goals, non-goals

### 2.1 Vision
Let anyone, anywhere, experience the *feeling* of the Kumbh snan with respect and accuracy: the cold dawn, the sound of conches and bells, the crowd, the river, and the stillness of the dip.

### 2.2 Goals
| # | Goal | Measure |
|---|---|---|
| G1 | Convincing physical presence in water | Splash, ripples, wading slowdown, underwater visuals + audio muffling |
| G2 | Respectful, accurate ritual flow | Reviewed by a knowledgeable local (pandit / elder) before public release |
| G3 | Accessible in 3 languages | Full UI + captions in EN/HI/MR; mantra text in Devanagari with transliteration and meaning |
| G4 | Runs where people are | Desktop browser (Chrome/Edge/Firefox/Safari), Quest 2 APK |
| G5 | Complete UX shell | Main menu, language, settings, pause, tutorial, credits |

### 2.3 Non-goals (demo)
- No multiplayer, no accounts, no analytics, no monetization.
- No photoreal fluid simulation, no real-time GI, no full 2027 mela crowd simulation.
- No hand tracking (controllers only), no mobile-browser support (show a friendly "use desktop" notice).
- No depiction of deities as characters; no claim of being an official Kumbh product.

### 2.4 Audience
Students, diaspora, tourism/heritage audiences, people unable to travel, educators. Age 12+ (calm pacing, no violence).

---

## 3. Cultural and ethical guidelines

This is a sacred ritual for millions. Treat it accordingly.

1. **Consult** a local priest/pujari or scholar for the ritual order, mantra text and pronunciation before any public release. All mantra text in this document is **provisional and must be verified**.
2. **No sacrilege.** No jump scares, humor, gamification (no points, timers, scores) or failure states in the ritual. The dip counter is a gentle counter, not a score.
3. **Naga sadhus and akharas:** depict as dignified, stylized silhouettes at distance (ash, saffron, flags, processions). Avoid nudity and close-up caricature. Do not use real identifiable people.
4. **No deity avatars or faces.** Use symbols (diya, trishul flags, conch, temple spires, rangoli) instead.
5. **Audio:** chants must be properly licensed or recorded with permission (§15).
6. **Disclaimer** on first launch and in credits: *educational and cultural demonstration, not an official Kumbh Mela product, not a substitute for pilgrimage.*
7. **Comfort and safety:** VR comfort options, photosensitivity-safe flashing (none), calm audio levels.
8. **Accuracy statements:** where traditions differ (akhara order, local customs), show the neutral version and mark it in credits as "simplified".

---

## 4. Research summary

> Dates and history below are taken from the research you collected (aggregator and news sources). **VERIFY** all dates against the official Maharashtra Simhastha Mahakumbh portal (`simhasthamahakumbh.maharashtra.gov.in`) before publishing.

### 4.1 The ritual (generic)
- **Purpose:** cleansing, spiritual merit, liberation (moksha).
- **Timing:** Brahma Muhurat (~4:00–6:00 AM) is considered most auspicious.
- **Order:** akharas (Naga Sadhus etc.) bathe first in a procession (Peshwai), then the public.
- **The dip:** brief prayer, touch water to the head, an **odd number** of dips (3, 5 or 7) while chanting.

### 4.2 Nashik specifics
- Simhastha occurs when Jupiter enters Leo (Simha Rashi), once every ~12 years; the Godavari is called *Dakshin Ganga*.
- **Two bathing sites ~28 km apart:** Ramkund (Panchavati, Nashik — Vaishnava akharas) and Kushavarta Tirtha (Trimbakeshwar — Shaiva akharas). Origin: an 18th-century clash and a Peshwa settlement (see research notes).
- Ramkund is associated with Lord Rama's exile at Panchavati; Trimbakeshwar houses a Jyotirlinga and Kushavarta, tied to Sage Gautama.
- Alternate ghats on non-Shahi days: Ahilyabai Holkar Ghat, Naroshankar Ghat, Kapila Sangam, Tapovan.

### 4.3 Key dates (as provided in research — VERIFY)
| Date | Event | Location |
|---|---|---|
| 31 Oct 2026 | Simhastha opening (flag hoisting) | — |
| 15 Jun – 30 Sep 2027 | Main Mela period | Nashik / Trimbakeshwar |
| 29 Jul 2027 | Nagar Pradakshina (14 km) | Nashik |
| 2 Aug 2027 | First Amrit Snan | Ramkund & Kushavarta |
| 31 Aug 2027 | Second Amrit Snan (main) | Ramkund & Kushavarta |
| 11 Sep 2027 | Third Amrit Snan (Vaishnava) | Ramkund |
| 12 Sep 2027 | Third Amrit Snan (Shaiva) | Kushavarta, Trimbakeshwar |
| 24 Jul 2028 | Simhastha concludes | — |

**Design decision:** the demo is set at **Ramkund** (single location, Vaishnava akhara snan, compact stepped tank, ideal for a bounded water volume). Trimbakeshwar/Kushavarta is a future expansion.

---

## 5. Experience design

### 5.1 Narrative arc (target 8–12 minutes)
| Phase | Duration | Description |
|---|---|---|
| Boot + disclaimer + language | 0:30 | Click to start (required for browser audio), choose language |
| Intro cinematic | 1:00–1:30 | Pre-dawn Panchavati, conches, distant akhara Peshwai procession, narration sets context |
| Free roam / orientation | 1:00 | Tutorial hints (move, look, interact), ambient pilgrims, temple bells |
| Ritual | 5:00–6:00 | Steps R01–R09 (§5.2) |
| Outro | 1:00 | Reflection card, dip count, cultural info cards, credits link |

### 5.2 Ritual step table (state machine content)
`Observe` = optional cinematic; the user may skip. Platform columns give the primary interaction.

| ID | Step | Intent | Flat-screen interaction | VR interaction | Feedback |
|---|---|---|---|---|---|
| R00 | Arrival | Orient, dawn, procession distant | WASD + mouse to ghat marker | Joystick locomotion / teleport | Conch, bells, ambient murmur, sky transitions |
| R00b | Akhara snan (observe) | Respect order: akharas bathe first | Watch from the steps; wait for conch | Same | Distant chanting; conch signals public may enter |
| R01 | Pranam | Bow to river before entering | Press **E** at step marker (camera dips slightly) | Trigger on marker or physically bow (optional) | Soft bell, caption |
| R02 | Sankalp | Silent vow | Hold **E** 2 s | Hold trigger 2 s | Sankalp card, ambient hush |
| R03 | Enter the Godavari | Wade in | Walk down steps | Same | Footsteps → splash, ripples, 55% speed in water, cold-breath haptic |
| R04 | Touch water to head | Achaman / anointing | Hold **E** facing water, then release (cupped-hands animation) | Dip hand, raise above head | Water sound, drip VFX, haptic pulse |
| R05 | Snan mantra | Recite | Auto-play with captions (skippable) | Same | VO + Devanagari/transliteration/meaning panel |
| R06 | The dips (3/5/7) | Core act | Press **F** to dip (camera sequence) | Physically crouch below surface *or* press A for assisted blink-dip | Underwater visuals, audio muffle, bubbles, counter |
| R07 | Surya Arghya | Offer water to rising sun | Face east marker, hold **E** (cupped lift) | Raise both hands with palms up near marker | Sun glow, "Om Suryaya Namah" |
| R08 | Deepdaan (P1) | Float a diya | **E** to light, click to release on water | Grab diya, release on water | Floating, flame light, flow drift |
| R09 | Return and close | Exit the water | Walk up steps | Same | Drip overlay fades, outro card |

**Dip rule:** count a dip when the camera goes below the water surface for ≥ 0.6 s and then re-emerges (debounced). Required count = user's selection (default 3; options 3/5/7). After the final dip play the closing chant line.

### 5.3 Dip sequence (flat-screen) — frame-level
1. `F` pressed (only inside `WaterZone` with depth ≥ 0.5 m and not already dipping).
2. 0.0–0.5 s: camera lowers to `waterY − 0.25`, FOV −3°, splash VFX at camera XZ, haptic/rumble impulse.
3. 0.5 s: `SubmersionDetector` raises `Submerged = true` → underwater fog, volume, bubbles, audio crossfade, dull low rumble.
4. Hold 1.0–1.4 s (random jitter), spawn bubbles.
5. 1.4–2.2 s: camera rises; surface break splash; droplet overlay on lens (fades over 4 s).
6. `DipCompleted(count)` event fires; HUD increments; chant line plays.

**VR comfort variant:** never move the rig vertically on a timer (nausea). Assisted dip = 0.15 s fade-to-teal, snap camera offset, 1.2 s hold, fade back.

### 5.4 Intro cinematic (P0 simple, P1 full)
- P0: 20-s fade-in from black over dawn sky, title card, narration, skip button.
- P1: Timeline + Cinemachine fly-through of Ramkund with the procession on a spline.
- Always skippable. Always subtitled.

### 5.5 Tutorial hints (non-intrusive)
Contextual prompts, shown once: move/look → approach marker → "Press E" → in water "Press F to dip". Prompt glyphs adapt to platform (keyboard keys vs controller icons).

### 5.6 Outro
"You took N dips" · short cultural facts (3 cards, swipeable) · replay · settings · credits · disclaimer. Calm music fades out.

---

## 6. Controls and input spec

Use Unity's **Input System** (new). One `InputActionAsset` with maps `Player` and `UI`.

| Action | Keyboard + mouse | Gamepad | Quest 2 controller |
|---|---|---|---|
| Move | W A S D | Left stick | Left thumbstick |
| Look / Turn | Mouse | Right stick | Head + right thumbstick (snap 30° or smooth) |
| Walk faster (hold) | Left Shift | Left stick click | — (speed setting) |
| Crouch | C | B | Physical crouch |
| Interact / Confirm | E (hold variants) | X (West) | Trigger |
| Dip | F | Y (North) | A button (assisted) or physical crouch |
| Pause / Menu | Esc | Start | Left menu button |
| Toggle mantra panel | M | D-pad Up | Right B button |
| Skip cinematic/VO | Space | A (South) | Right trigger (hold) |
| UI navigate | Mouse / arrows | D-pad | Ray + trigger |

**WebGL-specific input rules**
- Browsers require a user gesture before audio and pointer lock → first screen is a **"Click to Begin"** button.
- Pressing Esc exits pointer lock (browser behavior). Treat *pointer-lock lost* as "open pause menu"; show "Click to resume".
- Provide an on-screen fullscreen button.

---

## 7. Technical architecture

### 7.1 Engine and package matrix
| Item | Choice | Notes |
|---|---|---|
| Unity | **Unity 6 LTS (6000.0.x) or newer 6000.x** | Use the version already installed; avoid upgrades mid-build |
| Render pipeline | **URP** | Required for Quest and WebGL performance |
| Color space | Linear | Supported on WebGL 2 and Quest |
| Input | `com.unity.inputsystem` | Single asset |
| XR | XR Plugin Management + OpenXR + Unity OpenXR: Meta + XR Interaction Toolkit **3.x** | Quest only (Android build target) |
| Animation/camera | Timeline, Cinemachine 3.x | Intro |
| Splines | `com.unity.splines` | NPC and procession paths |
| UI | uGUI + TextMeshPro (see §10.5 for Devanagari) | Optional: Unity UI Extensions (MIT) for radial menus |
| Audio | Unity Audio + AudioMixer (+ pre-baked muffled stems for WebGL) | See §9.1 |
| Localization | Custom lightweight JSON loader (P0); Unity Localization package is a later upgrade | Predictable for WebGL and agents |
| Tweening | Tiny in-house `Tween` utility (no dependency) | Optional: PrimeTween (MIT) |
| WebXR (P2) | `com.de-panther.webxr` (WebXR Export, MIT) | **VERIFY** Unity 6 compatibility |

### 7.2 Platform matrix
| Aspect | WebGL (P0) | Quest 2 (P1) |
|---|---|---|
| Graphics API | WebGL 2 | Vulkan (fallback GLES3) |
| Scripting backend | IL2CPP (WASM) | IL2CPP, ARM64 |
| Compute shaders | **Not available** | Available but avoid |
| Threads | None | Yes |
| Target FPS | 60 (floor 30) | 72 (Quest 2 default) |
| Rig | First-person CharacterController | XR Origin (6DoF) |
| UI | Screen Space canvas | World Space canvas at 1.6 m |
| Audio filters | Don't rely on `AudioLowPassFilter` (**VERIFY**); use stems | Mixer snapshots OK |
| Post-processing | Light (vignette, color adjust) | Minimal; avoid bloom/SSAO |
| Input | Keyboard/mouse (+ gamepad) | XRI controllers |

Keep both targets in **one scene** with a `PlatformRigSwitcher` that enables the correct rig at runtime (`XRSettings.isDeviceActive` / `Application.platform`). Use scripting define symbols (`SNAN_XR`, `SNAN_WEBGL`) via asmdefs; code must compile on both.

### 7.3 Scenes
| Scene | Purpose | Owner |
|---|---|---|
| `00_Boot` | Load settings, language, platform detect, "Click to Begin" | Agent |
| `01_Experience` | Menu overlay + intro + ritual + outro in a single scene | Systems: Agent · Environment: **You** |
| `99_Sandbox_Test` | Graybox systems test (flat plane + water quad + markers). Never shipped | Agent |

### 7.4 Folder structure
```
Assets/
  _Snan/
    Art/            (human-owned: Environment, Characters, Materials, Textures, VFXTextures)
    Audio/          Ambience/ Music/ SFX/ VO/{en,hi,mr}/ Mantras/
    Data/           Ritual/ (ScriptableObjects)  Themes/
    Editor/         SetupWizard, BuildScripts, Validators
    Fonts/          Devanagari + Latin sources and TMP assets
    Input/          SnanInputActions.inputactions
    Prefabs/        Markers/ Player/ Water/ UI/ VFX/ Props/
    Resources/      Localization/{en,hi,mr}.json
    Scenes/
    Scripts/
      Core/ Input/ Player/ Water/ Ritual/ Interaction/ Audio/ Haptics/
      UI/ Localization/ Settings/ NPC/ Atmosphere/ Platform/ Debug/
    Shaders/        Water, Ripple, UIOrnament, Droplets
    UI/             Sprites (9-slice), Icons, Themes
  Plugins/          (third party)
  Settings/         (URP assets: WebGL_Quality, Quest_Quality)
Packages/manifest.json
ProjectSettings/
```
One assembly definition per top-level script folder (`Snan.Core`, `Snan.Player`, …) to keep compile times down and enforce dependencies (Core depends on nothing; others depend on Core).

### 7.5 Code architecture
- **Event bus:** static `EventBus` with typed events (`RitualStepChanged`, `DipCompleted`, `Submerged`, `LanguageChanged`, `SettingsChanged`, `PauseChanged`). No direct manager-to-manager references.
- **Services:** a small `Services` registry for `IAudioService`, `ILocalizationService`, `ISettingsService`, `IInputRouter`, `IHapticsService`. Avoid scattered singletons.
- **State machine:** `ExperienceStateMachine` with states `Boot → LanguageSelect → MainMenu → Intro → FreeRoam → Ritual → Outro → Credits` (+ `Paused` overlay).
- **Data-driven ritual:** `RitualStepSO` assets define step order, localized keys, audio, anchor ids, completion rule. Changing the ritual needs no code changes.
- **Save:** `PlayerPrefs` JSON (language, audio levels, quality, comfort, subtitles, dip count preference). On WebGL, call `PlayerPrefs.Save()` after changes.

### 7.6 Script catalog (summary)
| Module | Key scripts | Responsibility |
|---|---|---|
| Core | `GameBootstrap`, `ExperienceStateMachine`, `EventBus`, `Services`, `SaveSystem`, `PlatformInfo` | App lifecycle, state, events, persistence |
| Input | `InputRouter` | Abstracts devices; exposes Move/Look/Interact/Dip/Menu and prompt-glyph set |
| Player | `FlatPlayerController`, `XRRigController`, `PlatformRigSwitcher`, `WadingController`, `HeadBob`, `DipSequence` | Locomotion, wading slowdown, dip camera |
| Water | `WaterSurface`, `WaterZone`, `SubmersionDetector`, `UnderwaterEffect`, `RipplePool`, `SplashVFX`, `LensDroplets`, `FloatingOffering` | Surface API, submersion state, visuals |
| Ritual | `RitualDirector`, `RitualStepSO`, `RitualStep` (behaviours), `DipCounter`, `ArghyaStep`, `DeepdaanStep`, `MantraPlayer` | Ritual flow |
| Interaction | `IInteractable`, `InteractionProbe`, `InteractionPrompt`, `HoldToConfirm` | Look-at/point + hold interactions |
| Audio | `AudioService`, `AmbientZone`, `UnderwaterAudioBlend`, `VoiceOverPlayer`, `FootstepSurfaces` | Mixer, stems, VO, subtitles source |
| Haptics | `HapticsService` | XR haptics + gamepad rumble |
| UI | `UIManager`, `ScreenBase`, screens, `HudController`, `MantraPanel`, `SubtitleBar`, `LocalizedText`, `CanvasModeSwitcher`, `ThemeSO` | UI shell |
| Localization | `LocalizationService`, `LanguageId`, `LocalizedAudioSet` | Strings + localized audio |
| Settings | `SettingsModel`, `SettingsApplier`, `QualityService` | Apply and persist |
| NPC | `SplineFollower`, `AmbientBather`, `ProcessionDirector` | Background life (P1) |
| Atmosphere | `AtmosphereController` | Time-of-day lerp (dawn) driven by gradients |
| Debug | `FpsOverlay`, `DebugConsole` | Dev tooling |

### 7.7 Core API sketches (contracts the agent must honor)
```csharp
// Water
public interface IWaterSurface {
    float GetHeight(Vector3 worldPos);          // world Y of surface at XZ
    bool Contains(Vector3 worldPos);            // inside a WaterZone
    Vector2 GetFlow(Vector3 worldPos);          // downstream direction * speed
}

// Submersion (hysteresis to avoid flicker)
public class SubmersionDetector : MonoBehaviour {
    public bool IsSubmerged { get; }            // camera below surface - enter margin
    public float DepthBelowSurface { get; }
    // Enter at y < surface - 0.02, exit at y > surface + 0.02
}

// Interaction
public interface IInteractable {
    string PromptKey { get; }                   // localization key
    float HoldSeconds { get; }                  // 0 = tap
    bool CanInteract(GameObject actor);
    void Interact(GameObject actor);
}

// Localization
public interface ILocalizationService {
    LanguageId Current { get; }
    string Get(string key);
    string Format(string key, params object[] args);
    void SetLanguage(LanguageId id);
}
```

---

## 8. Water, physics and VFX stack (adapted from research)

### 8.1 Research recommendation vs. demo decision
| Research suggestion | Verdict for this demo | Why | What we do instead |
|---|---|---|---|
| **Crest Water 4** (ocean/river FFT, height queries) | **Skip** | Built for large oceans; heavy GPU features, not suitable for WebGL 2 or Quest 2 at 72 FPS (**VERIFY**) | Custom Shader Graph flat water with scrolling normals, fresnel, soft color by vertex-color depth |
| **SilVR-Water / GPU ripple (Hugo Elias RT)** | **P2 optional** | Fragment-shader based, so it *can* run on WebGL; adds RT cost on Quest | P0: pooled ripple-ring quads at contact points. P2: 256² RT ripple sim |
| **SPH compute fluid** | **Skip** | Compute shaders unavailable on WebGL 2; heavy on Quest 2 | Shuriken particle splashes; pouring = particle stream + scrolling mesh shader |
| **Unity-WaterBuoyancy (mesh volume)** | **Skip** | Overkill for diyas/flowers | `FloatingOffering`: analytic height sample + sine bob + flow drift; optional 4-point rigidbody float (P2) |
| **URP Underwater Effects** | **Adapt** | Full volumetric effect too heavy | Fog + color volume + bubbles + below-surface plane + lens overlay (§8.3) |
| **JetUnit / GroundFlow haptic hardware** | **Roadmap** | Needs custom hardware | Document for installation version (§18) |

### 8.2 Surface model
- **WaterSurface prefab:** a subdivided plane (or quad) with the water material. Surface height = transform Y plus tiny sine ripple (shader-only; CPU query returns base height + small analytic sine so floating objects match).
- **Flow:** a single global flow vector per `WaterZone` (downstream direction, speed 0.15–0.4 m/s). Normal maps scroll along it.
- **Shader (Shader Graph, URP, mobile-friendly):** two normal-map layers scrolling at different speeds, fresnel-driven opacity, sky/reflection via cheap reflection probe or baked cubemap, no depth-texture dependency. Foam at steps via vertex color or a baked edge texture.
- **Two-sided:** render the underside (seen from below) with a different tint/opacity so the surface reads correctly when submerged.
- **Depth sense:** the environment artist paints depth into vertex color (0 = shore, 1 = deep) or relies on `WadingController`'s raycast depth sampling.

### 8.3 Underwater experience (all P0)
When `SubmersionDetector.IsSubmerged` becomes true:
- Enable exponential fog in teal-green (`RenderSettings.fog`), density ~0.15–0.3.
- Blend a **URP Volume** (color adjustments + vignette only).
- Spawn bubble particle system around camera (world-space, ~30 particles).
- Show a subtle light-shaft quad/cone from the sun (optional).
- Crossfade audio to the underwater stems (§9.1).
- Disable distant heavy effects (e.g., sky glow) to save frame time.

When emerging: surface-break splash, **lens droplets** (animated overlay quad parented to the camera ~0.15 m in front, alpha fades over ~4 s; works on both screen and VR, unlike Screen Space UI).

### 8.4 Wading and interaction effects
- **Wading:** `WadingController` raycasts ground under the player, computes `depth = waterY − groundY`; speed multiplier lerps 1 → 0.55 as depth goes 0 → 1.0 m; footstep sound switches to wade splashes; spawn ripple rings every 0.4 m traveled.
- **Ripples:** `RipplePool` (24 pooled quads, scale + alpha animation, additive/alpha-blended material) at feet, hands (VR), and splash points.
- **Splash VFX:** pooled `ParticleSystem` prefabs: `Splash_Small` (hands/feet), `Splash_Large` (dip entry/exit), `Droplets_Head` (touch water to head).
- **Floating offerings:** diya, marigold flowers; light flicker via Light intensity noise (disable shadows).

### 8.5 Environment contract for water (summary; full in §14.3)
The environment artist places a `WaterSurface` prefab, resizes it, and adds one `WaterZone` per bathing area with `surfaceY`, `flowDir`, `flowSpeed`. Everything else (ripples, splash, submersion) works automatically.

---

## 9. Sensory layer: audio and haptics

### 9.1 Audio architecture
**Mixer groups:** `Master → Music, Ambience, SFX, Voice, UI`. Each exposed as a parameter (`MasterVol`, etc.), set in dB from linear sliders (`20·log10(v)`).

**Underwater muffling (platform-safe approach)**
- Native/Quest: AudioMixer **Snapshots** `Normal` / `Underwater` with a low-pass (≈400–600 Hz) and slight reverb; transition 0.15 s.
- WebGL: audio filters may be unsupported (**VERIFY in a WebGL build, not in Editor**). Use **dual stems**: for key ambience loops (river, crowd, bells) ship a pre-muffled variant (low-passed offline in Audacity/ffmpeg). `UnderwaterAudioBlend` crossfades dry ↔ muffled stems and plays an underwater rumble loop. This approach also works everywhere, so make it the default and treat mixer snapshots as a bonus.

**Soundscape layers (loops, spatial where possible)**
| Layer | Examples | Notes |
|---|---|---|
| Base ambience | River lapping, pre-dawn birds, distant crowd murmur | 2D bed + 3D emitters at ghat |
| Temple life | Bells (ghanta), conch (shankh), damru, nagara/dhol (distant), kirtan | 3D emitters, long falloff |
| Procession | Drums, brass, chanting crowd | Only during Peshwai moments |
| Ritual SFX | Wading steps, hand splash, water pour, dip entry/exit, bubbles, droplets | Pool sources |
| UI | Soft brass-bell click, panel open/close | Quiet |
| Music | Gentle drone (tanpura), flute; no beats during dips | Ducks under VO |
| Voice | Narration (EN/HI/MR), mantra recitation (language-neutral Sanskrit) | Subtitles always available |

**Ducking:** Music −8 dB and Ambience −4 dB while Voice plays.
**Distance:** 3D spatial blend for emitters; Quest uses simple spatializer (no heavy HRTF plugins).
**Format/size (WebGL):** mono Vorbis for VO/loops, 64–96 kbps; stereo only for music; total audio ≤ 25 MB.

### 9.2 Mantras and recitation
Provisional set — **must be verified with a priest/scholar**:

| Use | Devanagari | Transliteration | Meaning (EN) |
|---|---|---|---|
| Snan mantra | गङ्गे च यमुने चैव गोदावरि सरस्वति । नर्मदे सिन्धु कावेरि जलेऽस्मिन् सन्निधिं कुरु ॥ | Gange cha Yamune chaiva Godavari Sarasvati, Narmade Sindhu Kaveri jale 'smin sannidhim kuru | "O Ganga, Yamuna, Godavari, Saraswati, Narmada, Sindhu and Kaveri — be present in this water." |
| Surya Arghya | ॐ सूर्याय नमः | Om Suryaya Namah | "Salutations to the Sun." |
| Gayatri (optional) | ॐ भूर्भुवः स्वः । तत्सवितुर्वरेण्यं । भर्गो देवस्य धीमहि । धियो यो नः प्रचोदयात् ॥ | Om bhur bhuvah svah, tat savitur varenyam, bhargo devasya dhimahi, dhiyo yo nah prachodayat | Prayer to the divine light to illuminate the intellect |
| Closing | हर हर गंगे / जय गोदावरी | Har Har Gange / Jai Godavari | Devotional invocation |

Mantra Panel shows three tiers: **Devanagari → Transliteration → Meaning (in selected UI language)**. Each can be toggled in Settings.

### 9.3 Haptics
| Event | Quest controller | Gamepad |
|---|---|---|
| Hand breaks surface | impulse 0.6 amp, 0.08 s | short high-frequency rumble |
| Moving hand in water | continuous low amp scaled by hand speed (0.05–0.3) | — |
| Wading | gentle periodic pulse each step | low rumble pulse |
| Dip entry | 0.8 amp, 0.15 s both hands | strong short rumble |
| Dip exit | 0.5 amp, 0.10 s | medium rumble |
| Conch moment | slow swell 0.2→0.4, 1 s | — |

Implementation notes: with **XR Interaction Toolkit 3.x** use `HapticImpulsePlayer` on each controller; with 2.x use `XRBaseController.SendHapticImpulse` (**VERIFY the installed version**). Flat-screen gamepad uses `Gamepad.current.SetMotorSpeeds`. A global `Haptics Intensity` setting scales all values (0–100%, default 70%).

---

## 10. UI / UX specification

### 10.1 Screen inventory
| Screen | Purpose | P |
|---|---|---|
| Click-to-Begin | Browser gesture, disclaimer line | P0 |
| Language Select | EN / हिन्दी / मराठी, large buttons, remember choice | P0 |
| Main Menu | Begin Snan, Settings, Controls, Credits, (Quit/Reload) | P0 |
| Dip Count Picker | 3 / 5 / 7 selector before ritual | P0 |
| HUD | Step title, instruction, dip counter, interaction prompt | P0 |
| Mantra Panel | 3-tier text + play/skip | P0 |
| Subtitle Bar | Narration captions | P0 |
| Pause Menu | Resume, Settings, Main Menu, Quit | P0 |
| Settings (tabs) | Audio, Language, Graphics, Controls/Comfort, Accessibility | P0 |
| Controls Help | Platform-specific glyph chart | P1 |
| Outro | Dip count, info cards, replay, credits | P0 |
| Credits / Licenses | Asset credits, disclaimer | P0 |
| Loading | Saffron progress ring (mandala) | P1 |
| Radial Mantra/Chakra Menu (UI Extensions) | Select recitation | P2 |

### 10.2 Navigation flow
```
ClickToBegin → LanguageSelect → MainMenu → [Settings ↔] → DipCountPicker → Intro → FreeRoam → Ritual → Outro → (Replay | MainMenu | Credits)
                                  ↑ Pause overlay available from Intro onward ↑
```

### 10.3 Visual language
Inspired by Indian temple/manuscript aesthetics, restrained and legible.

| Token | Value | Use |
|---|---|---|
| `--saffron` | `#E8730C` | Primary buttons, highlights |
| `--saffron-light` | `#FF9933` | Hover, glow |
| `--kumkum` | `#B3261E` | Accent, alerts, selected states |
| `--sandalwood` | `#F5E6CA` | Panel background |
| `--brass` | `#B08D57` | Borders, ornaments |
| `--indigo-dawn` | `#1B1F3B` | Dark panel / overlay |
| `--river-teal` | `#2F6F73` | Water-related accents |
| `--ink` | `#3B2414` | Text on light panels |
| `--cream-text` | `#FBF3E4` | Text on dark panels |

Panels: 9-sliced sandalwood parchment with brass corner brackets; header cap with a torana (temple-arch) motif; lotus/mandala rosette for loading and selected states. Subtle animated rangoli ring behind the selected button (Shader Graph polar-coordinate rotation, very slow). Keep animation calm (ease-out, 150–250 ms).

### 10.4 Layout and sizing
- Design at 1920×1080 reference, Canvas Scaler *Scale With Screen Size*, match 0.5.
- Minimum touch/click target 48 px; VR targets ≥ 5 cm at 1.6 m.
- **VR:** World Space canvas, 1.6 m from the head, scale 0.001, ~2.0 m × 1.2 m panels, soft follow (lazy follow with 0.5 s delay) for HUD; pause/settings fixed in space. Use `TrackedDeviceGraphicRaycaster` + XR UI Input Module.
- **HUD (flat):** top-center step title; bottom-center instruction + prompt; right-top dip counter (3 diya icons that light up); bottom subtitle bar (above 8% margin).

### 10.5 Typography and Devanagari (critical)
| Use | Font (OFL) | Notes |
|---|---|---|
| Display / titles | Tiro Devanagari Hindi / Marathi (Google Fonts), Eczar or Rozha One | Calligraphic heritage look |
| UI body | Noto Sans Devanagari + Noto Sans (Latin) | High legibility, VR tooltips |
| Mantras | Tiro Devanagari (large) | Good conjunct rendering |

**Problem:** TextMeshPro (including the Unity 6 version) does not perform complex-script shaping. Devanagari vowel signs (matras), reph and conjuncts may appear misplaced or broken even when glyphs exist.

**Gate-0 spike (15 minutes, before any UI work):**
1. Generate a TMP Font Asset (Dynamic or Static) from Noto Sans Devanagari, Unicode `0900–097F`, atlas 2048.
2. Render: `गङ्गे च यमुने चैव गोदावरि सरस्वति`, `क्षमा ज्ञान श्री कृष्ण`, `मराठी सेटिंग्ज उपशीर्षके`.
3. Compare with the same text in a browser.
4. If broken, choose a fallback:
   - **Fallback A (preferred for flat-screen):** UI Toolkit with the Advanced Text Generator (Unity 6), which supports complex scripts (**VERIFY**; UI Toolkit world-space for VR needs a newer Unity 6.x, **VERIFY**).
   - **Fallback B (bulletproof, works everywhere):** a build-time tool renders every Hindi/Marathi string to a PNG/atlas using a shaping-aware renderer (Pillow + libraqm, or a headless browser) and `LocalizedText` swaps to a `Sprite`/`RawImage` for HI/MR. Dynamic strings with numbers (e.g., dip counts) are pre-rendered for 1–7.
   - **Fallback C:** use a community Indic shaping package for TMP if one is verified to work with the installed version.
5. Record the decision in `docs/DECISIONS.md`.

### 10.6 Accessibility
Subtitles on by default; size S/M/L; high-contrast panel option; reduce-motion option (disables head bob, shortens dip animation); color-blind safe (no color-only cues); left-handed option for VR; seated mode (height offset).

---

## 11. Localization

**Languages:** `en`, `hi`, `mr`. Stored as `Resources/Localization/{lang}.json` (flat key → string). Language persisted; default = saved, else browser/OS language if it matches, else English.

### 11.1 Rules
- Keys are `area.item[.variant]`, lowercase, dot-separated.
- Strings support `{0}`, `{1}` placeholders.
- Never concatenate sentences in code; use whole-sentence keys.
- Plural/ordinal in Hindi/Marathi differs; avoid grammar-dependent counters (use "2 / 3").
- Every localized asset (VO, images with text) goes through `LocalizedAudioSet`/`LocalizedSpriteSet`.
- Fallback chain: selected language → English → key id (and log a warning).
- Hindi and Marathi translations below are **draft; get native review** (Marathi: you; Hindi: a friend).

### 11.2 Starter string table (draft)
| Key | English | हिन्दी | मराठी |
|---|---|---|---|
| `ui.title` | Amrit Snan — Nashik Simhastha | अमृत स्नान — नाशिक सिंहस्थ | अमृत स्नान — नाशिक सिंहस्थ |
| `ui.start` | Begin the Snan | स्नान आरंभ करें | स्नान सुरू करा |
| `ui.click_to_begin` | Click to begin | शुरू करने के लिए क्लिक करें | सुरू करण्यासाठी क्लिक करा |
| `ui.settings` | Settings | सेटिंग्स | सेटिंग्ज |
| `ui.language` | Language | भाषा | भाषा |
| `ui.resume` | Resume | जारी रखें | पुढे सुरू ठेवा |
| `ui.back` | Back | वापस | मागे |
| `ui.quit` | Quit | बाहर निकलें | बाहेर पडा |
| `ui.controls` | Controls | नियंत्रण | नियंत्रणे |
| `ui.credits` | Credits | श्रेय | श्रेयनामावली |
| `ui.volume.master` | Master volume | मुख्य ध्वनि | मुख्य आवाज |
| `ui.volume.music` | Music | संगीत | संगीत |
| `ui.volume.ambient` | Ambience | वातावरण ध्वनि | वातावरणीय आवाज |
| `ui.volume.voice` | Narration | वर्णन | निवेदन |
| `ui.volume.sfx` | Effects | प्रभाव ध्वनि | ध्वनी प्रभाव |
| `ui.subtitles` | Subtitles | उपशीर्षक | उपशीर्षके |
| `ui.mantra.show` | Show mantra text | मंत्र का पाठ दिखाएँ | मंत्राचा मजकूर दाखवा |
| `ui.quality` | Graphics quality | ग्राफ़िक्स गुणवत्ता | ग्राफिक्स गुणवत्ता |
| `ui.comfort` | VR comfort | VR आराम | VR सुखद अनुभव |
| `ui.dips.choose` | How many dips? | कितनी डुबकियाँ? | किती डुबक्या? |
| `step.arrival.title` | Arrival at the ghat | घाट पर आगमन | घाटावर आगमन |
| `step.arrival.instr` | Walk toward the river steps as dawn breaks. | भोर होते ही नदी की सीढ़ियों की ओर बढ़ें। | पहाटेच्या वेळी नदीच्या पायऱ्यांकडे चला. |
| `step.pranam.title` | Pranam | प्रणाम | प्रणाम |
| `step.pranam.instr` | Bow to the sacred river before entering. | प्रवेश से पहले पवित्र नदी को प्रणाम करें। | प्रवेश करण्यापूर्वी पवित्र नदीला नमस्कार करा. |
| `step.sankalp.title` | Sankalp (sacred resolve) | संकल्प | संकल्प |
| `step.sankalp.instr` | Take a silent vow with a pure heart. | शुद्ध मन से संकल्प लें। | शुद्ध मनाने संकल्प करा. |
| `step.enter.title` | Enter the Godavari | गोदावरी में प्रवेश | गोदावरीत प्रवेश |
| `step.enter.instr` | Walk down the steps into the water. | सीढ़ियों से उतरकर जल में प्रवेश करें। | पायऱ्या उतरून पाण्यात प्रवेश करा. |
| `step.sprinkle.title` | Touch the water to your head | जल को मस्तक से लगाएँ | पाणी मस्तकाला लावा |
| `step.sprinkle.instr` | Cup the water in your hands and touch it to your head. | अंजलि में जल लेकर मस्तक पर लगाएँ। | ओंजळीत पाणी घेऊन मस्तकाला लावा. |
| `step.mantra.title` | Snan mantra | स्नान मंत्र | स्नान मंत्र |
| `step.dips.title` | The sacred dips | पवित्र डुबकियाँ | पवित्र डुबक्या |
| `step.dips.instr` | Dip fully into the water. {0} / {1} | पूरी तरह डुबकी लगाएँ। {0} / {1} | पूर्णपणे डुबकी मारा. {0} / {1} |
| `step.arghya.title` | Surya Arghya | सूर्य अर्घ्य | सूर्य अर्घ्य |
| `step.arghya.instr` | Face the rising sun and offer water with folded hands. | उगते सूर्य की ओर मुख करके जल अर्पित करें। | उगत्या सूर्याकडे तोंड करून जल अर्पण करा. |
| `step.deepdaan.title` | Deepdaan | दीपदान | दीपदान |
| `step.deepdaan.instr` | Place a lit diya on the river. | प्रज्वलित दीप को नदी में प्रवाहित करें। | प्रज्वलित दिवा नदीत सोडा. |
| `step.exit.title` | Return to the ghat | घाट पर वापसी | घाटावर परत |
| `prompt.interact` | Press {0} | {0} दबाएँ | {0} दाबा |
| `prompt.hold` | Hold {0} | {0} दबाए रखें | {0} दाबून ठेवा |
| `outro.title` | May your snan bring peace. | आपका स्नान शांति प्रदान करे। | तुमचे स्नान तुम्हाला शांती देवो. |
| `outro.dips` | You took {0} dips. | आपने {0} डुबकियाँ लगाईं। | तुम्ही {0} डुबक्या मारल्या. |
| `legal.disclaimer` | This is an educational and cultural demo. It is not an official Kumbh Mela product. | यह एक शैक्षणिक और सांस्कृतिक डेमो है। यह कुंभ मेले का आधिकारिक उत्पाद नहीं है। | हे शैक्षणिक आणि सांस्कृतिक डेमो आहे. हे कुंभमेळ्याचे अधिकृत उत्पादन नाही. |

### 11.3 Voice-over strategy
| Option | Effort | Quality | Note |
|---|---|---|---|
| Record yourself/friends (EN/HI/MR) | Medium | Best, authentic | Do 8–10 short lines only |
| Open-source Indic TTS (e.g., AI4Bharat models) or government Bhashini API | Low | Acceptable for demo | **VERIFY** license/usage terms |
| Subtitles only | None | OK for P0 | Always the fallback |

Keep narration to ~10 short lines: intro (3), arrival, pranam, sankalp, water, dips, arghya, outro. Mantras are language-neutral recordings.

---

## 12. Settings specification

| Category | Setting | Type | Default | Platforms |
|---|---|---|---|---|
| Language | Language | EN / HI / MR | saved / English | All |
| Audio | Master / Music / Ambience / Narration / Effects | Slider 0–100 | 100 / 60 / 80 / 100 / 80 | All |
| Audio | Mute when unfocused (web) | Toggle | On | WebGL |
| Subtitles | Subtitles | Toggle | On | All |
| Subtitles | Size | S / M / L | M | All |
| Mantra | Show Devanagari / Transliteration / Meaning | 3 toggles | All on | All |
| Graphics | Quality preset | Low / Medium / High | Auto (Medium) | WebGL |
| Graphics | Render scale | 0.6–1.0 | 1.0 | WebGL, Quest |
| Graphics | Field of view | 60–100 | 75 | Flat |
| Graphics | Fullscreen button | Action | — | WebGL |
| Graphics | Show FPS | Toggle | Off | All |
| Controls | Mouse sensitivity | Slider | 1.0 | Flat |
| Controls | Invert Y | Toggle | Off | Flat |
| Controls | Gamepad rumble | Toggle | On | Flat |
| Comfort | Head bob | Toggle | On | Flat |
| Comfort | Reduce motion | Toggle | Off | All |
| VR Comfort | Turn style | Snap / Smooth | Snap 30° | Quest |
| VR Comfort | Locomotion | Smooth / Teleport | Smooth | Quest |
| VR Comfort | Move vignette | Toggle | On | Quest |
| VR Comfort | Dominant hand | Left / Right | Right | Quest |
| VR Comfort | Seated mode (height offset) | Toggle | Off | Quest |
| VR Comfort | Haptics intensity | Slider | 70% | Quest |
| Ritual | Default dip count | 3 / 5 / 7 | 3 | All |

All settings apply immediately, persist across sessions, and can be reset to defaults.

---

## 13. Performance budgets

| Metric | WebGL (desktop browser) | Quest 2 |
|---|---|---|
| Frame rate | 60 FPS target, 30 FPS floor | 72 FPS locked (never drop below) |
| Visible triangles | ≤ 1.5 M | ≤ 750 K total, ≤ 100 K characters |
| Draw calls (post-batching) | ≤ 300 | ≤ 150 |
| Realtime lights | 1 directional + ≤ 4 small | 1 directional (+ baked) |
| Shadows | 1 cascade, 1024, soft off | Prefer baked; optional 1 cascade 512 on hero only |
| Texture size | ≤ 2048, ≤ 1024 for most | ≤ 2048 (ASTC), most ≤ 1024 |
| Post-processing | Vignette + color | None except comfort vignette via mesh |
| MSAA | 2× | 4× (+ fixed foveated rendering) |
| Animated characters | ≤ 40 | ≤ 15 (rest static/billboard) |
| Particles | ≤ 2000 live | ≤ 500 live |
| Build size | ≤ 150 MB uncompressed, ≤ 80 MB initial download | ≤ 400 MB APK |
| Load time | ≤ 15 s on broadband | — |

**Optimization checklist:** static batching and GPU instancing; baked lightmaps + light probes; LODs on props; texture atlasing; compress audio; disable realtime reflection probes (bake); object pooling for splash/ripples; avoid `Find`/`GetComponent` in `Update`; no GC allocations in hot loops; use `Profiler`, `Frame Debugger`, and Meta's OVR Metrics Tool on Quest.

**WebGL build settings:** Brotli compression (host must send `Content-Encoding: br`), else enable *Decompression Fallback* (e.g., GitHub Pages); strip engine code; managed stripping High; disable exceptions; no development build for release; Data caching on.

---

## 14. Environment and level design brief (human-owned)

> Out of scope for the agent. Included so the world fits the systems.

### 14.1 Location: Ramkund, Panchavati, Nashik
- Rectangular stone-lined kund (tank) on the Godavari with wide stepped ghats, surrounded by temples, old stone buildings, small shrines, and the river continuing downstream.
- Time: pre-dawn (indigo, ~4:30) → sunrise (~6:00); the sun rises over the *east* edge where the Arghya marker sits.
- Atmosphere: lamp light, mist over water, marigold garlands, flags, brass pots, flower sellers, priests on platforms, pilgrims in groups, bells.

### 14.2 Level layout recommendation
| Zone | Purpose | Notes |
|---|---|---|
| Arrival plaza | Spawn, orientation, tutorial hints | Gentle approach toward the river |
| Ghat steps (top) | Pranam, Sankalp markers | Stone steps with lamps |
| Water entry | Steps descend into the kund | Depth 0 → 1.2 m over ~6 steps |
| Dip area | Main bathing zone | Flat-bottom, depth ~1.2–1.4 m (chest height), bounded by steps/ropes |
| Arghya spot | Faces east/sunrise | Clear sky view |
| Deepdaan edge (P1) | Release diyas | Flow carries them downstream |
| Procession route | Distant akhara Peshwai on far bank/street | Spline path, visible from plaza |
| Background | Temples (e.g., Kapaleshwar, Sundarnarayan vicinity), buildings, trees | Modular, instanced |

Use real photos as references (own photography preferred; check licenses for others).

### 14.3 Environment Integration Contract (what your scene must provide)
The agent builds marker prefabs in `Assets/_Snan/Prefabs/Markers/`. You drag them into your scene.

| Marker prefab | Component | Required fields | Count |
|---|---|---|---|
| `PlayerSpawn` | `PlayerSpawnPoint` | facing arrow | 1 |
| `WaterSurface` | `WaterSurface` (+ MeshRenderer water material) | scale to river | ≥ 1 |
| `WaterZone` | `WaterZone` (BoxCollider, IsTrigger) | `surfaceY`, `flowDir`, `flowSpeed`, `minDipDepth` | ≥ 1 |
| `RitualAnchor_Pranam` | `RitualAnchor` (id=`pranam`) | trigger radius | 1 |
| `RitualAnchor_Sankalp` | `RitualAnchor` (id=`sankalp`) | radius | 1 |
| `RitualAnchor_Enter` | `RitualAnchor` (id=`enter`) | volume at water edge | 1 |
| `RitualAnchor_DipArea` | `RitualAnchor` (id=`dip`) | volume of dip area | 1 |
| `RitualAnchor_Arghya` | `RitualAnchor` (id=`arghya`) | facing direction (east) | 1 |
| `RitualAnchor_Deepdaan` | `RitualAnchor` (id=`deepdaan`) | release area on water | 1 |
| `AudioZone` | `AmbientZone` | clip set, radius, priority | many |
| `NPCPath` | Spline + `SplineFollower` | speed, loop | many |
| `ProcessionPath` | Spline + `ProcessionDirector` | group prefabs | 1 |
| `SunDirection` | `AtmosphereAnchor` | sun rotation start/end | 1 |
| `PlayableBounds` | BoxCollider(s) | keep player inside | ≥ 1 |

**Layers:** `Default`, `Water`, `Ground`, `Interactable`, `NPC`, `Player`, `UI`, `Ignore Raycast`. Ground colliders must be on `Ground` (used for wading depth raycasts). Static environment meshes must be marked *Static* for baking.

**Tags:** `Player`, `MainCamera`, `Respawn`.

**Rules for the environment:** keep within the §13 budgets; bake lighting; no realtime GI; collisions simple (box/mesh colliders on steps); steps ≤ 0.2 m rise (CharacterController step offset 0.3).

### 14.4 Atmosphere (shared)
`AtmosphereController` lerps directional light color/intensity/rotation, ambient color, fog color/density and skybox exposure along a 0→1 `dawnProgress` using gradients stored in a ScriptableObject. You supply the sky material and tune the gradients.

---

## 15. Assets, sourcing and licensing

| Category | Source | License to check |
|---|---|---|
| Fonts | Google Fonts (Tiro Devanagari, Noto, Eczar, Rozha One) | SIL OFL |
| Vector ornaments | SVG Repo (Indian collection) | Verify per asset (often CC0/PD) |
| UI framework helpers | Unity UI Extensions | MIT / BSD-3 |
| 3D props | Own models; Sketchfab (CC-BY/CC0 with credit); Kenney (CC0) | Credit in-app |
| Characters/anims | Mixamo (Adobe account, free) | Adobe terms: usable in projects, not for resale as standalone assets |
| Audio SFX | Freesound (filter CC0/CC-BY), Pixabay, Sonniss GDC bundle | Verify; credit CC-BY |
| Mantras/music | Record with permission; check public-domain/traditional vs. specific recordings | Recordings have their own copyright |
| Textures | ambientCG, Poly Haven | CC0 |
| HDR sky | Poly Haven | CC0 |

Keep `docs/CREDITS.md` and an in-app Credits screen updated with every asset used.

---

## 16. Build, deployment and QA

### 16.1 WebGL build
1. Switch platform to WebGL; set Quality = `WebGL_Quality` URP asset.
2. Player Settings: Brotli (or gzip + fallback), IL2CPP, stripping High, Data caching on, resolution/canvas "fill browser window".
3. Custom WebGL template (P2): saffron loader with mandala progress ring and language toggle.
4. Host options: **itch.io (HTML5 zip, easiest)**, Netlify/Cloudflare Pages/Vercel, GitHub Pages (enable *Decompression Fallback*; larger loads).
5. Test locally via an HTTP server (not `file://`).

### 16.2 Quest 2 APK
1. Switch to Android, IL2CPP, ARM64, Vulkan, min API 29, linear color.
2. XR Plug-in Management → OpenXR + Meta Quest feature group; enable Foveated Rendering if available.
3. XR Origin rig, Interaction Profiles (Oculus Touch), Single-Pass Instanced.
4. Enable Developer Mode on the headset; deploy via Build and Run (ADB) or SideQuest / Meta Quest Developer Hub.
5. Profile with OVR Metrics Tool; confirm 72 FPS.

### 16.3 WebXR (P2)
Install WebXR Export (`com.de-panther.webxr`), add its interaction sample rig, test on **Quest Browser** over HTTPS. **VERIFY** compatibility with your Unity 6 version; if broken, ship Quest APK only and keep WebGL flat-only.

### 16.4 Test matrix
| Area | Cases |
|---|---|
| Boot | Click-to-begin gating, audio starts, language persists after reload |
| Localization | All screens in EN/HI/MR, Devanagari correct, no overflow, fallback logs |
| Input | WASD/mouse, gamepad, pointer-lock loss opens pause, Esc behavior |
| Ritual | Complete flow, skip, restart, dip counting (3/5/7), no double count |
| Water | Enter/exit, wading slowdown, ripples, splash, submersion toggle with no flicker |
| Audio | Mixer sliders, ducking, underwater muffling (WebGL **and** Quest) |
| Settings | Persist and apply, reset to defaults |
| Performance | FPS capture in busiest view on each target |
| Browsers | Chrome, Edge, Firefox, Safari (desktop); mobile shows notice |
| Quest | Locomotion, snap turn, UI ray, haptics, comfort vignette, 72 FPS |
| Soak | 15-minute run, memory stable (no leaks from pools/events) |

---

## 17. One-day plan, scope tiers, risks

### 17.1 Two parallel tracks
| Hour | Track A — Systems (agent + you) | Track B — Environment (you) |
|---|---|---|
| 0–1 | Project setup, packages, URP assets, **Devanagari spike**, folder + asmdefs | Collect references; block out ghat with ProBuilder/primitives |
| 1–3 | Core (bootstrap, events, state machine, input), flat player, interaction | Terrain/steps/kund graybox; place marker prefabs as available |
| 3–5 | Water (surface, zone, submersion, underwater), dip sequence, ripples/splash | Modular buildings and props, lighting bake setup |
| 5–7 | Ritual director + steps, audio service, localization, UI shell (menu/HUD/settings) | Set dressing, flags, lamps, NPC placeholders |
| 7–9 | Integration: drop systems into your scene, wire anchors, polish | Final lighting bake, sky, atmosphere gradients |
| 9–11 | WebGL build, browser test, perf pass, fix | Performance fixes in the scene |
| 11–13 | Quest rig + build, comfort, haptics, 72 FPS check | — |
| 13+ | Buffer, credits, deploy, record demo video | — |

If Track B is behind, run the ritual in the **graybox scene**; the demo still works.

### 17.2 Scope tiers
| Tier | Items |
|---|---|
| **P0 (ship the demo)** | Boot/click-to-begin; language select (EN/HI/MR); main menu; flat-screen player (WASD + mouse); interaction system; water surface + zone; wading; ripples + splash; dip sequence with underwater visuals + audio; ritual director R00–R07, R09; HUD; mantra panel; subtitles; settings (audio, language, graphics, subtitles); pause; outro; credits; WebGL build and deploy |
| **P1 (if time)** | Quest 2 rig + locomotion + UI ray + haptics; Deepdaan; intro Timeline cinematic; NPC bathers + procession; gamepad; controls screen; loading screen; VR comfort options |
| **P2 (later)** | WebXR; RT ripple simulation; radial mantra menu; custom WebGL template; hand tracking; lens refraction; crowd LOD systems; Trimbakeshwar site |

### 17.3 Risk register
| # | Risk | Likelihood | Impact | Mitigation |
|---|---|---|---|---|
| R1 | Devanagari renders incorrectly in TMP | High | High | Gate-0 spike; Fallback A/B/C (§10.5) |
| R2 | One day is too short | High | High | P0 only; graybox fallback; cut P1 early |
| R3 | WebGL performance/size | Medium | High | Budgets in §13, Brotli, texture limits |
| R4 | Audio filters unsupported in WebGL | Medium | Medium | Dual-stem crossfade |
| R5 | Quest 2 below 72 FPS | Medium | High | Baked lighting, no post, FFR, reduced characters |
| R6 | WebXR incompatibility with Unity 6 | Medium | Low | Treat as P2; ship APK |
| R7 | Mantra/ritual inaccuracy | Medium | High | Priest/scholar review; label as "simplified" |
| R8 | Asset/audio licensing problems | Medium | Medium | Only CC0/CC-BY; maintain CREDITS.md |
| R9 | Agent hallucinates package APIs | Medium | Medium | Agent must inspect `Library/PackageCache` and compile after each phase |
| R10 | Motion sickness in VR | Medium | Medium | Snap turn, vignette, no forced camera motion, blink-dip |
| R11 | Pointer-lock/gesture issues in browsers | Medium | Low | Click-to-begin, pause-on-unlock |

---

## 18. Post-demo roadmap
1. Review by priest/scholar, native-speaker review of HI/MR strings, record real narration.
2. Trimbakeshwar/Kushavarta site, Shaiva akhara flow, Nagar Pradakshina.
3. WebXR build for Quest Browser (no install).
4. Real-time crowd, richer Peshwai procession, day/night cycle.
5. Hand tracking and physical-hand water interaction; RT ripple simulation.
6. Installation mode: mist/air/water-jet haptics (Arduino sync via serial/OSC), haptic floor, wind and temperature cues.
7. Education pack: info cards, quiz, teacher mode, offline kiosk build.
8. Analytics-free usability testing with pilgrims and elders.

---

## 19. Appendices

### A. Glossary
| Term | Meaning |
|---|---|
| Amrit/Shahi Snan | "Nectar/Royal" bath; the main ritual bathing of the Kumbh led by akharas |
| Akhara | Monastic order (Shaiva, Vaishnava, Udasin) |
| Brahma Muhurat | Pre-dawn auspicious hour (~4–6 AM) |
| Ghat | Stepped riverbank |
| Kund | Sacred tank/pool (e.g., Ramkund) |
| Sankalp | Ritual vow/resolve |
| Arghya | Offering of water, here to the Sun |
| Deepdaan | Floating a lamp (diya) on the river |
| Peshwai | Ceremonial procession |
| Simhastha | Kumbh when Jupiter is in Leo; Nashik/Ujjain |
| Torana | Decorative temple arch |
| 6DoF | Six degrees of freedom (head position + rotation) |

### B. Source list (from research)
- Maharashtra Simhastha Mahakumbh Portal (snan calendar): `https://simhasthamahakumbh.maharashtra.gov.in/hi/snan-calendar`
- Nashik Kumbh Mela guides: `nashikkumbhmela.co.in`, `nashikkumbhmelaguide.com`, `nashiktourism.com`
- History: Wikipedia — *Nashik-Trimbakeshwar Simhastha*; Hindustan Times archive on sect conflict
- Tools: Unity UI Extensions (`unity-ui-extensions.github.io`), Unity XR Interaction Toolkit Examples (GitHub), Jettelly UI Toolkit design system article, SVG Repo (Indian collection), Google Fonts (Tiro Devanagari, Noto Sans Devanagari)
- Water research: Crest, SilVR-Water, Unity-SPH, Unity-WaterBuoyancy, URP Underwater Effects, JetUnit (UIST), GroundFlow

### C. Open decisions (answer before/at kickoff)
1. Exact Unity 6 version installed? (`6000.0.x` vs newer)
2. Is the Quest 2 available for testing today, or is VR a code-only P1 for now?
3. Will narration be recorded, TTS, or subtitles-only for the demo?
4. Who reviews the mantras and Hindi/Marathi strings?
5. Hosting choice (itch.io recommended for speed).
6. Is the 2027 mela infrastructure (barricades, tents) to be shown, or a timeless Ramkund?

### D. Definition of Done checklist
- [ ] Compiles with zero errors/warnings in Editor, WebGL and Android targets
- [ ] Full ritual completable in ≤ 12 minutes
- [ ] All screens fully localized (EN/HI/MR), Devanagari renders correctly
- [ ] Settings persist; reset works
- [ ] Underwater visuals + audio work in WebGL build (tested in browser)
- [ ] 60 FPS WebGL (mid-range laptop), 72 FPS Quest 2
- [ ] Credits and disclaimer present
- [ ] Deployed URL + Quest APK + README with run instructions
