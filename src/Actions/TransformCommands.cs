namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    public sealed class SelectModeCommand : HighlightCommand
    {
        public SelectModeCommand() : base("Select", Groups.Transform, UnrealShortcuts.SelectMode) { }

        protected override Boolean IsOn(EditorState state) => state.Widget == "none";
    }

    public sealed class TranslateModeCommand : HighlightCommand
    {
        public TranslateModeCommand() : base("Translate", Groups.Transform, UnrealShortcuts.TranslateMode) { }

        protected override Boolean IsOn(EditorState state) => state.Widget == "translate";
    }

    public sealed class RotateModeCommand : HighlightCommand
    {
        public RotateModeCommand() : base("Rotate", Groups.Transform, UnrealShortcuts.RotateMode) { }

        protected override Boolean IsOn(EditorState state) => state.Widget == "rotate";
    }

    public sealed class ScaleModeCommand : HighlightCommand
    {
        public ScaleModeCommand() : base("Scale", Groups.Transform, UnrealShortcuts.ScaleMode) { }

        protected override Boolean IsOn(EditorState state) => state.Widget == "scale";
    }

    public sealed class CycleTransformCommand : UnrealShortcutCommand
    {
        public CycleTransformCommand() : base("Cycle Gizmo", Groups.Transform, UnrealShortcuts.CycleTransform) { }
    }

    public sealed class CoordSystemCommand : UnrealShortcutCommand
    {
        public CoordSystemCommand() : base("Local / World", Groups.Transform, UnrealShortcuts.CycleCoordSystem) { }

        // Globe for world space, box for local space, like the viewport toolbar.
        protected override KeyLook? GetLook(EditorState state) => state?.Coord switch
        {
            "local" => new KeyLook(KeyRenderer.Normal, nameof(FrontViewCommand), "Local"),
            "world" => new KeyLook(KeyRenderer.Normal, Label: "World"),
            _ => null,
        };
    }

    public sealed class ToggleSnapCommand : UnrealShortcutCommand
    {
        public ToggleSnapCommand() : base("Toggle Snap", Groups.Transform, UnrealShortcuts.ToggleSnap) { }

        // Snapping of the current transform mode, as X toggles it.
        protected override KeyLook? GetLook(EditorState state)
        {
            var on = state?.Widget switch
            {
                "rotate" => state.RotSnap,
                "scale" => state.ScaleSnap,
                "translate" or "none" => state.GridSnap,
                _ => (Boolean?)null,
            };
            return on == true ? new KeyLook(KeyRenderer.Active) : null;
        }
    }

    public sealed class SurfaceSnappingCommand : UnrealShortcutCommand
    {
        public SurfaceSnappingCommand() : base("Surface Snap", Groups.Transform, UnrealShortcuts.SurfaceSnapping) { }
    }

    public sealed class GridSizeUpCommand : UnrealShortcutCommand
    {
        public GridSizeUpCommand() : base("Grid Size +", Groups.Transform, UnrealShortcuts.GridSizeUp) { }

        protected override KeyLook? GetLook(EditorState state) =>
            state?.GridSize > 0 ? new KeyLook(KeyRenderer.Normal, Label: $"Grid {EditorState.FormatNumber(state.GridSize)}") : null;
    }

    public sealed class GridSizeDownCommand : UnrealShortcutCommand
    {
        public GridSizeDownCommand() : base("Grid Size −", Groups.Transform, UnrealShortcuts.GridSizeDown) { }

        protected override KeyLook? GetLook(EditorState state) =>
            state?.GridSize > 0 ? new KeyLook(KeyRenderer.Normal, Label: $"Grid {EditorState.FormatNumber(state.GridSize)}") : null;
    }

    public sealed class RotationGridUpCommand : UnrealShortcutCommand
    {
        public RotationGridUpCommand() : base("Rotation Grid +", Groups.Transform, UnrealShortcuts.RotationGridUp) { }

        protected override KeyLook? GetLook(EditorState state) =>
            state?.RotGridSize > 0 ? new KeyLook(KeyRenderer.Normal, Label: $"Rot {EditorState.FormatNumber(state.RotGridSize)}°") : null;
    }

    public sealed class RotationGridDownCommand : UnrealShortcutCommand
    {
        public RotationGridDownCommand() : base("Rotation Grid −", Groups.Transform, UnrealShortcuts.RotationGridDown) { }

        protected override KeyLook? GetLook(EditorState state) =>
            state?.RotGridSize > 0 ? new KeyLook(KeyRenderer.Normal, Label: $"Rot {EditorState.FormatNumber(state.RotGridSize)}°") : null;
    }

    public sealed class SnapToFloorCommand : UnrealShortcutCommand
    {
        public SnapToFloorCommand() : base("Snap To Floor", Groups.Transform, UnrealShortcuts.SnapToFloor) { }
    }

    public sealed class SnapPivotToFloorCommand : UnrealShortcutCommand
    {
        public SnapPivotToFloorCommand() : base("Pivot To Floor", Groups.Transform, UnrealShortcuts.SnapPivotToFloor) { }
    }

    public sealed class SnapOriginToGridCommand : UnrealShortcutCommand
    {
        public SnapOriginToGridCommand() : base("Snap To Grid", Groups.Transform, UnrealShortcuts.SnapOriginToGrid) { }
    }

    // Snapping toggles of the viewport toolbar (no default shortcut).
    public abstract class SnapToggleCommand : BridgeCommand
    {
        private readonly String _kind;

        protected SnapToggleCommand(String displayName, String description, String kind)
            : base(displayName, description, Groups.Transform)
        {
            this._kind = kind;
        }

        protected abstract Boolean IsOn(EditorState state);

        protected override void Run() => UnrealBridge.TryAction("snap", this._kind);

        protected override KeyLook? GetLook(EditorState state) => state != null && this.IsOn(state) ? new KeyLook(KeyRenderer.Active) : null;
    }

    public sealed class GridSnapCommand : SnapToggleCommand
    {
        public GridSnapCommand() : base("Grid Snap", "Turns position grid snapping on or off", "position") { }

        protected override Boolean IsOn(EditorState state) => state.GridSnap;
    }

    public sealed class RotationSnapCommand : SnapToggleCommand
    {
        public RotationSnapCommand() : base("Rotation Snap", "Turns rotation snapping on or off", "rotation") { }

        protected override Boolean IsOn(EditorState state) => state.RotSnap;
    }

    public sealed class ScaleSnapCommand : SnapToggleCommand
    {
        public ScaleSnapCommand() : base("Scale Snap", "Turns scale snapping on or off", "scale") { }

        protected override Boolean IsOn(EditorState state) => state.ScaleSnap;
    }
}
