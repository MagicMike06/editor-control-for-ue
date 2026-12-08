namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // Sequencer playback and keys, on the Sequencer opened last. Bridge only: Sequencer's shortcuts (Space, arrows,
    // Enter) mean something else when another panel has the focus.
    public abstract class SequencerCommand : BridgeCommand
    {
        private readonly String _command;

        protected SequencerCommand(String displayName, String description, String command)
            : base(displayName, description, Groups.Sequencer)
        {
            this._command = command;
        }

        protected override void Run() => UnrealBridge.TryAction("sequencer", this._command);

        protected override KeyLook? GetLook(EditorState state) =>
            state != null && state.Sequencer == "none" ? new KeyLook(KeyRenderer.Dim) : null;
    }

    public sealed class SequencerPlayCommand : SequencerCommand
    {
        public SequencerPlayCommand() : base("Play Sequence", "Plays or pauses the open Sequencer", "TogglePlay") { }

        protected override KeyLook? GetLook(EditorState state) => state?.Sequencer switch
        {
            "playing" => new KeyLook(KeyRenderer.Active, nameof(PlayPauseCommand), "Pause"),
            "none" => new KeyLook(KeyRenderer.Dim),
            _ => null,
        };
    }

    public sealed class SequencerStepForwardCommand : SequencerCommand
    {
        public SequencerStepForwardCommand() : base("Next Frame", "Steps the Sequencer one frame forward", "StepForward") { }
    }

    public sealed class SequencerStepBackwardCommand : SequencerCommand
    {
        public SequencerStepBackwardCommand() : base("Previous Frame", "Steps the Sequencer one frame back", "StepBackward") { }
    }

    public sealed class SequencerNextKeyCommand : SequencerCommand
    {
        public SequencerNextKeyCommand() : base("Next Key", "Jumps to the next key in the Sequencer", "StepToNextKey") { }
    }

    public sealed class SequencerPreviousKeyCommand : SequencerCommand
    {
        public SequencerPreviousKeyCommand() : base("Previous Key", "Jumps to the previous key in the Sequencer", "StepToPreviousKey") { }
    }

    public sealed class SequencerSetKeyCommand : SequencerCommand
    {
        public SequencerSetKeyCommand() : base("Set Key", "Sets a key on the selected Sequencer tracks", "SetKey") { }
    }

    public sealed class SequencerStartCommand : SequencerCommand
    {
        public SequencerStartCommand() : base("Jump To Start", "Jumps to the start of the playback range", "JumpToStart") { }
    }

    public sealed class SequencerEndCommand : SequencerCommand
    {
        public SequencerEndCommand() : base("Jump To End", "Jumps to the end of the playback range", "JumpToEnd") { }
    }
}
