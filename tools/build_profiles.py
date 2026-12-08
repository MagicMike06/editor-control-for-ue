#!/usr/bin/env python3
"""Builds the default Options+ profiles (src/package/profiles/*.lp5) from profiles/*.json.

An .lp5 is a zip holding ApplicationInfo.json (the app entry), ProfileInfo.json (the layout), metadata/ (package
yaml, key previews for the profile picker) and ActionIcons/ (icon templates of the folders the profile defines).
Device types: Loupedeck70 = MX Keypad / MX Creative Keypad, Loupedeck71 = MX Creative Dialpad, Loupedeck72 = Actions Ring.
GUIDs are derived from names, so rebuilding updates the same profile instead of adding a new one.

Requires the icons from build_icons.py. With --sheet, also writes docs/default-profiles.png.
"""
import base64
import functools
import io
import json
import re
import sys
import uuid
import zipfile
from datetime import datetime, timezone
from pathlib import Path

import resvg_py
from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parent.parent
SRC = ROOT / "src"
PACKAGE = SRC / "package"
PLUGIN = "UnrealEditorControls"
NAMESPACE = "Loupedeck.UnrealEditorControlsPlugin"
APP_NAME = "@_" + PLUGIN.lower()
APP_DISPLAY_NAME = "Unreal Editor"
PROFILE_DISPLAY_NAME = "Editor Controls for Unreal"
LAYOUT7 = "Loupedeck.Service.Devices.Loupedeck7Devices."
PROFILE_ACTION = "$@Generic___@ProfileAction___"
FOLDER_DESCRIPTION = "Group and nest multiple actions"
DEVICE_NAMES = {"Loupedeck70": "MX Keypad / MX Creative Keypad", "Loupedeck71": "MX Creative Dialpad", "Loupedeck72": "Actions Ring"}

KEY = 116
FONT_FILES = ["C:/Windows/Fonts/segoeui.ttf", "/System/Library/Fonts/Helvetica.ttc", "DejaVuSans.ttf"]
BLACK, WHITE = 0xFF000000, 0xFFFFFFFF


def guid(*parts: str) -> str:
    return uuid.uuid5(uuid.NAMESPACE_URL, "/".join((PLUGIN,) + parts)).hex.upper()


def action_name(cls: str) -> str:
    if cls.endswith("Folder"):  # dynamic folders are referenced through the folder action
        return f"${PLUGIN}___#DynamicFolder___DynamicFolder#{NAMESPACE}.{cls}"
    return f"${PLUGIN}___{NAMESPACE}.{cls}"


def font(size: int) -> ImageFont.FreeTypeFont:
    for name in FONT_FILES:
        try:
            return ImageFont.truetype(name, size)
        except OSError:
            continue
    return ImageFont.load_default(size)


def plugin_version() -> str:
    yaml = (PACKAGE / "metadata" / "LoupedeckPackage.yaml").read_text(encoding="utf-8")
    return re.search(r"^version:\s*(\S+)", yaml, re.M).group(1)


@functools.cache
def display_names() -> dict:
    """Class name -> display name, read from the action sources (the base(...) or displayName: argument)."""
    names = {}
    for cs in [*(SRC / "Actions").glob("*.cs"), *(SRC / "Folders").glob("*.cs"), *(SRC / "Haptics").glob("*.cs")]:
        text = cs.read_text(encoding="utf-8")
        names.update(re.findall(r'public (\w+)\(\)\s*:\s*base\("([^"]+)"', text))
        names.update(re.findall(r'public (\w+)\(\)\s*:\s*base\(\s*\n\s*"([^"]+)"', text))
        names.update(re.findall(r'public (\w+)\(\)\s*\{\s*this\.DisplayName = "([^"]+)"', text))
        names.update(re.findall(r'public (\w+)\(\)\s*:\s*base\(displayName: "([^"]+)"', text))
        # Time dilation presets: base(0.25f) -> "Time Dilation 0.25×" (TimeDilationPresetCommand)
        names.update((cls, f"Time Dilation {float(value):g}×") for cls, value in re.findall(r'public (\w+)\(\)\s*:\s*base\(([\d.]+)f\)', text))
    return names


