using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Linq;
using System.Threading;

namespace AlmostFastDash.Overlays
{
    /// <summary>
    /// Starts the launcher's apps and closes again only the ones it started. What it started is kept in
    /// launcher.started next to the exe (process id and start time, so a reused id is never mistaken for it), so the
    /// main window's Launch now and the running dashboard share it.
    /// </summary>
    internal static class AppLauncher
    {
        private static readonly string StartedPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher.started");
        private static readonly object Gate = new object();
        private static int _launching;

        /// <summary>
        /// Starts every app that's on and not already running, one after another with each one's delay, on a thread of
        /// its own so nothing waits for it. Does nothing while a launch is still going.
        /// </summary>
        public static void LaunchAll(IEnumerable<LaunchApp> apps, Action<string> report = null)
        {
            List<LaunchApp> list = (apps ?? Enumerable.Empty<LaunchApp>()).Where(a => a.Enabled && !string.IsNullOrWhiteSpace(a.Path))
                .Select(a => SettingsStore.Clone(a)).ToList();
            if (list.Count == 0 || Interlocked.Exchange(ref _launching, 1) == 1) return;
            new Thread(() =>
            {
                try
                {
                    foreach (LaunchApp app in list)
                    {
                        if (app.DelaySeconds > 0) Thread.Sleep(Math.Min(120, app.DelaySeconds) * 1000);
                        report?.Invoke(Launch(app));
                    }
                }
                finally { Interlocked.Exchange(ref _launching, 0); }
            }) { IsBackground = true, Name = "Launcher" }.Start();
        }

        /// <summary>Starts one app unless it's already running; says what happened.</summary>
        internal static string Launch(LaunchApp app)
        {
            try
            {
                if (!File.Exists(app.Path)) return app.Name + ": not found at " + app.Path;
                if (Process.GetProcessesByName(app.Name).Length > 0) return app.Name + ": already running";
                var start = new ProcessStartInfo(app.Path, app.Arguments ?? "")
                {
                    UseShellExecute = true,
                    WorkingDirectory = Path.GetDirectoryName(app.Path) ?? "",
                    WindowStyle = app.Minimized ? ProcessWindowStyle.Minimized : ProcessWindowStyle.Normal
                };
                using (Process process = Process.Start(start))
                {
                    if (process == null) return app.Name + ": started";
                    Record(process);
                    return app.Name + ": started";
                }
            }
            catch (Exception exception)
            {
                // Most often an app that needs to run as administrator: Windows asks, and a no lands here.
                return app.Name + ": couldn't start (" + exception.Message + ")";
            }
        }

        private static void Record(Process process)
        {
            try
            {
                string line = process.Id.ToString(CultureInfo.InvariantCulture) + " " +
                    process.StartTime.ToUniversalTime().Ticks.ToString(CultureInfo.InvariantCulture);
                lock (Gate) File.AppendAllText(StartedPath, line + "\n");
            }
            catch (InvalidOperationException) { }
            catch (System.ComponentModel.Win32Exception) { }
            catch (IOException) { }
            catch (UnauthorizedAccessException) { }
        }

        /// <summary>
        /// Closes the apps the launcher started that are still running: asked politely first, as closing their window
        /// would, and ended after a few seconds if they're still there. Apps you started yourself are left alone.
        /// </summary>
        public static int CloseStarted()
        {
            List<Process> running = new List<Process>();
            lock (Gate)
            {
                try
                {
                    if (!File.Exists(StartedPath)) return 0;
                    foreach (string line in File.ReadAllLines(StartedPath))
                    {
                        string[] parts = line.Trim().Split(' ');
                        if (parts.Length != 2 || !int.TryParse(parts[0], out int id) || !long.TryParse(parts[1], out long ticks)) continue;
                        try
                        {
                            Process process = Process.GetProcessById(id);
                            if (process.StartTime.ToUniversalTime().Ticks == ticks) running.Add(process);
                            else process.Dispose();
                        }
                        catch (ArgumentException) { }
                        catch (InvalidOperationException) { }
                        catch (System.ComponentModel.Win32Exception) { }
                    }
                    File.Delete(StartedPath);
                }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
            foreach (Process process in running)
                try { process.CloseMainWindow(); } catch (InvalidOperationException) { }
            DateTime until = DateTime.UtcNow.AddSeconds(5);
            foreach (Process process in running)
            {
                try
                {
                    int left = (int)Math.Max(0, (until - DateTime.UtcNow).TotalMilliseconds);
                    if (!process.WaitForExit(left)) process.Kill();
                }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
                finally { process.Dispose(); }
            }
            return running.Count;
        }
    }

