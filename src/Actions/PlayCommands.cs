namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // Play turns into Stop while a play session runs (with the bridge).
    public sealed class PlayCommand : UnrealShortcutCommand
    {
        public PlayCommand() : base("Play", Groups.Play, UnrealShortcuts.Play) { }

        protected override void RunCommand(String actionParameter) =>
            (UnrealBridge.State?.IsPlaying == true ? UnrealShortcuts.Stop : this.Shortcut).Send(this.Plugin.ClientApplication);

        protected override KeyLook? GetLook(EditorState state) =>
            state?.Play == "playing" ? new KeyLook(KeyRenderer.Active, nameof(StopCommand), "Stop") : null;
    }

    public sealed class SimulateCommand : UnrealShortcutCommand
    {
        public SimulateCommand() : base("Simulate", Groups.Play, UnrealShortcuts.Simulate) { }

        protected override void RunCommand(String actionParameter) =>
            (UnrealBridge.State?.IsPlaying == true ? UnrealShortcuts.Stop : this.Shortcut).Send(this.Plugin.ClientApplication);

        protected override KeyLook? GetLook(EditorState state) =>
            state?.Play == "simulating" ? new KeyLook(KeyRenderer.Active, nameof(StopCommand), "Stop") : null;
    }

    public sealed class StopCommand : UnrealShortcutCommand
    {
        public StopCommand() : base("Stop", Groups.Play, UnrealShortcuts.Stop) { }

        protected override KeyLook? GetLook(EditorState state) =>
            state == null ? null : new KeyLook(state.IsPlaying ? KeyRenderer.Failed : KeyRenderer.Dim);
    }

    public sealed class PlayPauseCommand : UnrealShortcutCommand
    {
        public PlayPauseCommand() : base("Pause / Resume", Groups.Play, UnrealShortcuts.PlayPause) { }

        protected override KeyLook? GetLook(EditorState state) =>
            state?.Paused == true ? new KeyLook(KeyRenderer.Busy, nameof(PlayCommand), "Resume") : null;
    }

    public sealed class PossessEjectCommand : UnrealShortcutCommand
    {
        public PossessEjectCommand() : base("Possess / Eject", Groups.Play, UnrealShortcuts.PossessEject) { }
    }

    public sealed class PlayFromHereCommand : UnrealShortcutCommand
    {
        public PlayFromHereCommand() : base("Play From Here", Groups.Play, UnrealShortcuts.PlayFromHere) { }
    }

    public sealed class AdvanceFrameCommand : BridgeCommand
    {
        public AdvanceFrameCommand() : base("Advance Frame", "Advances a paused game by one frame", Groups.Play) { }

        protected override void Run() => UnrealBridge.TryRunCommand(UnrealShortcuts.AdvanceFrameId, null);

        protected override KeyLook? GetLook(EditorState state) => state?.Paused == true ? new KeyLook(KeyRenderer.Busy) : null;
    }

    // Time dilation of the play world (WorldSettings.TimeDilation), like the slomo console command.
    public abstract class TimeDilationPresetCommand : BridgeCommand
    {
        private readonly Single _value;

        protected TimeDilationPresetCommand(Single value)
            : base($"Time Dilation {EditorState.FormatTimeDilation(value)}", "Sets the game's time dilation while playing", Groups.Play)
        {
            this._value = value;
        }

        protected override void Run() => UnrealBridge.TryAction("timeDilation", this._value);

        protected override KeyLook? GetLook(EditorState state)
        {
            if (state == null)
            {
                return null;
            }

            var current = state.IsPlaying && Math.Abs(state.TimeDilation - this._value) < 0.001f;
            return new KeyLook(current ? KeyRenderer.Active : KeyRenderer.Normal, Label: EditorState.FormatTimeDilation(this._value));
        }
    }

    public sealed class TimeDilationQuarterCommand : TimeDilationPresetCommand
    {
        public TimeDilationQuarterCommand() : base(0.25f) { }
    }

    public sealed class TimeDilationNormalCommand : TimeDilationPresetCommand
    {
        public TimeDilationNormalCommand() : base(1f) { }
    }

    public sealed class TimeDilationDoubleCommand : TimeDilationPresetCommand
    {
        public TimeDilationDoubleCommand() : base(2f) { }
    }

    public abstract class TimeDilationStepCommand : BridgeCommand
    {
        private readonly Int32 _direction;

        protected TimeDilationStepCommand(String displayName, Int32 direction)
            : base(displayName, "Changes the game's time dilation by one step while playing", Groups.Play)
        {
            this._direction = direction;
        }

        protected override void Run() => UnrealBridge.TryAction("timeDilationStep", this._direction);

        protected override KeyLook? GetLook(EditorState state) => state?.IsPlaying == true
            ? new KeyLook(
                Math.Abs(state.TimeDilation - 1) < 0.001f ? KeyRenderer.Normal : KeyRenderer.Active,
                Label: EditorState.FormatTimeDilation(state.TimeDilation))
            : null;
    }

    public sealed class SlowDownCommand : TimeDilationStepCommand
    {
        public SlowDownCommand() : base("Slow Down", -1) { }
    }

    public sealed class SpeedUpCommand : TimeDilationStepCommand
    {
        public SpeedUpCommand() : base("Speed Up", 1) { }
    }
}
