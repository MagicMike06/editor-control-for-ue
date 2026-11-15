#!/usr/bin/env python3
"""Generates the plugin's icons from icons/map.tsv and the vendored Tabler outline icons (icons/tabler/, MIT).

src/package/actionicons/   white glyph, shown on device keys
src/package/actionsymbols/ black glyph, shown next to the action in the Options+ action list
src/package/metadata/Icon256x256.png   plugin icon

Options+ renders these SVGs from fills only, so Tabler's strokes are converted to filled outlines with picosvg.
Files are named after the action class: Loupedeck.UnrealEditorControlsPlugin.<Class>.svg.

Requires: pip install picosvg resvg-py pillow   (see requirements.txt)
"""
import io
import re
import sys
from pathlib import Path

import resvg_py
from PIL import Image
from picosvg.svg import SVG

ROOT = Path(__file__).resolve().parent.parent
ICONS = ROOT / "icons"
PACKAGE = ROOT / "src" / "package"
NAMESPACE = "Loupedeck.UnrealEditorControlsPlugin"
PLUGIN_ICON = "adjustments-horizontal"

# Tabler's invisible 24x24 frame: Options+ would draw it as a solid square.
FRAME = re.compile(r'\s*<path[^>]*d="M0 0h24v24H0z"[^>]*/>')


def read_map() -> dict:
    entries = {}
    for line in (ICONS / "map.tsv").read_text(encoding="utf-8").splitlines():
        if line.strip() and not line.startswith("#"):
            action, icon = line.split("\t")
            entries[action] = icon
    return entries


def outline(icon: str) -> str:
    """The Tabler icon as filled outlines (no strokes), black, 24x24."""
    svg = (ICONS / "tabler" / f"{icon}.svg").read_text(encoding="utf-8")
    svg = FRAME.sub("", svg)
    svg = re.sub(r'\s+class="[^"]*"', "", svg).replace('stroke="currentColor"', 'stroke="#000000"')
    return SVG.fromstring(svg).topicosvg().tostring()


def recolor(svg: str, color: str, size: int) -> str:
    svg = re.sub(r'fill="[^"]*"', f'fill="{color}"', svg).replace("<defs/>", "")
    svg = re.sub(r'width="[\d.]+"', f'width="{size}"', svg, count=1)
    return re.sub(r'height="[\d.]+"', f'height="{size}"', svg, count=1)


def render(svg: str, size: int) -> Image.Image:
    png = resvg_py.svg_to_bytes(svg_string=svg, width=size, height=size)
    return Image.open(io.BytesIO(bytes(png))).convert("RGBA")


def plugin_icon(glyph: str) -> Image.Image:
    """Dark rounded tile with the white glyph: reads on both the light and dark Options+ themes."""
    inner = re.sub(r"^<svg[^>]*>|</svg>$", "", recolor(glyph, "#FFFFFF", 24).strip())
    svg = (
        '<svg xmlns="http://www.w3.org/2000/svg" width="256" height="256" viewBox="0 0 256 256">'
        '<rect x="8" y="8" width="240" height="240" rx="52" fill="#16161A"/>'
        '<rect x="8" y="8" width="240" height="240" rx="52" fill="none" stroke="#3A3A44" stroke-width="4"/>'
        f'<g transform="translate(48 48) scale(6.6667)">{inner}</g></svg>'
    )
    return render(svg, 256)


def main() -> int:
    targets = {"actionicons": ("#FFFFFF", 100), "actionsymbols": ("#000000", 24)}
    for folder in targets:
        out = PACKAGE / folder
        out.mkdir(parents=True, exist_ok=True)
        for old in out.glob("*.svg"):
            old.unlink()

    missing = []
    entries = read_map()
    for action, icon in entries.items():
        if not (ICONS / "tabler" / f"{icon}.svg").exists():
            missing.append(icon)
            continue
        glyph = outline(icon)
        # Options+ looks up dynamic folder icons under an extra "#DynamicFolder___DynamicFolder#" name too.
        names = [f"{NAMESPACE}.{action}.svg"]
        if action.endswith("Folder"):
            names.append(f"#DynamicFolder___DynamicFolder#{NAMESPACE}.{action}.svg")
        for folder, (color, size) in targets.items():
            for name in names:
                (PACKAGE / folder / name).write_text(recolor(glyph, color, size), encoding="utf-8")

    (PACKAGE / "metadata").mkdir(parents=True, exist_ok=True)
    plugin_icon(outline(PLUGIN_ICON)).save(PACKAGE / "metadata" / "Icon256x256.png")

    print(f"{len(entries) - len(missing)} action icons -> {PACKAGE.relative_to(ROOT)}/actionicons + actionsymbols")
    if missing:
        print("missing Tabler icons: " + ", ".join(sorted(set(missing))), file=sys.stderr)
        return 1
    return 0


if __name__ == "__main__":
    sys.exit(main())
