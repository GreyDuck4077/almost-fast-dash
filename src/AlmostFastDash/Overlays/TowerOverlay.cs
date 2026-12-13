using System;
using System.Drawing;

namespace AlmostFastDash.Overlays
{
    /// <summary>
    /// The standings tower over the game, run by the dashboard while it's turned on (Settings › Parts of the app). It
    /// has a window of its own, see-through and clicked through, and draws at most four times a second, only the rows
    /// that changed: the order itself is read from iRacing four times a second.
    /// </summary>
    internal sealed class TowerOverlay : IDisposable
    {
        private const int RefreshMilliseconds = 250;
        private MonitorOutput _window;
        private StandingsTower _tower;
        private DemoRace _demo;
        private TowerLayout _layout;
        private string _shape, _options;
        private GeneralSettings _general;
        private int _generation = -1, _width;
        private long _due, _layoutDue;

        /// <summary>Follows the settings and the session; cheap between refreshes.</summary>
        public void Update(TelemetrySnapshot snapshot, GeneralSettings general)
        {
            FollowLayout(general);

            // While it's being placed it shows made-up standings if there are no real ones, so there's something to move.
            bool unlocked = OverlayUnlock.Requested(OverlayUnlock.Tower);
            bool live = snapshot != null && snapshot.Connected && !snapshot.IsPreview && snapshot.Standings.Length > 0 &&
                snapshot.CarState != CarState.Garage;
            // Demo mode (the Overlays page): made-up racing until iRacing has a real session.
            bool demo = general.OverlayDemo && !live;
            _window.Update(100, live || unlocked || demo, unlocked);
            if (!_window.Showing || !_window.Ready) return;

            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            bool whole = _window.Generation != _generation || _window.PlaceSize.Width != _width;
            if (!whole && now < _due) return;
            _due = now + RefreshMilliseconds * System.Diagnostics.Stopwatch.Frequency / 1000;
            _generation = _window.Generation;
            _width = _window.PlaceSize.Width;

            // Without iRacing (demo mode, or placing it): the made-up race.
            TelemetrySnapshot data = live ? snapshot : (_demo ?? (_demo = new DemoRace())).Now();
            TowerModel model = TowerModel.From(data, _layout);
            bool changed = _tower.Draw(model, _width);
            if (changed || whole)
                _window.Submit(_tower.Frame, whole ? new Rectangle(Point.Empty, _tower.Frame.Size) : _tower.Changed);
        }

        /// <summary>
        /// Follows the tower's options (checked once a second, or at once when the settings are new): new columns or lines
        /// make a new window, as its shape changes; other options only a new drawing.
        /// </summary>
        private void FollowLayout(GeneralSettings general)
        {
            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            if (_window != null && ReferenceEquals(general, _general) && now < _layoutDue) return;
            _general = general;
            _layoutDue = now + System.Diagnostics.Stopwatch.Frequency;
            TowerLayout layout = TowerLayout.From(general);
            string options = string.Join("|", layout.Signature, layout.Names, layout.Decimals, layout.Sign, layout.Opacity,
                layout.ClassOnly, layout.OtherLeaders);
            if (_window != null && options == _options) return;
            if (_window == null || layout.Signature != _shape)
            {
                Close();
                _window = MonitorOutput.OverGame(WindowPlacement.StandingsTower, new Size(layout.Width, layout.Height), "Standings");
                Console.WriteLine("Standings tower on.");
            }
            _tower?.Dispose();
            _tower = new StandingsTower(layout);
            _layout = layout;
            _shape = layout.Signature;
            _options = options;
            _generation = -1;
        }

        private void Close()
        {
            _window?.Dispose();
            _window = null;
            _tower?.Dispose();
            _tower = null;
            _generation = -1;
        }

        public void Dispose() => Close();
    }
}
