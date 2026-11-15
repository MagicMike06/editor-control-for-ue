namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    public sealed class LiveCodingCommand : UnrealShortcutCommand
    {
        public LiveCodingCommand() : base("Live Coding", Groups.Build, UnrealShortcuts.LiveCoding) { }

        protected override KeyLook? GetLook(EditorState state) => state?.LiveCoding switch
        {
            "compiling" => new KeyLook(KeyRenderer.Busy, Label: "Compiling"),
            "succeeded" => new KeyLook(KeyRenderer.Good),
            "failed" => new KeyLook(KeyRenderer.Failed, Label: "Failed"),
            _ => null,
        };
    }

    public sealed class CompileBlueprintCommand : UnrealShortcutCommand
    {
        public CompileBlueprintCommand() : base("Compile Blueprint", Groups.Build, UnrealShortcuts.CompileBlueprint) { }
    }

    // Shows the number of shaders still compiling.
    public sealed class RecompileShadersCommand : UnrealShortcutCommand
    {
        public RecompileShadersCommand() : base("Recompile Shaders", Groups.Build, UnrealShortcuts.RecompileShaders) { }

        protected override KeyLook? GetLook(EditorState state) =>
            state?.Shaders > 0 ? new KeyLook(KeyRenderer.Busy, Label: $"Shaders {state.Shaders}") : null;
    }

    public sealed class BuildLightingCommand : UnrealShortcutCommand
    {
        public BuildLightingCommand() : base("Build Lighting", Groups.Build, UnrealShortcuts.BuildLighting) { }
    }

    public sealed class ProfileGpuCommand : UnrealShortcutCommand
    {
        public ProfileGpuCommand() : base("Profile GPU", Groups.Build, UnrealShortcuts.ProfileGpu) { }
    }

    // Errors logged since the count was last cleared; a press opens the Output Log and clears the count.
    public sealed class ErrorsCommand : BridgeCommand
    {
        public ErrorsCommand() : base("Errors", "Counts errors in the Output Log; press to open it and reset the count", Groups.Build) { }

        protected override void Run()
        {
            UnrealBridge.TryAction("openTab", "OutputLog");
            UnrealBridge.TryAction("resetErrors");
        }

        protected override KeyLook? GetLook(EditorState state) => state == null
            ? null
            : new KeyLook(state.Errors > 0 ? KeyRenderer.Failed : KeyRenderer.Normal, Label: $"{this.LocalizedName} {state.Errors}");
    }

    // A console command typed in the action's settings in Options+.
    public sealed class RunConsoleCommand : PluginDynamicCommand
    {
        public RunConsoleCommand()
            : base(displayName: "Console Command", description: "Runs a console command, e.g. stat fps" + BridgeCommand.Required, groupName: Groups.Build)
        {
            this.MakeProfileAction("text;Console command:");
        }

        protected override void RunCommand(String actionParameter)
        {
            if (String.IsNullOrWhiteSpace(actionParameter))
            {
                return;
            }

            if (!UnrealBridge.TryAction("console", actionParameter.Trim()))
            {
                PluginLog.Info("Console Command needs the Editor Controls bridge plugin in the Unreal project");
            }
        }

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            String.IsNullOrWhiteSpace(actionParameter) ? base.GetCommandDisplayName(actionParameter, imageSize) : actionParameter.Trim();
    }
}
