using System;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Reflection;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;

namespace AlmostFastDash.UI
{
    public partial class MainWindow : Window
    {
        // ------------------------------------------------------------------
        // Dashboard process control
        // ------------------------------------------------------------------

        private async void StartDashboard_Click(object sender, RoutedEventArgs e) => await StartDashboardAsync();

        /// <summary>
        /// Starts the dashboards (restarting them if they're running) and updates the header. The overlays, if they're
        /// running, carry on: both run in the one dashboard process, which follows run.parts.
        /// </summary>
        private async Task StartDashboardAsync() => await StartPartAsync(dashboards: true);

        private async void StartOverlays_Click(object sender, RoutedEventArgs e) => await StartPartAsync(dashboards: false);

        /// <summary>
        /// Starts one half: in the running process when there is one (it picks it up within a second), or by starting
        /// the process for just that half. Pressed again while it runs, it restarts the process, keeping both halves as
        /// they were.
        /// </summary>
        private async Task StartPartAsync(bool dashboards)
        {
            FlushSave();
            _dashboardOperationInProgress = true;
            StartButton.IsEnabled = false;
            OverlaysStartButton.IsEnabled = false;
            bool wasRunning = IsDashboardRunning();
            (bool runDashboards, bool runOverlays) = RunParts.Read();
            bool already = wasRunning && (dashboards ? runDashboards : runOverlays);
            if (dashboards) ReleaseDevices();
            bool running;
            if (wasRunning && !already)
            {
                PartStatus(dashboards, "Starting…", "Brush.Warning");
                RunParts.Write(runDashboards || dashboards, runOverlays || !dashboards);
                await Task.Delay(1200);
                running = IsDashboardRunning();
            }
            else
            {
                if (wasRunning)
                {
                    PartStatus(dashboards, "Restarting…", "Brush.Warning");
                    Launch("--stop");
                    await WaitForDashboardState(false, 10000);
                }
                else PartStatus(dashboards, "Starting…", "Brush.Warning");
                RunParts.Write(wasRunning ? runDashboards : dashboards, wasRunning ? runOverlays : !dashboards);
                Launch("--run");
                running = await WaitForDashboardState(true, 10000);
            }
            _dashboardOperationInProgress = false;
            StartButton.IsEnabled = true;
            OverlaysStartButton.IsEnabled = true;
            RefreshDashboardStatus();
            if (!running) PartStatus(dashboards, "Couldn't start", "Brush.Danger");
        }

        private async void StopDashboard_Click(object sender, RoutedEventArgs e) => await StopPartAsync(dashboards: true);

        private async void StopOverlays_Click(object sender, RoutedEventArgs e) => await StopPartAsync(dashboards: false);

        /// <summary>Stops the dashboards and the overlays (the whole process); true once it has stopped.</summary>
        private async Task<bool> StopDashboardAsync()
        {
            _dashboardOperationInProgress = true;
            SetStatus("Stopping…", "Brush.Warning");
            Launch("--stop");
            bool stopped = await WaitForDashboardState(false, 10000);
            _dashboardOperationInProgress = false;
            if (stopped) RefreshDashboardStatus(); else SetStatus("Didn't stop", "Brush.Danger");
            return stopped;
        }

        /// <summary>Stops one half; with the other not running either, the whole process stops.</summary>
        private async Task StopPartAsync(bool dashboards)
        {
            (bool runDashboards, bool runOverlays) = RunParts.Read();
            bool otherRuns = IsDashboardRunning() && (dashboards ? runOverlays : runDashboards);
            if (!otherRuns)
            {
                if (dashboards) await StopDashboardAsync();
                else
                {
                    _dashboardOperationInProgress = true;
                    PartStatus(false, "Stopping…", "Brush.Warning");
                    Launch("--stop");
                    await WaitForDashboardState(false, 10000);
                    _dashboardOperationInProgress = false;
                    RefreshDashboardStatus();
                }
                return;
            }
            _dashboardOperationInProgress = true;
            PartStatus(dashboards, "Stopping…", "Brush.Warning");
            RunParts.Write(!dashboards && runDashboards, dashboards && runOverlays);
            if (!dashboards)
            {
                StopPlacingTower();
                StopPlacingPanel();
            }
            await Task.Delay(1200);
            _dashboardOperationInProgress = false;
            RefreshDashboardStatus();
        }

        private void PartStatus(bool dashboards, string text, string brushKey)
        {
            if (dashboards) SetStatus(text, brushKey);
            else
            {
                OverlaysStatusText.Text = text;
                OverlaysDot.Fill = (Brush)FindResource(brushKey);
            }
        }

        /// <summary>Whether the overlays are running now: the dashboard process, with its overlay half on.</summary>
        private static bool OverlaysRunning() => IsDashboardRunning() && RunParts.Read().overlays;

        /// <summary>Whether the dashboards are running now: the dashboard process, with its dashboard half on.</summary>
        private static bool DashboardsRunning() => IsDashboardRunning() && RunParts.Read().dashboards;

