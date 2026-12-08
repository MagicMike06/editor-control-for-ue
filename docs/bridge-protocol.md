# Editor bridge protocol (v1)

Link between the Logi plugin (`src/`, C#) and the companion Unreal Editor plugin (`unreal/EditorControlsBridge`, C++).

## Transport

- **The Logi plugin is the server**: TCP on `127.0.0.1`, port 47290 when free, otherwise any free port. It outlives
  editor restarts; every running Unreal Editor connects as a client and reconnects every 2 s when the link drops.
- **Endpoint file**: `<LocalAppData>/UnrealEditorControls/bridge.json` (`%LOCALAPPDATA%` on Windows,
  `~/Library/Application Support` on macOS), rewritten at every start of the Logi plugin:
  `{"protocol":1,"port":47290,"token":"<32 hex chars>"}`. It sits in the user's profile, so only that user can read it.
- **Framing**: one JSON object per line, UTF-8, `\n`-terminated. Unknown fields and unknown message types are ignored.
- **Authentication**: the first line from the editor is `hello` with the token. A wrong token or protocol closes the
  connection.

## Editor → plugin

| type | fields | when |
|---|---|---|
| `hello` | `protocol`, `token`, `pid`, `project`, `projectDir`, `engine` ("5.8.0"), `plugin` (bridge version) | first line |
| `state` | see below | on connect, then whenever a field changes (at most 10 per second) |
| `levels` | `items`: `[{"path":"/Game/Maps/Main","name":"Main"}]` | on connect, when map assets change, on `listLevels` |
| `tools` | `items`: `[{"id":"fn:/Script/Mod.Class:Fn","label":"…","group":"…"}]` (also `eub:` / `euw:` asset ids, `py:<script under Content/Python>`, `cmd:<console command>`, `cvar:<console variable>`) | on connect, after Live Coding / hot reload, when Editor Utility assets change, on `listTools` |
| `recent` | `items`: `[{"path":"/Game/…/Asset.Asset","name":"Asset"}]`, most recent first | on connect and when an asset is opened in an editor |
| `result` | `seq`, `ok`, `error` | answer to `command` when it could not run (`ok: false`) |

### `state`

| field | values |
|---|---|
| `focused` | the editor has OS focus |
| `play` | `none`, `playing`, `simulating` |
| `paused` | PIE / SIE paused |
| `liveCoding` | `unavailable`, `idle`, `compiling`, `succeeded`, `failed` (last result) |
| `errors`, `warnings` | log errors / warnings since the editor started or since the last `resetErrors` |
| `shaders` | shader compile jobs remaining |
| `widget` | `none`, `translate`, `rotate`, `scale` (active level viewport gizmo) |
| `coord` | `world`, `local` |
| `gridSnap`, `rotSnap`, `scaleSnap` | snapping toggles |
| `gridSize`, `rotGridSize` | current snap sizes (cm, degrees) |
| `viewMode` | `Lit`, `Unlit`, `Wireframe`, `DetailLighting`, `LightingOnly`, `LightComplexity`, `ShaderComplexity`, `LightmapDensity`, `Other` |
| `view` | `perspective`, `top`, `bottom`, `front`, `back`, `left`, `right`, `other` |
| `gameView`, `realtime` | active level viewport flags |
| `cameraSpeed` | viewport camera speed (continuous since UE 5.7) |
| `timeDilation` | world time dilation of the play world (1 when not playing) |
| `level` | name of the open map |
| `bookmarks` | bit *n* set when bookmark *n* exists in the open level |
| `tracing` | an Unreal Insights trace is running |
| `selected` | number of selected actors |
| `debugging` | a Blueprint breakpoint holds the game thread (the bridge keeps running from Slate meanwhile) |
| `breakpoints`, `ensures` | Blueprint breakpoints hit, ensures failed, since the editor started |
| `lightingBuilds`, `lightingFailures` | lighting builds that succeeded / failed since the editor started |
| `recording` | Take Recorder is recording |
| `activeTools` | ids of the console toggles (`cvar:`) whose variable has the On value |
| `brush` | what the brush dials act on: the active interactive tool's name, `Landscape` or `Foliage`; absent otherwise |
| `sequencer`, `sequencerFrame` | `stopped` / `playing` and the current display frame of the Sequencer opened last; absent without one |
| `lightIntensity`, `lightTemperature` (0 when off), `lightRadius` | first selected actor with a light component |
| `cameraFocalLength`, `cameraAperture`, `cameraFocusDistance` | first selected actor with a cine camera component |

## Plugin → editor

| type | fields | effect |
|---|---|---|
| `command` | `id` ("Context.Command"), `seq` | runs the UI command through the editor's command lists, as its shortcut would; `LiveCoding.Compile` starts Live Coding |
| `action` | `name`, `value` | `timeDilation` (set), `timeDilationStep` (±1 along 0.05 · 0.1 · 0.25 · 0.5 · 0.75 · 1 · 1.5 · 2 · 4 · 8), `cameraSpeedStep` (±1: 5 % of the speed slider's range), `cameraSpeed` (set the speed), `snap` (`position`/`rotation`/`scale`, toggles), `openTab` (tab id), `openLevel` (package path), `console` (console command), `resetErrors`, `runTool` (tool id), `openAsset` (object path), `nudgeX` / `nudgeY` / `nudgeZ` (grid steps, ±), `rotateYaw` / `rotatePitch` / `rotateRoll` (rotation-grid steps, ±), `trace` (toggles an Insights trace to a file), `sequencer` (`TogglePlay`, `StepForward`, `StepBackward`, `StepToNextKey`, `StepToPreviousKey`, `SetKey`, `JumpToStart`, `JumpToEnd`), `sequencerScrub` (frames, ±), `brushSize` / `brushStrength` / `brushFalloff` (steps, ±), `lightIntensity` (×1.1 per step) / `lightTemperature` (100 K) / `lightRadius` (×1.1), `cameraFocalLength` (1 mm) / `cameraAperture` (one f-stop) / `cameraFocusDistance` (×1.1) on the selected actors, one undo step per message |
| `listLevels` | | asks for a fresh `levels` message |
| `listTools` | | asks for a fresh `tools` message |

Commands that fail (`result` with `ok: false`) fall back to the keystroke when Unreal is the active window.
