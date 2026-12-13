using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Threading;

namespace AlmostFastDash.UI
{
    /// <summary>
    /// The Overlays page's lap log, data blocks and horizontal standings: each one's switch, its options, and Move, which
    /// unlocks it over the game to be dragged and resized. The running dashboard follows them within a second.
    /// </summary>
    public partial class MainWindow
    {
        private DispatcherTimer _placingPanel;
        private Button _placingButton;

        private void LoadOverlayPanels()
        {
            GeneralSettings general = _settings.General;
            LapLogToggle.IsChecked = general.LapLogEnabled;
            DataBlocksToggle.IsChecked = general.DataBlocksEnabled;
            TickerToggle.IsChecked = general.TickerEnabled;
            Pick(LapLogRowsChoice, Nearest(general.LapLogRows, 5, 8, 10, 15).ToString());
            LapLogTempsToggle.IsChecked = general.LapLogTemps;
            general.DataBlocks = DataBlockCatalog.Normalize(general.DataBlocks);
            Pick(DataBlocksPerRowChoice, Nearest(general.DataBlocksPerRow, 1, 2, 3, 4, 6, 8).ToString());
            Pick(TickerCarsChoice, Nearest(general.TickerCars, 5, 7, 9, 11, 13).ToString());
            Pick(TickerGapChoice, general.TickerGap == "You" ? "You" : "Interval");
            TickerClassToggle.IsChecked = general.TickerClassOnly;
            BuildDataBlocks();
            ApplyOverlayPanels();
        }

        private void OverlayParts_Click(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            GeneralSettings general = _settings.General;
            // An overlay just turned on opens its options.
            if (LapLogToggle.IsChecked == true && !general.LapLogEnabled) SetCardOpen("LapLog", true);
            if (DataBlocksToggle.IsChecked == true && !general.DataBlocksEnabled) SetCardOpen("DataBlocks", true);
            if (TickerToggle.IsChecked == true && !general.TickerEnabled) SetCardOpen("Ticker", true);
            general.LapLogEnabled = LapLogToggle.IsChecked == true;
            general.DataBlocksEnabled = DataBlocksToggle.IsChecked == true;
            general.TickerEnabled = TickerToggle.IsChecked == true;
            if (_placingButton != null && !PanelOn((string)_placingButton.Tag)) StopPlacingPanel();
            ApplyOverlayPanels();
            Save();
        }

        private void OverlayOptions_Changed(object sender, RoutedEventArgs e)
        {
            if (_loading) return;
            GeneralSettings general = _settings.General;
            if (int.TryParse(Picked(LapLogRowsChoice), out int rows)) general.LapLogRows = rows;
            general.LapLogTemps = LapLogTempsToggle.IsChecked == true;
            if (int.TryParse(Picked(DataBlocksPerRowChoice), out int perRow)) general.DataBlocksPerRow = perRow;
            if (int.TryParse(Picked(TickerCarsChoice), out int cars)) general.TickerCars = cars;
            general.TickerGap = Picked(TickerGapChoice) ?? "Interval";
            general.TickerClassOnly = TickerClassToggle.IsChecked == true;
            ShowDataBlocksNote();
            Save();
        }

        /// <summary>Shows only the options of the overlays that are on.</summary>
        private void ApplyOverlayPanels()
        {
            GeneralSettings general = _settings.General;
            ShowCard(LapLogExpand, LapLogOptions, "LapLog", general.LapLogEnabled);
            ShowCard(DataBlocksExpand, DataBlocksOptions, "DataBlocks", general.DataBlocksEnabled);
            ShowCard(TickerExpand, TickerOptions, "Ticker", general.TickerEnabled);
        }

        /// <summary>Whether an overlay card's options are open; a card folds to its title and switch.</summary>
        private bool CardOpen(string key) => _settings.General.OverlaysOpen?.Contains(key) == true;

        private void SetCardOpen(string key, bool open)
        {
            GeneralSettings general = _settings.General;
            if (general.OverlaysOpen == null) general.OverlaysOpen = new List<string>();
            general.OverlaysOpen.Remove(key);
            if (open) general.OverlaysOpen.Add(key);
        }

        private void OverlayCard_Click(object sender, RoutedEventArgs e) => ToggleCard((string)((FrameworkElement)sender).Tag);

        private void OverlayCardTitle_Click(object sender, System.Windows.Input.MouseButtonEventArgs e) =>
            ToggleCard((string)((FrameworkElement)sender).Tag);

        /// <summary>Opens or folds a card's options; an overlay that's off has none to show.</summary>
        private void ToggleCard(string key)
        {
            if (!(key == "Tower" ? _settings.General.StandingsTowerEnabled : PanelOn(key))) return;
            SetCardOpen(key, !CardOpen(key));
            ApplyParts();
            ApplyOverlayPanels();
            Save();
        }

        /// <summary>The arrow: shown while the overlay is on, pointing up when its options are open.</summary>
        private void ShowCard(Button arrow, FrameworkElement options, string key, bool on)
        {
            bool open = on && CardOpen(key);
            options.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
            arrow.Visibility = on ? Visibility.Visible : Visibility.Hidden;
            arrow.Content = open ? "\uE70E" : "\uE70D";
        }

