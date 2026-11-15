namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;
    using System.Runtime.InteropServices;
    using System.Text.Json;

    // The shortcuts the user rebound in Editor Preferences → Keyboard Shortcuts. Unreal saves only the changed chords,
    // in EditorKeyBindings.ini of the engine's per-user Saved folder (shared by every project of that engine version):
    //   installed engine:  %LOCALAPPDATA%\UnrealEngine\<major.minor>\Saved\Config\WindowsEditor\EditorKeyBindings.ini
    //   source build:      <Engine>\Saved\Config\WindowsEditor\EditorKeyBindings.ini
    // The file of the editor in front is read again whenever it changes on disk.
    internal static class UnrealKeyBindings
    {
        // Lookup result for one command.
        public enum Binding
        {
            Default,  // not rebound: use the default chord
            Rebound,  // rebound to the returned chord
            Unbound,  // the user removed every chord: the command has no shortcut
        }

        private static readonly Object Sync = new();
        private static String _editorPath;
        private static BindingsFile _file;

        public static Binding Resolve(String commandId, out UnrealChord chord) => ResolveIn(Current(), commandId, out chord);

        internal static Binding ResolveIn(IReadOnlyDictionary<String, Dictionary<Int32, UnrealChord?>> bindings, String commandId, out UnrealChord chord)
        {
            chord = default;
            if (bindings == null || !bindings.TryGetValue(commandId, out var saved))
            {
                return Binding.Default;
            }

            // Only the chords the user changed are saved: index 0 is the primary chord, 1 the alternate one, and a chord
            // saved as "None" (null) was cleared. The catalog knows only primary defaults, so an untouched primary wins.
            if (!saved.TryGetValue(0, out var primary))
            {
                return Binding.Default;
            }

            if (primary.HasValue)
            {
                chord = primary.Value;
                return Binding.Rebound;
            }

            if (saved.TryGetValue(1, out var alternate) && alternate.HasValue)
            {
                chord = alternate.Value;
                return Binding.Rebound;
            }

            return Binding.Unbound;
        }

        private static IReadOnlyDictionary<String, Dictionary<Int32, UnrealChord?>> Current()
        {
            var editor = FrontEditorPath();
            lock (Sync)
            {
                if (editor != null && editor != _editorPath)
                {
                    _editorPath = editor;
                    var path = BindingsPath(editor);
                    _file = path == null ? null : new BindingsFile(path);
                    PluginLog.Info($"Unreal Editor {editor}: key bindings from {path ?? "(not found)"}");
                }

                return _file?.Bindings;
            }
        }

        // Full path of UnrealEditor.exe in front; null when another app is in front (the last one stays in use).
        private static String FrontEditorPath()
        {
            if (!OperatingSystem.IsWindows())
            {
                return null;
            }

            try
            {
                GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
                using var process = Process.GetProcessById((Int32)pid);
                var name = process.ProcessName;
                return name.Equals("UnrealEditor", StringComparison.OrdinalIgnoreCase) || name.Equals("UE4Editor", StringComparison.OrdinalIgnoreCase)
                    ? process.MainModule?.FileName
                    : null;
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or System.ComponentModel.Win32Exception)
            {
                return null;
            }
        }

        internal static String BindingsPath(String editorExe)
        {
            // <Engine>\Binaries\Win64\UnrealEditor.exe
            var engine = Path.GetFullPath(Path.Combine(Path.GetDirectoryName(editorExe)!, "..", ".."));
            var platformDir = Path.Combine("Saved", "Config", "WindowsEditor", "EditorKeyBindings.ini");

            if (!File.Exists(Path.Combine(engine, "Build", "InstalledBuild.txt")))
            {
                return Path.Combine(engine, platformDir); // source build: the engine's own Saved folder
            }

            var version = EngineVersion(engine, editorExe);
            if (version == null)
            {
                return null;
            }

            var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UnrealEngine");
            return Path.Combine(root, version, platformDir);
        }

        // "5.8": from Engine\Build\Build.version, else from the executable's version resource.
        private static String EngineVersion(String engine, String editorExe)
        {
            try
            {
                var buildVersion = Path.Combine(engine, "Build", "Build.version");
                if (File.Exists(buildVersion))
                {
                    using var json = JsonDocument.Parse(File.ReadAllText(buildVersion));
                    return $"{json.RootElement.GetProperty("MajorVersion").GetInt32()}.{json.RootElement.GetProperty("MinorVersion").GetInt32()}";
                }

                var info = FileVersionInfo.GetVersionInfo(editorExe);
                return info.FileMajorPart > 0 ? $"{info.FileMajorPart}.{info.FileMinorPart}" : null;
            }
            catch (Exception ex) when (ex is IOException or JsonException or KeyNotFoundException or UnauthorizedAccessException)
            {
                PluginLog.Warning(ex, $"Could not read the version of the engine at {engine}");
                return null;
            }
        }

        // One EditorKeyBindings.ini, re-parsed when its timestamp changes.
        private sealed class BindingsFile
        {
            private readonly String _path;
            private DateTime _stamp = DateTime.MinValue;
            private IReadOnlyDictionary<String, Dictionary<Int32, UnrealChord?>> _bindings = new Dictionary<String, Dictionary<Int32, UnrealChord?>>();

            public BindingsFile(String path) => this._path = path;

            public IReadOnlyDictionary<String, Dictionary<Int32, UnrealChord?>> Bindings
            {
                get
                {
                    try
                    {
                        var stamp = File.Exists(this._path) ? File.GetLastWriteTimeUtc(this._path) : DateTime.MinValue;
                        if (stamp != this._stamp)
                        {
                            this._stamp = stamp;
                            this._bindings = stamp == DateTime.MinValue
                                ? new Dictionary<String, Dictionary<Int32, UnrealChord?>>()
                                : EditorKeyBindingsIni.Parse(File.ReadAllLines(this._path));
                            PluginLog.Info($"{this._bindings.Count} rebound Unreal commands in {this._path}");
                        }
                    }
                    catch (IOException ex)
                    {
                        PluginLog.Warning(ex, $"Could not read {this._path}");
                    }

                    return this._bindings;
                }
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern UInt32 GetWindowThreadProcessId(IntPtr window, out UInt32 processId);
    }

    // Parser for the [UserDefinedChords] section of EditorKeyBindings.ini (FUserDefinedChords::SaveChords): one JSON
    // object per entry, with { } " \ / | written as ~OpenBracket~ ~CloseBracket~ ~Quote~ ~Backslash~ ~Forwardslash~ ~Bar~.
    internal static class EditorKeyBindingsIni
    {
        private static readonly (String Token, String Text)[] SpecialChars =
        {
            ("~OpenBracket~", "{"), ("~CloseBracket~", "}"), ("~Quote~", "\""),
            ("~Backslash~", "\\"), ("~Forwardslash~", "/"), ("~Bar~", "|"),
        };

        // "Context.Command" → chords by index (0 = primary, 1 = alternate); null for a chord cleared by the user.
        public static Dictionary<String, Dictionary<Int32, UnrealChord?>> Parse(IEnumerable<String> lines)
        {
            var result = new Dictionary<String, Dictionary<Int32, UnrealChord?>>(StringComparer.Ordinal);
            String section = null;
            foreach (var raw in lines)
            {
                var line = raw.Trim();
                if (line.StartsWith('[') && line.EndsWith(']'))
                {
                    section = line[1..^1];
                    continue;
                }

                if (section is not ("UserDefinedChords" or "UserDefinedGestures"))
                {
                    continue;
                }

                var equals = line.IndexOf('=');
                if (equals < 0 || line.TrimStart('+', '.').StartsWith(section, StringComparison.Ordinal) == false)
                {
                    continue;
                }

                var value = line[(equals + 1)..].Trim();
                if (value.Length >= 2 && value[0] == '"' && value[^1] == '"')
                {
                    value = value[1..^1].Replace("\\\"", "\"").Replace("\\\\", "\\");
                }

                foreach (var (token, text) in SpecialChars)
                {
                    value = value.Replace(token, text);
                }

                if (TryParseEntry(value, out var id, out var index, out var chord))
                {
                    if (!result.TryGetValue(id, out var chords))
                    {
                        result[id] = chords = new Dictionary<Int32, UnrealChord?>();
                    }

                    chords[index] = chord;
                }
            }

            return result;
        }

        private static Boolean TryParseEntry(String json, out String id, out Int32 index, out UnrealChord? chord)
        {
            id = null;
            index = 0;
            chord = null;
            try
            {
                using var doc = JsonDocument.Parse(json);
                var root = doc.RootElement;
                if (!root.TryGetProperty("BindingContext", out var context) || !root.TryGetProperty("CommandName", out var command))
                {
                    return false;
                }

                id = $"{context.GetString()}.{command.GetString()}";
                index = root.TryGetProperty("ChordIndex", out var i) && i.ValueKind == JsonValueKind.Number ? Math.Clamp(i.GetInt32(), 0, 1) : 0;

                var keyName = root.TryGetProperty("Key", out var key) ? key.GetString() : null;
                if (UnrealKeyNames.TryParse(keyName, out var unrealKey))
                {
                    var modifiers = UnrealModifiers.None;
                    if (Flag(root, "Control") || Flag(root, "Command"))
                    {
                        modifiers |= UnrealModifiers.Control;
                    }

                    if (Flag(root, "Alt"))
                    {
                        modifiers |= UnrealModifiers.Alt;
                    }

                    if (Flag(root, "Shift"))
                    {
                        modifiers |= UnrealModifiers.Shift;
                    }

                    chord = new UnrealChord(unrealKey, modifiers);
                }
                else if (!String.IsNullOrEmpty(keyName) && keyName != "None")
                {
                    PluginLog.Info($"{id} is bound to '{keyName}', which cannot be sent as a keystroke");
                }

                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        private static Boolean Flag(JsonElement root, String name) =>
            root.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;
    }
}
