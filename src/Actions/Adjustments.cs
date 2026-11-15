namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // Base for dials that show a value from the live editor state and redraw when it changes.
    public abstract class LiveAdjustment : PluginDynamicAdjustment
    {
        private String _drawn;

        protected LiveAdjustment(String displayName, String description, Boolean hasReset)
            : base(displayName: displayName, description: description, groupName: Groups.Dials, hasReset: hasReset)
        {
        }

        // Shown next to the dial; null shows nothing.
        protected virtual String Value(EditorState state) => null;

        protected override Boolean OnLoad()
        {
            UnrealBridge.Changed += this.OnBridgeChanged;
            return true;
        }

        protected override Boolean OnUnload()
        {
            UnrealBridge.Changed -= this.OnBridgeChanged;
            return true;
        }

        protected override String GetAdjustmentValue(String actionParameter) =>
            UnrealBridge.State is { } state ? this.Value(state) : null;

        private void OnBridgeChanged()
        {
            var value = UnrealBridge.State is { } state ? this.Value(state) : null;
            if (value != this._drawn)
            {
                this._drawn = value;
                this.AdjustmentValueChanged();
            }
        }
    }

    // A dial mapped to two Unreal commands, one per direction, sent once per tick.
    public abstract class ShortcutPairAdjustment : LiveAdjustment
    {
        // A fast spin reports many ticks at once; more than this per event only floods the editor.
        private const Int32 MaxTicksPerEvent = 8;

        private readonly UnrealShortcut _decrease;
        private readonly UnrealShortcut _increase;

        protected ShortcutPairAdjustment(String displayName, String description, UnrealShortcut decrease, UnrealShortcut increase)
            : base(displayName, description, hasReset: false)
        {
            this._decrease = decrease;
            this._increase = increase;
        }

        protected override void ApplyAdjustment(String actionParameter, Int32 diff)
        {
            var shortcut = diff < 0 ? this._decrease : this._increase;
            for (var i = 0; i < Math.Min(Math.Abs(diff), MaxTicksPerEvent); i++)
            {
                if (!shortcut.Send(this.Plugin.ClientApplication))
                {
                    return;
                }
            }
        }
    }

    public sealed class UndoRedoAdjustment : ShortcutPairAdjustment
    {
        public UndoRedoAdjustment() : base("Undo / Redo", "Turn left to undo, right to redo", UnrealShortcuts.Undo, UnrealShortcuts.Redo) { }
    }

    public sealed class GridSizeAdjustment : ShortcutPairAdjustment
    {
        public GridSizeAdjustment() : base("Grid Size", "Position grid size ([ / ])", UnrealShortcuts.GridSizeDown, UnrealShortcuts.GridSizeUp) { }

        protected override String Value(EditorState state) => state.GridSize > 0 ? EditorState.FormatNumber(state.GridSize) : null;
    }

    public sealed class RotationGridAdjustment : ShortcutPairAdjustment
    {
        public RotationGridAdjustment() : base("Rotation Grid", "Rotation grid size (Shift+[ / Shift+])", UnrealShortcuts.RotationGridDown, UnrealShortcuts.RotationGridUp) { }

        protected override String Value(EditorState state) => state.RotGridSize > 0 ? EditorState.FormatNumber(state.RotGridSize) + "°" : null;
    }

    public sealed class NavigateListAdjustment : ShortcutPairAdjustment
    {
        public NavigateListAdjustment() : base("Navigate List", "Up / Down in the Outliner or Content Browser", UnrealShortcuts.ArrowUp, UnrealShortcuts.ArrowDown) { }
    }

    // Steps through a list of commands, one entry per tick; press jumps back to the first entry. With the bridge the
    // position follows the editor; without it the dial keeps its own, which drifts when the editor is changed by hand.
    public abstract class ShortcutCycleAdjustment : LiveAdjustment
    {
        private readonly (String Name, String State, UnrealShortcut Shortcut)[] _entries;
        private Int32 _index;

        protected ShortcutCycleAdjustment(String displayName, String description, params (String Name, String State, UnrealShortcut Shortcut)[] entries)
            : base(displayName, description, hasReset: true)
        {
            this._entries = entries;
        }

        // The editor's current value matching an entry's State (e.g. state.Widget).
        protected abstract String Current(EditorState state);

        protected override String Value(EditorState state) => this._entries[this.IndexIn(state) ?? this._index].Name;

        protected override String GetAdjustmentValue(String actionParameter) =>
            UnrealBridge.State is { } state ? this.Value(state) : this._entries[this._index].Name;

        protected override void ApplyAdjustment(String actionParameter, Int32 diff)
        {
            if (diff == 0)
            {
                return;
            }

            this._index = this.IndexIn(UnrealBridge.State) ?? this._index;
            this._index = (((this._index + Math.Sign(diff)) % this._entries.Length) + this._entries.Length) % this._entries.Length;
            this.Select();
        }

        protected override void RunCommand(String actionParameter)
        {
            this._index = 0;
            this.Select();
        }

        private Int32? IndexIn(EditorState state)
        {
            if (state == null)
            {
                return null;
            }

            var current = this.Current(state);
            var found = Array.FindIndex(this._entries, e => e.State == current);
            return found >= 0 ? found : null;
        }

        private void Select()
        {
            this._entries[this._index].Shortcut.Send(this.Plugin.ClientApplication);
            this.AdjustmentValueChanged();
        }
    }

    public sealed class TransformToolAdjustment : ShortcutCycleAdjustment
    {
        public TransformToolAdjustment()
            : base("Transform Tool", "Select → Translate → Rotate → Scale; press for Select",
                ("Select", "none", UnrealShortcuts.SelectMode),
                ("Move", "translate", UnrealShortcuts.TranslateMode),
                ("Rotate", "rotate", UnrealShortcuts.RotateMode),
                ("Scale", "scale", UnrealShortcuts.ScaleMode))
        {
        }

        protected override String Current(EditorState state) => state.Widget;
    }

    public sealed class ViewModeAdjustment : ShortcutCycleAdjustment
    {
        public ViewModeAdjustment()
            : base("View Mode", "Lit → Unlit → Wireframe → Detail Lighting → Lighting Only; press for Lit",
                ("Lit", "Lit", UnrealShortcuts.Lit),
                ("Unlit", "Unlit", UnrealShortcuts.Unlit),
                ("Wire", "Wireframe", UnrealShortcuts.Wireframe),
                ("Detail", "DetailLighting", UnrealShortcuts.DetailLighting),
                ("Light", "LightingOnly", UnrealShortcuts.LightingOnly))
        {
        }

        protected override String Current(EditorState state) => state.ViewMode;
    }

    public sealed class ViewAngleAdjustment : ShortcutCycleAdjustment
    {
        public ViewAngleAdjustment()
            : base("Viewport View", "Perspective → Top → Front → Left → Bottom → Back → Right; press for Perspective",
                ("Persp", "perspective", UnrealShortcuts.Perspective),
                ("Top", "top", UnrealShortcuts.Top),
                ("Front", "front", UnrealShortcuts.Front),
                ("Left", "left", UnrealShortcuts.Left),
                ("Bottom", "bottom", UnrealShortcuts.Bottom),
                ("Back", "back", UnrealShortcuts.Back),
                ("Right", "right", UnrealShortcuts.Right))
        {
        }

        protected override String Current(EditorState state) => state.View;
    }

    // A dial that sends one bridge action per tick (value ±1) and resets on press. Needs the bridge.
    public abstract class BridgeStepAdjustment : LiveAdjustment
    {
        private const Int32 MaxStepsPerEvent = 3;

        private readonly String _stepAction;
        private readonly String _resetAction;
        private readonly Object _resetValue;

        protected BridgeStepAdjustment(String displayName, String description, String stepAction, String resetAction, Object resetValue)
            : base(displayName, description + BridgeCommand.Required, hasReset: true)
        {
            this._stepAction = stepAction;
            this._resetAction = resetAction;
            this._resetValue = resetValue;
        }

        protected override void ApplyAdjustment(String actionParameter, Int32 diff)
        {
            for (var i = 0; i < Math.Min(Math.Abs(diff), MaxStepsPerEvent); i++)
            {
                UnrealBridge.TryAction(this._stepAction, Math.Sign(diff));
            }
        }

        protected override void RunCommand(String actionParameter) => UnrealBridge.TryAction(this._resetAction, this._resetValue);
    }

    public sealed class TimeDilationAdjustment : BridgeStepAdjustment
    {
        public TimeDilationAdjustment()
            : base("Time Dilation", "Slows down or speeds up the game while playing; press for 1×", "timeDilationStep", "timeDilation", 1f)
        {
        }

        protected override String Value(EditorState state) => EditorState.FormatTimeDilation(state.TimeDilation);
    }

    public sealed class CameraSpeedAdjustment : BridgeStepAdjustment
    {
        public CameraSpeedAdjustment()
            : base("Camera Speed", "Viewport camera speed, 5 % of the speed slider per tick; press for 1", "cameraSpeedStep", "cameraSpeed", 1f)
        {
        }

        protected override String Value(EditorState state) => state.CameraSpeed > 0 ? EditorState.FormatNumber(state.CameraSpeed) : null;
    }
}
