namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // Blueprint debugger. The step keys light up while a breakpoint holds the game.
    public abstract class DebugStepCommand : UnrealShortcutCommand
    {
        protected DebugStepCommand(String displayName, UnrealShortcut shortcut)
            : base(displayName, Groups.Debug, shortcut)
        {
        }

        protected override KeyLook? GetLook(EditorState state) =>
            state?.Debugging == true ? new KeyLook(KeyRenderer.Active) : null;
    }

    public sealed class ToggleBreakpointCommand : UnrealShortcutCommand
    {
        public ToggleBreakpointCommand() : base("Toggle Breakpoint", Groups.Debug, UnrealShortcuts.ToggleBreakpoint) { }
    }

    public sealed class ContinueExecutionCommand : DebugStepCommand
    {
        public ContinueExecutionCommand() : base("Continue", UnrealShortcuts.ContinueExecution) { }
    }

    public sealed class StepIntoCommand : DebugStepCommand
    {
        public StepIntoCommand() : base("Step Into", UnrealShortcuts.StepInto) { }
    }

    public sealed class StepOverCommand : DebugStepCommand
    {
        public StepOverCommand() : base("Step Over", UnrealShortcuts.StepOver) { }
    }

    public sealed class StepOutCommand : DebugStepCommand
    {
        public StepOutCommand() : base("Step Out", UnrealShortcuts.StepOut) { }
    }
}
