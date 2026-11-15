namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.IO;
    using System.Linq;

    // Links the plugin to the Unreal Editor (UE5 process "UnrealEditor", UE4 "UE4Editor").
    public class UnrealEditorControlsApplication : ClientApplication
    {
        public const String BundleId = "com.epicgames.UnrealEditor";

        private Boolean? _installed;

        protected override String[] GetProcessNames() => new[] { "UnrealEditor", "UE4Editor" };

        protected override String GetBundleName() => BundleId;

        // Options+ lists the app under "Supported applications" only when this reports Installed.
        public override ClientApplicationStatus GetApplicationStatus() =>
            (this._installed ??= FindInstalledEngine()) || this.IsRunning()
                ? ClientApplicationStatus.Installed
                : ClientApplicationStatus.NotInstalled;

        private static Boolean FindInstalledEngine()
        {
            try
            {
                if (OperatingSystem.IsWindows())
                {
                    // Epic Games Launcher installs engines as "<Program Files>\Epic Games\UE_5.x".
                    var root = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "Epic Games");
                    return Directory.Exists(root) && Directory.EnumerateDirectories(root, "UE_*")
                        .Any(dir => File.Exists(Path.Combine(dir, "Engine", "Binaries", "Win64", "UnrealEditor.exe"))
                            || File.Exists(Path.Combine(dir, "Engine", "Binaries", "Win64", "UE4Editor.exe")));
                }

                if (OperatingSystem.IsMacOS())
                {
                    return Directory.Exists("/Users/Shared/Epic Games") && Directory.EnumerateDirectories("/Users/Shared/Epic Games", "UE_*").Any();
                }
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                PluginLog.Warning(ex, "Could not look for installed Unreal engines");
            }

            return false;
        }
    }
}
