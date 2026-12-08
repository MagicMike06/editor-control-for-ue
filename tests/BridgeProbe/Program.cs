// BridgeProbe: takes over the bridge endpoint file, waits for an Unreal Editor with the EditorControlsBridge plugin to
// connect, then runs a script of commands and prints what the editor reports. The previous endpoint file is restored
// on exit (reload the Logi plugin afterwards so the editor reconnects to it).
//
//   dotnet run --project tests/BridgeProbe -- [script.txt]
//
// Script lines: `command <Context.Command>`, `action <name> [value]`, `listLevels`, `wait <seconds>`, `state`.
// Without a script, a built-in smoke test runs.
using System.Net;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.Json.Nodes;

var endpointPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UnrealEditorControls", "bridge.json");
var backup = File.Exists(endpointPath) ? File.ReadAllText(endpointPath) : null;
var token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
var listener = new TcpListener(IPAddress.Loopback, 0);
listener.Start();
var port = ((IPEndPoint)listener.LocalEndpoint).Port;
Directory.CreateDirectory(Path.GetDirectoryName(endpointPath)!);
File.WriteAllText(endpointPath, JsonSerializer.Serialize(new { protocol = 1, port, token }));
Console.WriteLine($"probe listening on {port}; waiting up to 900 s for the editor...");

