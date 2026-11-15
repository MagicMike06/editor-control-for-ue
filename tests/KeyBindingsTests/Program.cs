namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.IO;

    // Minimal checks without a test framework: exit code 1 on the first failure.
    internal static class Program
    {
        private static Int32 _failures;

        // An entry exactly as FUserDefinedChords::SaveChords writes it: condensed JSON, special characters as tokens.
        private static String Entry(String context, String command, Int32 index, String key, Boolean ctrl = false, Boolean alt = false, Boolean shift = false) =>
            ("{\"BindingContext\":\"" + context + "\",\"CommandName\":\"" + command + "\",\"ChordIndex\":" + index +
             ",\"Control\":" + Bool(ctrl) + ",\"Alt\":" + Bool(alt) + ",\"Shift\":" + Bool(shift) + ",\"Command\":false,\"Key\":\"" + key + "\"}")
            .Replace("{", "~OpenBracket~").Replace("}", "~CloseBracket~").Replace("\"", "~Quote~");

        private static String Bool(Boolean value) => value ? "true" : "false";

        private static Int32 Main()
        {
            var ini = new[]
            {
                "[SectionsToSave]",
                "bCanSaveAllSections=true",
                "",
                "[UserDefinedChords]",
                "+UserDefinedChords=" + Entry("EditorViewport", "IncrementPositionGridSize", 0, "UnknownCharCode_249"),   // ù
                "UserDefinedChords=" + Entry("EditorViewport", "DecrementPositionGridSize", 0, "Asterix", shift: true),
                "+UserDefinedChords=" + Entry("SystemWideCommands", "OpenConsoleCommandBox", 0, "None"),                 // cleared
                "+UserDefinedChords=" + Entry("PlayWorld", "RepeatLastPlay", 1, "F5"),                                   // alternate only
                "+UserDefinedChords=" + Entry("GenericCommands", "Undo", 0, "None"),
                "+UserDefinedChords=" + Entry("GenericCommands", "Undo", 1, "Z", ctrl: true, alt: true),
                "+UserDefinedChords=" + Entry("LevelEditor", "SnapToFloor", 0, "MiddleMouseButton"),                    // not a key
                "+UserDefinedChords=" + Entry("EditorViewport", "LitMode", 0, "Four", alt: true, shift: true),
                "",
                "[OtherSection]",
                "+UserDefinedChords=" + Entry("EditorViewport", "UnlitMode", 0, "U"),                                     // ignored
            };

            var bindings = EditorKeyBindingsIni.Parse(ini);
            Check("entries parsed", bindings.Count == 7, bindings.Count.ToString());

            Expect(bindings, "EditorViewport.IncrementPositionGridSize", UnrealKeyBindings.Binding.Rebound, "ù");
            Expect(bindings, "EditorViewport.DecrementPositionGridSize", UnrealKeyBindings.Binding.Rebound, "Shift+*");
            Expect(bindings, "SystemWideCommands.OpenConsoleCommandBox", UnrealKeyBindings.Binding.Unbound, null);
            Expect(bindings, "PlayWorld.RepeatLastPlay", UnrealKeyBindings.Binding.Default, null);
            Expect(bindings, "GenericCommands.Undo", UnrealKeyBindings.Binding.Rebound, "Ctrl+Alt+Z");
            Expect(bindings, "LevelEditor.SnapToFloor", UnrealKeyBindings.Binding.Unbound, null);
            Expect(bindings, "EditorViewport.LitMode", UnrealKeyBindings.Binding.Rebound, "Alt+Shift+4");
            Expect(bindings, "EditorViewport.UnlitMode", UnrealKeyBindings.Binding.Default, null);

            // Engine install layout → per-user ini path.
            var installed = UnrealKeyBindings.BindingsPath(@"C:\Program Files\Epic Games\UE_5.8\Engine\Binaries\Win64\UnrealEditor.exe");
            var expected = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "UnrealEngine", "5.8", "Saved", "Config", "WindowsEditor", "EditorKeyBindings.ini");
            if (File.Exists(@"C:\Program Files\Epic Games\UE_5.8\Engine\Build\InstalledBuild.txt"))
            {
                Check("installed engine path", installed == expected, installed);
            }

            var source = UnrealKeyBindings.BindingsPath(@"D:\UE\Engine\Binaries\Win64\UnrealEditor.exe");
            Check("source build path", source == @"D:\UE\Engine\Saved\Config\WindowsEditor\EditorKeyBindings.ini", source);

            // Keys typed through the current keyboard layout.
            Check("letter key", UnrealKey.Vk(VirtualKeyCode.KeyA, "A").TryResolve(out var a) && a == VirtualKeyCode.KeyA, a.ToString());
            Console.WriteLine($"  layout: ']' {(UnrealKey.Char(']').TryResolve(out var rb) ? rb.ToString() : "not typeable")}, " +
                              $"'ù' {(UnrealKey.Char('ù').TryResolve(out var u) ? u.ToString() : "not typeable")}");

            Console.WriteLine(_failures == 0 ? "All checks passed." : $"{_failures} check(s) failed.");
            return _failures == 0 ? 0 : 1;
        }

        private static void Expect(System.Collections.Generic.Dictionary<String, System.Collections.Generic.Dictionary<Int32, UnrealChord?>> bindings,
            String id, UnrealKeyBindings.Binding expected, String chord)
        {
            var actual = Resolve(bindings, id, out var resolved);
            var ok = actual == expected && (chord == null || resolved.ToString() == chord.Replace("Ctrl+", OperatingSystem.IsMacOS() ? "Cmd+" : "Ctrl+"));
            Check(id, ok, $"{actual} {(actual == UnrealKeyBindings.Binding.Rebound ? resolved.ToString() : "")}");
        }

        // Same rules as UnrealKeyBindings.Resolve, applied to a parsed file instead of the editor in front.
        private static UnrealKeyBindings.Binding Resolve(System.Collections.Generic.Dictionary<String, System.Collections.Generic.Dictionary<Int32, UnrealChord?>> bindings,
            String id, out UnrealChord chord) => UnrealKeyBindings.ResolveIn(bindings, id, out chord);

        private static void Check(String name, Boolean ok, String detail)
        {
            Console.WriteLine($"{(ok ? "ok  " : "FAIL")} {name}: {detail}");
            if (!ok)
            {
                _failures++;
            }
        }
    }
}
