namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // Moves or rotates the selected actors in world space, one grid step per tick, with a parameter per axis.
    // Each dial event is one undo step in Unreal. Needs the bridge.
    public abstract class AxisAdjustment : LiveAdjustment
    {
        private const Int32 MaxStepsPerEvent = 8;

        private readonly String _actionPrefix;

        protected AxisAdjustment(String displayName, String description, String actionPrefix, params String[] axes)
            : base(displayName, description + BridgeCommand.Required, hasReset: false)
        {
            this._actionPrefix = actionPrefix;
            foreach (var axis in axes)
            {
                this.AddParameter(axis, $"{displayName} {axis}", Groups.Dials);
            }
        }

        protected override void ApplyAdjustment(String actionParameter, Int32 diff)
        {
            if (String.IsNullOrEmpty(actionParameter) || diff == 0)
            {
                return;
            }

            UnrealBridge.TryAction(this._actionPrefix + actionParameter, Math.Clamp(diff, -MaxStepsPerEvent, MaxStepsPerEvent));
        }

        protected override String GetAdjustmentDisplayName(String actionParameter, PluginImageSize imageSize) =>
            actionParameter == null ? base.GetAdjustmentDisplayName(actionParameter, imageSize) : $"{this.DisplayName} {actionParameter}";
    }

    public sealed class NudgeAdjustment : AxisAdjustment
    {
        public NudgeAdjustment()
            : base("Nudge", "Moves the selected actors along a world axis by the grid size", "nudge", "X", "Y", "Z")
        {
        }

        protected override String Value(EditorState state) =>
            state.Selected == 0 ? "—" : EditorState.FormatNumber(state.GridSize);
    }

    public sealed class RotateAdjustment : AxisAdjustment
    {
        public RotateAdjustment()
            : base("Rotate", "Rotates the selected actors around a world axis by the rotation grid size", "rotate", "Yaw", "Pitch", "Roll")
        {
        }

        protected override String Value(EditorState state) =>
            state.Selected == 0 ? "—" : EditorState.FormatNumber(state.RotGridSize) + "°";
    }

    // Starts an Unreal Insights trace to a file, or stops the running one. Red while recording.
    public sealed class TraceCommand : BridgeCommand
    {
        public TraceCommand() : base("Insights Trace", "Starts or stops an Unreal Insights trace to a file", Groups.Build) { }

        protected override void Run() => UnrealBridge.TryAction("trace");

        protected override KeyLook? GetLook(EditorState state) =>
            state?.Tracing == true ? new KeyLook(KeyRenderer.Failed, Label: "Tracing") : null;
    }
}