var failures = 0;
try
{
    using var accept = new CancellationTokenSource(TimeSpan.FromSeconds(900));
    using var client = await listener.AcceptTcpClientAsync(accept.Token);
    var stream = client.GetStream();
    var reader = new StreamReader(stream, new UTF8Encoding(false));
    var writer = new StreamWriter(stream, new UTF8Encoding(false)) { AutoFlush = true, NewLine = "\n" };

    var hello = JsonNode.Parse(await reader.ReadLineAsync() ?? "{}")!;
    Console.WriteLine($"hello: {hello.ToJsonString()}" .Replace(token, "<token>"));
    Check("token", hello["token"]?.GetValue<string>() == token);

    JsonNode state = null;
    var levels = new List<string>();
    var results = new List<string>();
    var tools = new List<string>();
    var recent = new List<string>();
    var readLoop = Task.Run(async () =>
    {
        while (await reader.ReadLineAsync() is { } line)
        {
            var message = JsonNode.Parse(line)!;
            switch (message["type"]?.GetValue<string>())
            {
                case "state": state = message; break;
                case "levels": lock (levels) { levels.Clear(); levels.AddRange(message["items"]!.AsArray().Select(i => i!["path"]!.GetValue<string>())); } break;
                case "tools": lock (tools) { tools.Clear(); tools.AddRange(message["items"]!.AsArray().Select(i => i!["id"]!.GetValue<string>())); } break;
                case "recent": lock (recent) { recent.Clear(); recent.AddRange(message["items"]!.AsArray().Select(i => i!["path"]!.GetValue<string>())); } break;
                case "result": lock (results) { results.Add(message.ToJsonString()); } Console.WriteLine($"  result: {message.ToJsonString()}"); break;
            }
        }
    });

    var seq = 0;
    async Task Send(object message) => await writer.WriteLineAsync(JsonSerializer.Serialize(message));
    Task Command(string id) => Send(new { type = "command", id, seq = ++seq });
    Task Action(string name, object value = null) => Send(new { type = "action", name, value });
    string S(string field) => state?[field]?.ToJsonString() ?? "null";

    async Task Expect(string label, Func<bool> condition, double seconds = 3)
    {
        var until = DateTime.UtcNow.AddSeconds(seconds);
        while (DateTime.UtcNow < until && !condition())
        {
            await Task.Delay(100);
        }

        Check(label, condition());
    }

    void Check(string label, bool ok)
    {
        Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {label}");
        if (!ok) failures++;
    }

    await Expect("first state", () => state != null, 5);
    await Task.Delay(3000); // the level viewport refuses commands while the editor is still starting
    Console.WriteLine($"state: {state?.ToJsonString()}");

    var script = args.Length > 0 ? File.ReadAllLines(args[0]) : null;
    if (script != null)
    {
        foreach (var raw in script)
        {
            var parts = raw.Trim().Split(' ', 3, StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length == 0 || parts[0].StartsWith('#')) continue;
            switch (parts[0])
            {
                case "command": await Command(parts[1]); break;
                case "action": await Action(parts[1], parts.Length > 2 ? (double.TryParse(parts[2], System.Globalization.CultureInfo.InvariantCulture, out var n) ? n : parts[2]) : null); break;
                case "listLevels": await Send(new { type = "listLevels" }); break;
                case "wait": await Task.Delay(TimeSpan.FromSeconds(double.Parse(parts[1], System.Globalization.CultureInfo.InvariantCulture))); break;
                case "state": Console.WriteLine($"state: {state?.ToJsonString()}"); break;
            }
        }
    }
    else
    {
        // Viewport commands and live state.
        await Command("EditorViewport.RotateMode");
        await Expect("RotateMode → widget rotate", () => S("widget") == "\"rotate\"");
        await Command("EditorViewport.TranslateMode");
        await Expect("TranslateMode → widget translate", () => S("widget") == "\"translate\"");
        await Command("EditorViewport.UnlitMode");
        await Expect("UnlitMode → viewMode Unlit", () => S("viewMode") == "\"Unlit\"");
        await Command("EditorViewport.LitMode");
        await Expect("LitMode → viewMode Lit", () => S("viewMode") == "\"Lit\"");
        await Command("EditorViewport.Top");
        await Expect("Top → view top", () => S("view") == "\"top\"");
        await Command("EditorViewport.Perspective");
        await Expect("Perspective → view perspective", () => S("view") == "\"perspective\"");
        var coord = S("coord");
        await Command("EditorViewport.CycleTransformGizmoCoordSystem");
        await Expect("coord system toggles", () => S("coord") != coord);
        await Command("EditorViewport.CycleTransformGizmoCoordSystem");

        // Actions.
        var grid = S("gridSnap");
        await Action("snap", "position");
        await Expect("snap position toggles", () => S("gridSnap") != grid);
        await Action("snap", "position");
        await Expect("snap position restored", () => S("gridSnap") == grid);
        await Action("cameraSpeed", 2);
        await Expect("camera speed 2", () => S("cameraSpeed") == "2");
        await Action("cameraSpeedStep", 1);
        await Expect("camera speed step increases", () => state?["cameraSpeed"]?.GetValue<double>() > 2);
        await Action("cameraSpeed", 1);
        var gridSize = S("gridSize");
        await Command("EditorViewport.IncrementPositionGridSize");
        await Expect("grid size increments", () => S("gridSize") != gridSize);
        await Command("EditorViewport.DecrementPositionGridSize");
        await Command("LevelViewport.SetBookmark3");
        await Expect("SetBookmark3 → bookmark bit 3", () => state?["bookmarks"] is { } b && (b.GetValue<int>() & 8) != 0);
        await Action("openTab", "OutputLog");
        await Action("console", "stat fps");
        await Action("console", "stat fps");

        // Unknown command reports an error.
        await Command("EditorViewport.NoSuchCommand");
        await Expect("unknown command → result ok:false", () => { lock (results) return results.Any(r => r.Contains("NoSuchCommand")); });

        // Play in editor.
        await Command("PlayWorld.RepeatLastPlay");
        await Expect("Play → play playing", () => S("play") == "\"playing\"", 30);
        await Action("timeDilation", 0.5);
        await Expect("time dilation 0.5", () => S("timeDilation") == "0.5");
        await Action("timeDilationStep", 1);
        await Expect("time dilation step → 0.75", () => S("timeDilation") == "0.75");
        await Command("PlayWorld.TogglePlayPauseOfPlaySession");
        await Expect("pause → paused", () => S("paused") == "true");
        await Command("PlayWorld.SingleFrameAdvance");
        await Task.Delay(500); // a step is pending until the next frame
        await Command("PlayWorld.TogglePlayPauseOfPlaySession");
        await Expect("resume → not paused", () => S("paused") == "false");
        await Command("PlayWorld.StopPlaySession");
        await Expect("Stop → play none", () => S("play") == "\"none\"", 15);

        // Phase 3: project tools, nudging, Insights trace, recent assets.
        await Expect("tools list has SayHello", () => { lock (tools) return tools.Any(t => t.EndsWith(":SayHello")); }, 5);
        string spawn; lock (tools) spawn = tools.FirstOrDefault(t => t.EndsWith(":SpawnCube"));
        Check("tools list has SpawnCube", spawn != null);
        lock (tools) Console.WriteLine($"tools: {string.Join(", ", tools)}");
        if (spawn != null)
        {
            await Action("runTool", spawn);
            await Expect("SpawnCube → 1 actor selected", () => S("selected") == "1");
            await Action("nudgeZ", 3);
            await Action("rotateYaw", 2);
            await Task.Delay(500);
            await Command("GenericCommands.Undo");
            await Command("GenericCommands.Undo");
            await Command("GenericCommands.Undo");
            await Expect("three undos remove the cube", () => S("selected") == "0");
        }

        await Action("trace");
        await Expect("trace starts", () => S("tracing") == "true", 5);
        await Action("trace");
        await Expect("trace stops", () => S("tracing") == "false", 5);

        await Action("openAsset", "/Engine/BasicShapes/Cube.Cube");
        await Expect("opened asset in recent list", () => { lock (recent) return recent.FirstOrDefault() == "/Engine/BasicShapes/Cube.Cube"; }, 5);

        // Phase 4: debugging and event state, console and Python tools, light and camera dials, Sequencer, brushes.
        Check("state reports debugging", S("debugging") == "false");
        Check("state reports recording", S("recording") == "false");
        string Tool(string suffix) { lock (tools) return tools.FirstOrDefault(t => t.EndsWith(suffix)); }
        bool Active(string id) => state?["activeTools"]?.AsArray().Any(t => t!.GetValue<string>() == id) == true;
        double Num(string field) => state?[field] is JsonValue v ? v.GetValue<double>() : double.NaN;

        Check("tools list has console command", Tool("cmd:stat fps") != null);
        Check("tools list has console toggle", Tool("cvar:r.Shadow.Virtual.Enable") != null);
        Check("tools list has Python tool", Tool("py:hello_tool.py") != null);
        Check("untagged Python module not listed", Tool("helper_module.py") == null);

        var vsm = Active("cvar:r.Shadow.Virtual.Enable");
        await Action("runTool", "cvar:r.Shadow.Virtual.Enable");
        await Expect("console toggle switches", () => Active("cvar:r.Shadow.Virtual.Enable") != vsm);
        await Action("runTool", "cvar:r.Shadow.Virtual.Enable");
        await Expect("console toggle switches back", () => Active("cvar:r.Shadow.Virtual.Enable") == vsm);
        await Action("runTool", "py:hello_tool.py");

        var ensures = Num("ensures");
        await Action("console", "debug ensure");
        await Expect("ensure counted", () => Num("ensures") > ensures, 5);

        if (Tool(":SpawnLight") is { } spawnLight)
        {
            await Action("runTool", spawnLight);
            await Expect("SpawnLight → light intensity in state", () => !double.IsNaN(Num("lightIntensity")));
            var intensity = Num("lightIntensity");
            await Action("lightIntensity", 2);
            await Expect("light intensity ×1.21", () => Math.Abs(Num("lightIntensity") - intensity * 1.21) < intensity * 0.01);
            await Action("lightTemperature", 1);
            await Expect("light temperature on", () => Num("lightTemperature") > 0);
            await Action("lightRadius", -1);
            await Task.Delay(300);
            for (var i = 0; i < 4; i++) await Command("GenericCommands.Undo");
            await Expect("four undos remove the light", () => S("selected") == "0");
        }
        else Check("tools list has SpawnLight", false);

        if (Tool(":SpawnCineCamera") is { } spawnCamera)
        {
            await Action("runTool", spawnCamera);
            await Expect("SpawnCineCamera → focal length in state", () => !double.IsNaN(Num("cameraFocalLength")));
            var focal = Num("cameraFocalLength");
            await Action("cameraFocalLength", 5);
            await Expect("focal length +5 mm", () => Math.Abs(Num("cameraFocalLength") - focal - 5) < 0.01);
            var aperture = Num("cameraAperture");
            await Action("cameraAperture", 1);
            await Expect("aperture one stop up", () => Num("cameraAperture") > aperture);
            var focus = Num("cameraFocusDistance");
            await Action("cameraFocusDistance", 1);
            await Expect("focus distance ×1.1", () => Num("cameraFocusDistance") > focus);
            await Task.Delay(300);
            for (var i = 0; i < 4; i++) await Command("GenericCommands.Undo");
            await Expect("four undos remove the camera", () => S("selected") == "0");
        }
        else Check("tools list has SpawnCineCamera", false);

        if (Tool(":OpenTestSequence") is { } openSequence)
        {
            Check("no Sequencer before", state?["sequencer"] == null);
            await Action("runTool", openSequence);
            await Expect("Sequencer open → stopped", () => S("sequencer") == "\"stopped\"", 10);
            await Action("sequencer", "JumpToStart");
            await Expect("jump to start → frame 0", () => S("sequencerFrame") == "0");
            await Action("sequencerScrub", 5);
            await Expect("scrub 5 → frame 5", () => S("sequencerFrame") == "5");
            await Action("sequencer", "StepForward");
            await Expect("step forward → frame 6", () => S("sequencerFrame") == "6");
            await Action("sequencer", "TogglePlay");
            await Expect("toggle play → playing", () => S("sequencer") == "\"playing\"");
            await Action("sequencer", "TogglePlay");
            await Expect("toggle play again → stopped", () => S("sequencer") == "\"stopped\"");
        }
        else Check("tools list has OpenTestSequence", false);

        if (Tool(":LandscapeMode") is { } landscape)
        {
            Check("no brush outside brush modes", state?["brush"] == null);
            await Action("runTool", landscape);
            await Expect("Landscape mode → brush Landscape", () => S("brush") == "\"Landscape\"", 5);
            await Action("brushSize", 2);
            await Action("brushStrength", -1);
            await Action("brushFalloff", 1);
            await Task.Delay(300);
            Check("brush actions keep the editor alive", state != null);
        }
        else Check("tools list has LandscapeMode", false);

        await Send(new { type = "listLevels" });
        await Task.Delay(500);
        lock (levels) Console.WriteLine($"levels: {string.Join(", ", levels)}");
        Console.WriteLine($"final state: {state?.ToJsonString()}");
    }
}
catch (OperationCanceledException)
{
    Console.WriteLine("FAIL no editor connected");
    failures++;
}
finally
{
    listener.Stop();
    if (backup != null) File.WriteAllText(endpointPath, backup);
}

Console.WriteLine(failures == 0 ? "All checks passed." : $"{failures} check(s) failed.");
return failures == 0 ? 0 : 1;
