namespace Loupedeck.UnrealEditorControlsPlugin
{
    using System;
    using System.Collections.Concurrent;
    using System.IO;
    using System.Reflection;

    // Draws keys whose look follows the editor state: an action's own icon (the generated actionicons SVGs, embedded
    // in the assembly) in a state colour, with the label under it, laid out like the default icon template.
    internal static class KeyRenderer
    {
        public static readonly BitmapColor Normal = new(255, 255, 255);
        public static readonly BitmapColor Active = new(64, 156, 255);    // a mode or toggle that is on
        public static readonly BitmapColor Busy = new(255, 184, 0);       // compiling, paused, in progress
        public static readonly BitmapColor Good = new(48, 200, 96);
        public static readonly BitmapColor Failed = new(240, 64, 64);
        public static readonly BitmapColor Dim = new(110, 110, 110);      // needs the editor bridge

        private static readonly Assembly Assembly = typeof(KeyRenderer).Assembly;
        private static readonly ConcurrentDictionary<String, String> Svgs = new();

        // icon: the action class whose icon to draw (e.g. "PlayCommand").
        public static BitmapImage Draw(String icon, BitmapColor color, String label, PluginImageSize size)
        {
            using var builder = new BitmapBuilder(size);
            builder.Clear(BitmapColor.Black);
            var w = builder.Width;
            var h = builder.Height;

            var svg = Svg(icon);
            if (svg != null)
            {
                var hex = $"#{color.R:X2}{color.G:X2}{color.B:X2}";
                var image = BitmapImage.FromSvg(svg.Replace("#FFFFFF", hex));
                if (image != null)
                {
                    var glyph = (Int32)(w * 0.6);
                    builder.DrawImage(image, (w - glyph) / 2, (Int32)(h * 0.06), glyph, glyph);
                }
            }

            if (!String.IsNullOrEmpty(label))
            {
                var fontSize = Math.Max(9, w / 8);
                builder.DrawText(label, 0, (Int32)(h * 0.7), w, (Int32)(h * 0.3), color, fontSize);
            }

            return builder.ToImage();
        }

        private static String Svg(String icon) => Svgs.GetOrAdd(icon, name =>
        {
            using var stream = Assembly.GetManifestResourceStream($"icons.{name}.svg");
            if (stream == null)
            {
                return null;
            }

            using var reader = new StreamReader(stream);
            return reader.ReadToEnd();
        });
    }
}
