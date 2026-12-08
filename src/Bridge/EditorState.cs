namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;
    using System.Text.Json;

    // Live editor state reported by the Unreal bridge (see docs/bridge-protocol.md).
    public sealed class EditorState
    {
        public Boolean Focused { get; private init; }
        public String Play { get; private init; } = "none";
        public Boolean Paused { get; private init; }
        public String LiveCoding { get; private init; } = "unavailable";
        public Int32 Errors { get; private init; }
        public Int32 Warnings { get; private init; }
        public Int32 Shaders { get; private init; }
        public String Widget { get; private init; }
        public String Coord { get; private init; }
        public Boolean GridSnap { get; private init; }
        public Boolean RotSnap { get; private init; }
        public Boolean ScaleSnap { get; private init; }
        public Single GridSize { get; private init; }
        public Single RotGridSize { get; private init; }
        public String ViewMode { get; private init; }
        public String View { get; private init; }
        public Boolean GameView { get; private init; }
        public Boolean Realtime { get; private init; }
        public Single CameraSpeed { get; private init; }
        public Single TimeDilation { get; private init; } = 1;
        public String Level { get; private init; }
        public Int32 Bookmarks { get; private init; }
        public Boolean Tracing { get; private init; }
        public Int32 Selected { get; private init; }

        // Phase 4: Blueprint debugging, event counters for haptics, brushes, Sequencer, selected light and camera.
        public Boolean Debugging { get; private init; }
        public Int32 Breakpoints { get; private init; }
        public Int32 Ensures { get; private init; }
        public Int32 LightingBuilds { get; private init; }
        public Int32 LightingFailures { get; private init; }
        public Boolean Recording { get; private init; }
        public String Brush { get; private init; }
        public String Sequencer { get; private init; } = "none";
        public Int32 SequencerFrame { get; private init; }
        public Single? LightIntensity { get; private init; }
        public Single? LightTemperature { get; private init; }
        public Single? LightRadius { get; private init; }
        public Single? CameraFocalLength { get; private init; }
        public Single? CameraAperture { get; private init; }
        public Single? CameraFocusDistance { get; private init; }
        public IReadOnlySet<String> ActiveTools { get; private init; } = new HashSet<String>();

        public Boolean IsPlaying => this.Play != "none";

        public static EditorState Parse(JsonElement json) => new()
        {
            Focused = Bool(json, "focused"),
            Play = Text(json, "play") ?? "none",
            Paused = Bool(json, "paused"),
            LiveCoding = Text(json, "liveCoding") ?? "unavailable",
            Errors = Int(json, "errors"),
            Warnings = Int(json, "warnings"),
            Shaders = Int(json, "shaders"),
            Widget = Text(json, "widget"),
            Coord = Text(json, "coord"),
            GridSnap = Bool(json, "gridSnap"),
            RotSnap = Bool(json, "rotSnap"),
            ScaleSnap = Bool(json, "scaleSnap"),
            GridSize = Float(json, "gridSize", 0),
            RotGridSize = Float(json, "rotGridSize", 0),
            ViewMode = Text(json, "viewMode"),
            View = Text(json, "view"),
            GameView = Bool(json, "gameView"),
            Realtime = Bool(json, "realtime"),
            CameraSpeed = Float(json, "cameraSpeed", 0),
            TimeDilation = Float(json, "timeDilation", 1),
            Level = Text(json, "level"),
            Bookmarks = Int(json, "bookmarks"),
            Tracing = Bool(json, "tracing"),
            Selected = Int(json, "selected"),
            Debugging = Bool(json, "debugging"),
            Breakpoints = Int(json, "breakpoints"),
            Ensures = Int(json, "ensures"),
            LightingBuilds = Int(json, "lightingBuilds"),
            LightingFailures = Int(json, "lightingFailures"),
            Recording = Bool(json, "recording"),
            Brush = Text(json, "brush"),
            Sequencer = Text(json, "sequencer") ?? "none",
            SequencerFrame = Int(json, "sequencerFrame"),
            LightIntensity = Optional(json, "lightIntensity"),
            LightTemperature = Optional(json, "lightTemperature"),
            LightRadius = Optional(json, "lightRadius"),
            CameraFocalLength = Optional(json, "cameraFocalLength"),
            CameraAperture = Optional(json, "cameraAperture"),
            CameraFocusDistance = Optional(json, "cameraFocusDistance"),
            ActiveTools = Strings(json, "activeTools"),
        };

        // "0.25×", "1×", "1.5×"
        public static String FormatTimeDilation(Single value) => value.ToString("0.##", CultureInfo.InvariantCulture) + "×";

        // "10", "2.5", "1000"
        public static String FormatNumber(Single value) => value.ToString("0.##", CultureInfo.InvariantCulture);

        private static Boolean Bool(JsonElement json, String name) =>
            json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.True;

        private static Int32 Int(JsonElement json, String name) =>
            json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number && value.TryGetInt32(out var number) ? number : 0;

        private static Single Float(JsonElement json, String name, Single fallback) =>
            json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetSingle() : fallback;

        private static Single? Optional(JsonElement json, String name) =>
            json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Number ? value.GetSingle() : null;

        private static HashSet<String> Strings(JsonElement json, String name)
        {
            var set = new HashSet<String>();
            if (json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in value.EnumerateArray())
                {
                    if (item.ValueKind == JsonValueKind.String)
                    {
                        set.Add(item.GetString());
                    }
                }
            }

            return set;
        }

        private static String Text(JsonElement json, String name) =>
            json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
    }

    public sealed record LevelItem(String Path, String Name);

    // A project tool: Id is "fn:<class path>:<function>", "eub:<asset path>", "euw:<asset path>", "py:<script>",
    // "cmd:<console command>" or "cvar:<console variable>".
    public sealed record ToolItem(String Id, String Label, String Group);
}
