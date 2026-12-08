namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // How a key looks for the current editor state. Icon: another action class whose icon to draw; Label: replaces the
    // display name on the key.
    public readonly record struct KeyLook(BitmapColor Color, String Icon = null, String Label = null);

    // A key that follows the live editor state reported by the bridge. Without a look (null) Options+ draws the
    // action's normal icon.
    public abstract class LiveCommand : PluginDynamicCommand
    {
        private String _drawn;

        protected LiveCommand(String displayName, String description, String groupName)
            : base(displayName: displayName, description: description, groupName: groupName)
        {
        }

        protected String LocalizedName => this.Plugin.Localization.LocalizeDisplayName(this.DisplayName) ?? this.DisplayName;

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

        // Null keeps the normal look. state is null without a connected bridge.
        protected virtual KeyLook? GetLook(EditorState state) => null;

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var look = this.GetLook(UnrealBridge.State);
            return look is { } l ? KeyRenderer.Draw(l.Icon ?? this.GetType().Name, l.Color, l.Label ?? this.LocalizedName, imageSize) : null;
        }

        // Redraw only when the look changes: state messages arrive up to 10 times a second.
        private void OnBridgeChanged()
        {
            var look = this.GetLook(UnrealBridge.State);
            var key = look is { } l ? $"{l.Color}|{l.Icon}|{l.Label}" : "";
            if (key != this._drawn)
            {
                this._drawn = key;
                this.ActionImageChanged();
            }
        }
    }

    // A key that runs one Unreal Editor command: through the bridge when connected, else as its keyboard shortcut.
    public abstract class UnrealShortcutCommand : LiveCommand
    {
        protected UnrealShortcutCommand(String displayName, String groupName, UnrealShortcut shortcut)
            : base(displayName, shortcut.Description, groupName)
        {
            this.Shortcut = shortcut;
        }

        protected UnrealShortcut Shortcut { get; }

        protected override void RunCommand(String actionParameter) => this.Shortcut.Send(this.Plugin.ClientApplication);
    }

    // Highlights the key while a mode or toggle is on.
    public abstract class HighlightCommand : UnrealShortcutCommand
    {
        protected HighlightCommand(String displayName, String groupName, UnrealShortcut shortcut)
            : base(displayName, groupName, shortcut)
        {
        }

        protected abstract Boolean IsOn(EditorState state);

        protected override KeyLook? GetLook(EditorState state) =>
            state != null && this.IsOn(state) ? new KeyLook(KeyRenderer.Active) : null;
    }

    // An action only the editor bridge can perform (no Unreal shortcut behind it). Without the bridge the key is dimmed
    // and a press only logs why.
    public abstract class BridgeCommand : LiveCommand
    {
        public const String Required = " · needs the Editor Controls bridge plugin in Unreal";

        protected BridgeCommand(String displayName, String description, String groupName)
            : base(displayName, description + Required, groupName)
        {
        }

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            UnrealBridge.Connected
                ? base.GetCommandImage(actionParameter, imageSize)
                : KeyRenderer.Draw(this.GetType().Name, KeyRenderer.Dim, this.LocalizedName, imageSize);

        protected override void RunCommand(String actionParameter)
        {
            if (UnrealBridge.Connected)
            {
                this.Run();
            }
            else
            {
                PluginLog.Info($"{this.DisplayName} needs the Editor Controls bridge plugin in the Unreal project");
            }
        }

        protected abstract void Run();
    }

    internal static class Groups
    {
        public const String Play = "Play";
        public const String Build = "Build & Status";
        public const String Viewport = "Viewport";
        public const String ViewModes = "View Modes";
        public const String Transform = "Transform & Snap";
        public const String Actors = "Actors";
        public const String Selection = "Selection";
        public const String Edit = "Edit & Files";
        public const String Windows = "Windows";
        public const String Bookmarks = "Camera Bookmarks";
        public const String Folders = "Folders";
        public const String Debug = "Blueprint Debug";
        public const String Sequencer = "Sequencer";
        public const String Dials = "Dials";
    }
}
