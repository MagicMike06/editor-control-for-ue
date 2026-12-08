namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Globalization;

    // A dial that sends its ticks to one bridge action (value: ticks, at most 8 per event). Needs the bridge.
    public abstract class BridgeDeltaAdjustment : LiveAdjustment
    {
        private const Int32 MaxStepsPerEvent = 8;

        private readonly String _action;

        protected BridgeDeltaAdjustment(String displayName, String description, String action, Boolean hasReset = false)
            : base(displayName, description + BridgeCommand.Required, hasReset)
        {
            this._action = action;
        }

        protected override void ApplyAdjustment(String actionParameter, Int32 diff)
        {
            if (diff != 0)
            {
                UnrealBridge.TryAction(this._action, Math.Clamp(diff, -MaxStepsPerEvent, MaxStepsPerEvent));
            }
        }
    }

    // Brushes of the active editor mode: the active Modeling or Mesh Paint tool, else Landscape, else Foliage (size
    // only). The dial shows what it acts on.
    public sealed class BrushSizeAdjustment : BridgeDeltaAdjustment
    {
        public BrushSizeAdjustment() : base("Brush Size", "Brush size of Landscape, Foliage, Mesh Paint and Modeling sculpt tools", "brushSize") { }

        protected override String Value(EditorState state) => state.Brush ?? "—";
    }

    public sealed class BrushStrengthAdjustment : BridgeDeltaAdjustment
    {
        public BrushStrengthAdjustment() : base("Brush Strength", "Brush strength of Landscape, Mesh Paint and Modeling sculpt tools", "brushStrength") { }

        protected override String Value(EditorState state) => state.Brush ?? "—";
    }

    public sealed class BrushFalloffAdjustment : BridgeDeltaAdjustment
    {
        public BrushFalloffAdjustment() : base("Brush Falloff", "Brush falloff of Landscape, Mesh Paint and Modeling sculpt tools", "brushFalloff") { }

        protected override String Value(EditorState state) => state.Brush ?? "—";
    }

    // Scrubs the open Sequencer one frame per tick; press plays or pauses.
    public sealed class SequencerScrubAdjustment : BridgeDeltaAdjustment
    {
        public SequencerScrubAdjustment() : base("Timeline", "Scrubs the open Sequencer one frame per tick; press to play or pause", "sequencerScrub", hasReset: true) { }

        protected override String Value(EditorState state) => state.Sequencer == "none" ? "—" : state.SequencerFrame.ToString(CultureInfo.InvariantCulture);

        protected override void RunCommand(String actionParameter) => UnrealBridge.TryAction("sequencer", "TogglePlay");
    }

    // A property of the selected lights or cine cameras, with one parameter per property. Each dial event is one undo
    // step in Unreal.
    public abstract class SelectionPropertyAdjustment : BridgeDeltaAdjustment
    {
        private readonly (String Parameter, String Action, Func<EditorState, String> Value)[] _properties;
        private String _drawn;

        protected SelectionPropertyAdjustment(String displayName, String description, params (String Parameter, String Action, Func<EditorState, String> Value)[] properties)
            : base(displayName, description, action: null)
        {
            this._properties = properties;
            foreach (var property in properties)
            {
                this.AddParameter(property.Parameter, $"{displayName} {property.Parameter}", Groups.Dials);
            }
        }

        protected override void ApplyAdjustment(String actionParameter, Int32 diff)
        {
            var property = this.Find(actionParameter);
            if (property != null && diff != 0)
            {
                UnrealBridge.TryAction(property.Value.Action, Math.Clamp(diff, -8, 8));
            }
        }

        protected override String GetAdjustmentValue(String actionParameter) =>
            UnrealBridge.State is { } state && this.Find(actionParameter) is { } property ? property.Value(state) ?? "—" : null;

        protected override String GetAdjustmentDisplayName(String actionParameter, PluginImageSize imageSize) =>
            actionParameter == null ? base.GetAdjustmentDisplayName(actionParameter, imageSize) : $"{this.DisplayName} {actionParameter}";

        protected override Boolean OnLoad()
        {
            UnrealBridge.Changed += this.OnValuesChanged;
            return base.OnLoad();
        }

        protected override Boolean OnUnload()
        {
            UnrealBridge.Changed -= this.OnValuesChanged;
            return base.OnUnload();
        }

        private (String Parameter, String Action, Func<EditorState, String> Value)? Find(String parameter)
        {
            foreach (var property in this._properties)
            {
                if (property.Parameter == parameter)
                {
                    return property;
                }
            }

            return null;
        }

        private void OnValuesChanged()
        {
            var state = UnrealBridge.State;
            var drawn = state == null ? "" : String.Join("|", Array.ConvertAll(this._properties, p => p.Value(state)));
            if (drawn != this._drawn)
            {
                this._drawn = drawn;
                foreach (var property in this._properties)
                {
                    this.AdjustmentValueChanged(property.Parameter);
                }
            }
        }

        protected static String Format(Single? value, String format, String unit = "") =>
            value is { } v ? v.ToString(format, CultureInfo.InvariantCulture) + unit : null;
    }

    public sealed class LightAdjustment : SelectionPropertyAdjustment
    {
        public LightAdjustment()
            : base("Light", "Intensity (×1.1 per tick), temperature (100 K per tick) or attenuation radius of the selected lights",
                ("Intensity", "lightIntensity", s => Format(s.LightIntensity, "0.##")),
                ("Temperature", "lightTemperature", s => s.LightTemperature is 0 ? "off" : Format(s.LightTemperature, "0", " K")),
                ("Radius", "lightRadius", s => Format(s.LightRadius, "0")))
        {
        }
    }

    public sealed class CineCameraAdjustment : SelectionPropertyAdjustment
    {
        public CineCameraAdjustment()
            : base("Cine Camera", "Focal length (1 mm per tick), aperture (one f-stop per tick) or manual focus distance of the selected cine cameras",
                ("Focal Length", "cameraFocalLength", s => Format(s.CameraFocalLength, "0.#", " mm")),
                ("Aperture", "cameraAperture", s => s.CameraAperture is { } a ? "f/" + a.ToString("0.#", CultureInfo.InvariantCulture) : null),
                ("Focus", "cameraFocusDistance", s => Format(s.CameraFocusDistance, "0")))
        {
        }
    }
}
