namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Diagnostics;
    using System.IO;
    using System.Linq;

    // Links the plugin to the Unreal Editor (UE5 process "UnrealEditor", UE4 "UE4Editor").
    public class UnrealEditorControlsApplication : ClientApplication
    {
        public const String BundleId = "com.epicgames.UnrealEditor";

        private Boolean? _installed;

        private static readonly String[] ProcessNames = { "UnrealEditor", "UE4Editor" };

        protected override String[] GetProcessNames() => ProcessNames;

        // An Unreal Editor process is running.
        public static Boolean IsEditorRunning() => ProcessNames.Any(name =>
        {
            var processes = Process.GetProcessesByName(name);
            foreach (var process in processes)
            {
                process.Dispose();
            }

            return processes.Length > 0;
        });

        // The frontmost window belongs to an Unreal Editor.
        public static Boolean IsEditorInFront()
        {
            var pid = Foreground.ProcessId;
            if (pid == 0)
            {
                return false;
            }

            try
            {
                using var process = Process.GetProcessById(pid);
                return ProcessNames.Contains(process.ProcessName, StringComparer.OrdinalIgnoreCase);
            }
            catch (ArgumentException)
            {
                return false; // the process just exited
            }
        }

        protected override String GetBundleName() => BundleId;

        // Options+ lists the app under "Supported applications" only when this reports Installed.
        public override ClientApplicationStatus GetApplicationStatus() =>
            (this._installed ??= FindInstalledEngine()) || IsEditorRunning()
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
