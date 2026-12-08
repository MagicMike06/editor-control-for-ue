# Privacy

Editor Controls for Unreal does not collect, store or send any personal or usage data. It has no analytics, no
telemetry, no account and no internet connection.

What stays on your computer:

- **The connection to the Unreal Editor.** The Logi Options+ plugin and the Editor Controls Bridge plugin talk over the
  loopback interface (`127.0.0.1`), never over the network. A random token, created each time the plugin starts and
  stored in `%LOCALAPPDATA%\UnrealEditorControls\bridge.json`, keeps other local programs from connecting.
- **Plugin settings.** Logi Plugin Service keeps the names of your project tools, so keys holding them keep their
  labels while Unreal is closed.
- **Recent assets.** The bridge keeps the paths of the assets you opened lately in the project's
  `EditorPerProjectUserSettings.ini`.
- **Logs.** The plugins write to the Logi Plugin Service log and the Unreal Output Log, on your computer.

Questions: https://github.com/MagicMike06/editor-control-for-ue/issues
