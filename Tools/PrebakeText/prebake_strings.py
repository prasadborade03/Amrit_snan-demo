#!/usr/bin/env python3
"""
Pre-bakes Hindi (hi) and Marathi (mr) localization strings to RGBA PNG sprites
using Pillow + libraqm complex-script shaping for Unity Gate-0 fallback rendering.

Outputs:
  Assets/_Snan/Resources/PrebakedText/{hi,mr}/*.png
  Assets/_Snan/Resources/PrebakedText/manifest.json
"""

import argparse
import json
import re
import sys
from pathlib import Path

try:
    from PIL import Image, ImageDraw, ImageFont, features
except ImportError as exc:
    print(
        "[ERROR] Pillow is not installed. Run: pip install pillow",
        file=sys.stderr,
    )
    raise SystemExit(1) from exc


DEFAULT_GLYPHS = ["E", "F", "X", "Y", "Trigger", "A", "B"]


def verify_raqm() -> None:
    if not features.check("raqm"):
        print(
            "[ERROR] Pillow was built without libraqm support (features.check('raqm') == False).\n"
            "Devanagari matras and conjuncts will NOT shape properly without libraqm.\n"
            "See Tools/PrebakeText/README.md for installation steps.",
            file=sys.stderr,
        )
        raise SystemExit(2)


def find_font(fonts_dir: Path, preferred_names: list[str]) -> Path | None:
    if not fonts_dir.exists():
        return None
    all_fonts = list(fonts_dir.rglob("*.ttf")) + list(fonts_dir.rglob("*.otf"))
    for pref in preferred_names:
        for f in all_fonts:
            if pref.lower() in f.name.lower():
                return f
    for f in all_fonts:
        if "devanagari" in f.name.lower():
            return f
    return all_fonts[0] if all_fonts else None


def sanitize_filename(key: str) -> str:
    return re.sub(r"[^a-zA-Z0-9._-]+", "_", key).replace(".", "_")


def expand_entries(table: dict[str, str]) -> list[tuple[str, str]]:
    expanded: list[tuple[str, str]] = []
    for key, text in table.items():
        if "{0}" not in text and "{1}" not in text:
            expanded.append((key, text))
            continue

        if key == "step.dips.instr":
            for req in (3, 5, 7):
                for done in range(0, req + 1):
                    expanded.append((f"{key}__{done}_{req}", text.format(done, req)))
        elif key == "outro.dips":
            for dips in range(0, 8):
                expanded.append((f"{key}__{dips}", text.format(dips)))
        elif "{0}" in text and "{1}" not in text:
            for glyph in DEFAULT_GLYPHS:
                expanded.append((f"{key}__{glyph}", text.format(glyph)))
        else:
            expanded.append((key, text))
    return expanded


def wrap_text(text: str, font: ImageFont.FreeTypeFont, max_width: int, draw: ImageDraw.ImageDraw) -> list[str]:
    if max_width <= 0:
        return text.splitlines() or [text]

    lines: list[str] = []
    for paragraph in text.splitlines() or [text]:
        words = paragraph.split(" ")
        current = ""
        for word in words:
            candidate = word if not current else f"{current} {word}"
            bbox = draw.textbbox((0, 0), candidate, font=font)
            if bbox[2] - bbox[0] <= max_width or not current:
                current = candidate
            else:
                lines.append(current)
                current = word
        if current:
            lines.append(current)
    return lines or [""]


