namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    public sealed class FocusSelectedCommand : UnrealShortcutCommand
    {
        public FocusSelectedCommand() : base("Focus", Groups.Viewport, UnrealShortcuts.FocusSelected) { }
    }

    public sealed class GameViewCommand : HighlightCommand
    {
        public GameViewCommand() : base("Game View", Groups.Viewport, UnrealShortcuts.GameView) { }

        protected override Boolean IsOn(EditorState state) => state.GameView;
    }

    public sealed class ImmersiveCommand : UnrealShortcutCommand
    {
        public ImmersiveCommand() : base("Immersive", Groups.Viewport, UnrealShortcuts.Immersive) { }
    }

    public sealed class RealtimeCommand : HighlightCommand
    {
        public RealtimeCommand() : base("Realtime", Groups.Viewport, UnrealShortcuts.Realtime) { }

        protected override Boolean IsOn(EditorState state) => state.Realtime;
    }

    public sealed class ShowFpsCommand : UnrealShortcutCommand
    {
        public ShowFpsCommand() : base("Show FPS", Groups.Viewport, UnrealShortcuts.ShowFps) { }
    }

    public sealed class ScreenshotCommand : UnrealShortcutCommand
    {
        public ScreenshotCommand() : base("Screenshot", Groups.Viewport, UnrealShortcuts.Screenshot) { }
    }

    public sealed class PilotSelectedCommand : UnrealShortcutCommand
    {
        public PilotSelectedCommand() : base("Pilot Actor", Groups.Viewport, UnrealShortcuts.PilotSelected) { }
    }

    public sealed class PerspectiveViewCommand : HighlightCommand
    {
        public PerspectiveViewCommand() : base("Perspective", Groups.Viewport, UnrealShortcuts.Perspective) { }

        protected override Boolean IsOn(EditorState state) => state.View == "perspective";
    }

    public sealed class TopViewCommand : HighlightCommand
    {
        public TopViewCommand() : base("Top", Groups.Viewport, UnrealShortcuts.Top) { }

        protected override Boolean IsOn(EditorState state) => state.View == "top";
    }

    public sealed class BottomViewCommand : HighlightCommand
    {
        public BottomViewCommand() : base("Bottom", Groups.Viewport, UnrealShortcuts.Bottom) { }

        protected override Boolean IsOn(EditorState state) => state.View == "bottom";
    }

    public sealed class FrontViewCommand : HighlightCommand
    {
        public FrontViewCommand() : base("Front", Groups.Viewport, UnrealShortcuts.Front) { }

        protected override Boolean IsOn(EditorState state) => state.View == "front";
    }

    public sealed class BackViewCommand : HighlightCommand
    {
        public BackViewCommand() : base("Back", Groups.Viewport, UnrealShortcuts.Back) { }

        protected override Boolean IsOn(EditorState state) => state.View == "back";
    }

    public sealed class LeftViewCommand : HighlightCommand
    {
        public LeftViewCommand() : base("Left", Groups.Viewport, UnrealShortcuts.Left) { }

        protected override Boolean IsOn(EditorState state) => state.View == "left";
    }

    public sealed class RightViewCommand : HighlightCommand
    {
        public RightViewCommand() : base("Right", Groups.Viewport, UnrealShortcuts.Right) { }

        protected override Boolean IsOn(EditorState state) => state.View == "right";
    }

    public sealed class NextViewCommand : UnrealShortcutCommand
    {
        public NextViewCommand() : base("Next View", Groups.Viewport, UnrealShortcuts.NextView) { }
    }

    // View modes
    public sealed class LitModeCommand : HighlightCommand
    {
        public LitModeCommand() : base("Lit", Groups.ViewModes, UnrealShortcuts.Lit) { }

        protected override Boolean IsOn(EditorState state) => state.ViewMode == "Lit";
    }

    public sealed class UnlitModeCommand : HighlightCommand
    {
        public UnlitModeCommand() : base("Unlit", Groups.ViewModes, UnrealShortcuts.Unlit) { }

        protected override Boolean IsOn(EditorState state) => state.ViewMode == "Unlit";
    }

    public sealed class WireframeModeCommand : HighlightCommand
    {
        public WireframeModeCommand() : base("Wireframe", Groups.ViewModes, UnrealShortcuts.Wireframe) { }

        protected override Boolean IsOn(EditorState state) => state.ViewMode == "Wireframe";
    }

    public sealed class DetailLightingModeCommand : HighlightCommand
    {
        public DetailLightingModeCommand() : base("Detail Lighting", Groups.ViewModes, UnrealShortcuts.DetailLighting) { }

        protected override Boolean IsOn(EditorState state) => state.ViewMode == "DetailLighting";
    }

    public sealed class LightingOnlyModeCommand : HighlightCommand
    {
        public LightingOnlyModeCommand() : base("Lighting Only", Groups.ViewModes, UnrealShortcuts.LightingOnly) { }

        protected override Boolean IsOn(EditorState state) => state.ViewMode == "LightingOnly";
    }

    public sealed class LightComplexityModeCommand : HighlightCommand
    {
        public LightComplexityModeCommand() : base("Light Complexity", Groups.ViewModes, UnrealShortcuts.LightComplexity) { }

        protected override Boolean IsOn(EditorState state) => state.ViewMode == "LightComplexity";
    }

    public sealed class ShaderComplexityModeCommand : HighlightCommand
    {
        public ShaderComplexityModeCommand() : base("Shader Complexity", Groups.ViewModes, UnrealShortcuts.ShaderComplexity) { }

        protected override Boolean IsOn(EditorState state) => state.ViewMode == "ShaderComplexity";
    }

    public sealed class LightmapDensityModeCommand : HighlightCommand
    {
        public LightmapDensityModeCommand() : base("Lightmap Density", Groups.ViewModes, UnrealShortcuts.LightmapDensity) { }

        protected override Boolean IsOn(EditorState state) => state.ViewMode == "LightmapDensity";
    }
}
