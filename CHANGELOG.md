# Changelog

## 0.4.1

Prepared for the Logitech Marketplace.

- New original plugin icon.
- The package declares Windows only, the platform it is tested on.
- Shorter package description (Marketplace limit of 500 characters).
- Developer EULA (`EULA.md`) and privacy statement (`PRIVACY.md`).
- Unreal Editor detection without undocumented PluginApi members.

## 0.4.0

First public release.

**Downloads**

- `UnrealEditorControls_0.4.0.lplug4`: the Logi Options+ plugin. Open it to install.
- `EditorControlsBridge_0.4.0.zip`: the optional Unreal Editor plugin. Unzip it into `<YourProject>\Plugins\`.

**Highlights**

- 118 key actions and 17 dial actions for the Unreal Editor on MX Creative Console (MX Keypad, MX Creative Dialpad),
  the Actions Ring and Loupedeck devices, with ready-made profiles.
- Shortcuts you changed in Unreal's *Editor Preferences* are followed; keyboard layouts such as AZERTY are handled.
- With the Editor Controls Bridge plugin in a project:
  - keys show the editor's state and work while Unreal is in the background;
  - Levels, Project Tools and Recent Assets folders;
  - project tools from C++ functions, Editor Utility Blueprints and Widgets, Python scripts, and console commands
    and variables;
  - Blueprint debugger keys, Sequencer keys and a Timeline dial;
  - dials for Landscape, Foliage and sculpt brushes, the selected lights and cine cameras, nudging and rotating actors,
    time dilation and camera speed;
  - MX Master 4 vibrations for play, Live Coding, shaders, errors, breakpoints, ensures, lighting builds and recorded
    takes.
- English and French.

**Requirements**

Logi Options+ with Logi Plugin Service 6.4 or later. The bridge is built for Unreal Engine 5.8 on Windows (UE 5.7 or
later from source).