def render_string_png(
    text: str,
    font: ImageFont.FreeTypeFont,
    output_path: Path,
    max_width: int,
    padding: int,
) -> tuple[int, int]:
    dummy = Image.new("RGBA", (16, 16), (0, 0, 0, 0))
    draw = ImageDraw.Draw(dummy)
    lines = wrap_text(text, font, max_width, draw)

    line_spacing = int(font.size * 0.3)
    line_heights: list[int] = []
    max_line_w = 1
    for line in lines:
        bbox = draw.textbbox((0, 0), line, font=font)
        w = max(1, bbox[2] - bbox[0])
        h = max(1, bbox[3] - bbox[1])
        max_line_w = max(max_line_w, w)
        line_heights.append(h)

    total_h = sum(line_heights) + line_spacing * max(0, len(lines) - 1)
    img_w = max_line_w + padding * 2
    img_h = total_h + padding * 2

    img = Image.new("RGBA", (img_w, img_h), (255, 255, 255, 0))
    canvas = ImageDraw.Draw(img)

    y = padding
    for idx, line in enumerate(lines):
        bbox = canvas.textbbox((0, 0), line, font=font)
        offset_x = padding - bbox[0]
        offset_y = y - bbox[1]
        canvas.text((offset_x, offset_y), line, font=font, fill=(255, 255, 255, 255))
        y += line_heights[idx] + line_spacing

    output_path.parent.mkdir(parents=True, exist_ok=True)
    img.save(output_path, format="PNG")
    return img_w, img_h


def main() -> None:
    repo_root = Path(__file__).resolve().parents[2]
    parser = argparse.ArgumentParser(description="Prebake Devanagari localization PNG sprites.")
    parser.add_argument("--l10n-dir", type=Path, default=repo_root / "Assets/_Snan/Resources/Localization")
    parser.add_argument("--fonts-dir", type=Path, default=repo_root / "Assets/_Snan/Fonts")
    parser.add_argument("--out-dir", type=Path, default=repo_root / "Assets/_Snan/Resources/PrebakedText")
    parser.add_argument("--font-hi", type=Path, default=None)
    parser.add_argument("--font-mr", type=Path, default=None)
    parser.add_argument("--font-size", type=int, default=42)
    parser.add_argument("--max-width", type=int, default=1400)
    parser.add_argument("--padding", type=int, default=10)
    args = parser.parse_args()

    verify_raqm()

    font_hi_path = args.font_hi or find_font(
        args.fonts_dir,
        ["NotoSansDevanagari-Regular", "TiroDevanagariHindi-Regular", "NotoSansDevanagari"],
    )
    font_mr_path = args.font_mr or find_font(
        args.fonts_dir,
        ["TiroDevanagariMarathi-Regular", "NotoSansDevanagari-Regular", "NotoSansDevanagari"],
    )

    if font_hi_path is None or font_mr_path is None:
        print(
            f"[ERROR] No .ttf/.otf fonts found in '{args.fonts_dir}'. "
            "Download SIL OFL Devanagari fonts per Assets/_Snan/Fonts/README.md first.",
            file=sys.stderr,
        )
        raise SystemExit(3)

    font_hi = ImageFont.truetype(str(font_hi_path), args.font_size, layout_engine=ImageFont.Layout.RAQM)
    font_mr = ImageFont.truetype(str(font_mr_path), args.font_size, layout_engine=ImageFont.Layout.RAQM)

    manifest_entries: list[dict] = []
    lang_configs = [("hi", font_hi), ("mr", font_mr)]

    for lang_code, font in lang_configs:
        json_path = args.l10n_dir / f"{lang_code}.json"
        if not json_path.exists():
            print(f"[WARN] Missing localization file: {json_path}")
            continue

        table = json.loads(json_path.read_text(encoding="utf-8"))
        for entry_key, resolved_text in expand_entries(table):
            file_stem = sanitize_filename(entry_key)
            png_path = args.out_dir / lang_code / f"{file_stem}.png"
            w, h = render_string_png(resolved_text, font, png_path, args.max_width, args.padding)
            manifest_entries.append(
                {
                    "lang": lang_code,
                    "key": entry_key,
                    "resourcePath": f"PrebakedText/{lang_code}/{file_stem}",
                    "width": w,
                    "height": h,
                }
            )

    args.out_dir.mkdir(parents=True, exist_ok=True)
    manifest_path = args.out_dir / "manifest.json"
    manifest_path.write_text(
        json.dumps({"entries": manifest_entries}, ensure_ascii=False, indent=2),
        encoding="utf-8",
    )
    print(f"[OK] Prebaked {len(manifest_entries)} sprites -> {manifest_path}")


if __name__ == "__main__":
    main()
