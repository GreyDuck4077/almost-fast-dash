using System;
using System.Windows;

namespace AlmostFastDash.UI
{
    /// <summary>
    /// The parts of the app that can be turned off: the wheel screen and the LED devices (switches on their Devices cards)
    /// and each overlay. A part that's off is never started by the dashboard (DashboardRunner follows the switch within a second), this
    /// window stops looking for its hardware, and its controls are hidden.
    /// </summary>
    public partial class MainWindow
    {
        private void LoadParts()
        {
            GeneralSettings general = _settings.General;
            WheelScreenToggle.IsChecked = general.WheelScreenEnabled;
            LightsToggle.IsChecked = general.LightsEnabled;
            TowerToggle.IsChecked = general.StandingsTowerEnabled;
            LoadTower();
            LoadOverlayPanels();
            ApplyParts();
        }

        private void Parts_Click(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            _settings.General.WheelScreenEnabled = WheelScreenToggle.IsChecked == true;
            _settings.General.LightsEnabled = LightsToggle.IsChecked == true;
            if (TowerToggle.IsChecked == true && !_settings.General.StandingsTowerEnabled) SetCardOpen("Tower", true);
            _settings.General.StandingsTowerEnabled = TowerToggle.IsChecked == true;
            if (!_settings.General.LightsEnabled) ReleaseDevices();
            if (!_settings.General.StandingsTowerEnabled) StopPlacingTower();
            ApplyParts();
            Save();
        }

        /// <summary>Shows only the controls of the parts that are on.</summary>
        private void ApplyParts()
        {
            GeneralSettings general = _settings.General;
            Visibility wheel = general.WheelScreenEnabled ? Visibility.Visible : Visibility.Collapsed,
                lights = general.LightsEnabled ? Visibility.Visible : Visibility.Collapsed;
            // The cards stay, with their switch; what's inside folds away.
            WheelScreenBody.Visibility = wheel;
            WheelScreenHeader.Margin = new Thickness(0, 0, 0, general.WheelScreenEnabled ? 18 : 0);
            WheelScreenCaption.Text = general.WheelScreenEnabled
                ? "Only one program can drive it at a time, so close other dashboard software."
                : "Off: the app never looks for a wheel screen over USB.";
            ShowWheel.Visibility = wheel;
            LedDevicesBody.Visibility = lights;
            LedDevicesHeader.Margin = new Thickness(0, 0, 0, general.LightsEnabled ? 18 : 0);
            AddDeviceButton.Visibility = lights;
            LedDevicesCaption.Text = general.LightsEnabled
                ? "Wheel LEDs, light bars, Arduino boards, Adalight strips and WLED."
                : "Off: no LED loop and no device connections, and the light designer is hidden.";
            LightsCard.Visibility = lights;
            LedStripsHost.Visibility = lights;
            MirrorLeds.Visibility = general.WheelScreenEnabled || general.LightsEnabled ? Visibility.Visible : Visibility.Collapsed;
            MirrorNote.Visibility = MirrorLeds.Visibility;
            ShowCard(TowerExpand, TowerOptions, "Tower", general.StandingsTowerEnabled);
            // Back on: look for the screen straight away rather than trust a stale answer.
            _screenCheckedAt = DateTime.MinValue;
        }
    }
}
