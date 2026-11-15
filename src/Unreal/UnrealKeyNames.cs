namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Generic;
    using System.Globalization;

    // Unreal FKey names (as saved in EditorKeyBindings.ini) → keys the plugin can press.
    internal static class UnrealKeyNames
    {
        private const String SyntheticCharPrefix = "UnknownCharCode_";

        private static readonly Dictionary<String, UnrealKey> Keys = Build();

        // False for "None" (an unbound chord) and for keys a keystroke cannot produce (mouse buttons, gamepad…).
        public static Boolean TryParse(String name, out UnrealKey key)
        {
            key = default;
            if (String.IsNullOrEmpty(name) || name == "None")
            {
                return false;
            }

            if (Keys.TryGetValue(name, out key))
            {
                return true;
            }

            // Characters with no named key (é, ù, ², ... on non-US layouts) are saved by character code.
            if (name.StartsWith(SyntheticCharPrefix, StringComparison.Ordinal)
                && Int32.TryParse(name.AsSpan(SyntheticCharPrefix.Length), NumberStyles.Integer, CultureInfo.InvariantCulture, out var code)
                && code is > 32 and <= Char.MaxValue)
            {
                key = UnrealKey.Char((Char)code);
                return true;
            }

            return false;
        }

        private static Dictionary<String, UnrealKey> Build()
        {
            var keys = new Dictionary<String, UnrealKey>(StringComparer.Ordinal);

            void Vk(String name, VirtualKeyCode code, String label = null) => keys[name] = UnrealKey.Vk(code, label ?? name);

            for (var c = 'A'; c <= 'Z'; c++)
            {
                Vk(c.ToString(), (VirtualKeyCode)c);
            }

            String[] digits = { "Zero", "One", "Two", "Three", "Four", "Five", "Six", "Seven", "Eight", "Nine" };
            for (var i = 0; i < 10; i++)
            {
                Vk(digits[i], (VirtualKeyCode)('0' + i), i.ToString(CultureInfo.InvariantCulture));
                Vk("NumPad" + digits[i], (VirtualKeyCode)((Int32)VirtualKeyCode.NumPad0 + i), "Num " + i);
            }

            for (var i = 1; i <= 24; i++)
            {
                Vk("F" + i, (VirtualKeyCode)((Int32)VirtualKeyCode.F1 + i - 1));
            }

            Vk("SpaceBar", VirtualKeyCode.Space, "Space");
            Vk("Enter", VirtualKeyCode.Return);
            Vk("Escape", VirtualKeyCode.Escape, "Esc");
            Vk("Tab", VirtualKeyCode.Tab);
            Vk("BackSpace", VirtualKeyCode.Back, "Backspace");
            Vk("Delete", VirtualKeyCode.Delete);
            Vk("Insert", VirtualKeyCode.Insert);
            Vk("Home", VirtualKeyCode.Home);
            Vk("End", VirtualKeyCode.End);
            Vk("PageUp", VirtualKeyCode.PageUp);
            Vk("PageDown", VirtualKeyCode.PageDown);
            Vk("Up", VirtualKeyCode.ArrowUp);
            Vk("Down", VirtualKeyCode.ArrowDown);
            Vk("Left", VirtualKeyCode.ArrowLeft);
            Vk("Right", VirtualKeyCode.ArrowRight);
            Vk("Pause", VirtualKeyCode.Pause);
            Vk("Multiply", VirtualKeyCode.Multiply, "Num *");
            Vk("Add", VirtualKeyCode.Add, "Num +");
            Vk("Subtract", VirtualKeyCode.Subtract, "Num -");
            Vk("Decimal", VirtualKeyCode.Decimal, "Num .");
            Vk("Divide", VirtualKeyCode.Divide, "Num /");

            // Unreal names these keys after the character they type (FGenericPlatformInput's printable key map).
            var characters = new Dictionary<String, Char>
            {
                ["Semicolon"] = ';', ["Equals"] = '=', ["Comma"] = ',', ["Hyphen"] = '-', ["Underscore"] = '_',
                ["Period"] = '.', ["Slash"] = '/', ["Tilde"] = '`', ["LeftBracket"] = '[', ["Backslash"] = '\\',
                ["RightBracket"] = ']', ["Apostrophe"] = '\'', ["Quote"] = '"', ["LeftParantheses"] = '(',
                ["RightParantheses"] = ')', ["Ampersand"] = '&', ["Asterix"] = '*', ["Caret"] = '^', ["Dollar"] = '$',
                ["Exclamation"] = '!', ["Colon"] = ':', ["Section"] = '§',
            };
            foreach (var (name, character) in characters)
            {
                keys[name] = UnrealKey.Char(character);
            }

            return keys;
        }
    }
}