@functools.cache
def icon_map() -> dict:
    lines = (ROOT / "icons" / "map.tsv").read_text(encoding="utf-8").splitlines()
    return dict(line.split("\t") for line in lines if line.strip() and not line.startswith("#"))


def action_svg(cls: str) -> str:
    return (PACKAGE / "actionicons" / f"{NAMESPACE}.{cls}.svg").read_text(encoding="utf-8")


def tabler_svg_white(icon: str) -> str:
    """Stroked Tabler icon in white, for folder icon templates."""
    svg = (ROOT / "icons" / "tabler" / f"{icon}.svg").read_text(encoding="utf-8")
    svg = re.sub(r'\s*<path[^>]*d="M0 0h24v24H0z"[^>]*/>', "", svg)
    svg = re.sub(r'\s+class="[^"]*"', "", svg).replace('stroke="currentColor"', 'stroke="#FFFFFF"')
    return re.sub(r'width="24"\s+height="24"', 'width="100" height="100"', svg, count=1)


def key_image(svg: str, label: str) -> Image.Image:
    """A key as Options+ draws it with the default icon template: glyph on top, label below, on black."""
    scale = KEY / 100
    key = Image.new("RGBA", (KEY, KEY), (0, 0, 0, 255))
    size = round(60 * scale)
    glyph = Image.open(io.BytesIO(bytes(resvg_py.svg_to_bytes(svg_string=svg, width=size, height=size)))).convert("RGBA")
    key.paste(glyph, (round(20 * scale), round(6 * scale)), glyph)
    draw = ImageDraw.Draw(key)
    f = font(15)
    while draw.textlength(label, font=f) > KEY - 6 and f.size > 9:
        f = font(f.size - 1)
    draw.text((KEY / 2, round(85 * scale)), label, fill="white", font=f, anchor="mm")
    return key


def png_base64(image: Image.Image) -> str:
    out = io.BytesIO()
    image.save(out, format="PNG")
    return base64.b64encode(out.getvalue()).decode("ascii")


def folder_template(icon: str, label: str) -> dict:
    return {
        "backgroundColor": BLACK,
        "items": [
            {
                "$type": "Loupedeck.Service.ActionIconImageItem, LoupedeckShared",
                "image": base64.b64encode(tabler_svg_white(icon).encode("utf-8")).decode("ascii"),
                "imageFileName": f"{icon}.svg",
                "imageColor": WHITE,
                "imageRotation": "None",
                "isVisible": True,
                "itemType": "Image",
                "area": {"x": 20, "y": 6, "width": 60, "height": 60, "isFullScreen": False},
            },
            {
                "$type": "Loupedeck.Service.ActionIconTextItem, LoupedeckShared",
                "text": label,
                "textColor": WHITE,
                "fontSize": 5,
                "fontName": "Brown Logitech Pan Light",
                "isVisible": True,
                "itemType": "Text",
                "area": {"x": 0, "y": 70, "width": 100, "height": 30, "isFullScreen": False},
            },
        ],
    }


def control(i: int, press=None, rotate=None) -> dict:
    return {"$type": LAYOUT7 + "ProfileLayoutControl7, LoupedeckService", "controlId": i, "pressAction": press, "rotateAction": rotate}


def page(name: str, display_name: str, controls: list, description=None) -> dict:
    return {"$type": LAYOUT7 + "ProfileLayoutPage7, LoupedeckService", "name": name, "displayName": display_name,
            "description": description, "controls": controls}


