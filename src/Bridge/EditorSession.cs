namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Generic;
    using System.IO;
    using System.Net.Sockets;
    using System.Text;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    // One connected Unreal Editor: reads its messages line by line and writes ours.
    internal sealed class EditorSession : IDisposable
    {
        private static readonly UTF8Encoding Utf8 = new(false);

        private readonly TcpClient _client;
        private readonly StreamWriter _writer;
        private readonly Object _writeLock = new();

        public EditorSession(TcpClient client)
        {
            this._client = client;
            this._writer = new StreamWriter(client.GetStream(), Utf8) { AutoFlush = true, NewLine = "\n" };
        }

        public Int32 Pid { get; private set; }

        public String Project { get; private set; }

        public String Engine { get; private set; }

        public EditorState State { get; private set; }

        public IReadOnlyList<LevelItem> Levels { get; private set; } = Array.Empty<LevelItem>();

        public IReadOnlyList<ToolItem> Tools { get; private set; } = Array.Empty<ToolItem>();

        public IReadOnlyList<LevelItem> RecentAssets { get; private set; } = Array.Empty<LevelItem>();

        public DateTime LastFocusedUtc { get; private set; }

        // Reads until the editor disconnects. onHello validates the first line; onChange runs after every message.
        public async Task RunAsync(Func<JsonElement, Boolean> onHello, Action onChange, Action<Int32, String> onResult, CancellationToken cancellation)
        {
            using var reader = new StreamReader(this._client.GetStream(), Utf8);
            var first = true;
            while (!cancellation.IsCancellationRequested)
            {
                var line = await reader.ReadLineAsync(cancellation).ConfigureAwait(false);
                if (line == null)
                {
                    return;
                }

                JsonDocument doc;
                try
                {
                    doc = JsonDocument.Parse(line);
                }
                catch (JsonException)
                {
                    PluginLog.Warning("Ignoring a malformed message from the Unreal bridge");
                    continue;
                }

                using (doc)
                {
                    var json = doc.RootElement;
                    var type = json.TryGetProperty("type", out var t) ? t.GetString() : null;
                    if (first)
                    {
                        if (type != "hello" || !onHello(json))
                        {
                            return;
                        }

                        first = false;
                        this.Pid = json.TryGetProperty("pid", out var pid) && pid.TryGetInt32(out var p) ? p : 0;
                        this.Project = json.TryGetProperty("project", out var project) ? project.GetString() : null;
                        this.Engine = json.TryGetProperty("engine", out var engine) ? engine.GetString() : null;
                        continue;
                    }

                    switch (type)
                    {
                        case "state":
                            this.State = EditorState.Parse(json);
                            if (this.State.Focused)
                            {
                                this.LastFocusedUtc = DateTime.UtcNow;
                            }

                            break;
                        case "levels":
                            this.Levels = ParseLevels(json);
                            break;
                        case "recent":
                            this.RecentAssets = ParseLevels(json);
                            break;
                        case "tools":
                            this.Tools = ParseTools(json);
                            break;
                        case "result":
                            if (json.TryGetProperty("ok", out var ok) && ok.ValueKind == JsonValueKind.False)
                            {
                                var seq = json.TryGetProperty("seq", out var s) && s.TryGetInt32(out var n) ? n : 0;
                                onResult(seq, json.TryGetProperty("error", out var e) ? e.GetString() : null);
                            }

                            continue;
                        default:
                            continue;
                    }

                    onChange();
                }
            }
        }

        public Boolean Send(Object message)
        {
            var line = JsonSerializer.Serialize(message);
            try
            {
                lock (this._writeLock)
                {
                    this._writer.WriteLine(line);
                }

                return true;
            }
            catch (Exception ex) when (ex is IOException or ObjectDisposedException or InvalidOperationException)
            {
                return false;
            }
        }

        public void Dispose()
        {
            this._client.Dispose();
        }

        private static IReadOnlyList<ToolItem> ParseTools(JsonElement json)
        {
            var tools = new List<ToolItem>();
            if (json.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in items.EnumerateArray())
                {
                    var id = item.TryGetProperty("id", out var i) ? i.GetString() : null;
                    var label = item.TryGetProperty("label", out var l) ? l.GetString() : null;
                    var group = item.TryGetProperty("group", out var g) ? g.GetString() : null;
                    if (!String.IsNullOrEmpty(id))
                    {
                        tools.Add(new ToolItem(id, String.IsNullOrEmpty(label) ? id : label, String.IsNullOrEmpty(group) ? null : group));
                    }
                }
            }

            return tools;
        }

        private static IReadOnlyList<LevelItem> ParseLevels(JsonElement json)
        {
            var levels = new List<LevelItem>();
            if (json.TryGetProperty("items", out var items) && items.ValueKind == JsonValueKind.Array)
            {
                foreach (var item in items.EnumerateArray())
                {
                    var path = item.TryGetProperty("path", out var p) ? p.GetString() : null;
                    var name = item.TryGetProperty("name", out var n) ? n.GetString() : null;
                    if (!String.IsNullOrEmpty(path))
                    {
                        levels.Add(new LevelItem(path, name ?? path));
                    }
                }
            }

            return levels;
        }
    }
}
