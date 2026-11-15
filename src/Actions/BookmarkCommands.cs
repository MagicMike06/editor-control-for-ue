namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // Unreal's own camera bookmarks (per level): one action each for jump and set, with a parameter per slot 1–9, 0.
    // With the bridge, slots that hold a bookmark in the open level are highlighted.
    public abstract class BookmarkCommand : PluginDynamicCommand
    {
        private static readonly Int32[] Slots = { 1, 2, 3, 4, 5, 6, 7, 8, 9, 0 };

        private readonly String _label;
        private readonly Func<Int32, UnrealShortcut> _shortcut;
        private Int32 _drawnBookmarks = -1;

        protected BookmarkCommand(String displayName, String label, String description, Func<Int32, UnrealShortcut> shortcut)
            : base(displayName: displayName, description: description, groupName: Groups.Bookmarks)
        {
            this._label = label;
            this._shortcut = shortcut;
            foreach (var slot in Slots)
            {
                this.AddParameter(slot.ToString(), $"{label} {slot}", Groups.Bookmarks);
            }
        }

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

        protected override void RunCommand(String actionParameter)
        {
            if (Int32.TryParse(actionParameter, out var slot) && slot is >= 0 and <= 9)
            {
                this._shortcut(slot).Send(this.Plugin.ClientApplication);
            }
        }

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize) =>
            actionParameter == null ? base.GetCommandDisplayName(actionParameter, imageSize) : $"{this._label} {actionParameter}";

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            var state = UnrealBridge.State;
            if (state == null || !Int32.TryParse(actionParameter, out var slot))
            {
                return null;
            }

            var exists = (state.Bookmarks & (1 << slot)) != 0;
            return KeyRenderer.Draw(this.GetType().Name, exists ? KeyRenderer.Active : KeyRenderer.Normal, $"{this._label} {slot}", imageSize);
        }

        private void OnBridgeChanged()
        {
            var bookmarks = UnrealBridge.State?.Bookmarks ?? -1;
            if (bookmarks != this._drawnBookmarks)
            {
                this._drawnBookmarks = bookmarks;
                this.ActionImageChanged();
            }
        }
    }

    public sealed class JumpToBookmarkCommand : BookmarkCommand
    {
        public JumpToBookmarkCommand()
            : base("Jump To Bookmark", "Bookmark", "Moves the viewport camera to a saved bookmark (0–9)", UnrealShortcuts.JumpToBookmark)
        {
        }
    }

    public sealed class SetBookmarkCommand : BookmarkCommand
    {
        public SetBookmarkCommand()
            : base("Set Bookmark", "Set Bookmark", "Saves the viewport camera as a bookmark (Ctrl+0–9)", UnrealShortcuts.SetBookmark)
        {
        }
    }
}
