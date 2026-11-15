namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Runtime.InteropServices;

    // The process that owns the frontmost window (Windows only; 0 elsewhere).
    internal static class Foreground
    {
        public static Int32 ProcessId
        {
            get
            {
                if (!OperatingSystem.IsWindows())
                {
                    return 0;
                }

                GetWindowThreadProcessId(GetForegroundWindow(), out var pid);
                return (Int32)pid;
            }
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern UInt32 GetWindowThreadProcessId(IntPtr window, out UInt32 processId);
    }
}
