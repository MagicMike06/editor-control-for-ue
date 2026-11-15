namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    public sealed class UndoCommand : UnrealShortcutCommand
    {
        public UndoCommand() : base("Undo", Groups.Edit, UnrealShortcuts.Undo) { }
    }

    public sealed class RedoCommand : UnrealShortcutCommand
    {
        public RedoCommand() : base("Redo", Groups.Edit, UnrealShortcuts.Redo) { }
    }

    public sealed class CutCommand : UnrealShortcutCommand
    {
        public CutCommand() : base("Cut", Groups.Edit, UnrealShortcuts.Cut) { }
    }

    public sealed class CopyCommand : UnrealShortcutCommand
    {
        public CopyCommand() : base("Copy", Groups.Edit, UnrealShortcuts.Copy) { }
    }

    public sealed class PasteCommand : UnrealShortcutCommand
    {
        public PasteCommand() : base("Paste", Groups.Edit, UnrealShortcuts.Paste) { }
    }

    public sealed class SaveCommand : UnrealShortcutCommand
    {
        public SaveCommand() : base("Save Level", Groups.Edit, UnrealShortcuts.Save) { }
    }

    public sealed class SaveAllCommand : UnrealShortcutCommand
    {
        public SaveAllCommand() : base("Save All", Groups.Edit, UnrealShortcuts.SaveAll) { }
    }

    public sealed class NewLevelCommand : UnrealShortcutCommand
    {
        public NewLevelCommand() : base("New Level", Groups.Edit, UnrealShortcuts.NewLevel) { }
    }

    public sealed class OpenLevelCommand : UnrealShortcutCommand
    {
        public OpenLevelCommand() : base("Open Level", Groups.Edit, UnrealShortcuts.OpenLevel) { }
    }

    public sealed class OpenAssetCommand : UnrealShortcutCommand
    {
        public OpenAssetCommand() : base("Open Asset", Groups.Edit, UnrealShortcuts.OpenAsset) { }
    }

    // Windows
    public sealed class ContentDrawerCommand : UnrealShortcutCommand
    {
        public ContentDrawerCommand() : base("Content Drawer", Groups.Windows, UnrealShortcuts.ContentDrawer) { }
    }

    public sealed class ContentBrowserCommand : UnrealShortcutCommand
    {
        public ContentBrowserCommand() : base("Content Browser", Groups.Windows, UnrealShortcuts.ContentBrowser) { }
    }

    public sealed class ConsoleCommand : UnrealShortcutCommand
    {
        public ConsoleCommand() : base("Console", Groups.Windows, UnrealShortcuts.Console) { }
    }

    public sealed class OutputLogCommand : UnrealShortcutCommand
    {
        public OutputLogCommand() : base("Output Log", Groups.Windows, UnrealShortcuts.OutputLog) { }
    }

    public sealed class ProjectSettingsCommand : UnrealShortcutCommand
    {
        public ProjectSettingsCommand() : base("Project Settings", Groups.Windows, UnrealShortcuts.ProjectSettings) { }
    }

    public sealed class EditorPreferencesCommand : UnrealShortcutCommand
    {
        public EditorPreferencesCommand() : base("Preferences", Groups.Windows, UnrealShortcuts.EditorPreferences) { }
    }

    public sealed class TabNavigationCommand : UnrealShortcutCommand
    {
        public TabNavigationCommand() : base("Switch Tab", Groups.Windows, UnrealShortcuts.TabNavigation) { }
    }

    public sealed class FullscreenCommand : UnrealShortcutCommand
    {
        public FullscreenCommand() : base("Fullscreen", Groups.Windows, UnrealShortcuts.Fullscreen) { }
    }

    // Editor tabs without a default shortcut, opened (or focused) by tab id through the bridge.
    public abstract class OpenTabCommand : BridgeCommand
    {
        private readonly String _tabId;

        protected OpenTabCommand(String displayName, String tabId)
            : base(displayName, $"Opens or focuses the {displayName} tab", Groups.Windows)
        {
            this._tabId = tabId;
        }

        protected override void Run() => UnrealBridge.TryAction("openTab", this._tabId);
    }

    public sealed class OutlinerTabCommand : OpenTabCommand
    {
        public OutlinerTabCommand() : base("Outliner", "LevelEditorSceneOutliner") { }
    }

    public sealed class DetailsTabCommand : OpenTabCommand
    {
        public DetailsTabCommand() : base("Details", "LevelEditorSelectionDetails") { }
    }

    public sealed class WorldSettingsTabCommand : OpenTabCommand
    {
        public WorldSettingsTabCommand() : base("World Settings", "WorldSettingsTab") { }
    }

    public sealed class PlaceActorsTabCommand : OpenTabCommand
    {
        public PlaceActorsTabCommand() : base("Place Actors", "PlacementBrowser") { }
    }

    public sealed class OutputLogTabCommand : OpenTabCommand
    {
        public OutputLogTabCommand() : base("Output Log Tab", "OutputLog") { }
    }

    public sealed class MessageLogTabCommand : OpenTabCommand
    {
        public MessageLogTabCommand() : base("Message Log", "MessageLog") { }
    }
}