class Profile:
    def __init__(self, layout: dict):
        self.layout = layout
        self.device = layout["device"]
        self.profile_actions = []
        self.folder_pages = []
        self.folder_icons = {}
        self.folders = {}  # action name -> (icon, label)

    def key_action(self, key) -> str:
        if isinstance(key, str):
            if key not in display_names():
                raise SystemExit(f"{self.layout['file']}: unknown action {key}")
            return action_name(key)

        folder_id = guid(self.device, "folder", key["folder"])
        name = PROFILE_ACTION + folder_id
        self.profile_actions.append({
            "$type": "Loupedeck.Service.ApplicationProfileCommand, LoupedeckService",
            "isCommand": True,
            "name": name,
            "templateActionName": "$@Generic___@OpenFolder",
            "actionParameters": {
                "$type": "Loupedeck.ActionEditorActionParameters, PluginApi",
                "parameters": {"$type": "Loupedeck.StringDictionaryNoCase, PluginApi", "folderName": ""},
                "count": 1,
            },
            "displayName": key["folder"],
            "description": FOLDER_DESCRIPTION,
            "groupName": "Folders",
            "superGroupName": "@navigation",
            "isProfileAction": True,
            "isMultiState": False,
            "isResetCommand": False,
            "adjustmentName": None,
            "states": None,
        })
        controls = [control(i, self.key_action(k)) for i, k in enumerate(key["keys"])]
        self.folder_pages.append(page(folder_id, "Folder", controls, FOLDER_DESCRIPTION))
        self.folder_icons[name] = folder_template(key["icon"], key["folder"])
        self.folders[name] = (key["icon"], key["folder"])
        return name

    def preview(self, i: int, action):
        if action is None:
            return None
        if action in self.folders:
            icon, label = self.folders[action]
            svg = tabler_svg_white(icon)
        else:
            cls = action.rsplit(".", 1)[1].split("#")[-1]
            svg, label = action_svg(cls), display_names()[cls]
        return {"controlId": i, "actionName": action, "displayName": label, "description": "", "image": png_base64(key_image(svg, label))}

    def build(self) -> Path:
        device = self.device
        press_pages = [
            page(guid(device, "page", p["name"]), p["name"], [control(i, self.key_action(k)) for i, k in enumerate(p["keys"])])
            for p in self.layout["pages"]
        ]
        for d in self.layout.get("dials", []):
            if d and d not in display_names():
                raise SystemExit(f"{self.layout['file']}: unknown dial {d}")
        dials = [action_name(d) if d else None for d in self.layout.get("dials", [])]
        rotate_pages = [page(guid(device, "dials"), "Dial Page", [control(i, rotate=d) for i, d in enumerate(dials)])] if dials else []

        profile_id = guid(device, "profile")
        workspace_id = guid(device, "workspace")
        profile = {
            "$type": "Loupedeck.Service.ApplicationProfile, LoupedeckService",
            "name": profile_id,
            "profileFlags": "None",
            "displayName": PROFILE_DISPLAY_NAME,
            "description": None,
            "deviceType": device,
            "applicationName": APP_NAME,
            "nativePluginName": PLUGIN,
            "hasNativePlugin": True,
            "additionalNativePluginNames": ["DefaultWin"],
            "lastModifiedTimeUtc": datetime.now(timezone.utc).strftime("%Y-%m-%dT%H:%M:%S.%f0Z"),
            "profileSettings": {"$type": "Loupedeck.DictionaryNoCase`1[[System.String, System.Private.CoreLib]], PluginApi"},
            "actionImages90": None,
            "actionImages60": None,
            "wheelImages": None,
            "actionColors": None,
            "layout": {
                "$type": LAYOUT7 + "ProfileLayout7, LoupedeckService",
                "deviceType": device,
                "profileFlags": "None",
                "layoutModes": [{
                    "$type": LAYOUT7 + "ProfileLayoutMode7, LoupedeckService",
                    "deviceType": device,
                    "modeName": "main",
                    "parentModeName": None,
                    "actions": None,
                    "dynamicButtonPages": None,
                    "dynamicEncoderPages": None,
                    "workspaces": [{
                        "$type": LAYOUT7 + "ProfileLayoutWorkspace7, LoupedeckService",
                        "name": workspace_id,
                        "displayName": "Workspace 1",
                        "description": None,
                        "pressPages": press_pages,
                        "rotatePages": rotate_pages,
                    }],
                    "homeWorkspaceName": workspace_id,
                }],
                "folderPages": self.folder_pages,
            },
            "macroCommands": [],
            "macroAdjustments": [],
            "profileCommands": [],
            "profileAdjustments": [],
            "conversionHistory": None,
            "packageName": None,
            "packageVersion": None,
            "profileActions": self.profile_actions,
        }

        app_info = {
            "$type": "Loupedeck.Service.SupportedApplicationInfo, LoupedeckService",
            "name": APP_NAME,
            "displayName": APP_DISPLAY_NAME,
            "description": None,
            "deviceType": device,
            "nativePluginName": PLUGIN,
            "hasNativePlugin": True,
            "processOrBundleName": None,
            "modes": [{"$type": "Loupedeck.Service.ApplicationMode, LoupedeckService", "name": "main", "parentModeName": None, "displayName": "Main"}],
            "defaultProfileName": profile_id,
            "isEnabled": True,
        }

        preview = {
            "buttonPages": [self.preview(c["controlId"], c["pressAction"]) for c in press_pages[0]["controls"]],
            "encoderPages": [self.preview(i, d) for i, d in enumerate(dials)],
        }

        out = PACKAGE / "profiles" / self.layout["file"]
        out.parent.mkdir(parents=True, exist_ok=True)
        with zipfile.ZipFile(out, "w", zipfile.ZIP_DEFLATED) as z:
            z.write(PACKAGE / "metadata" / "Icon256x256.png", "ApplicationIcon.png")
            z.writestr("ApplicationInfo.json", json.dumps(app_info, indent=4, ensure_ascii=False))
            z.writestr("ProfileInfo.json", json.dumps(profile, indent=4, ensure_ascii=False))
            for name, template in self.folder_icons.items():
                z.writestr(f"ActionIcons/{name}.ict", json.dumps(template, indent=2, ensure_ascii=False))
            z.writestr("metadata/AdvancedInfo.json", json.dumps({"additionalPluginNames": [PLUGIN]}, indent=4))
            z.writestr("metadata/LoupedeckPackage.yaml",
                       f"type: Profile5\nname: {profile_id}\ndisplayName: {PROFILE_DISPLAY_NAME}\nversion: {plugin_version()}\n")
            z.writestr("metadata/ProfilePreview.json", json.dumps(preview, indent=4, ensure_ascii=False))
        return out


