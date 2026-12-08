namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    // The project's tools: C++ functions marked EditorControlsAction, Editor Utility Blueprints and Widgets. Groups
    // come first as subfolders, then tools without a group; inside a group the first button goes back up.
    public sealed class ProjectToolsFolder : PluginDynamicFolder
    {
        private const String GroupPrefix = "group:";
        private const String Up = "up";

        private String _group;

        public ProjectToolsFolder()
        {
            this.DisplayName = "Project Tools";
            this.Description = "Tools of the open project (functions marked EditorControlsAction, Editor Utility Blueprints and Widgets)" + BridgeCommand.Required;
            this.GroupName = Groups.Folders;
        }

        public override PluginDynamicFolderNavigation GetNavigationArea(DeviceType _) => PluginDynamicFolderNavigation.ButtonArea;

        public override Boolean Load()
        {
            UnrealBridge.Changed += this.OnBridgeChanged;
            return true;
        }

        public override Boolean Unload()
        {
            UnrealBridge.Changed -= this.OnBridgeChanged;
            return true;
        }

        public override Boolean Activate()
        {
            this._group = null;
            UnrealBridge.TrySend(new { type = "listTools" });
            this.ButtonActionNamesChanged();
            return base.Activate();
        }

        public override IEnumerable<String> GetButtonPressActionNames(DeviceType deviceType)
        {
            var tools = UnrealBridge.Tools;
            if (tools.Count == 0)
            {
                return new[] { this.CreateCommandName("") };
            }

            if (this._group != null)
            {
                return new[] { this.CreateCommandName(Up) }
                    .Concat(tools.Where(t => t.Group == this._group).Select(t => this.CreateCommandName(t.Id)));
            }

            return tools.Where(t => t.Group != null).Select(t => t.Group).Distinct().OrderBy(g => g, StringComparer.CurrentCultureIgnoreCase)
                .Select(g => this.CreateCommandName(GroupPrefix + g))
                .Concat(tools.Where(t => t.Group == null).Select(t => this.CreateCommandName(t.Id)));
        }

        public override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize)
        {
            if (String.IsNullOrEmpty(actionParameter))
            {
                return UnrealBridge.Connected ? "No tools" : "No bridge";
            }

            if (actionParameter == Up)
            {
                return "‹ " + this._group;
            }

            if (actionParameter.StartsWith(GroupPrefix, StringComparison.Ordinal))
            {
                return actionParameter.Substring(GroupPrefix.Length);
            }

            return UnrealBridge.Tools.FirstOrDefault(t => t.Id == actionParameter)?.Label ?? actionParameter;
        }

        public override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            if (String.IsNullOrEmpty(actionParameter))
            {
                return null;
            }

            var icon = actionParameter == Up ? nameof(UndoCommand)
                : actionParameter.StartsWith(GroupPrefix, StringComparison.Ordinal) ? nameof(ProjectToolsFolder)
                : nameof(ProjectToolCommand);
            var color = UnrealBridge.State?.ActiveTools.Contains(actionParameter) == true ? KeyRenderer.Active : KeyRenderer.Normal;
            return KeyRenderer.Draw(icon, color, this.GetCommandDisplayName(actionParameter, imageSize), imageSize);
        }

        public override void RunCommand(String actionParameter)
        {
            if (String.IsNullOrEmpty(actionParameter))
            {
                return;
            }

            if (actionParameter == Up)
            {
                this._group = null;
                this.ButtonActionNamesChanged();
            }
            else if (actionParameter.StartsWith(GroupPrefix, StringComparison.Ordinal))
            {
                this._group = actionParameter.Substring(GroupPrefix.Length);
                this.ButtonActionNamesChanged();
            }
            else
            {
                UnrealBridge.TryAction("runTool", actionParameter);
            }
        }

        private IReadOnlyList<ToolItem> _shown;
        private String _active = "";

        // Rebuild the buttons only when the list changes: state messages arrive up to 10 times a second. Console
        // toggles light up while on.
        private void OnBridgeChanged()
        {
            var tools = UnrealBridge.Tools;
            var active = UnrealBridge.State?.ActiveTools is { } set ? String.Join(",", set.Order()) : "";
            if (ReferenceEquals(tools, this._shown) && active == this._active)
            {
                return;
            }

            this._active = active;

            this._shown = tools;
            if (this._group != null && !tools.Any(t => t.Group == this._group))
            {
                this._group = null; // the group is gone (another project in front)
            }

            this.ButtonActionNamesChanged();
        }
    }

    // Assets recently opened in an asset editor in the open project; a press opens the asset again.
    public sealed class RecentAssetsFolder : PluginDynamicFolder
    {
        public RecentAssetsFolder()
        {
            this.DisplayName = "Recent Assets";
            this.Description = "Assets you recently opened in the project; a press opens one again" + BridgeCommand.Required;
            this.GroupName = Groups.Folders;
        }

        public override PluginDynamicFolderNavigation GetNavigationArea(DeviceType _) => PluginDynamicFolderNavigation.ButtonArea;

        public override Boolean Load()
        {
            UnrealBridge.Changed += this.OnBridgeChanged;
            return true;
        }

        public override Boolean Unload()
        {
            UnrealBridge.Changed -= this.OnBridgeChanged;
            return true;
        }

        public override IEnumerable<String> GetButtonPressActionNames(DeviceType deviceType)
        {
            var recent = UnrealBridge.RecentAssets;
            return recent.Count == 0 ? new[] { this.CreateCommandName("") } : recent.Select(a => this.CreateCommandName(a.Path));
        }

        public override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize)
        {
            if (String.IsNullOrEmpty(actionParameter))
            {
                return UnrealBridge.Connected ? "Nothing yet" : "No bridge";
            }

            return UnrealBridge.RecentAssets.FirstOrDefault(a => a.Path == actionParameter)?.Name ?? actionParameter;
        }

        public override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize) =>
            String.IsNullOrEmpty(actionParameter)
                ? null
                : KeyRenderer.Draw(nameof(EditAssetCommand), KeyRenderer.Normal, this.GetCommandDisplayName(actionParameter, imageSize), imageSize);

        public override void RunCommand(String actionParameter)
        {
            if (!String.IsNullOrEmpty(actionParameter) && UnrealBridge.TryAction("openAsset", actionParameter))
            {
                this.Close();
            }
        }

        private IReadOnlyList<LevelItem> _shown;

        private void OnBridgeChanged()
        {
            var recent = UnrealBridge.RecentAssets;
            if (!ReferenceEquals(recent, this._shown))
            {
                this._shown = recent;
                this.ButtonActionNamesChanged();
            }
        }
    }
}
