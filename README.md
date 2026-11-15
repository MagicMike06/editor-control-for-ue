# Editor Controls for Unreal

A Logi Options+ plugin that puts the Unreal Editor on Logitech MX Creative Console keys and dials, the Actions Ring
and Loupedeck devices: **105 key actions, 11 dial actions, 3 dynamic folders and default profiles** for MX Keypad,
MX Creative Dialpad and the Actions Ring. Add the optional **Editor Controls Bridge** plugin to a project and the keys
show live editor state, work while Unreal is in the background, and an MX Master 4 vibrates when the editor needs you.

![Default profiles](docs/default-profiles.png)

Status: **phase 3** (project tools, recent assets, nudge dials, Insights). In English and French. Roadmap: [docs/proposition-actions-unreal.md](docs/proposition-actions-unreal.md).

## Actions

| Group | Actions |
|---|---|
| Play | Play (turns into Stop), Simulate, Stop, Pause / Resume, Possess / Eject, Play From Here, Advance Frame¹, Time Dilation 0.25× / 1× / 2×¹, Slow Down¹, Speed Up¹ |
| Build & Status | Live Coding (compiling / succeeded / failed), Compile Blueprint, Recompile Shaders (shows shaders left), Build Lighting, Profile GPU, Errors¹ (count; opens the Output Log), Console Command¹ (typed in the action settings), Insights Trace¹ (red while recording), Test Vibration |
| Viewport | Focus, Game View, Immersive, Realtime, Show FPS, Screenshot, Pilot Actor, Perspective / Top / Bottom / Front / Back / Left / Right, Next View |
| View Modes | Lit, Unlit, Wireframe, Detail Lighting, Lighting Only, Light Complexity, Shader Complexity, Lightmap Density |
| Transform & Snap | Select, Translate, Rotate, Scale, Cycle Gizmo, Local / World, Toggle Snap, Surface Snap, Grid Size ±, Rotation Grid ±, Snap To Floor, Pivot To Floor, Snap To Grid, Grid / Rotation / Scale Snap¹ |
| Actors | Duplicate, Delete, Rename, Group, Ungroup, Attach, Hide / Show, Show All, Edit Asset, Browse To Asset, Actor Details |
| Selection | Select All, Select None, Same Class, Select Children, Descendants |
| Edit & Files | Undo, Redo, Cut, Copy, Paste, Save Level, Save All, New Level, Open Level, Open Asset |
| Windows | Content Drawer, Content Browser, Console, Output Log, Project Settings, Preferences, Switch Tab, Fullscreen, Outliner¹, Details¹, World Settings¹, Place Actors¹, Output Log Tab¹, Message Log¹ |
| Camera Bookmarks | Jump To Bookmark 0–9, Set Bookmark 0–9 (slot chosen in Options+; saved slots light up) |
| Folders | Levels¹ (maps, the open one highlighted), Project Tools¹ (see below), Recent Assets¹ (assets opened lately; a press reopens one) |
| Project Tools | Project Tool¹ — every tool of the project as its own action, ready for a key |
| Dials | Undo / Redo, Grid Size, Rotation Grid, Navigate List, Transform Tool, View Mode, Viewport View, Time Dilation¹, Camera Speed¹, Nudge X / Y / Z¹, Rotate Yaw / Pitch / Roll¹ (selected actors, one grid step per tick, one undo step per turn) |

¹ Needs the bridge plugin; without it the key is dimmed.

## Project tools

Mark a static, parameterless C++ function and it becomes a key:

```cpp
UFUNCTION(meta = (EditorControlsAction = "Snap To Ground", EditorControlsGroup = "Level Design"))
static void SnapSelectionToGround();
```

Editor Utility Blueprints (`Run`) and Editor Utility Widgets of the project are listed too. Each press is one undo step.
Guide: [docs/project-tools.md](docs/project-tools.md).

## With and without the bridge

