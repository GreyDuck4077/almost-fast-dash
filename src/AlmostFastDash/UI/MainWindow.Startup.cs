using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace AlmostFastDash.UI
{
    /// <summary>
    /// The Startup page: programs to close when iRacing starts (and open again after), and apps to open with it (and close
    /// after). The running dashboard does both when iRacing starts and closes (LauncherPart); Run now and Put back do
    /// the same from here.
    /// </summary>
    public partial class MainWindow
    {
        private void LoadLauncher()
        {
            GeneralSettings general = _settings.General;
            if (general.LauncherApps == null) general.LauncherApps = new List<LaunchApp>();
            if (general.CloseOnStart == null) general.CloseOnStart = new List<CloseApp>();
            LauncherToggle.IsChecked = general.LauncherEnabled;
            LaunchWithToggle.IsChecked = general.LaunchWithIRacing;
            CloseWithToggle.IsChecked = general.CloseWithIRacing;
            ReopenToggle.IsChecked = general.ReopenClosedApps;
            ShowLauncherApps();
        }

        private void ShowLauncherApps()
        {
            GeneralSettings general = _settings.General;
            LauncherList.ItemsSource = null;
            LauncherList.ItemsSource = general.LauncherApps;
            LauncherEmpty.Visibility = general.LauncherApps.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
            CloseList.ItemsSource = null;
            CloseList.ItemsSource = general.CloseOnStart;
            CloseEmpty.Visibility = general.CloseOnStart.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        }

        private void Launcher_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            GeneralSettings general = _settings.General;
            general.LauncherEnabled = LauncherToggle.IsChecked == true;
            general.LaunchWithIRacing = LaunchWithToggle.IsChecked == true;
            general.CloseWithIRacing = CloseWithToggle.IsChecked == true;
            general.ReopenClosedApps = ReopenToggle.IsChecked == true;
            ApplySections();
            Save();
        }

        /// <summary>A switch, the wait or Minimized changed on an app (the binding has already set it).</summary>
        private void LauncherApp_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            foreach (LaunchApp app in _settings.General.LauncherApps)
                app.DelaySeconds = Math.Max(0, Math.Min(120, app.DelaySeconds));
            Save();
        }

        private void CloseApp_Changed(object sender, RoutedEventArgs e)
        {
            if (!_loading) Save();
        }

        private void LauncherAdd_Click(object sender, RoutedEventArgs e)
        {
            string[] files = PickPrograms("Add an app to open with iRacing");
            if (files == null) return;
            List<LaunchApp> apps = _settings.General.LauncherApps;
            foreach (string path in files)
                if (!apps.Any(a => string.Equals(a.Path, path, StringComparison.OrdinalIgnoreCase)))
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

        private void CloseAdd_Click(object sender, RoutedEventArgs e)
        {
            string[] files = PickPrograms("Add a program to close when iRacing starts");
            if (files == null) return;
            foreach (string path in files) AddClose(path);
        }

        private void CloseRemove_Click(object sender, RoutedEventArgs e)
        {
            if ((sender as Button)?.Tag is CloseApp app)
            {
                _settings.General.CloseOnStart.Remove(app);
                ShowLauncherApps();
                Save();
            }
        }

        private void AddClose(string path)
        {
            string name = System.IO.Path.GetFileNameWithoutExtension(path);
            if (AppCloser.IsProtected(name))
            {
                ShowSaved(name + " is part of Windows or iRacing, so it's never closed.");
                return;
            }
            List<CloseApp> list = _settings.General.CloseOnStart;
            if (list.Any(a => string.Equals(a.Name, name, StringComparison.OrdinalIgnoreCase))) return;
            list.Add(new CloseApp { Path = path });
            ShowLauncherApps();
            Save();
        }

        /// <summary>Lists the programs with a window open now, to pick one to close when iRacing starts.</summary>
        private void CloseAddRunning_Click(object sender, RoutedEventArgs e)
        {
            if (RunningPicker.Visibility == Visibility.Visible)
            {
                RunningPicker.Visibility = Visibility.Collapsed;
                return;
            }
            RunningList.Children.Clear();
            int self = Process.GetCurrentProcess().Id;
            var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (Process process in Process.GetProcesses().OrderBy(p => p.ProcessName))
                using (process)
                {
                    try
                    {
                        if (process.Id == self || process.MainWindowHandle == IntPtr.Zero || AppCloser.IsProtected(process.ProcessName) ||
                            !seen.Add(process.ProcessName))
                            continue;
                        string path = AppCloser.ImagePath(process) ?? process.ProcessName + ".exe";
                        var pick = new Button { Style = (Style)FindResource("Btn.Ghost"), Content = process.ProcessName, Margin = new Thickness(0, 0, 6, 6),
                            ToolTip = path };
                        pick.Click += (s, a) =>
                        {
                            AddClose(path);
                            RunningList.Children.Remove(pick);
                        };
                        RunningList.Children.Add(pick);
                    }
                    catch (InvalidOperationException) { }
                }
            RunningPicker.Visibility = Visibility.Visible;
        }

        private string[] PickPrograms(string title)
        {
            var dialog = new Microsoft.Win32.OpenFileDialog { Title = title, Filter = "Programs (*.exe)|*.exe", Multiselect = true };
            return dialog.ShowDialog(this) == true ? dialog.FileNames : null;
        }

        private void LauncherLaunch_Click(object sender, RoutedEventArgs e)
        {
            Startup.IRacingStarted(_settings.General, Report, true);
            ShowSaved("Running startup…");
        }

        private void LauncherClose_Click(object sender, RoutedEventArgs e)
        {
            Startup.IRacingClosed(_settings.General, Report, true);
            ShowSaved("Putting things back…");
        }

        private void Report(string message) => Dispatcher.BeginInvoke(new Action(() => ShowSaved(message)));
    }
}
