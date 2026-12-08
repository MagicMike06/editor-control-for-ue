# Editor Controls for Unreal

Unreal Editor on your Logitech keys and dials. A Logi Options+ plugin for the **MX Creative Console** (MX Keypad and
MX Creative Dialpad), the **Actions Ring** and **Loupedeck** devices.

![Default profiles](docs/default-profiles.png)

- **118 key actions and 17 dial actions**: Play and Simulate, Live Coding, the Blueprint debugger, Sequencer, views and
  view modes, transform tools and snapping, actors, selection, camera bookmarks, files and editor windows; dials for
  Landscape, Foliage and sculpt brushes, the Sequencer timeline, and the selected lights and cine cameras.
- **Ready-made profiles** for MX Keypad (9 pages), MX Creative Dialpad and the Actions Ring.
- **Your shortcuts**: a shortcut you changed in Unreal's *Editor Preferences* is followed.
- **Optional Unreal plugin, Editor Controls Bridge**: keys that show what the editor is doing, keys that work while
  Unreal is in the background, folders for your levels, your project's own tools (C++, Blueprint, Python, console)
  and recent assets, and MX Master 4 vibrations when the editor needs you.
- In English and French.

## Installing

1. Install [Logi Options+](https://www.logitech.com/software/logi-options-plus.html) (Logi Plugin Service 6.4 or later).
2. Download `UnrealEditorControls_<version>.lplug4` from the
   [Releases](https://github.com/MagicMike06/editor-control-for-ue/releases) page and open it: Options+ installs the
   plugin.
3. Open the Unreal Editor. The profile for your device is selected when the editor is in front; drag more actions from
   the *Editor Controls for Unreal* group in the Options+ side panel.

### Editor Controls Bridge (optional)

1. Download `EditorControlsBridge_<version>.zip` from the same release.
2. Unzip it into `<YourProject>\Plugins\` (it holds an `EditorControlsBridge` folder), or into
   `<Engine>\Engine\Plugins\Marketplace\` for every project of that engine.
3. Open the project. Options+ shows *Connected to Unreal: &lt;project&gt;* next to the plugin.

The bridge is an editor-only module: nothing of it goes into a packaged game. It talks to Options+ on `127.0.0.1` only.

## Actions

| Group | Actions |
|---|---|
| Play | Play (turns into Stop), Simulate, Stop, Pause / Resume, Possess / Eject, Play From Here, Advance Frame¹, Time Dilation 0.25× / 1× / 2×¹, Slow Down¹, Speed Up¹ |
| Build & Status | Live Coding (shows compiling / succeeded / failed), Compile Blueprint, Recompile Shaders (shows shaders left), Build Lighting, Profile GPU, Errors¹ (error count; opens the Output Log), Console Command¹ (any command, typed in the action settings), Insights Trace¹ (red while recording), Test Vibration |
| Viewport | Focus, Game View, Immersive, Realtime, Show FPS, Screenshot, Pilot Actor, Perspective / Top / Bottom / Front / Back / Left / Right, Next View |
| View Modes | Lit, Unlit, Wireframe, Detail Lighting, Lighting Only, Light Complexity, Shader Complexity, Lightmap Density |
| Transform & Snap | Select, Translate, Rotate, Scale, Cycle Gizmo, Local / World, Toggle Snap, Surface Snap, Grid Size −/+, Rotation Grid −/+, Snap To Floor, Pivot To Floor, Snap To Grid, Grid / Rotation / Scale Snap¹ |
| Actors | Duplicate, Delete, Rename, Group, Ungroup, Attach, Hide / Show, Show All, Edit Asset, Browse To Asset, Actor Details |
| Selection | Select All, Select None, Same Class, Select Children, Descendants |
| Edit & Files | Undo, Redo, Cut, Copy, Paste, Save Level, Save All, New Level, Open Level, Open Asset |
| Windows | Content Drawer, Content Browser, Console, Output Log, Project Settings, Preferences, Switch Tab, Fullscreen, Outliner¹, Details¹, World Settings¹, Place Actors¹, Output Log Tab¹, Message Log¹ |
| Camera Bookmarks | Jump To Bookmark 0–9, Set Bookmark 0–9 (saved slots light up¹) |
| Blueprint Debug | Toggle Breakpoint, Continue, Step Over, Step Into, Step Out (light up while a breakpoint holds the game¹) |
| Sequencer | Play Sequence¹ (turns into Pause), Previous / Next Frame¹, Previous / Next Key¹, Set Key¹, Jump To Start¹, Jump To End¹ |
| Folders | Levels¹ (the project's maps, the open one highlighted), Project Tools¹, Recent Assets¹ (assets opened lately) |
| Project Tools | Project Tool¹: any tool of the project on its own key |

| Dial | Turn |
|---|---|
| Undo / Redo | Steps through the undo history |
| Grid Size, Rotation Grid | Changes the snap step |
| Navigate List | Arrow up / down in the focused list |
| Transform Tool, View Mode, Viewport View | Cycles through tools, view modes or views |
| Time Dilation¹ | Slows down or speeds up the game while it plays |
| Camera Speed¹ | Viewport camera speed |
| Nudge X / Y / Z¹, Rotate Yaw / Pitch / Roll¹ | Moves or rotates the selected actors one grid step per tick; one undo step per turn |
| Brush Size¹, Brush Strength¹, Brush Falloff¹ | Brush of the active Modeling or Mesh Paint tool, else Landscape, else Foliage (size only); shows what it acts on |
| Timeline¹ | Scrubs the Sequencer one frame per tick and shows the frame; press to play or pause |
| Light Intensity / Temperature / Radius¹ | Selected lights: intensity ×1.1, 100 K or radius ×1.1 per tick; shows the value |
| Cine Camera Focal Length / Aperture / Focus¹ | Selected cine cameras: 1 mm, one f-stop or focus distance ×1.1 per tick; shows the value |

¹ Needs the Editor Controls Bridge in the project; without it the key is dimmed.

## With the bridge

| | Without the bridge | With the bridge |
|---|---|---|
| How a key acts | Sends the Unreal shortcut | Runs the editor command directly |
| Unreal in the background | Keys do nothing | Keys act on the editor you used last |
| Keyboard layout | Some punctuation shortcuts (`[`, `]`, `` ` ``) cannot be typed on AZERTY or QWERTZ | Not involved |
| Keys | Fixed icons | Show the active tool, view mode, view, snapping, play / pause, Live Coding result, shaders left, errors, grid size, time dilation, saved bookmarks, breakpoints and Sequencer playback |
| MX Master 4 | — | Vibrates when play starts or stops, Live Coding succeeds or fails, shaders finish compiling, a new error is logged, a Blueprint breakpoint is hit, an ensure fails, a lighting build finishes or fails, and Take Recorder finishes a take |
| Cycling dials | Keep their own position | Follow the editor |

With several editors open, keys act on the one in front, or on the one used last while Unreal is in the background.

## Project tools

With the bridge, your project's tools become keys, in the **Project Tools** folder and one by one in the Options+ side
panel:

- **C++ functions**: mark a static, parameterless function of an editor module.

  ```cpp
  UFUNCTION(meta = (EditorControlsAction = "Snap To Ground", EditorControlsGroup = "Level Design"))
  static void SnapSelectionToGround();
  ```

- **Editor Utility Blueprints** with a `Run` function, and **Editor Utility Widgets** (opened as a tab), under `/Game`.
- **Python scripts** under `Content/Python` with an `# EditorControlsAction: Label` comment.
- **Console commands and variables** listed in *Project Settings › Plugins › Editor Controls*: a command runs on a
  press (`stat unit`), a variable switches between two values and its key lights up while on.

Each press is one undo step. See the [project tools guide](docs/project-tools.md).

## Shortcuts

Without the bridge, keys send the default shortcuts of Unreal Engine 5.8. If you changed a shortcut in *Editor
Preferences → Keyboard Shortcuts*, the key sends yours; if you removed it, the key does nothing.

## Known limitations

- **Default profiles are installed once.** Options+ does not replace a profile you already have: after an update, reset
  the profile in Options+ to get new pages, or drag the new actions from the side panel.
- **The Errors key** counts errors logged since the editor started, startup errors included, until you press it.
- **Camera Speed** moves the speed slider by 5 % of its range per tick.
- The first key press right after the editor starts can fall back to the shortcut while the viewport loads.
- Labels drawn on live keys (*Stop*, *Resume*, *Compiling*…) and vibration event names are in English only.
- Shortcuts set in *Project Settings* and the Live Coding shortcut setting are not read.
- **Toggle Breakpoint** is a keystroke (F9): the Blueprint graph must have the focus. The other debugger keys work
  from anywhere with the bridge.
- **Foliage** takes only the Brush Size dial; Foliage paint density has no command to drive.
- **Sequencer keys** act on the Sequencer opened last.
- Tested with Unreal Engine 5.8 on Windows. The bridge needs Unreal Engine 5.7 or later; macOS is untested.

## Building from source

See [CONTRIBUTING.md](CONTRIBUTING.md).

## Credits

Inspired by [Editor Controls for Unity](https://github.com/Valentinchik/editor-controls-for-unity). Icons:
[Tabler Icons](https://tabler.io/icons) (MIT).

Unreal and Unreal Engine are trademarks of Epic Games. Logitech, Logi, MX and Options+ are trademarks of Logitech. This
project is not affiliated with either.

## License

[MIT](LICENSE). See also the [end user license agreement](EULA.md) and the [privacy statement](PRIVACY.md): the
plugin collects no data.
