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
        private TelemetrySnapshot _preview;
        private DemoRace _demo;
        private int _rows, _generation = -1, _width;
        private long _due;

        /// <summary>Follows the settings and the session; cheap between refreshes.</summary>
        public void Update(TelemetrySnapshot snapshot, GeneralSettings general)
        {
            int rows = Math.Max(10, Math.Min(30, general.TowerRows));
            if (_window == null || rows != _rows)
            {
                Close();
                _rows = rows;
                _tower = new StandingsTower(rows);
                _window = MonitorOutput.OverGame(WindowPlacement.StandingsTower, StandingsTower.BaseSize(rows), "Standings");
                Console.WriteLine("Standings tower on.");
            }

            // While it's being placed it shows made-up standings if there are no real ones, so there's something to move.
            bool unlocked = OverlayUnlock.Requested(OverlayUnlock.Tower);
            bool live = snapshot != null && snapshot.Connected && !snapshot.IsPreview && snapshot.Standings.Length > 0 &&
                snapshot.CarState != CarState.Garage;
            // Demo mode (the Overlays page): made-up racing until iRacing has a real session.
            bool demo = general.OverlayDemo && !live;
            if (!demo) _demo = null;
            _window.Update(100, live || unlocked || demo, unlocked);
            if (!_window.Showing || !_window.Ready) return;

            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            bool whole = _window.Generation != _generation || _window.PlaceSize.Width != _width;
            if (!whole && now < _due) return;
            _due = now + RefreshMilliseconds * System.Diagnostics.Stopwatch.Frequency / 1000;
            _generation = _window.Generation;
            _width = _window.PlaceSize.Width;

            TelemetrySnapshot data = live ? snapshot : demo ? (_demo ?? (_demo = new DemoRace())).Now()
                : _preview ?? (_preview = IRacingTelemetrySource.CreatePreviewSnapshot());
            TowerModel model = TowerModel.From(data, rows, general.TowerGap != "Leader", general.TowerClassOnly);
            bool changed = _tower.Draw(model, _width);
            if (changed || whole)
                _window.Submit(_tower.Frame, whole ? new Rectangle(Point.Empty, _tower.Frame.Size) : _tower.Changed);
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
