namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Runtime.InteropServices;
    using System.Text;

    [Flags]
    public enum UnrealModifiers
    {
        None = 0,
        Shift = 1,
        Control = 2, // EModifierKey::Control — the Command key on macOS, like the Unreal Editor does
        Alt = 4,
    }

    // One key of an Unreal chord. Letters, digits and named keys are sent by virtual key code. Punctuation keys
    // ([ ] ` ; , . = -) are identified by Unreal through the character the key types, so they are resolved against
    // the keyboard layout of the window in front: on layouts where no key types that character unshifted (AZERTY has
    // no plain '[' or '`'), the Unreal default cannot be pressed at all and the chord is reported as unreachable.
    public readonly struct UnrealKey
    {
        private UnrealKey(VirtualKeyCode virtualKey, Char character, String name)
        {
            this.VirtualKey = virtualKey;
            this.Character = character;
            this.Name = name;
        }

        public VirtualKeyCode VirtualKey { get; }

        // '\0' for keys sent by virtual key code.
        public Char Character { get; }

        public String Name { get; }

        public static UnrealKey Vk(VirtualKeyCode key, String name) => new(key, '\0', name);

        public static UnrealKey Char(Char character) => new(VirtualKeyCode.None, character, character.ToString());

        public Boolean TryResolve(out VirtualKeyCode key)
        {
            if (this.Character == '\0')
            {
                key = this.VirtualKey;
                return true;
            }

            return KeyboardLayout.TryGetUnshiftedKey(this.Character, out key);
        }

        public override String ToString() => this.Name;
    }

    public readonly record struct UnrealChord(UnrealKey Key, UnrealModifiers Modifiers = UnrealModifiers.None)
    {
        public ModifierKey ToModifierKey()
        {
            var result = ModifierKey.None;
            if (this.Modifiers.HasFlag(UnrealModifiers.Shift))
            {
                result |= ModifierKey.Shift;
            }

            if (this.Modifiers.HasFlag(UnrealModifiers.Control))
            {
                result |= ModifierKey.ControlOrCommand;
            }

            if (this.Modifiers.HasFlag(UnrealModifiers.Alt))
            {
                result |= ModifierKey.Alt;
            }

            return result;
        }

        public override String ToString()
        {
            var text = new StringBuilder();
            if (this.Modifiers.HasFlag(UnrealModifiers.Control))
            {
                text.Append(OperatingSystem.IsMacOS() ? "Cmd+" : "Ctrl+");
            }

            if (this.Modifiers.HasFlag(UnrealModifiers.Alt))
            {
                text.Append("Alt+");
            }

            if (this.Modifiers.HasFlag(UnrealModifiers.Shift))
            {
                text.Append("Shift+");
            }

            return text.Append(this.Key.Name).ToString();
        }
    }

    internal static class KeyboardLayout
    {
        public static Boolean TryGetUnshiftedKey(Char character, out VirtualKeyCode key)
        {
            if (OperatingSystem.IsWindows())
            {
                var thread = GetWindowThreadProcessId(GetForegroundWindow(), out _);
                var result = VkKeyScanExW(character, GetKeyboardLayout(thread));

                // Low byte: virtual key; high byte: shift state needed to type the character (0 = none).
                if (result != -1 && (result & 0xFF00) == 0)
                {
                    key = (VirtualKeyCode)(result & 0xFF);
                    return true;
                }

                key = VirtualKeyCode.None;
                return false;
            }

            // macOS: the Logi service maps US key codes to the active layout itself.
            key = character switch
            {
                '[' => VirtualKeyCode.Oem4,
                ']' => VirtualKeyCode.Oem6,
                '`' => VirtualKeyCode.Oem3,
                ';' => VirtualKeyCode.Oem1,
                ',' => VirtualKeyCode.Comma,
                '.' => VirtualKeyCode.Period,
                '=' => VirtualKeyCode.Equals,
                '-' => VirtualKeyCode.Minus,
                _ => VirtualKeyCode.None,
            };
            return key != VirtualKeyCode.None;
        }

        [DllImport("user32.dll")]
        private static extern IntPtr GetForegroundWindow();

        [DllImport("user32.dll")]
        private static extern UInt32 GetWindowThreadProcessId(IntPtr window, out UInt32 processId);

        [DllImport("user32.dll")]
        private static extern IntPtr GetKeyboardLayout(UInt32 threadId);

        [DllImport("user32.dll", CharSet = CharSet.Unicode)]
        private static extern Int16 VkKeyScanExW(Char character, IntPtr layout);
    }
}