def write_sheet(layouts: list) -> Path:
    """docs/default-profiles.png: every page of every default profile."""
    cell, label_w, header = KEY + 6, 170, 40
    rows = []
    for layout in layouts:
        rows.append(("header", DEVICE_NAMES[layout["device"]]))
        for p in layout["pages"]:
            rows.append((p["name"], p["keys"]))
            rows += [(f"{k['folder']} (folder)", k["keys"]) for k in p["keys"] if isinstance(k, dict)]
        dials = [d for d in layout.get("dials", []) if d]
        if dials:
            rows.append(("Dials", dials))

    width = label_w + 9 * cell + 10
    height = sum(header if kind == "header" else cell for kind, _ in rows) + 10
    sheet = Image.new("RGB", (width, height), (30, 30, 30))
    draw = ImageDraw.Draw(sheet)
    y = 5
    for kind, keys in rows:
        if kind == "header":
            draw.text((10, y + header / 2), keys, fill="white", font=font(20), anchor="lm")
            y += header
            continue
        draw.text((10, y + cell / 2), kind, fill=(170, 170, 170), font=font(15), anchor="lm")
        for i, key in enumerate(keys):
            if isinstance(key, dict):
                image = key_image(tabler_svg_white(key["icon"]), key["folder"])
            else:
                image = key_image(action_svg(key), display_names()[key])
            sheet.paste(image, (label_w + i * cell, y + 3))
        y += cell

    out = ROOT / "docs" / "default-profiles.png"
    out.parent.mkdir(exist_ok=True)
    sheet.save(out)
    return out


def main() -> int:
    order = ["Loupedeck70", "Loupedeck71", "Loupedeck72"]
    layouts = sorted((json.loads(p.read_text(encoding="utf-8")) for p in (ROOT / "profiles").glob("*.json")),
                     key=lambda l: order.index(l["device"]))
    for layout in layouts:
        print(f"{DEVICE_NAMES[layout['device']]} -> {Profile(layout).build().relative_to(ROOT)}")
    if "--sheet" in sys.argv:
        print("sheet ->", write_sheet(layouts).relative_to(ROOT))
    return 0


if __name__ == "__main__":
    sys.exit(main())
