namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Threading;

    // Application plugin for the Unreal Editor. Keys run editor commands through the companion Unreal plugin
    // (unreal/EditorControlsBridge) when a project has it, and fall back to keyboard shortcuts otherwise.
    public class UnrealEditorControlsPlugin : Plugin
    {
        private static readonly TimeSpan BridgeHintDelay = TimeSpan.FromSeconds(20);

        private HapticFeedback _haptics;
        private Timer _statusTimer;
        private DateTime? _withoutBridgeSinceUtc;
        private String _lastStatus;

        // Keystrokes need Unreal in front; bridge commands do not, but the plugin cannot tell Options+ per action.
        public override Boolean UsesApplicationApiOnly => false;

        public override Boolean HasNoApplication => false;

        public UnrealEditorControlsPlugin()
        {
            PluginLog.Init(this.Log);
            PluginResources.Init(this.Assembly);
        }

        public override void Load()
        {
            this._haptics = new HapticFeedback(this);
            this._haptics.Register();
            UnrealBridge.Changed += this._haptics.OnBridgeChanged;
            UnrealBridge.Changed += this.UpdateStatus;
            UnrealBridge.Start(UnrealEditorControlsApplication.IsEditorInFront);
            this._statusTimer = new Timer(this.OnStatusTimer, null, TimeSpan.FromSeconds(5), TimeSpan.FromSeconds(5));
        }

        public override void Unload()
        {
            this._statusTimer?.Dispose();
            UnrealBridge.Changed -= this.UpdateStatus;
            UnrealBridge.Changed -= this._haptics.OnBridgeChanged;
            UnrealBridge.Stop();
        }

        private void OnStatusTimer(Object state)
        {
            UnrealBridge.StopIfSuperseded();
            this.UpdateStatus();
        }

        // Shown in Options+ next to the plugin: the connected project, or a hint about the bridge plugin.
        private void UpdateStatus()
        {
            if (UnrealBridge.Count > 0 || !UnrealEditorControlsApplication.IsEditorRunning())
            {
                this._withoutBridgeSinceUtc = null;
                var project = UnrealBridge.Project;
                this.SetStatus(Loupedeck.PluginStatus.Normal, project != null ? $"Connected to Unreal: {project}" : null);
                return;
            }

            this._withoutBridgeSinceUtc ??= DateTime.UtcNow;
            if (DateTime.UtcNow - this._withoutBridgeSinceUtc > BridgeHintDelay)
            {
                this.SetStatus(
                    Loupedeck.PluginStatus.Warning,
                    "Keys work as Unreal shortcuts. Add the Editor Controls bridge plugin to your project for live keys and background control.");
            }
        }

        private void SetStatus(Loupedeck.PluginStatus status, String message)
        {
            var key = $"{status}|{message}";
            if (key == this._lastStatus)
            {
                return;
            }

            this._lastStatus = key;
            this.OnPluginStatusChanged(status, message);
        }
    }
}