    /// <summary>
    /// Closes the programs the user listed when iRacing starts, to free the PC for it, and opens them again after. What
    /// it closed is kept in launcher.closed next to the exe, so they can be reopened even after a restart.
    /// </summary>
    internal static class AppCloser
    {
        private static readonly string ClosedPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "launcher.closed");
        private static readonly object Gate = new object();

        /// <summary>Never closed, whatever the list says: iRacing itself, this app and the parts of Windows.</summary>
        private static readonly HashSet<string> Protected = new HashSet<string>(StringComparer.OrdinalIgnoreCase)
        {
            "iRacingSim64DX11", "iRacingSim64", "iRacingUI", "iRacingService", "iRacingService64", "iRacingLauncher",
            "AlmostFastDash", "explorer", "dwm", "csrss", "winlogon", "wininit", "lsass", "services", "svchost", "smss",
            "System", "Idle", "sihost", "ctfmon", "fontdrvhost", "conhost", "taskhostw", "RuntimeBroker", "audiodg"
        };

        internal static bool IsProtected(string name) => string.IsNullOrWhiteSpace(name) || Protected.Contains(name.Trim());

        /// <summary>
        /// Closes every running copy of each program that's on: asked to close first, as closing its window would, then
        /// ended if it's still there after a few seconds (at once for Force). Returns what it closed.
        /// </summary>
        public static List<string> CloseListed(IEnumerable<CloseApp> apps)
        {
            var closed = new List<string>();
            var waiting = new List<Process>();
            foreach (CloseApp app in (apps ?? Enumerable.Empty<CloseApp>()).Where(a => a.Enabled))
            {
                string name = app.Name;
                if (IsProtected(name)) continue;
                foreach (Process process in Process.GetProcessesByName(name))
                {
                    string path = ImagePath(process);
                    // Picked with Browse: only that program, not another one with the same file name.
                    if (System.IO.Path.IsPathRooted(app.Path) && path != null &&
                        !string.Equals(path, app.Path, StringComparison.OrdinalIgnoreCase))
                    {
                        process.Dispose();
                        continue;
                    }
                    try
                    {
                        if (path != null) Remember(path);
                        if (app.Force || !process.CloseMainWindow()) process.Kill();
                        else waiting.Add(process);
                        if (!closed.Contains(name)) closed.Add(name);
                    }
                    catch (InvalidOperationException) { }
                    catch (System.ComponentModel.Win32Exception) { }
                    finally { if (!waiting.Contains(process)) process.Dispose(); }
                }
            }
            DateTime until = DateTime.UtcNow.AddSeconds(5);
            foreach (Process process in waiting)
            {
                try
                {
                    int left = (int)Math.Max(0, (until - DateTime.UtcNow).TotalMilliseconds);
                    if (!process.WaitForExit(left)) process.Kill();
                }
                catch (InvalidOperationException) { }
                catch (System.ComponentModel.Win32Exception) { }
                finally { process.Dispose(); }
            }
            return closed;
        }

        /// <summary>Opens again the programs closed for iRacing (each once, minimized if it was a tray app it can't tell).</summary>
        public static int ReopenClosed()
        {
            string[] paths;
            lock (Gate)
            {
                try
                {
                    if (!File.Exists(ClosedPath)) return 0;
                    paths = File.ReadAllLines(ClosedPath).Select(l => l.Trim()).Where(l => l.Length > 0)
                        .Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
                    File.Delete(ClosedPath);
                }
                catch (IOException) { return 0; }
                catch (UnauthorizedAccessException) { return 0; }
            }
            int opened = 0;
            foreach (string path in paths)
            {
                if (!File.Exists(path) || Process.GetProcessesByName(System.IO.Path.GetFileNameWithoutExtension(path)).Length > 0) continue;
                try
                {
                    using (Process.Start(new ProcessStartInfo(path) { UseShellExecute = true,
                        WorkingDirectory = System.IO.Path.GetDirectoryName(path) ?? "" }))
                        opened++;
                }
                catch (Exception) { }
            }
            return opened;
        }