| | Without the bridge | With the bridge |
|---|---|---|
| How a key acts | Sends the Unreal shortcut (your own binding if you rebound it) | Runs the editor command directly; falls back to the shortcut if the editor refuses it |
| Unreal in the background | Keys do nothing | Keys act on the editor you used last |
| Keyboard layout | Punctuation shortcuts (`[`, `]`, `` ` ``) can be unreachable on AZERTY/QWERTZ | Not involved |
| Key looks | Static icons | Active tool, view mode, view, snapping, play / pause, Live Coding result, shaders left, errors, grid size, time dilation, bookmarks |
| Haptics (MX Master 4) | — | Play started / stopped, Live Coding succeeded / failed, shaders compiled, new error |
| Dials that cycle | Keep their own position | Follow the editor |

The shortcuts are the defaults of Unreal Engine 5.8, read from the engine sources (`UI_COMMAND` declarations). A
shortcut you changed in *Editor Preferences → Keyboard Shortcuts* wins: the plugin reads `EditorKeyBindings.ini` of the
editor in front (`%LOCALAPPDATA%\UnrealEngine\<version>\Saved\Config\WindowsEditor\` for a Launcher engine,
`<Engine>\Saved\Config\WindowsEditor\` for a source build).

## Installing the bridge plugin

1. Build it (`./build.ps1 -Unreal`, see below) or take `dist/EditorControlsBridge`.
2. Copy the folder to `<YourProject>\Plugins\EditorControlsBridge` (or to `<Engine>\Engine\Plugins\Marketplace\` for every
   project of that engine).
3. Open the project. The Output Log shows *LogEditorControlsBridge: Connected to Logi Options+*, and Options+ shows
   *Connected to Unreal: &lt;project&gt;* next to the plugin.

The bridge is an editor-only module (never in a packaged game). It connects to the Logi plugin on `127.0.0.1` only,
with a per-session token from `%LOCALAPPDATA%\UnrealEditorControls\bridge.json`, and runs a fixed set of commands and
actions ([protocol](docs/bridge-protocol.md)). With several editors open, keys act on the one in front, or on the one
used last while Unreal is in the background.

## Known limitations

- **Default profiles are installed once.** A profile already installed for a device is never replaced; the new *Live*
  Keypad page appears only after resetting the profile in Options+ (or drag the new actions from the side panel).
- **Camera speed** is continuous since UE 5.7: a dial tick moves the speed slider by 5 % of its range.
- **The Errors key** counts errors logged since the editor started (startup errors included) until you press it.
- The first command after the editor starts can be refused while the viewport is still loading; it then falls back to the
  shortcut.
- Labels drawn at runtime on live keys (*Stop*, *Resume*, *Compiling*, *Tracing*…) and the haptic event names are
  in English only.
- Shortcuts set in a project's *Project Settings* (`ProjectDefinedChords`) and the Live Coding hotkey setting are not read.
- Built and tested with Unreal Engine 5.8 on Windows. The bridge code targets UE 5.7+ (camera speed API); macOS is
  untested.

## Building

Requirements: .NET 10 SDK, Logi Options+ with Logi Plugin Service ≥ 6.4, Python 3, `LogiPluginTool`
(`dotnet tool install --global LogiPluginTool`); for the bridge, Unreal Engine 5.8 and Visual Studio with the C++ game
development workload.

```powershell
./build.ps1           # Logi plugin: icons + profiles + Debug build; links bin/Debug into Logi Plugin Service and reloads it
./build.ps1 -Pack     # Logi plugin: Release build -> dist/UnrealEditorControls_<version>.lplug4, verified with logiplugintool
./build.ps1 -Unreal   # Bridge plugin: RunUAT BuildPlugin -> dist/EditorControlsBridge
```

The repository follows the layout of Logi's plugin template (`logiplugintool generate`):

- `UnrealEditorControlsPlugin.slnx` opens the Logi plugin and the tests in Visual Studio 2022 17.13+ or Rider. A Debug
  build links and reloads the plugin; **F5** starts Logi Plugin Service from `src/UnrealEditorControlsPlugin.csproj.user`
  (create it from the template's if missing: it is ignored by git).
- `.vscode/` has the same build, package, install and uninstall tasks for VS Code, and *Attach to Logi Plugin Service*.
- `PluginApi` comes from the `LogiPluginApi` NuGet package, with Logi's analyzer rules in `src/.editorconfig`.

Run `./build.ps1` after changing icons, profiles or translations: the solution builds the code only.

### Tests

```powershell
dotnet run --project tests/KeyBindingsTests   # EditorKeyBindings.ini parser and key resolution
dotnet run --project tests/BridgeProbe        # stands in for the Logi plugin: start it, then open a project with the
                                              # bridge; it drives the editor and checks the reported state
```

`BridgeProbe` takes over `bridge.json` while it runs and restores it on exit; the Logi plugin then sees a foreign token
and stops its bridge, so reload it afterwards (`./build.ps1`). The project-tool checks need `tests/UnrealProject`: copy it
somewhere, put a copy of `dist/EditorControlsBridge` in its `Plugins` folder, build it once and open it.

### Layout

| Path | What |
|---|---|
| `UnrealEditorControlsPlugin.slnx`, `.vscode/` | Solution and VS Code tasks, as in Logi's template |
| `src/` | The Logi plugin project: `UnrealEditorControlsPlugin.cs` (plugin), `UnrealEditorControlsApplication.cs` (Unreal Editor process), `.editorconfig` |
| `src/Unreal/` | Shortcut catalog (`UnrealShortcuts.cs`), chords and keyboard layouts, `EditorKeyBindings.ini` reader |
| `src/Bridge/` | Loopback server for the bridge (`UnrealBridge.cs`), sessions, editor state |
| `src/Actions/` | Action classes per group; `LiveCommand` / `BridgeCommand` bases in `UnrealShortcutCommand.cs`; dials in `Adjustments.cs` |
| `src/Folders/`, `src/Haptics/`, `src/Keys/` | Levels folder, MX Master 4 events, key renderer |
| `src/Helpers/` | `PluginLog`, `PluginResources` (template helpers), foreground window |
| `src/package/` | Package files: `metadata/LoupedeckPackage.yaml`, haptic mapping, generated icons and profiles |
| `unreal/EditorControlsBridge/` | The Unreal bridge plugin (C++, editor module) |
| `icons/`, `profiles/`, `tools/` | Icon map + vendored Tabler icons (MIT), default profile layouts, generators |
| `localization/` | XLIFF template from Logi Plugin Service + `fr-FR.json`; `tools/build_xliff.py` builds the translated files |
| `tests/` | `KeyBindingsTests` (ini parser), `BridgeProbe` (end-to-end driver), `UnrealProject` (C++ test project with example tools) |
| `docs/` | Proposal and roadmap, bridge protocol, project tools guide, default profile sheet |

### Adding an action

1. Shortcut-backed: add it to `UnrealShortcuts.cs` (command id and default chord) and a one-line class in
   `src/Actions/*.cs`; the bridge runs any Unreal UI command by its id. Bridge-only: derive from `BridgeCommand` and, if
   needed, add an action to `FEditorBridge::RunAction`.
2. Add `<ClassName>	<tabler-icon>` to `icons/map.tsv` and copy the Tabler outline SVG into `icons/tabler/`.
3. Translate the new strings: regenerate the template (open `loupedeck://plugin/UnrealEditorControls/xliff`, copy
   `bin/Debug/localization.generated/UnrealEditorControls.xliff` to `localization/UnrealEditorControls.template.xliff`)
   and add them to `localization/fr-FR.json`; `build_xliff.py` fails on any missing string.
4. `./build.ps1`.

## Credits

Architecture inspired by [Editor Controls for Unity](https://github.com/Valentinchik/editor-controls-for-unity).
Icons: [Tabler Icons](https://tabler.io/icons), MIT. Unreal and Unreal Engine are trademarks of Epic Games; Logitech,
Logi, MX and Options+ are trademarks of Logitech. This project is not affiliated with either.
