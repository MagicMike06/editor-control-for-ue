namespace Loupedeck.UnrealEditorControlsPlugin
{
    public sealed class DuplicateCommand : UnrealShortcutCommand
    {
        public DuplicateCommand() : base("Duplicate", Groups.Actors, UnrealShortcuts.Duplicate) { }
    }

    public sealed class DeleteCommand : UnrealShortcutCommand
    {
        public DeleteCommand() : base("Delete", Groups.Actors, UnrealShortcuts.Delete_) { }
    }

    public sealed class RenameCommand : UnrealShortcutCommand
    {
        public RenameCommand() : base("Rename", Groups.Actors, UnrealShortcuts.Rename) { }
    }

    public sealed class GroupCommand : UnrealShortcutCommand
    {
        public GroupCommand() : base("Group", Groups.Actors, UnrealShortcuts.Group) { }
    }

    public sealed class UngroupCommand : UnrealShortcutCommand
    {
        public UngroupCommand() : base("Ungroup", Groups.Actors, UnrealShortcuts.Ungroup) { }
    }

    public sealed class AttachCommand : UnrealShortcutCommand
    {
        public AttachCommand() : base("Attach", Groups.Actors, UnrealShortcuts.Attach) { }
    }

    public sealed class ToggleVisibilityCommand : UnrealShortcutCommand
    {
        public ToggleVisibilityCommand() : base("Hide / Show", Groups.Actors, UnrealShortcuts.ToggleVisibility) { }
    }

    public sealed class ShowAllCommand : UnrealShortcutCommand
    {
        public ShowAllCommand() : base("Show All", Groups.Actors, UnrealShortcuts.ShowAll) { }
    }

    public sealed class EditAssetCommand : UnrealShortcutCommand
    {
        public EditAssetCommand() : base("Edit Asset", Groups.Actors, UnrealShortcuts.EditAsset) { }
    }

    public sealed class BrowseToAssetCommand : UnrealShortcutCommand
    {
        public BrowseToAssetCommand() : base("Browse To Asset", Groups.Actors, UnrealShortcuts.BrowseToAsset) { }
    }

    public sealed class ActorDetailsCommand : UnrealShortcutCommand
    {
        public ActorDetailsCommand() : base("Actor Details", Groups.Actors, UnrealShortcuts.ActorDetails) { }
    }

    // Selection
    public sealed class SelectAllCommand : UnrealShortcutCommand
    {
        public SelectAllCommand() : base("Select All", Groups.Selection, UnrealShortcuts.SelectAll) { }
    }

    public sealed class SelectNoneCommand : UnrealShortcutCommand
    {
        public SelectNoneCommand() : base("Select None", Groups.Selection, UnrealShortcuts.SelectNone) { }
    }

    public sealed class SelectSameClassCommand : UnrealShortcutCommand
    {
        public SelectSameClassCommand() : base("Same Class", Groups.Selection, UnrealShortcuts.SelectSameClass) { }
    }

    public sealed class SelectChildrenCommand : UnrealShortcutCommand
    {
        public SelectChildrenCommand() : base("Select Children", Groups.Selection, UnrealShortcuts.SelectChildren) { }
    }

    public sealed class SelectDescendantsCommand : UnrealShortcutCommand
    {
        public SelectDescendantsCommand() : base("Descendants", Groups.Selection, UnrealShortcuts.SelectDescendants) { }
    }
}
