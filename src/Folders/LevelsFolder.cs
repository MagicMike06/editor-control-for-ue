namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;

    // The project's maps (assets under /Game), the open one highlighted; a press opens the map. Needs the bridge.
    public sealed class LevelsFolder : PluginDynamicFolder
    {
        private IReadOnlyList<LevelItem> _shown = Array.Empty<LevelItem>();
        private String _openLevel;

        public LevelsFolder()
        {
            this.DisplayName = "Levels";
            this.Description = "Maps of the open project; the open one is highlighted" + BridgeCommand.Required;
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
            UnrealBridge.TrySend(new { type = "listLevels" });
            this._shown = UnrealBridge.Levels;
            this.ButtonActionNamesChanged();
            return base.Activate();
        }

        public override IEnumerable<String> GetButtonPressActionNames(DeviceType deviceType) =>
            this._shown.Count == 0
                ? new[] { this.CreateCommandName("") }
                : this._shown.Select(level => this.CreateCommandName(level.Path));

        public override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize)
        {
            if (String.IsNullOrEmpty(actionParameter))
            {
                return UnrealBridge.Connected ? "No levels" : "No bridge";
            }

            return this._shown.FirstOrDefault(level => level.Path == actionParameter)?.Name ?? actionParameter;
        }

        public override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            if (String.IsNullOrEmpty(actionParameter))
            {
                return null;
            }

            var name = this.GetCommandDisplayName(actionParameter, imageSize);
            var open = UnrealBridge.State?.Level == name;
            return KeyRenderer.Draw(nameof(OpenLevelCommand), open ? KeyRenderer.Active : KeyRenderer.Normal, name, imageSize);
        }

        public override void RunCommand(String actionParameter)
        {
            if (!String.IsNullOrEmpty(actionParameter) && UnrealBridge.TryAction("openLevel", actionParameter))
            {
                this.Close();
            }
        }

        private void OnBridgeChanged()
        {
            var levels = UnrealBridge.Levels;
            var open = UnrealBridge.State?.Level;
            if (!ReferenceEquals(levels, this._shown))
            {
                this._shown = levels;
                this.ButtonActionNamesChanged();
            }
            else if (open != this._openLevel)
            {
                this._openLevel = open;
                this.ButtonActionNamesChanged();
            }
        }
    }
}
