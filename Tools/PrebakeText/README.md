# PrebakeText (`Tools/PrebakeText/`)

Build-time Devanagari text sprite generator for *Amrit Snan — Nashik Simhastha* (**Gate-0 Fallback B** per Master Project Document §10.5 and [`docs/DECISIONS.md`](../../docs/DECISIONS.md) `D11`).

## Current Project Status

- **Active Runtime Default:** `SettingsModel.textBackend = TextBackend.Tmp` (`TmpTextRenderer`).
- **Prebaked Output Folder (`Assets/_Snan/Resources/PrebakedText/`):** Not generated/populated unless human Gate-0 visual testing in `Assets/_Snan/Scenes/99_Sandbox_Test.unity` reveals broken Devanagari vowel signs (matras), reph, or conjuncts in TextMeshPro.
- **How Unity Consumes It:** `PrebakedTextRenderer` (attached alongside `TmpTextRenderer` on every `LocalizedText` component via `SnanUiBuilder` and `SnanSceneBuilder`) reads `Resources/PrebakedText/manifest.json` at runtime, swaps in pre-shaped PNG sprites when `TextBackend.Prebaked` is selected (`4` key in `99_Sandbox_Test` or Language tab toggle in `SettingsScreen`), and falls back cleanly to TMP for any unbaked key.

---

## 1. Prerequisites

1. Source SIL OFL `.ttf` fonts are already present under `Assets/_Snan/Fonts/` (notably `NotoSansDevanagari-Regular.ttf` and `TiroDevanagariMarathi-Regular.ttf`).
2. Install Python 3.10+ and **Pillow with `libraqm`** (FriBidi + HarfBuzz + Raqm):
   - **Windows (recommended):**
     ```powershell
     py -m pip install pillow
     ```
     If `py -c "from PIL import features; print(features.check('raqm'))"` prints `False`, install `fribidi` / `libraqm` DLLs or use Conda:
     ```powershell
     conda install -c conda-forge pillow libraqm
     ```
   - **macOS (Homebrew):**
     ```bash
     brew install libraqm harfbuzz fribidi
     pip install --no-binary :all: pillow
     ```
   - **Ubuntu/Debian:**
     ```bash
     sudo apt-get install -y libraqm-dev libharfbuzz-dev libfribidi-dev
     pip install pillow
     ```

Verify complex-script shaping is active:
```powershell
py -c "from PIL import features; assert features.check('raqm'), 'raqm missing!'"
```

---

## 2. Generate Prebaked Sprites & Manifest

From the repository root:
```powershell
py Tools/PrebakeText/prebake_strings.py
```

This reads `Assets/_Snan/Resources/Localization/{hi,mr}.json` (`147` keys each, expanding `{0}` placeholder keys for glyphs `E/F/X/Y/Trigger/A/B`, `outro.dips`, and `step.dips.instr` `{0}/{1}`, while leaving `ui.dips.counter` `"{0} / {1}"` to TMP numeric rendering) and writes:
- `Assets/_Snan/Resources/PrebakedText/{hi,mr}/*.png` (white-on-transparent RGBA so Unity `Image.color` tints freely)
- `Assets/_Snan/Resources/PrebakedText/manifest.json`

Optional flags:
- `--font-hi <path>` — override Hindi `.ttf`/`.otf` path
- `--font-mr <path>` — override Marathi `.ttf`/`.otf` path
- `--font-size 42` — pixel height for rasterization
- `--max-width 1400` — word-wrap width in pixels
- `--padding 10` — border padding around text in pixels

---

## 3. Unity Import Settings

After running `prebake_strings.py`:
1. Return to Unity Editor so it imports `Assets/_Snan/Resources/PrebakedText/`.
2. Select all generated PNGs under `Assets/_Snan/Resources/PrebakedText/{hi,mr}/` and set **Texture Type = Sprite (2D and UI)**.
3. In-game, switch **TextBackend** to `Prebaked` (press **`4`** in `99_Sandbox_Test.unity` or enable the `Prebaked` toggle in the Language tab of `SettingsScreen`) to verify crisp shaped Devanagari sprites.
