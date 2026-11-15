namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Concurrent;
    using System.Collections.Generic;
    using System.IO;
    using System.Linq;
    using System.Net;
    using System.Net.Sockets;
    using System.Security.Cryptography;
    using System.Text.Json;
    using System.Threading;
    using System.Threading.Tasks;

    // Loopback server for the companion Unreal Editor plugin (unreal/EditorControlsBridge). See docs/bridge-protocol.md.
    // The editor keys act on: the one in front if it runs the bridge; while Unreal is in the background, the one focused
    // last. When the editor in front has no bridge, keys fall back to keystrokes, which reach that window.
    internal static class UnrealBridge
    {
        public const Int32 Protocol = 1;
        private const Int32 PreferredPort = 47290;

        private static readonly Object Sync = new();
        private static readonly List<EditorSession> Sessions = new();
        private static readonly ConcurrentDictionary<Int32, Action> Fallbacks = new();
        private static TcpListener _listener;
        private static CancellationTokenSource _cancellation;
        private static String _token;
        private static Int32 _seq;
        private static Func<Boolean> _unrealInFront = () => false;

        // Raised on connect, disconnect and every message that changes state; may come from a socket thread.
        public static event Action Changed;

        public static Boolean Connected => Target() != null;

        // Live state of the target editor, or null without a connected bridge.
        public static EditorState State => Target()?.State;

        public static String Project => Target()?.Project;

        public static IReadOnlyList<LevelItem> Levels => Target()?.Levels ?? Array.Empty<LevelItem>();

        public static IReadOnlyList<ToolItem> Tools => Target()?.Tools ?? Array.Empty<ToolItem>();

        public static IReadOnlyList<LevelItem> RecentAssets => Target()?.RecentAssets ?? Array.Empty<LevelItem>();

        public static Int32 Count
        {
            get
            {
                lock (Sync)
                {
                    return Sessions.Count;
                }
            }
        }

        public static IReadOnlyList<(Int32 Pid, EditorState State)> Editors
        {
            get
            {
                lock (Sync)
                {
                    return Sessions.Where(s => s.State != null).Select(s => (s.Pid, s.State)).ToList();
                }
            }
        }

        public static Int32? TargetPid => Target()?.Pid;

        public static void Start(Func<Boolean> unrealInFront)
        {
            Stop(); // a reload without Unload must not leave the previous listener running
            _unrealInFront = unrealInFront;
            _token = Convert.ToHexString(RandomNumberGenerator.GetBytes(16));
            _cancellation = new CancellationTokenSource();
            _listener = Listen();
            var port = ((IPEndPoint)_listener.LocalEndpoint).Port;
            WriteEndpointFile(port);
            _ = AcceptLoopAsync(_cancellation.Token);
            PluginLog.Info($"Unreal bridge listening on 127.0.0.1:{port}");
        }

        public static void Stop()
        {
            _cancellation?.Cancel();
            _listener?.Stop();
            lock (Sync)
            {
                foreach (var session in Sessions)
                {
                    session.Dispose();
                }

                Sessions.Clear();
            }
        }

        // Logi Plugin Service can load a new instance of the plugin without unloading the old one (reloads, updates).
        // The newest instance owns the endpoint file; an older one that finds another token there stops listening and
        // drops its editors, which then reconnect to the new instance.
        public static void StopIfSuperseded()
        {
            if (_listener == null || _token == null)
            {
                return;
            }

            try
            {
                using var json = JsonDocument.Parse(File.ReadAllText(EndpointPath));
                if (json.RootElement.TryGetProperty("token", out var token) && token.GetString() != _token)
                {
                    PluginLog.Info("Another instance of the plugin took over the Unreal bridge; stopping this one");
                    Stop();
                    _listener = null;
                    _token = null;
                    RaiseChanged();
                }
            }
            catch (Exception ex) when (ex is IOException or JsonException or UnauthorizedAccessException)
            {
                // Unreadable for a moment (being rewritten): check again next time.
            }
        }

        // Runs an Unreal UI command through the bridge. False when no bridge editor is the target (send the keystroke
        // instead). If the editor reports that the command could not run, onFailure is called while Unreal is in front.
        public static Boolean TryRunCommand(String commandId, Action onFailure)
        {
            var session = Target();
            if (session == null)
            {
                return false;
            }

            var seq = Interlocked.Increment(ref _seq);
            if (onFailure != null)
            {
                Fallbacks[seq] = onFailure;
                _ = Task.Delay(TimeSpan.FromSeconds(5)).ContinueWith(_ => Fallbacks.TryRemove(seq, out var _), TaskScheduler.Default);
            }

            return session.Send(new { type = "command", id = commandId, seq });
        }

        public static Boolean TryAction(String name, Object value = null) => Target()?.Send(new { type = "action", name, value }) ?? false;

        public static Boolean TrySend(Object message) => Target()?.Send(message) ?? false;

        private static EditorSession Target()
        {
            lock (Sync)
            {
                if (Sessions.Count == 0)
                {
                    return null;
                }

                if (_unrealInFront())
                {
                    // The editor in front, or none: a keystroke reaches an editor without the bridge.
                    var front = Foreground.ProcessId;
                    return Sessions.FirstOrDefault(s => s.Pid == front && s.State != null);
                }

                return Sessions.Where(s => s.State != null).OrderByDescending(s => s.LastFocusedUtc).FirstOrDefault();
            }
        }

        private static TcpListener Listen()
        {
            foreach (var port in new[] { PreferredPort, 0 })
            {
                try
                {
                    var listener = new TcpListener(IPAddress.Loopback, port);
                    listener.Start();
                    return listener;
                }
                catch (SocketException) when (port != 0)
                {
                    PluginLog.Info($"Port {port} is busy; using another one");
                }
            }

            throw new InvalidOperationException("unreachable");
        }

        public static String EndpointPath =>
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "UnrealEditorControls", "bridge.json");

        private static void WriteEndpointFile(Int32 port)
        {
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(EndpointPath)!);
                File.WriteAllText(EndpointPath, JsonSerializer.Serialize(new { protocol = Protocol, port, token = _token }));
                if (!OperatingSystem.IsWindows())
                {
                    File.SetUnixFileMode(EndpointPath, UnixFileMode.UserRead | UnixFileMode.UserWrite);
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                PluginLog.Error(ex, $"Could not write {EndpointPath}; the Unreal bridge cannot connect");
            }
        }

        private static async Task AcceptLoopAsync(CancellationToken cancellation)
        {
            while (!cancellation.IsCancellationRequested)
            {
                TcpClient client;
                try
                {
                    client = await _listener.AcceptTcpClientAsync(cancellation).ConfigureAwait(false);
                }
                catch (Exception ex) when (ex is OperationCanceledException or ObjectDisposedException or SocketException)
                {
                    return;
                }

                client.NoDelay = true;
                _ = Task.Run(() => RunSessionAsync(new EditorSession(client), cancellation), cancellation);
            }
        }

        private static async Task RunSessionAsync(EditorSession session, CancellationToken cancellation)
        {
            var registered = false;
            try
            {
                await session.RunAsync(
                    hello =>
                    {
                        var ok = hello.TryGetProperty("token", out var token) && token.GetString() == _token
                            && hello.TryGetProperty("protocol", out var protocol) && protocol.TryGetInt32(out var p) && p == Protocol;
                        if (!ok)
                        {
                            PluginLog.Warning("Rejected an Unreal bridge connection (wrong token or protocol)");
                            return false;
                        }

                        lock (Sync)
                        {
                            Sessions.Add(session);
                        }

                        registered = true;
                        PluginLog.Info($"Unreal Editor connected: {Text(hello, "project")} (Unreal {Text(hello, "engine")}, bridge {Text(hello, "plugin")})");
                        return true;
                    },
                    () =>
                    {
                        if (registered)
                        {
                            RaiseChanged();
                        }
                    },
                    OnResult,
                    cancellation).ConfigureAwait(false);
            }
            catch (Exception ex) when (ex is IOException or SocketException or OperationCanceledException or ObjectDisposedException)
            {
                // Editor closed or link dropped.
            }
            finally
            {
                lock (Sync)
                {
                    Sessions.Remove(session);
                }

                session.Dispose();
                if (registered)
                {
                    PluginLog.Info($"Unreal Editor disconnected: {session.Project}");
                    RaiseChanged();
                }
            }
        }

        private static String Text(JsonElement json, String name) =>
            json.TryGetProperty(name, out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : "?";

        private static void OnResult(Int32 seq, String error)
        {
            PluginLog.Info($"Unreal could not run command #{seq}: {error}");
            if (Fallbacks.TryRemove(seq, out var fallback) && _unrealInFront())
            {
                fallback();
            }
        }

        private static void RaiseChanged()
        {
            try
            {
                Changed?.Invoke();
            }
            catch (Exception ex)
            {
                PluginLog.Error(ex, "Bridge change handler failed");
            }
        }
    }
}