        private static void Remember(string path)
        {
            lock (Gate)
                try { File.AppendAllText(ClosedPath, path + "\n"); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
        }

        /// <summary>A process's program file, 32 or 64-bit alike (MainModule can't see 64-bit ones from this 32-bit app).</summary>
        internal static string ImagePath(Process process)
        {
            IntPtr handle = IntPtr.Zero;
            try
            {
                handle = OpenProcess(QueryLimitedInformation, false, process.Id);
                if (handle == IntPtr.Zero) return null;
                var text = new System.Text.StringBuilder(1024);
                int size = text.Capacity;
                return QueryFullProcessImageName(handle, 0, text, ref size) ? text.ToString() : null;
            }
            catch (InvalidOperationException) { return null; }
            finally { if (handle != IntPtr.Zero) CloseHandle(handle); }
        }

        private const uint QueryLimitedInformation = 0x1000;
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true)]
        private static extern IntPtr OpenProcess(uint access, bool inherit, int id);
        [System.Runtime.InteropServices.DllImport("kernel32.dll", SetLastError = true, CharSet = System.Runtime.InteropServices.CharSet.Unicode)]
        private static extern bool QueryFullProcessImageName(IntPtr process, int flags, System.Text.StringBuilder name, ref int size);
        [System.Runtime.InteropServices.DllImport("kernel32.dll")]
        private static extern bool CloseHandle(IntPtr handle);
    }

    /// <summary>
    /// The launcher inside the running dashboard: starts the apps when iRacing starts, and closes the ones it started
    /// once iRacing has been gone for a while (not just between sessions).
    /// </summary>
    internal sealed class LauncherPart
    {
        private const int ClosedSeconds = 20;
        private bool _connected;
        private DateTime _goneSinceUtc = DateTime.MaxValue;

        public void Update(TelemetrySnapshot snapshot, GeneralSettings general)
        {
            bool connected = snapshot != null && snapshot.Connected && !snapshot.IsPreview;
            if (connected && !_connected)
            {
                _goneSinceUtc = DateTime.MaxValue;
                Console.WriteLine("iRacing started.");
                Startup.IRacingStarted(general, Console.WriteLine);
            }
            if (!connected && _connected) _goneSinceUtc = DateTime.UtcNow;
            _connected = connected;
            if (!connected && DateTime.UtcNow - _goneSinceUtc > TimeSpan.FromSeconds(ClosedSeconds))
            {
                _goneSinceUtc = DateTime.MaxValue;
                Console.WriteLine("iRacing closed.");
                Startup.IRacingClosed(general, Console.WriteLine);
            }
        }
    }

    /// <summary>What Startup does when iRacing starts and after it closes; also the Startup page's Run now and Undo.</summary>
    internal static class Startup
    {
        /// <summary>Closes the listed programs, then starts the launcher's apps; off the caller's thread.</summary>
        public static void IRacingStarted(GeneralSettings general, Action<string> report, bool byHand = false)
        {
            List<CloseApp> close = (general.CloseOnStart ?? new List<CloseApp>()).Select(SettingsStore.Clone).ToList();
            bool launch = byHand || general.LaunchWithIRacing;
            List<LaunchApp> apps = general.LauncherApps;
            new Thread(() =>
            {
                List<string> closed = AppCloser.CloseListed(close);
                if (closed.Count > 0) report?.Invoke("Closed " + string.Join(", ", closed) + ".");
                if (launch) AppLauncher.LaunchAll(apps, report);
            }) { IsBackground = true, Name = "Startup" }.Start();
        }

        /// <summary>Closes the apps the launcher started and opens again the programs closed for iRacing; off the caller's thread.</summary>
        public static void IRacingClosed(GeneralSettings general, Action<string> report, bool byHand = false)
        {
            bool closeStarted = byHand || general.CloseWithIRacing, reopen = byHand || general.ReopenClosedApps;
            new Thread(() =>
            {
                if (closeStarted)
                {
                    int closed = AppLauncher.CloseStarted();
                    if (closed > 0) report?.Invoke("Closed " + closed + " apps the launcher started.");
                }
                if (reopen)
                {
                    int opened = AppCloser.ReopenClosed();
                    if (opened > 0) report?.Invoke("Opened " + opened + " apps again.");
                }
            }) { IsBackground = true, Name = "Startup undo" }.Start();
        }
    }
}
