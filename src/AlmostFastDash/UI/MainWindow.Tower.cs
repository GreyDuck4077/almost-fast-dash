using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AlmostFastDash.UI
{
    /// <summary>
    /// The standings tower's options on the Overlays page: lines, other classes, names, gaps, background, and its
    /// columns, each on or off and moved up or down. The running tower follows them within a second.
    /// </summary>
    public partial class MainWindow
    {
        private DispatcherTimer _placingTower;

        private void LoadTower()
        {
            GeneralSettings general = _settings.General;
            general.TowerColumns = StandingsColumns.Normalize(general.TowerColumns);
            Pick(TowerLinesChoice, Nearest(general.TowerRows, 15, 20, 25, 30, 35).ToString());
            Pick(TowerLeadersChoice, general.TowerOtherLeaders.ToString());
            TowerOthersToggle.IsChecked = !general.TowerClassOnly;
            Pick(TowerNamesChoice, general.TowerNames ?? "LAST");
            Pick(TowerDecimalsChoice, general.TowerDecimals >= 2 ? "2" : "1");
            TowerSignToggle.IsChecked = general.TowerSign;
            Pick(TowerOpacityChoice, Nearest(general.TowerOpacity, 100, 92, 75, 50, 25).ToString());
            BuildTowerColumns();
        }

        private void TowerOptions_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            GeneralSettings general = _settings.General;
            if (int.TryParse(Picked(TowerLinesChoice), out int lines)) general.TowerRows = lines;
            if (int.TryParse(Picked(TowerLeadersChoice), out int leaders)) general.TowerOtherLeaders = leaders;
            general.TowerClassOnly = TowerOthersToggle.IsChecked != true;
            general.TowerNames = Picked(TowerNamesChoice) ?? "LAST";
            general.TowerDecimals = Picked(TowerDecimalsChoice) == "2" ? 2 : 1;
            general.TowerSign = TowerSignToggle.IsChecked == true;
            if (int.TryParse(Picked(TowerOpacityChoice), out int opacity)) general.TowerOpacity = opacity;
            TowerLeadersChoice.IsEnabled = !general.TowerClassOnly;
            Save();
        }

        /// <summary>The column list: a switch, the column's name and what it shows, and up and down buttons.</summary>
        private void BuildTowerColumns() => BuildOnOffList(TowerColumnsList, _settings.General.TowerColumns, id =>
        {
            StandingsColumn c = StandingsColumns.Find(id);
            return (c.Header, c.Name, c.Description);
        }, ShowColumnsNote);

        /// <summary>How wide the tower is with the columns that are on.</summary>
        private void ShowColumnsNote()
        {
            List<StandingsColumn> on = _settings.General.TowerColumns.Where(c => c.On).Select(c => StandingsColumns.Find(c.Id)).ToList();
            int width = new TowerLayout { Columns = on }.Width;
            TowerColumnsNote.Text = on.Count + " of " + StandingsColumns.All.Count + " columns on, " + width +
                " px wide at its usual size. Each column makes it wider; the arrows set their order, left to right.";
        }

        private static int Nearest(int value, params int[] choices) => choices.OrderBy(c => System.Math.Abs(c - value)).First();

        private static void Pick(Panel choices, string tag)
        {
            foreach (RadioButton option in choices.Children.OfType<RadioButton>())
                option.IsChecked = (string)option.Tag == tag;
        }

        private static string Picked(Panel choices) =>
            choices.Children.OfType<RadioButton>().FirstOrDefault(o => o.IsChecked == true)?.Tag as string;

        /// <summary>
        /// Unlocks the standings tower over the game to be moved and resized (with made-up standings if iRacing isn't
        /// running), until Done or this window closes.
        /// </summary>
        private void PlaceTower_Click(object sender, RoutedEventArgs e)
        {
            StopPlacingPanel();
            if (_placingTower != null)
            {
                StopPlacingTower();
                return;
            }
            if (!OverlaysRunning())
            {
                PlaceTowerNote.Text = "Start the overlays first, with the play button next to Overlays at the top.";
                ShowSaved("Start the overlays first.");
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
            PlaceTowerNote.Text = "Move and resize it over the game while the overlays run.";
        }
    }
}
