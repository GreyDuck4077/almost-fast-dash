using System;
using System.Collections;
using System.Drawing;
using System.Drawing.Text;
using System.IO;
using System.Reflection;
using System.Resources;
using System.Runtime.InteropServices;

namespace AlmostFastDash.Overlays
{
    /// <summary>
    /// The fonts built into the exe (Assets\Fonts), for drawing with System.Drawing: the overlays are drawn into bitmaps,
    /// outside WPF, so they load the same files WPF uses from the exe's resources. Loaded once, on first use.
    /// </summary>
    internal static class EmbeddedFonts
    {
        private static readonly object Gate = new object();
        private static PrivateFontCollection _fonts;

        /// <summary>Roboto, the font iRacing lists for its own UI; Segoe UI if it can't be loaded.</summary>
        public static FontFamily Roboto => Family("Roboto");

        /// <summary>Whether <paramref name="name"/> is one of the fonts built into the exe (Roboto).</summary>
        public static bool IsBuiltIn(string name) =>
            !string.IsNullOrWhiteSpace(name) && name.Trim().Equals("Roboto", StringComparison.OrdinalIgnoreCase);

        public static FontFamily Family(string name)
        {
            lock (Gate)
            {
                if (_fonts == null) _fonts = Load();
                foreach (FontFamily family in _fonts.Families)
                    if (string.Equals(family.Name, name, StringComparison.OrdinalIgnoreCase)) return family;
            }
            return new FontFamily("Segoe UI");
        }

        private static PrivateFontCollection Load()
        {
            var fonts = new PrivateFontCollection();
            try
            {
                Assembly assembly = typeof(EmbeddedFonts).Assembly;
                using (Stream stream = assembly.GetManifestResourceStream(assembly.GetName().Name + ".g.resources"))
                {
                    if (stream == null) return fonts;
                    using (var reader = new ResourceReader(stream))
                        foreach (DictionaryEntry entry in reader)
                        {
                            string key = (string)entry.Key;
                            if (!key.StartsWith("assets/fonts/roboto", StringComparison.Ordinal) || !key.EndsWith(".ttf")) continue;
                            byte[] data;
                            using (var file = (Stream)entry.Value)
                            using (var copy = new MemoryStream())
                            {
                                file.CopyTo(copy);
                                data = copy.ToArray();
                            }
                            // GDI+ reads the font from this memory for as long as it's used: it's never freed.
                            IntPtr memory = Marshal.AllocCoTaskMem(data.Length);
                            Marshal.Copy(data, 0, memory, data.Length);
                            fonts.AddMemoryFont(memory, data.Length);
                        }
                }
            }
            catch (Exception exception)
            {
                Console.Error.WriteLine("Fonts not loaded: " + exception.Message);
            }
            return fonts;
        }
    }
}
