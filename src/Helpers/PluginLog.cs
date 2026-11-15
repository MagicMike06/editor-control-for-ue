namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;

    // Static access to the plugin logger, for code that has no Plugin reference.
    internal static class PluginLog
    {
        private static PluginLogFile _log;

        public static void Init(PluginLogFile log) => _log = log;

        public static void Verbose(String text) => _log?.Verbose(text);

        public static void Verbose(Exception ex, String text) => _log?.Verbose(ex, text);

        public static void Info(String text) => _log?.Info(text);

        public static void Info(Exception ex, String text) => _log?.Info(ex, text);

        public static void Warning(String text) => _log?.Warning(text);

        public static void Warning(Exception ex, String text) => _log?.Warning(ex, text);

        public static void Error(String text) => _log?.Error(text);

        public static void Error(Exception ex, String text) => _log?.Error(ex, text);
    }
}
