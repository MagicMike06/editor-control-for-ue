namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Generic;

    // MX Master 4 haptic events, raised on transitions of the editor state reported by the bridge. Waveforms are mapped
    // in package/events/extra/eventMapping.yaml and can be changed by the user in Options+.
    internal sealed class HapticFeedback
    {
        public const String PlayStarted = "playStarted";
        public const String PlayStopped = "playStopped";
        public const String LiveCodingSucceeded = "liveCodingSucceeded";
        public const String LiveCodingFailed = "liveCodingFailed";
        public const String ShadersCompiled = "shadersCompiled";
        public const String NewError = "newError";
        public const String BreakpointHit = "breakpointHit";
        public const String EnsureFailed = "ensureFailed";
        public const String LightingBuilt = "lightingBuilt";
        public const String LightingFailed = "lightingFailed";
        public const String TakeRecorded = "takeRecorded";
        public const String Test = "testVibration";

        private static readonly TimeSpan ErrorCooldown = TimeSpan.FromSeconds(3);

        private readonly Plugin _plugin;
        private readonly Object _sync = new();
        private readonly Dictionary<Int32, EditorState> _seen = new();
        private DateTime _lastErrorUtc = DateTime.MinValue;

        public HapticFeedback(Plugin plugin) => this._plugin = plugin;

        public void Register()
        {
            var events = this._plugin.PluginEvents;
            events.AddEvent(PlayStarted, "Play started", "Play or Simulate started in the editor");
            events.AddEvent(PlayStopped, "Play stopped", "The play session ended");
            events.AddEvent(LiveCodingSucceeded, "Live Coding succeeded", "A Live Coding compile finished and patched the editor");
            events.AddEvent(LiveCodingFailed, "Live Coding failed", "A Live Coding compile finished with errors");
            events.AddEvent(ShadersCompiled, "Shaders compiled", "Every pending shader finished compiling");
            events.AddEvent(NewError, "New error", "A new error appeared in the Output Log");
            events.AddEvent(BreakpointHit, "Breakpoint hit", "A Blueprint breakpoint paused the game");
            events.AddEvent(EnsureFailed, "Ensure failed", "An ensure failed in the editor or the game");
            events.AddEvent(LightingBuilt, "Lighting built", "A lighting build finished");
            events.AddEvent(LightingFailed, "Lighting build failed", "A lighting build failed");
            events.AddEvent(TakeRecorded, "Take recorded", "Take Recorder finished a recording");
            events.AddEvent(Test, "Test vibration", "Sent by the Test Vibration action");
        }

        public void Raise(String name)
        {
            try
            {
                this._plugin.PluginEvents.RaiseEvent(name);
            }
            catch (Exception ex)
            {
                PluginLog.Warning(ex, $"Could not raise haptic event {name}");
            }
        }

        // Each editor is compared with its own previous state, so switching projects is not taken for a transition.
        // Compile and shader results come from any editor (you switch away while waiting); play and errors only from
        // the editor the keys act on.
        public void OnBridgeChanged()
        {
            var target = UnrealBridge.TargetPid;
            var raise = new List<String>();
            lock (this._sync)
            {
                var alive = new HashSet<Int32>();
                foreach (var (pid, state) in UnrealBridge.Editors)
                {
                    alive.Add(pid);
                    if (this._seen.TryGetValue(pid, out var before) && !ReferenceEquals(before, state))
                    {
                        this.Compare(before, state, pid == target, raise);
                    }

                    this._seen[pid] = state;
                }

                foreach (var gone in new List<Int32>(this._seen.Keys))
                {
                    if (!alive.Contains(gone))
                    {
                        this._seen.Remove(gone);
                    }
                }
            }

            foreach (var name in raise)
            {
                PluginLog.Verbose($"Haptic event {name}");
                this.Raise(name);
            }
        }

        private void Compare(EditorState before, EditorState now, Boolean isTarget, List<String> raise)
        {
            if (before.LiveCoding == "compiling" && now.LiveCoding == "succeeded")
            {
                raise.Add(LiveCodingSucceeded);
            }
            else if (before.LiveCoding == "compiling" && now.LiveCoding == "failed")
            {
                raise.Add(LiveCodingFailed);
            }

            if (before.Shaders > 0 && now.Shaders == 0)
            {
                raise.Add(ShadersCompiled);
            }

            if (now.LightingBuilds > before.LightingBuilds)
            {
                raise.Add(LightingBuilt);
            }

            if (now.LightingFailures > before.LightingFailures)
            {
                raise.Add(LightingFailed);
            }

            if (before.Recording && !now.Recording)
            {
                raise.Add(TakeRecorded);
            }

            if (!isTarget)
            {
                return;
            }

            if (!before.IsPlaying && now.IsPlaying)
            {
                raise.Add(PlayStarted);
            }
            else if (before.IsPlaying && !now.IsPlaying)
            {
                raise.Add(PlayStopped);
            }

            if (now.Breakpoints > before.Breakpoints)
            {
                raise.Add(BreakpointHit);
            }

            if (now.Ensures > before.Ensures)
            {
                raise.Add(EnsureFailed);
            }

            if (now.Errors > before.Errors && DateTime.UtcNow - this._lastErrorUtc > ErrorCooldown)
            {
                this._lastErrorUtc = DateTime.UtcNow;
                raise.Add(NewError);
            }
        }
    }

    public sealed class TestVibrationCommand : PluginDynamicCommand
    {
        public TestVibrationCommand()
            : base(displayName: "Test Vibration", description: "Vibrates an MX Master 4 mouse", groupName: Groups.Build)
        {
        }

        protected override void RunCommand(String actionParameter) => this.Plugin.PluginEvents.RaiseEvent(HapticFeedback.Test);
    }
}
