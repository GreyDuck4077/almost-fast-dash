using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AlmostFastDash.UI
{
    /// <summary>
    /// Settings › Launcher: the programs to start with iRacing. The running dashboard starts them when iRacing starts a
    /// session and closes the ones it started after iRacing closes (LauncherPart); Launch now and Close them do the
    /// same from here.
    /// </summary>
    public partial class MainWindow
    {
        private void LoadLauncher()
        {
            GeneralSettings general = _settings.General;
            if (general.LauncherApps == null) general.LauncherApps = new List<LaunchApp>();
            LauncherToggle.IsChecked = general.LauncherEnabled;
            LaunchWithToggle.IsChecked = general.LaunchWithIRacing;
            CloseWithToggle.IsChecked = general.CloseWithIRacing;
            ShowLauncherApps();
        }

        private void ShowLauncherApps()
        {
            GeneralSettings general = _settings.General;
            LauncherList.ItemsSource = null;
            LauncherList.ItemsSource = general.LauncherApps;
            LauncherEmpty.Visibility = general.LauncherApps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            LauncherOptions.Visibility = general.LauncherEnabled ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Launcher_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            GeneralSettings general = _settings.General;
            general.LauncherEnabled = LauncherToggle.IsChecked == true;
            general.LaunchWithIRacing = LaunchWithToggle.IsChecked == true;
            general.CloseWithIRacing = CloseWithToggle.IsChecked == true;
            LauncherOptions.Visibility = general.LauncherEnabled ? Visibility.Visible : Visibility.Collapsed;
            Save();
        }

        /// <summary>A switch, the wait or Minimized changed on an app (the binding has already set it).</summary>
        private void LauncherApp_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            foreach (LaunchApp app in _settings.General.LauncherApps)
                app.DelaySeconds = System.Math.Max(0, System.Math.Min(120, app.DelaySeconds));
            Save();
        }

        private void LauncherAdd_Click(object sender, RoutedEventArgs e)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog
            {
                Title = "Add an app to start with iRacing",
                Filter = "Programs (*.exe)|*.exe",
                Multiselect = true
            };
            if (dialog.ShowDialog(this) != true) return;
            List<LaunchApp> apps = _settings.General.LauncherApps;
            foreach (string path in dialog.FileNames)
                if (!apps.Any(a => string.Equals(a.Path, path, System.StringComparison.OrdinalIgnoreCase)))
                    apps.Add(new LaunchApp { Path = path });
            ShowLauncherApps();
            Save();
        }

        private void LauncherRemove_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is LaunchApp app)
            {
                _settings.General.LauncherApps.Remove(app);
                ShowLauncherApps();
                Save();
            }
        }

        private void LauncherLaunch_Click(object sender, RoutedEventArgs e)
        {
            if (!_settings.General.LauncherApps.Any(a => a.Enabled))
            {
                ShowSaved("Add an app first.");
                return;
            }
            AppLauncher.LaunchAll(_settings.General.LauncherApps,
                message => Dispatcher.BeginInvoke(new System.Action(() => ShowSaved(message))));
        }

        private void LauncherClose_Click(object sender, RoutedEventArgs e)
        {
            System.Threading.Tasks.Task.Run(() =>
            {
                int closed = AppLauncher.CloseStarted();
                Dispatcher.BeginInvoke(new System.Action(() =>
                    ShowSaved(closed == 0 ? "None of the launcher's apps are running." : "Closed " + closed + " apps.")));
            });
        }
    }
}
