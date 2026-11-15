namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // One Unreal Editor command: its UI command id ("Context.Command", the names of Editor Preferences → Keyboard
    // Shortcuts) and its default chord, read from the Unreal Engine 5.8 sources. At send time a chord the user rebound
    // in the editor wins over the default. The id is also what the editor bridge (phase 2) will run directly.
    public sealed class UnrealShortcut
    {
        public UnrealShortcut(String id, UnrealChord chord, String note = null, Boolean rebindable = true, Boolean viaBridge = true)
        {
            this.Id = id;
            this.Chord = chord;
            this.Note = note;
            this.Rebindable = rebindable;
            this.ViaBridge = viaBridge;
        }

        // False for raw keys (arrows), which only make sense as keystrokes.
        public Boolean ViaBridge { get; }

        public String Id { get; }

        // The Unreal default.
        public UnrealChord Chord { get; }

        // Extra description text, e.g. which panel needs focus.
        public String Note { get; }

        // False for keys that are not Unreal UI commands (Live Coding's global hotkey, raw arrow keys).
        public Boolean Rebindable { get; }

        public String Description => this.Note == null ? this.Chord.ToString() : $"{this.Chord} · {this.Note}";

        // Through the editor bridge when it is connected (works in the background, ignores layout and bindings),
        // otherwise as a keystroke.
        public Boolean Send(ClientApplication application)
        {
            if (this.ViaBridge && UnrealBridge.TryRunCommand(this.Id, () => this.SendKeystroke(application)))
            {
                return true;
            }

            return this.SendKeystroke(application);
        }

        public Boolean SendKeystroke(ClientApplication application)
        {
            var chord = this.Chord;
            if (this.Rebindable)
            {
                switch (UnrealKeyBindings.Resolve(this.Id, out var rebound))
                {
                    case UnrealKeyBindings.Binding.Rebound:
                        chord = rebound;
                        break;
                    case UnrealKeyBindings.Binding.Unbound:
                        PluginLog.Info($"{this.Id} has no shortcut in Unreal (removed in Keyboard Shortcuts)");
                        return false;
                }
            }

            if (!chord.Key.TryResolve(out var key))
            {
                PluginLog.Warning($"{this.Id}: {chord} cannot be typed with the current keyboard layout; bind another key in Unreal (Editor Preferences → Keyboard Shortcuts)");
                return false;
            }

            PluginLog.Verbose($"{this.Id} → {chord}");
            application.SendKeyboardShortcut(key, chord.ToModifierKey());
            return true;
        }
    }
}
