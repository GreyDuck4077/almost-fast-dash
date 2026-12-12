using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AlmostFastDash.UI
{
    /// <summary>
    /// Settings › Parts of the app: the wheel screen, the LED lights and the standings tower can each be turned off. A
    /// part that's off is never started by the dashboard (DashboardRunner follows the switch within a second), this
    /// window stops looking for its hardware, and its controls are hidden.
    /// </summary>
    public partial class MainWindow
    {
        private DispatcherTimer _placingTower;

        private void LoadParts()
        {
            GeneralSettings general = _settings.General;
            WheelScreenToggle.IsChecked = general.WheelScreenEnabled;
            LightsToggle.IsChecked = general.LightsEnabled;
            TowerToggle.IsChecked = general.StandingsTowerEnabled;
            int rows = general.TowerRows;
            TowerRows10.IsChecked = rows <= 12;
            TowerRows15.IsChecked = rows > 12 && rows <= 17;
            TowerRows25.IsChecked = rows > 22;
            TowerRows20.IsChecked = rows > 17 && rows <= 22;
            TowerLeader.IsChecked = general.TowerGap == "Leader";
            TowerInterval.IsChecked = TowerLeader.IsChecked != true;
            TowerClassToggle.IsChecked = general.TowerClassOnly;
            ApplyParts();
        }

        private void Parts_Click(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            _settings.General.WheelScreenEnabled = WheelScreenToggle.IsChecked == true;
            _settings.General.LightsEnabled = LightsToggle.IsChecked == true;
            _settings.General.StandingsTowerEnabled = TowerToggle.IsChecked == true;
            if (!_settings.General.LightsEnabled) ReleaseDevices();
            if (!_settings.General.StandingsTowerEnabled) StopPlacingTower();
            ApplyParts();
            Save();
        }

        private void TowerOptions_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            foreach (RadioButton rows in new[] { TowerRows10, TowerRows15, TowerRows20, TowerRows25 })
                if (rows.IsChecked == true) _settings.General.TowerRows = int.Parse((string)rows.Tag);
            _settings.General.TowerGap = TowerLeader.IsChecked == true ? "Leader" : "Interval";
            _settings.General.TowerClassOnly = TowerClassToggle.IsChecked == true;
            Save();
        }

        /// <summary>Shows only the controls of the parts that are on.</summary>
        private void ApplyParts()
        {
            GeneralSettings general = _settings.General;
            Visibility wheel = general.WheelScreenEnabled ? Visibility.Visible : Visibility.Collapsed,
                lights = general.LightsEnabled ? Visibility.Visible : Visibility.Collapsed;
            WheelScreenCard.Visibility = wheel;
            ShowWheel.Visibility = wheel;
            LedDevicesCard.Visibility = lights;
            LightsCard.Visibility = lights;
            LedStripsHost.Visibility = lights;
            MirrorLeds.Visibility = general.WheelScreenEnabled || general.LightsEnabled ? Visibility.Visible : Visibility.Collapsed;
            MirrorNote.Visibility = MirrorLeds.Visibility;
            TowerOptions.Visibility = general.StandingsTowerEnabled ? Visibility.Visible : Visibility.Collapsed;
            // Back on: look for the screen straight away rather than trust a stale answer.
            _screenCheckedAt = DateTime.MinValue;
        }

        /// <summary>
        /// Unlocks the standings tower over the game to be moved and resized (with made-up standings if iRacing isn't
        /// running), until Done or this window closes.
        /// </summary>
        private void PlaceTower_Click(object sender, RoutedEventArgs e)
        {
            if (_placingTower != null)
            {
                StopPlacingTower();
                return;
            }
            if (!IsDashboardRunning())
            {
                PlaceTowerNote.Text = "Start the dashboard first: it runs the tower.";
                ShowSaved("Start the dashboard first.");
                return;
            }
            OverlayUnlock.Write(OverlayUnlock.Tower);
            _placingTower = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _placingTower.Tick += (s, a) => OverlayUnlock.Write(OverlayUnlock.Tower);
            _placingTower.Start();
            PlaceTowerButton.Content = "Done";
            PlaceTowerNote.Text = "Drag it to move it, or its corner to resize it, then click Done.";
        }

        private void StopPlacingTower()
        {
            if (_placingTower == null) return;
            _placingTower.Stop();
            _placingTower = null;
            OverlayUnlock.Clear();
            PlaceTowerButton.Content = "Move";
            PlaceTowerNote.Text = "Move and resize it over the game while the dashboard runs.";
        }
    }
}
