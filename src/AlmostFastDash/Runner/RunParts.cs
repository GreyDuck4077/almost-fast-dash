using System;
using System.IO;

namespace AlmostFastDash.Runner
{
    /// <summary>
    /// Which halves of the running dashboard process are started: the dashboards (wheel screen, the dashboard on the PC,
    /// the LEDs) and the overlays over the game. The main window's two play buttons write run.parts next to the exe;
    /// the running process reads it once a second and starts or stops each half. Without the file (the dashboard started
    /// with Windows, or from the command line) both run, as they always have.
    /// </summary>
    internal static class RunParts
    {
        internal static readonly string FilePath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "run.parts");

        public static (bool dashboards, bool overlays) Read()
        {
            try
            {
                if (!File.Exists(FilePath)) return (true, true);
                string text = File.ReadAllText(FilePath);
                return (text.Contains("dashboards"), text.Contains("overlays"));
            }
            catch (IOException) { return (true, true); }
            catch (UnauthorizedAccessException) { return (true, true); }
        }

        public static void Write(bool dashboards, bool overlays)
        {
            try { File.WriteAllText(FilePath, (dashboards ? "dashboards\n" : "") + (overlays ? "overlays\n" : "") + (dashboards || overlays ? "" : "none\n")); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        public static void Clear()
        {
            try { if (File.Exists(FilePath)) File.Delete(FilePath); }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }
    }
}
