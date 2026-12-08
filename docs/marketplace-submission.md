# Logitech Marketplace submission

Everything to fill in the submission form at https://marketplace.logi.com/contribute, checked against the
[Plugin Approval Guidelines](https://logitech.github.io/actions-sdk-docs/plugin-approval-guidelines).

## Package

| | |
|---|---|
| File | `dist/UnrealEditorControls_0.4.1.lplug4` (`./build.ps1 -Pack`, verified with `logiplugintool verify`) |
| Plugin name | Editor Controls for Unreal |
| Version | 0.4.1 |
| Operating system | Windows |
| Devices | MX Creative Console (MX Keypad, MX Creative Dialpad), Actions Ring, Loupedeck CT / Live / Live S; MX Master 4 for haptics |
| Application | Unreal Editor (Unreal Engine 5) |
| Price | Free |
| License | MIT |
| Developer EULA | https://github.com/MagicMike06/editor-control-for-ue/blob/main/EULA.md |
| Privacy | https://github.com/MagicMike06/editor-control-for-ue/blob/main/PRIVACY.md (no data collected) |
| Home page | https://github.com/MagicMike06/editor-control-for-ue |
| Support | https://github.com/MagicMike06/editor-control-for-ue/issues |

## Short description (108 / 120 characters)

```
Unreal Editor on MX Creative Console and Actions Ring: play, debug, Sequencer, viewport, actors and brushes.
```

## Long description (493 / 500 characters)

```
Control the Unreal Editor from MX Creative Console, the Actions Ring and Loupedeck devices. 118 key actions and 17 dial actions cover Play, Live Coding, the Blueprint debugger, Sequencer, views, transform and snapping, actors, brushes, lights and cameras, with ready-made profiles. Follows your own Unreal shortcuts. Requires Unreal Engine 5 on Windows. The optional free Editor Controls Bridge plugin for Unreal adds live key states, background control, project tools and MX Master 4 haptics.
```

## FAQ

**What do I need?**
Logi Options+ (Logi Plugin Service 6.4 or later) on Windows, a supported device and the Unreal Editor (Unreal
Engine 5).

**How do I install it?**
Install the plugin from the Marketplace, then open the Unreal Editor: the plugin's profile is selected when the editor
is in front. Drag more actions from the Editor Controls for Unreal group in the Options+ side panel.

**What does the Editor Controls Bridge add, and how do I install it?**
Without it, keys send Unreal's keyboard shortcuts (your own if you changed them) while the editor is in front. With
it, keys show the editor's state, work while Unreal is in the background, and the bridge-only actions are enabled:
Levels, Project Tools and Recent Assets folders, Sequencer, brush, light and camera dials, and MX Master 4 vibrations.
Download EditorControlsBridge from the project's GitHub releases (see the home page link), unzip it into the
Plugins folder of your Unreal project and open the project.

**Why are some keys grey?**
They need the Editor Controls Bridge in the open Unreal project.

**Does it collect data?**
No. The plugin and the bridge talk only on your computer (127.0.0.1) and send nothing over the internet.

## Images

- Plugin icon: `src/package/metadata/Icon256x256.png` (256 × 256 PNG, original artwork from
  `icons/plugin-icon.svg`).
- Gallery: use real screenshots only. Suggested: the Options+ action list with the plugin's groups, the MX Keypad
  with the default profile, a key lit by the bridge (for example Play turning into Stop). `docs/default-profiles.png`
  is rendered from the real default profiles.

## Checklist

Done in the repository:

- [x] Package built and verified with `logiplugintool`; named `pluginName_version.lplug4`.
- [x] `metadata/Icon256x256.png` is 256 × 256 PNG, original artwork; action icons in `actionicons/`.
- [x] `LoupedeckPackage.yaml` declares Windows only (`pluginFolderWin`), matching the tested platform.
- [x] Name: 26 characters, English, no developer name, no Logitech branding, Unreal used only referentially
  ("for Unreal").
- [x] Descriptions within limits, plain text, no links, prerequisites listed.
- [x] Developer EULA (`EULA.md`), privacy statement (`PRIVACY.md`), MIT license; bundled open source (Tabler Icons) is
  MIT.
- [x] No data collection, no network access beyond 127.0.0.1, no elevated permissions, no obfuscation.
- [x] Only the PluginApi library is used. `ClientApplication` checks are done with the plugin's own process code
  rather than undocumented members.
- [x] Links on the listing are public and reachable.

To do by the developer:

- [ ] Test the 0.4.1 package on the devices you list (install it from the `.lplug4`, not from the dev build).
- [ ] Sign in at https://marketplace.logi.com/contribute and accept the Logitech Marketplace Developer Agreement.
- [ ] Take the gallery screenshots.
- [ ] Submit the package and the texts above. Review currently takes several weeks.

## Points a reviewer may raise

- **Name.** The plugin is inspired by *Editor Controls for Unity* by another developer, and its name follows the same
  pattern. If the reviewers find it confusingly similar, alternatives: *Unreal Editor Deck*, *Keys for Unreal Editor*.
- **Unreal trademark.** "Unreal" is used referentially, as the guidelines allow ("built for [Product]"), and the
  listing says the plugin is independent. Logitech may still ask for evidence of permission.
- **PluginApi members.** The plugin also uses PluginApi members that the SDK site does not document page by page:
  `BitmapImage.FromSvg` (to tint action icons by editor state), `Localization.LocalizeDisplayName` (labels drawn on
  live keys), `RemoveAllParameters` and the `SuperGroupName` of an action parameter (project tools in the
  side panel). They are public members of PluginApi, without reflection or internal access.
