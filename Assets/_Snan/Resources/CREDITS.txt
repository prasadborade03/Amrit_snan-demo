# Credits & Attribution (`docs/CREDITS.md`)

## Disclaimer

> **Educational & Cultural Demonstration:** *Amrit Snan — Nashik Simhastha* is an independent educational and cultural demonstration. It is **not** an official Kumbh Mela product and is **not** a substitute for pilgrimage or sacred observance.
>
> **Provisional Mantras & Ritual Flow:** All Sanskrit mantra texts, transliterations, translations, and simplified ritual sequences used in this project are provisional until reviewed and verified by a knowledgeable priest (*pujari*) or scholar, and native Hindi/Marathi speakers. Where local or akhara traditions differ, a neutral simplified representation is shown.

---

## Third-Party Assets, Fonts, 3D Environment, Audio & Packages

*Every font, audio clip, 3D model, texture, icon, shader, or package used in the project is recorded here and mirrored in `Assets/_Snan/Resources/CREDITS.txt` for the in-app Credits screen.*

| Category | Asset / Package / Font | Author / Source | License | URL / Reference | Notes |
|---|---|---|---|---|---|
| Fonts | Noto Sans, Noto Sans Devanagari, Tiro Devanagari Hindi, Tiro Devanagari Marathi, Eczar, Rozha One, ABeeZee | Google Fonts | SIL Open Font License (OFL 1.1) | `Assets/_Snan/Fonts/` (`OFL.txt` per family) | Bundled `.ttf` fonts + Dynamic TMP `_SDF.asset` files |
| 3D Environment (Ramkund Master) | Godavari Ghat, Ramkund, 15 Preserved Landmarks & 405 Reconstructed Nashik Buildings (`Ramkund_Godavari_Master.blend`) | Project Author (Prasad Borade) + Poly Haven CC0 | Project / CC0 | `Ramkund_Blender_Master/` & `Assets/_Snan/Art/Environment/Models/` | Exported as 9 modular FBXs and unpacked into `Assets/_Snan/Scenes/Ram_kund1.unity` |
| PBR Textures & Props (Environment) | `sandstone_blocks_04`, `seaworn_sandstone_brick`, `stone_pavers`, `worn_asphalt`, `aerial_grass_rock`, 7 plaster packs, 4 roof packs, `rough_concrete`, `tree_small_02`, `shrub_01/02/03`, `wild_rooibos_bush`, `potted_plant_02`, `concrete_road_barrier`, `planter_box_01`, `rollershutter_door`, `Barrel_01`, `modular_electricity_poles`, `brass_diya_lantern`, `brass_pot_01`, `CoffeeCart_01`, `covered_car`, `flower_gazania`, `flower_ursinia`, `grass_bermuda_01`, `painted_wooden_bench` | Poly Haven (`polyhaven.com`) | CC0 (Public Domain) | `Ramkund_Blender_Master/Documentation/Asset_Manifest.md` | Full source URLs and local paths listed in `Asset_Manifest.md` |
| UI Art (Placeholder) | `Panel_Parchment.png`, `Frame_BrassCorners.png`, `Motif_ToranaArch.png`, `Motif_LotusRosette.png`, `SnanHoldRing.png`, `Icon_Diya_Unlit.png`, `Icon_Diya_Lit.png` | Project Procedural Generator (`SnanUiSpriteGenerator`) | Project / CC0 | `Assets/_Snan/UI/{Sprites,Icons}/` | Procedural 9-slice parchment/brass frames, motifs, and diya HUD icons |
| Water / VFX Textures & Shaders | `WaterNormal_A.png`, `WaterNormal_B.png`, `WaterRippleRing.png`, `LensDroplets.png`, `Snan_Water.shader`, `Snan_Ripple.shader`, `Snan_Droplets.shader`, `Snan_UI_Ornament.shader`, `Snan_VrComfortVignette.shader` | Project Procedural Generator & Custom HLSL (`SnanWaterTextureGenerator` / `Assets/_Snan/Shaders/`) | Project / CC0 | `Assets/_Snan/Shaders/` | WebGL 2 + Quest 2 URP custom shaders & procedural maps |
| Audio (Placeholder) | `River_Dry.wav`, `River_Muffled.wav`, `Underwater_Rumble.wav`, `Tanpura_Drone.wav`, `Temple_Bell.wav`, `Conch_Placeholder.wav`, `Footstep_DryStone.wav`, `Footstep_WetStone.wav`, `Footstep_Wade.wav`, `Splash_Small.wav`, `Splash_Large.wav`, `UI_Click.wav` | Project Procedural Synthesizer (`SnanAudioPlaceholderGenerator`) | **DO NOT SHIP — Procedural Placeholder** | `Assets/_Snan/Audio/{Ambience,Music,SFX}/` | **DO NOT SHIP.** Temporary synthesized WAV clips for testing; replace with licensed CC0/CC-BY or recorded audio before release |
| Mantra Audio | `SNAAN_MANTRA_-_Gange_Cha_Yamune_Chaiva_-_Mantra_to_Chant_Before_Bathing_for_Good_Health_and_Purity.wav` | User-provided | Pending final attribution details | `Assets/_Snan/Audio/Mantras/` | Snan mantra audio clip wired to `Step_06_mantra` (`RitualStepSO`), `MantraPlayer`, and `MantraPanel` ("Mantra Music" toggle) |
| Legacy / Reference Pack (Unused at Runtime) | `Assets/Imported_GodaAarti/` (`AllSkyFree`, `russian_buildings`, `abhi-pandit`, `AartiScene.unity`, props & audio clips) | Third-party / earlier prototype imports | Third-party (verify or exclude before release) | `Assets/Imported_GodaAarti/` | **Not used** by `_Snan` scenes or builds; kept for asset reference only |
| Unity Packages & Tooling | Unity URP (`17.5.0`), Shader Graph (`17.5.0`), Input System (`1.19.0`), uGUI/TMP (`2.5.0`), Cinemachine (`3.1.8`), Splines (`2.9.2`), Timeline (`1.8.12`), AI Navigation (`2.0.13`), XRI (`3.7.0`), XR Management (`4.7.0`), OpenXR (`1.19.0`), Meta OpenXR (`2.7.0`), `com.coplaydev.unity-mcp` | Unity Technologies / CoplayDev | Unity Companion License / MIT | `Packages/manifest.json` | Core runtime & editor packages |