        private bool PanelOn(string key) =>
            key == "LapLog" ? _settings.General.LapLogEnabled : key == "DataBlocks" ? _settings.General.DataBlocksEnabled
            : key == "Ticker" && _settings.General.TickerEnabled;

        private void BuildDataBlocks() => BuildOnOffList(DataBlocksList, _settings.General.DataBlocks, id =>
        {
            DataBlock b = DataBlockCatalog.Find(id);
            return (b.Label, b.Name, b.Description);
        }, ShowDataBlocksNote);

        private void ShowDataBlocksNote()
        {
            int on = _settings.General.DataBlocks.Count(b => b.On);
            DataBlocksNote.Text = on + " of " + DataBlockCatalog.All.Count + " tiles on, " +
                Math.Max(1, Math.Min(_settings.General.DataBlocksPerRow, on)) + " to a row. The arrows set their order, left to right, then down.";
        }

        /// <summary>
        /// Unlocks one overlay over the game to be moved and resized (with the demo race if iRacing isn't in a session),
        /// until Done, another Move, or this window closes.
        /// </summary>
        private void PlacePanel_Click(object sender, RoutedEventArgs e)
        {
            var button = (Button)sender;
            bool same = _placingButton == button;
            StopPlacingPanel();
            StopPlacingTower();
            if (same) return;
            TextBlock note = PlaceNote(button);
            if (!OverlaysRunning())
            {
                note.Text = "Start the overlays first, with the play button next to Overlays at the top.";
                ShowSaved("Start the overlays first.");
                return;
            }
            string key = (string)button.Tag;
            OverlayUnlock.Write(key);
            _placingPanel = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _placingPanel.Tick += (s, a) => OverlayUnlock.Write(key);
            _placingPanel.Start();
            _placingButton = button;
            button.Content = "Done";
            note.Text = "Drag it to move it, or its corner to resize it, then click Done.";
        }

        private TextBlock PlaceNote(Button button) =>
            button == LapLogPlaceButton ? LapLogPlaceNote : button == DataBlocksPlaceButton ? DataBlocksPlaceNote : TickerPlaceNote;

        private void StopPlacingPanel()
        {
            if (_placingPanel == null) return;
            _placingPanel.Stop();
            _placingPanel = null;
            OverlayUnlock.Clear();
            _placingButton.Content = "Move";
            PlaceNote(_placingButton).Text = "Move and resize it over the game while the dashboard runs.";
            _placingButton = null;
        }

        /// <summary>
        /// A list of things to turn on or off and put in order (the tower's columns, the data blocks): a switch, a short
        /// tag, the name and what it shows, and up and down buttons. <paramref name="changed"/> runs after each change.
        /// </summary>
        private void BuildOnOffList(Panel host, List<TowerColumn> items, Func<string, (string tag, string name, string description)> info,
            Action changed)
        {
            host.Children.Clear();
            for (int i = 0; i < items.Count; i++)
            {
                TowerColumn item = items[i];
                (string tag, string name, string description) = info(item.Id);
                int index = i;
                var row = new Grid { Margin = new Thickness(0, 0, 0, 4) };
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(96) });
                row.ColumnDefinitions.Add(new ColumnDefinition());
                row.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
                var toggle = new CheckBox { Style = (Style)FindResource("Switch"), IsChecked = item.On,
                    VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(0, 0, 14, 0), ToolTip = "Show it" };
                toggle.Click += (s, e) =>
                {
                    item.On = toggle.IsChecked == true;
                    changed();
                    Save();
                };
                row.Children.Add(toggle);
                var header = new TextBlock { Text = tag, Style = (Style)FindResource("T.Label"), VerticalAlignment = VerticalAlignment.Center };
                Grid.SetColumn(header, 1);
                row.Children.Add(header);
                var text = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
                text.Children.Add(new TextBlock { Text = name, Style = (Style)FindResource("T.Label") });
                text.Children.Add(new TextBlock { Text = description, Style = (Style)FindResource("T.Caption"), TextWrapping = TextWrapping.Wrap });
                Grid.SetColumn(text, 2);
                row.Children.Add(text);
                var moves = new StackPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center };
                moves.Children.Add(MoveButton("", "Move up", index > 0, () => MoveItem(host, items, info, changed, index, -1)));
                moves.Children.Add(MoveButton("", "Move down", index < items.Count - 1, () => MoveItem(host, items, info, changed, index, 1)));
                Grid.SetColumn(moves, 3);
                row.Children.Add(moves);
                host.Children.Add(row);
            }
            changed();
        }

        private Button MoveButton(string icon, string tip, bool enabled, Action move)
        {
            var button = new Button { Style = (Style)FindResource("Btn.Icon"), Content = icon, ToolTip = tip, IsEnabled = enabled,
                Margin = new Thickness(4, 0, 0, 0) };
            button.Click += (s, e) => move();
            return button;
        }

        private void MoveItem(Panel host, List<TowerColumn> items, Func<string, (string, string, string)> info, Action changed, int index, int by)
        {
            int to = index + by;
            if (to < 0 || to >= items.Count) return;
            TowerColumn moved = items[index];
            items.RemoveAt(index);
            items.Insert(to, moved);
            BuildOnOffList(host, items, info, changed);
            Save();
        }
    }
}
