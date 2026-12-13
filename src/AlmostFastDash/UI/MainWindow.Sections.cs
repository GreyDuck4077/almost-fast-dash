using System.Windows;

namespace AlmostFastDash.UI
{
    /// <summary>
    /// The master switches at the top of the Dashboards, Overlays and Startup pages. A section that's off is never run
    /// by the dashboard (DashboardRunner follows the switch within a second); its page stays, dimmed, to set it up.
    /// </summary>
    public partial class MainWindow
    {
        private void LoadSections()
        {
            DashboardsToggle.IsChecked = _settings.General.DashboardsEnabled;
            OverlaysToggle.IsChecked = _settings.General.OverlaysEnabled;
            DemoToggle.IsChecked = _settings.General.OverlayDemo;
            ApplySections();
        }

        private void Sections_Click(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            _settings.General.DashboardsEnabled = DashboardsToggle.IsChecked == true;
            _settings.General.OverlaysEnabled = OverlaysToggle.IsChecked == true;
            if (!_settings.General.OverlaysEnabled)
            {
                StopPlacingTower();
                StopPlacingPanel();
            }
            ApplySections();
            Save();
        }

        /// <summary>
        /// Demo mode on or off. The dashboard runs the overlays, so turning it on starts the dashboard if it isn't running.
        /// </summary>
        private async void Demo_Click(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            GeneralSettings general = _settings.General;
            general.OverlayDemo = DemoToggle.IsChecked == true;
            Save();
            if (!general.OverlayDemo) return;
            bool anyOn = general.StandingsTowerEnabled || general.LapLogEnabled || general.DataBlocksEnabled || general.TickerEnabled;
            if (!general.OverlaysEnabled || !anyOn)
                ShowSaved("Demo mode is on. Turn on Overlays and an overlay below to see it.");
            if (!OverlaysRunning()) await StartPartAsync(dashboards: false);
        }

        /// <summary>Each page's On or Off next to its switch, and its contents dimmed while it's off.</summary>
        private void ApplySections()
        {
            GeneralSettings general = _settings.General;
            DashboardsState.Text = general.DashboardsEnabled ? "On" : "Off";
            DashboardCards.Opacity = general.DashboardsEnabled ? 1 : 0.45;
            OverlaysState.Text = general.OverlaysEnabled ? "On" : "Off";
            OverlaysBody.Opacity = general.OverlaysEnabled ? 1 : 0.45;
            StartupState.Text = general.LauncherEnabled ? "On" : "Off";
            LauncherOptions.Opacity = general.LauncherEnabled ? 1 : 0.45;
        }
    }
}
