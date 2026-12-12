using System.Windows;

namespace AlmostFastDash.UI
{
    /// <summary>
    /// Settings › Parts of the app: the wheel screen and the LED lights can each be turned off. A part that's off is
    /// never started by the dashboard (DashboardRunner follows the switch within a second), this window stops
    /// looking for its hardware, and its controls are hidden.
    /// </summary>
    public partial class MainWindow
    {
        private void LoadParts()
        {
            WheelScreenToggle.IsChecked = _settings.General.WheelScreenEnabled;
            LightsToggle.IsChecked = _settings.General.LightsEnabled;
            ApplyParts();
        }

        private void Parts_Click(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            _settings.General.WheelScreenEnabled = WheelScreenToggle.IsChecked == true;
            _settings.General.LightsEnabled = LightsToggle.IsChecked == true;
            if (!_settings.General.LightsEnabled) ReleaseDevices();
            ApplyParts();
            Save();
        }

        /// <summary>Shows only the controls of the parts that are on.</summary>
        private void ApplyParts()
        {
            Visibility wheel = _settings.General.WheelScreenEnabled ? Visibility.Visible : Visibility.Collapsed,
                lights = _settings.General.LightsEnabled ? Visibility.Visible : Visibility.Collapsed;
            WheelScreenCard.Visibility = wheel;
            ShowWheel.Visibility = wheel;
            LedDevicesCard.Visibility = lights;
            LightsCard.Visibility = lights;
            LedStripsHost.Visibility = lights;
            MirrorLeds.Visibility = _settings.General.WheelScreenEnabled || _settings.General.LightsEnabled
                ? Visibility.Visible : Visibility.Collapsed;
            MirrorNote.Visibility = MirrorLeds.Visibility;
            // Back on: look for the screen straight away rather than trust a stale answer.
            _screenCheckedAt = System.DateTime.MinValue;
        }
    }
}