        /// <summary>The Overlays control in the header: running or stopped, and how many overlays are on.</summary>
        private void RefreshOverlaysStatus(bool processRunning)
        {
            GeneralSettings general = _settings.General;
            int on = (general.StandingsTowerEnabled ? 1 : 0) + (general.LapLogEnabled ? 1 : 0) + (general.DataBlocksEnabled ? 1 : 0) +
                (general.TickerEnabled ? 1 : 0);
            bool running = processRunning && RunParts.Read().overlays;
            if (!general.OverlaysEnabled)
            {
                PartStatus(false, "Turned off", "Brush.TextTertiary");
                OverlaysCountText.Text = "";
                OverlaysPill.ToolTip = "Overlays are turned off on the Overlays page.";
            }
            else if (running)
            {
                PartStatus(false, general.OverlayDemo ? "Running, demo" : "Running", "Brush.Success");
                OverlaysCountText.Text = " · " + on + " on";
                OverlaysPill.ToolTip = null;
            }
            else
            {
                PartStatus(false, "Stopped", "Brush.TextTertiary");
                OverlaysCountText.Text = " · " + on + " on";
                OverlaysPill.ToolTip = on == 0 ? "No overlay is turned on yet: turn them on on the Overlays page." : null;
            }
            SetRunButton(OverlaysStartButton, OverlaysStartIcon, !running, running ? "Restart the overlays" : "Start the overlays");
            OverlaysStopButton.IsEnabled = running;
            OverlaysStartButton.IsEnabled = general.OverlaysEnabled && !_dashboardOperationInProgress;
        }

        private static Process Launch(string arguments) => Process.Start(new ProcessStartInfo
        {
            FileName = Assembly.GetEntryAssembly().Location,
            Arguments = arguments,
            WorkingDirectory = AppDomain.CurrentDomain.BaseDirectory,
            UseShellExecute = true
        });

        private async Task<bool> WaitForDashboardState(bool expectedRunning, int timeoutMilliseconds)
        {
            int waited = 0;
            while (waited < timeoutMilliseconds)
            {
                if (IsDashboardRunning() == expectedRunning) return true;
                await Task.Delay(200);
                waited += 200;
            }
            return IsDashboardRunning() == expectedRunning;
        }

        private static bool IsDashboardRunning()
        {
            try
            {
                if (!File.Exists(DashboardRunner.DashboardStatusPath)) return false;
                if (!int.TryParse(File.ReadAllText(DashboardRunner.DashboardStatusPath).Trim(), out int pid)) return false;
                Process process = Process.GetProcessById(pid);
                // The exe was called AlmostFastOverlays before the rename; either is ours.
                return !process.HasExited && (string.Equals(process.ProcessName, "AlmostFastDash", StringComparison.OrdinalIgnoreCase) ||
                    string.Equals(process.ProcessName, "AlmostFastOverlays", StringComparison.OrdinalIgnoreCase));
            }
            catch { return false; }
        }

        private void RefreshDashboardStatus()
        {
            _dashboardRunning = IsDashboardRunning();
            RefreshOverlaysStatus(_dashboardRunning);
            // The process can be running for the overlays alone: then the dashboards are stopped.
            if (!_dashboardRunning || !RunParts.Read().dashboards)
            {
                SetStopped("Stopped");
                return;
            }
            SetStatus("Running", "Brush.Success");
            SetRunButton(StartButton, StartIcon, false, "Restart the dashboards");
            StopButton.IsEnabled = true;
            EndWelcome();
            string active = null, discipline = null;
            try
            {
                string[] lines = File.ReadAllLines(DashboardRunner.ActiveDashboardPath);
                active = lines.Length > 0 ? lines[0].Trim() : null;
                discipline = lines.Length > 1 ? lines[1].Trim() : null;
            }
            catch { }
            DashboardSettings shown = _settings.Dashboards.FirstOrDefault(d => d.Id == active);
            ActiveText.Text = shown == null ? "" : " · " + shown.Name;
            StatusPill.ToolTip = shown == null ? null
                : "Showing " + shown.Name + (string.IsNullOrEmpty(discipline) ? "" : " for a " + discipline.ToLowerInvariant() + " track");
            // Hidden by Show when at this point in iRacing (the running dashboard notes it in dashboard.hidden).
            string hidden = null;
            try { if (File.Exists(DashboardRunner.HiddenPath)) hidden = File.ReadAllText(DashboardRunner.HiddenPath).Trim(); }
            catch { }
            if (!string.IsNullOrEmpty(hidden) && Enum.TryParse(hidden, out CarState at))
            {
                SetStatus("Hidden", "Brush.TextTertiary");
                ActiveText.Text = " · " + AtPoint(at);
                StatusPill.ToolTip = "Running, hidden while " + AtPoint(at) + " (see Show when).";
            }
        }

        private void SetStopped(string text)
        {
            SetStatus(text, "Brush.TextTertiary");
            SetRunButton(StartButton, StartIcon, true, "Start the dashboards");
            StopButton.IsEnabled = false;
            ActiveText.Text = " · " + _settings.GetDefaultDashboard().Name;
            StatusPill.ToolTip = "Starts with " + _settings.GetDefaultDashboard().Name + ", the default dashboard";
        }

        private void SetStatus(string text, string brushKey)
        {
            StatusText.Text = text;
            StatusDot.Fill = (Brush)FindResource(brushKey);
        }

        /// <summary>
        /// The run controls in the header share one look: a filled play button when
        /// something is stopped, and a quiet secondary button (restart or stop) while it runs.
        /// </summary>
        private void SetRunButton(Button button, TextBlock icon, bool start, string tip, string runningGlyph = "\uE72C")
        {
            button.Style = (Style)FindResource(start ? "Btn.RunPrimary" : "Btn.RunIcon");
            icon.Text = start ? "\uE768" : runningGlyph;
            icon.Foreground = start ? (Brush)FindResource("Brush.OnAccent") : (Brush)FindResource("Brush.Text");
            button.ToolTip = tip;
        }
    }
}
