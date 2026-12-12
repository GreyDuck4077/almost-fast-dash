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
                if (general.LaunchWithIRacing)
                {
                    Console.WriteLine("iRacing started: launching apps.");
                    AppLauncher.LaunchAll(general.LauncherApps, Console.WriteLine);
                }
            }
            if (!connected && _connected) _goneSinceUtc = DateTime.UtcNow;
            _connected = connected;
            if (!connected && DateTime.UtcNow - _goneSinceUtc > TimeSpan.FromSeconds(ClosedSeconds))
            {
                _goneSinceUtc = DateTime.MaxValue;
                if (general.CloseWithIRacing)
                {
                    int closed = 0;
                    // Closing waits for the apps; off the dashboard's own thread.
                    new Thread(() => { closed = AppLauncher.CloseStarted(); if (closed > 0) Console.WriteLine("iRacing closed: closed " + closed + " apps."); })
                        { IsBackground = true, Name = "Launcher close" }.Start();
                }
            }
        }
    }
}
