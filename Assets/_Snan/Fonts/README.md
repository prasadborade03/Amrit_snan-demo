# Fonts & Devanagari Typography Guide (`Assets/_Snan/Fonts/`)

All fonts for *Amrit Snan — Nashik Simhastha* use the **SIL Open Font License (OFL 1.1)** from Google Fonts (with `OFL.txt` stored in each family directory).

---

## 1. Installed Font Families & Generated TMP SDF Assets

All 7 font families are already downloaded and **7 primary Dynamic TMP SDF Font Assets** have been generated into this directory via **`Snan > Fonts > Generate TMP Font Assets`** (`SnanFontAssetGenerator`):

| Family Folder | Role in Project | Source Regular Font Used | Generated TMP SDF Asset |
|---|---|---|---|
| `Noto_Sans/` | Primary English/Latin UI body & tooltips | `static/NotoSans-Regular.ttf` | `static/NotoSans-Regular_SDF.asset` |
| `Noto_Sans_Devanagari/` | Primary Hindi (`hi`) & Marathi (`mr`) UI body | `static/NotoSansDevanagari-Regular.ttf` | `static/NotoSansDevanagari-Regular_SDF.asset` |
| `Tiro_Devanagari_Hindi/` | Hindi display titles & **default Mantra font** | `TiroDevanagariHindi-Regular.ttf` | `TiroDevanagariHindi-Regular_SDF.asset` |
| `Tiro_Devanagari_Marathi/` | Marathi display titles & glyph forms | `TiroDevanagariMarathi-Regular.ttf` | `TiroDevanagariMarathi-Regular_SDF.asset` |
| `Eczar/` | Heritage Latin/Devanagari display font (`ThemeSO.displayFont`) | `static/Eczar-Regular.ttf` | `static/Eczar-Regular_SDF.asset` |
| `Rozha_One/` | Optional decorative Devanagari display face | `RozhaOne-Regular.ttf` | `RozhaOne-Regular_SDF.asset` |
| `ABeeZee/` | Clean readable Latin alternate | `ABeeZee-Regular.ttf` | `ABeeZee-Regular_SDF.asset` |

- **Global Fallbacks:** `SnanFontAssetGenerator` automatically wires `NotoSansDevanagari-Regular_SDF` and `NotoSans-Regular_SDF` into each font asset's fallback table AND into `Assets/TextMesh Pro/Resources/TMP Settings.asset` (`fallbackFontAssets`) so mixed Devanagari + Latin + digits render seamlessly.
- **Theme Assignments (`SnanDefaultTheme.asset`):** `displayFont = Eczar-Regular_SDF`, `bodyFont = NotoSans-Regular_SDF` (with `NotoSansDevanagari-Regular_SDF` fallback), `mantraFont = TiroDevanagariHindi-Regular_SDF`.

---

## 2. Regenerating TMP SDF Font Assets (`Snan > Fonts > Generate TMP Font Assets`)

`SnanFontAssetGenerator` filters automatically to the 7 primary `*-Regular.ttf` files (ignoring 100+ extra weight/condensed variants bundled inside `Noto_Sans/static/` and `Noto_Sans_Devanagari/static/`) and builds Dynamic `2048 x 2048` `SDFAA` multi-atlas assets seeded with:
- Basic Latin (`0020–007E`), Latin Extended / IAST diacritics (`00A0–017F` on Latin fonts), Devanagari (`0900–097F` incl. Danda/Double Danda `0964–0965`), `ZWNJ` (`200C`), `ZWJ` (`200D`), and em-dash (`2014`).

To rebuild all 7 `_SDF.asset` files after replacing any `.ttf`, simply run **`Snan > Fonts > Generate TMP Font Assets`** in Unity Editor (no manual Font Asset Creator steps required).

---

## 3. Gate-0 Devanagari Shaping Verification (`TmpTextRenderer` vs `PrebakedTextRenderer`)

Per Master Project Document §10.5, **TextMeshPro does not perform complex-script OpenType shaping** out of the box (vowel signs/matras, reph, and conjuncts may misplace depending on font glyph coverage).

1. Open `Assets/_Snan/Scenes/99_Sandbox_Test.unity` and press **Play** (`Gate0SandboxController`).
2. Compare the three canonical Gate-0 verification strings against a modern web browser displaying exact UTF-8 text:
   - `गङ्गे च यमुने चैव गोदावरि सरस्वति`
   - `क्षमा ज्ञान श्री कृष्ण`
   - `मराठी सेटिंग्ज उपशीर्षके`
3. Press **`1` / `2` / `3`** for EN/HI/MR and **`4`** to toggle live between `TmpTextRenderer` (`TextBackend.Tmp`, default) and `PrebakedTextRenderer` (`TextBackend.Prebaked`).
4. If any matra/reph/conjunct is visually broken in TMP during human QA, generate shaped PNG sprites via `Tools/PrebakeText/prebake_strings.py` (see [`Tools/PrebakeText/README.md`](../../../Tools/PrebakeText/README.md)) and record the production choice in [`docs/DECISIONS.md`](../../../docs/DECISIONS.md).
