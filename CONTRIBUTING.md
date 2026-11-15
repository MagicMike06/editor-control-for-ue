# Building and contributing

## Requirements

- .NET 10 SDK
- Logi Options+ with Logi Plugin Service 6.4 or later
- Python 3 (icon, profile and translation generators)
- `LogiPluginTool`: `dotnet tool install --global LogiPluginTool`
- For the bridge: Unreal Engine 5.8 and Visual Studio with the *Game development with C++* workload

## Building

```powershell
./build.ps1           # Logi plugin: icons, profiles, translations and a Debug build linked into Logi Plugin Service
./build.ps1 -Pack     # Logi plugin: Release build -> dist/UnrealEditorControls_<version>.lplug4, verified
./build.ps1 -Unreal   # Bridge: RunUAT BuildPlugin -> dist/EditorControlsBridge and dist/EditorControlsBridge_<version>.zip
                      # (-Engine "C:\Program Files\Epic Games\UE_5.8" by default)
```

The repository follows the layout of Logi's plugin template:

- `UnrealEditorControlsPlugin.slnx` opens the Logi plugin and the tests in Visual Studio 2022 17.13+ or Rider. A Debug
  build links and reloads the plugin; **F5** starts Logi Plugin Service through `src/UnrealEditorControlsPlugin.csproj.user`
  (ignored by git; copy it from a project made with `logiplugintool generate`).
- `.vscode/` has build, package, install and uninstall tasks, and *Attach to Logi Plugin Service*.
- `PluginApi` comes from the `LogiPluginApi` NuGet package; Logi's analyzer rules are in `src/.editorconfig`.

Run `./build.ps1` after changing icons, profiles or translations: the solution builds the code only.

## Tests

```powershell
dotnet run --project tests/KeyBindingsTests   # EditorKeyBindings.ini parser and key resolution
dotnet run --project tests/BridgeProbe        # stands in for the Logi plugin: start it, then open a project with the
                                              # bridge; it drives the editor and checks the reported state
```

`BridgeProbe` takes over `bridge.json` while it runs and restores it on exit; the Logi plugin then sees a foreign token
and stops its bridge, so reload it afterwards (`./build.ps1`). The project-tool checks need `tests/UnrealProject`: copy it
somewhere, put a copy of `dist/EditorControlsBridge` in its `Plugins` folder, build it once and open it.

## Layout

| Path | What |
|---|---|
| `src/` | The Logi plugin: `UnrealEditorControlsPlugin.cs` (plugin), `UnrealEditorControlsApplication.cs` (Unreal Editor process) |
| `src/Unreal/` | Shortcut catalog (`UnrealShortcuts.cs`), chords and keyboard layouts, `EditorKeyBindings.ini` reader |
| `src/Bridge/` | Loopback server for the bridge (`UnrealBridge.cs`), sessions, editor state |
| `src/Actions/` | Action classes per group; `LiveCommand` / `BridgeCommand` bases in `UnrealShortcutCommand.cs`; dials in `Adjustments.cs` |
| `src/Folders/`, `src/Haptics/`, `src/Keys/` | Dynamic folders, MX Master 4 events, key renderer |
| `src/Helpers/` | `PluginLog`, `PluginResources`, foreground window |
| `src/package/` | Package files: `metadata/LoupedeckPackage.yaml`, haptic mapping, generated icons, profiles and translations |
| `unreal/EditorControlsBridge/` | The Unreal bridge plugin (C++, editor module); protocol in [docs/bridge-protocol.md](docs/bridge-protocol.md) |
| `icons/`, `profiles/`, `tools/` | Icon map and vendored Tabler icons, default profile layouts, generators |
| `localization/` | XLIFF template from Logi Plugin Service and `fr-FR.json` |
| `tests/` | `KeyBindingsTests`, `BridgeProbe`, `UnrealProject` (C++ test project with example tools) |

## Adding an action

1. Shortcut-backed: add it to `UnrealShortcuts.cs` (command id and default chord) and a one-line class in
   `src/Actions/*.cs`; the bridge runs any Unreal UI command by its id. Bridge-only: derive from `BridgeCommand` and, if
   needed, add an action to `FEditorBridge::RunAction`.
2. Add `<ClassName>	<tabler-icon>` to `icons/map.tsv` and copy the Tabler outline SVG into `icons/tabler/`.
3. Translate the new strings: regenerate the template (open `loupedeck://plugin/UnrealEditorControls/xliff`, copy
   `bin/Debug/localization.generated/UnrealEditorControls.xliff` to `localization/UnrealEditorControls.template.xliff`)
   and add them to `localization/fr-FR.json`; `build_xliff.py` fails on any missing string.
4. `./build.ps1`.
