namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Linq;
    using System.Security.Cryptography;
    using System.Text;
    using System.Text.Json;

    // Every project tool as its own action in the Options+ side panel (Project Tools › group), so one tool can go
    // straight onto a key. Tools are remembered in a plugin setting: keys keep their name while Unreal is closed. A
    // key holding a tool the project in front does not have is dimmed; pressing it does nothing.
    public sealed class ProjectToolCommand : PluginDynamicCommand
    {
        private const String SuperGroup = "Project Tools";
        private const String SettingName = "ProjectTools";

        private readonly Object _sync = new();
        private Dictionary<String, KnownTool> _known = new();
        private IReadOnlyList<ToolItem> _lastList;
        private String _drawn;

        public ProjectToolCommand()
            : base(displayName: "Project Tool", description: "Runs a tool of the Unreal project" + BridgeCommand.Required, groupName: SuperGroup)
        {
        }

        protected override Boolean OnLoad()
        {
            this._known = this.LoadKnown();
            this.PublishParameters();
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
            KnownTool tool;
            lock (this._sync)
            {
                this._known.TryGetValue(actionParameter ?? "", out tool);
            }

            if (tool != null)
            {
                UnrealBridge.TryAction("runTool", tool.Id);
            }
        }

        protected override String GetCommandDisplayName(String actionParameter, PluginImageSize imageSize)
        {
            lock (this._sync)
            {
                return this._known.TryGetValue(actionParameter ?? "", out var tool) ? tool.Label : base.GetCommandDisplayName(actionParameter, imageSize);
            }
        }

        protected override BitmapImage GetCommandImage(String actionParameter, PluginImageSize imageSize)
        {
            KnownTool tool;
            lock (this._sync)
            {
                this._known.TryGetValue(actionParameter ?? "", out tool);
            }

            if (tool == null)
            {
                return null;
            }

            var available = UnrealBridge.Connected && UnrealBridge.Tools.Any(t => t.Id == tool.Id);
            var color = !available ? KeyRenderer.Dim
                : UnrealBridge.State?.ActiveTools.Contains(tool.Id) == true ? KeyRenderer.Active
                : KeyRenderer.Normal;
            return KeyRenderer.Draw(nameof(ProjectToolCommand), color, tool.Label, imageSize);
        }

        private void OnBridgeChanged()
        {
            var tools = UnrealBridge.Tools;
            var active = UnrealBridge.State?.ActiveTools;
            var drawn = $"{UnrealBridge.Connected}|{tools.GetHashCode()}|{(active == null ? "" : String.Join(",", active.Order()))}";
            if (drawn != this._drawn)
            {
                this._drawn = drawn;
                this.ActionImageChanged();
            }

            if (ReferenceEquals(tools, this._lastList) || tools.Count == 0)
            {
                return;
            }

            Boolean changed;
            lock (this._sync)
            {
                this._lastList = tools;
                var known = new Dictionary<String, KnownTool>(this._known);
                foreach (var tool in tools)
                {
                    known[Key(tool.Id)] = new KnownTool(tool.Id, tool.Label, tool.Group);
                }

                changed = known.Count != this._known.Count || known.Any(pair => !this._known.TryGetValue(pair.Key, out var old) || old != pair.Value);
                if (changed)
                {
                    this._known = known;
                    this.Plugin.SetPluginSetting(SettingName, JsonSerializer.Serialize(known.Values.ToList()), false);
                }
            }

            if (changed)
            {
                this.PublishParameters();
            }
        }

        private void PublishParameters()
        {
            lock (this._sync)
            {
                this.RemoveAllParameters();
                foreach (var (key, tool) in this._known)
                {
                    this.AddParameter(key, tool.Label, tool.Group ?? SuperGroup).SuperGroupName = SuperGroup;
                }
            }

            this.ParametersChanged();
            this.ActionImageChanged();
        }

        private Dictionary<String, KnownTool> LoadKnown()
        {
            try
            {
                if (this.Plugin.TryGetPluginSetting(SettingName, out var json) && !String.IsNullOrEmpty(json))
                {
                    return JsonSerializer.Deserialize<List<KnownTool>>(json).ToDictionary(tool => Key(tool.Id));
                }
            }
            catch (Exception ex) when (ex is JsonException or ArgumentException)
            {
                PluginLog.Warning(ex, "Ignoring an unreadable list of project tools");
            }

            return new Dictionary<String, KnownTool>();
        }

        // Tool ids hold characters Options+ action parameters do not take ('/', ':', '.'); a short hash keys them.
        private static String Key(String id) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(id)), 0, 6).ToLowerInvariant();

        public sealed record KnownTool(String Id, String Label, String Group);
    }
}
