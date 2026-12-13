using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;

namespace AlmostFastDash.Overlays
{
    /// <summary>One of your laps, as the lap log keeps it.</summary>
    internal sealed class LoggedLap
    {
        public int Lap;
        /// <summary>Its time; 0 when iRacing gave none (an out lap, a reset).</summary>
        public double Seconds;
        /// <summary>Its time against your best before it: below 0 for a new best. NaN for the first timed lap.</summary>
        public double ToBest = double.NaN;
        public double TrackTempC = double.NaN;
        /// <summary>Incident points picked up on it, and whether it went through the pits.</summary>
        public int Incidents;
        public bool Pit;
    }

    /// <summary>
    /// Your laps this session, kept from the telemetry: each lap's time when iRacing gives it (a moment after the line),
    /// the track's temperature then, incidents picked up on it and whether it went through the pits. A new session (laps
    /// counting down) starts it again.
    /// </summary>
    internal sealed class LapRecorder
    {
        public const int Kept = 30;
        private readonly List<LoggedLap> _laps = new List<LoggedLap>();
        private int _lapsDone = -1, _incidentsAtStart;
        private double _lastTime = -1, _doneAt = -1, _best;
        private bool _pitThisLap;
        private int _pending = -1;

        /// <summary>Newest first.</summary>
        public IReadOnlyList<LoggedLap> Laps => _laps;

        /// <summary>Your best timed lap this session, or 0.</summary>
        public double Best => _best;

        /// <summary>A change to show: goes up each time a lap is added.</summary>
        public int Version { get; private set; }

        public void Observe(int lapsDone, double lastLap, double trackTempC, int incidents, bool onPitRoad, double now)
        {
            if (lapsDone < _lapsDone || _lapsDone < 0)
            {
                // A new session, or the first look: start again from here.
                if (_lapsDone >= 0) Clear();
                _lapsDone = lapsDone;
                _lastTime = lastLap;
                _incidentsAtStart = incidents;
                _pitThisLap = onPitRoad;
                return;
            }
            if (onPitRoad) _pitThisLap = true;
            if (lapsDone > _lapsDone)
            {
                // Over the line: the lap's time comes a moment later, so it waits for it (or 3 s, for a time the same
                // to the thousandth as the one before, or none).
                _pending = lapsDone;
                _doneAt = now;
                var lap = new LoggedLap { Lap = lapsDone, Incidents = Math.Max(0, incidents - _incidentsAtStart), Pit = _pitThisLap,
                    TrackTempC = trackTempC };
                _laps.Insert(0, lap);
                if (_laps.Count > Kept) _laps.RemoveAt(_laps.Count - 1);
                _lapsDone = lapsDone;
                _incidentsAtStart = incidents;
                _pitThisLap = onPitRoad;
                Version++;
            }
            if (_pending > 0 && _laps.Count > 0 && _laps[0].Lap == _pending)
            {
                bool fresh = lastLap > 0 && Math.Abs(lastLap - _lastTime) > 0.0005;
                if (fresh || now - _doneAt > 3)
                {
                    LoggedLap lap = _laps[0];
                    lap.Seconds = lastLap > 0 ? lastLap : 0;
                    if (lap.Seconds > 0)
                    {
                        lap.ToBest = _best > 0 ? lap.Seconds - _best : double.NaN;
                        if (_best <= 0 || lap.Seconds < _best) _best = lap.Seconds;
                    }
                    _lastTime = lastLap;
                    _pending = -1;
                    Version++;
                }
            }
        }

        public void Clear()
        {
            _laps.Clear();
            _best = 0;
            _pending = -1;
            _lapsDone = -1;
            Version++;
        }

        /// <summary>A made-up stint for demo mode: a lap every few seconds, with a stop and an incident on the way.</summary>
        public static LapRecorder Demo(int laps)
        {
            var recorder = new LapRecorder();
            var random = new Random(11);
            double temp = 31.5;
            recorder.Observe(0, 0, temp, 0, false, 0);
            int incidents = 0;
            for (int i = 1; i <= laps; i++)
            {
                double lap = 87.4 + (i == 1 ? 3.2 : 0) + (random.NextDouble() - 0.4) * 0.8 + (i == 6 ? 24 : 0);
                if (i == 4) incidents += 2;
                temp -= random.NextDouble() * 0.3;
                recorder.Observe(i - 1, 0, temp, incidents, i == 6, i * 100 - 50);
                recorder.Observe(i, lap - 0.001, temp, incidents, false, i * 100);
                recorder.Observe(i, lap, temp, incidents, false, i * 100 + 0.1);
            }
            return recorder;
        }
    }

    /// <summary>
    /// The lap log over the game: your best lap in a band at the top, then your laps, newest first, each with its time,
    /// its gap to your best before it (green for a new best, red for slower), the track's temperature, and marks for a
    /// lap with an incident or a stop.
    /// </summary>
    internal sealed class LapLogPanel : OverlayPanel
    {
        private const int Width = 300, HeaderHeight = 30, BestHeight = 46, LabelHeight = 18, RowHeight = 24, RowGap = 1;
        private int _rows = 8;
        private bool _temps = true;
        private UnitSystem _units = UnitSystem.Default;
        private readonly LapRecorder _live = new LapRecorder();
        private LapRecorder _demo;
        private DateTime _demoNext;
        private int _demoLaps = 7;
        private string _topDrawn;
        private string[] _rowsDrawn = new string[0];

        public override string PlaceKey => "LapLog";
        public override string Title => "Lap log";
        public override Size BaseSize => new Size(Width, HeaderHeight + BestHeight + LabelHeight + _rows * (RowHeight + RowGap));

        /// <summary>What it keeps of your laps (for the checks).</summary>
        internal LapRecorder Recorder => _live;

        protected override string Apply(GeneralSettings general)
        {
            _rows = Math.Max(5, Math.Min(15, general.LapLogRows));
            _temps = general.LapLogTemps;
            _units = new UnitSystem(general);
            return _rows.ToString(CultureInfo.InvariantCulture);
        }

        public override void Observe(TelemetrySnapshot snapshot, bool live)
        {
            if (!live || snapshot == null) return;
            _live.Observe(snapshot.LapsCompleted, snapshot.LastLapSeconds, snapshot.TrackTempC, snapshot.IncidentPoints,
                snapshot.OnPitRoad, Environment.TickCount / 1000.0);
        }

        protected override void Forget()
        {
            _topDrawn = null;
            _rowsDrawn = new string[_rows];
        }

        protected override void DrawChanges(Graphics g, TelemetrySnapshot data, bool demo, ref Rectangle changed)
        {
            LapRecorder laps = demo ? DemoLaps() : _live;
            string best = laps.Best > 0 ? LapTime(laps.Best) : "-:--.---";
            LoggedLap bestLap = laps.Laps.FirstOrDefault(l => l.Seconds > 0 && Math.Abs(l.Seconds - laps.Best) < 0.0005);
            string bestTemp = _temps && bestLap != null ? Temp(bestLap.TrackTempC) : "";
            string top = best + "|" + bestTemp + "|" + Opacity;
            if (top != _topDrawn)
            {
                _topDrawn = top;
                changed = Union(changed, Clear(g, new RectangleF(0, 0, Width, HeaderHeight + BestHeight + LabelHeight)));
                DrawHeader(g, new RectangleF(0, 0, Width, HeaderHeight), "LAP TIMES");
                var band = new RectangleF(0, HeaderHeight, Width, BestHeight);
                Fill(g, Back(OverlayColors.RowBack, 245), band);
                Fill(g, OverlayColors.Purple, new RectangleF(0, band.Y, 4, band.Height));
                DrawText(g, "YOUR BEST", Badge, OverlayColors.Secondary, new RectangleF(14, band.Y, 80, band.Height), StringAlignment.Near);
                DrawText(g, best, Big, laps.Best > 0 ? OverlayColors.Purple : OverlayColors.Tertiary,
                    new RectangleF(84, band.Y, 140, band.Height), StringAlignment.Center);
                DrawText(g, bestTemp, Regular, OverlayColors.Secondary, new RectangleF(Width - 76, band.Y, 66, band.Height), StringAlignment.Far);
                float y = HeaderHeight + BestHeight;
                Fill(g, Back(OverlayColors.HeaderBack, 225), new RectangleF(0, y, Width, LabelHeight));
                DrawText(g, "LAP", Badge, OverlayColors.Tertiary, new RectangleF(10, y, 40, LabelHeight), StringAlignment.Near);
                DrawText(g, "TIME", Badge, OverlayColors.Tertiary, new RectangleF(50, y, 90, LabelHeight), StringAlignment.Far);
                DrawText(g, "TO BEST", Badge, OverlayColors.Tertiary, new RectangleF(150, y, 76, LabelHeight), StringAlignment.Far);
                if (_temps) DrawText(g, "TRACK", Badge, OverlayColors.Tertiary, new RectangleF(Width - 76, y, 66, LabelHeight), StringAlignment.Far);
            }
            for (int i = 0; i < _rows; i++)
            {
                LoggedLap lap = i < laps.Laps.Count ? laps.Laps[i] : null;
                bool isBest = lap != null && lap.Seconds > 0 && Math.Abs(lap.Seconds - laps.Best) < 0.0005;
                string key = lap == null ? "" : string.Join("|", lap.Lap, lap.Seconds, lap.ToBest, lap.TrackTempC, lap.Incidents, lap.Pit,
                    isBest, Opacity, i % 2);
                if (key == _rowsDrawn[i]) continue;
                _rowsDrawn[i] = key;
                var row = new RectangleF(0, HeaderHeight + BestHeight + LabelHeight + i * (RowHeight + RowGap), Width, RowHeight);
                changed = Union(changed, Clear(g, row));
                Fill(g, Back(i % 2 == 0 ? OverlayColors.RowBack : OverlayColors.RowAlternate, 235), row);
                if (lap == null) continue;
                DrawRow(g, lap, isBest, row);
            }
        }

        private void DrawRow(Graphics g, LoggedLap lap, bool isBest, RectangleF row)
        {
            DrawText(g, lap.Lap.ToString(CultureInfo.InvariantCulture), Bold, OverlayColors.Text, new RectangleF(10, row.Y, 40, row.Height),
                StringAlignment.Near);
            Color time = lap.Seconds <= 0 ? OverlayColors.Tertiary : isBest ? OverlayColors.Purple : OverlayColors.Text;
            DrawText(g, lap.Seconds > 0 ? LapTime(lap.Seconds) : "-:--.---", Regular, time, new RectangleF(50, row.Y, 90, row.Height),
                StringAlignment.Far);
            // Marks after the time: an incident (red, with its points) and a stop (blue).
            float x = 144;
            if (lap.Incidents > 0)
            {
                var mark = new RectangleF(x, row.Y + 5, 22, row.Height - 10);
                Fill(g, OverlayColors.Bad, mark);
                DrawText(g, lap.Incidents + "x", Badge, Color.White, mark, StringAlignment.Center);
                x += 25;
            }
            if (lap.Pit)
            {
                var mark = new RectangleF(x, row.Y + 5, 24, row.Height - 10);
                Fill(g, OverlayColors.Accent, mark);
                DrawText(g, "PIT", Badge, Color.White, mark, StringAlignment.Center);
            }
            string delta = double.IsNaN(lap.ToBest) || lap.Seconds <= 0 ? "" :
                (lap.ToBest < 0 ? "-" : "+") + Math.Abs(lap.ToBest).ToString("0.000", CultureInfo.InvariantCulture);
            DrawText(g, delta, Regular, lap.ToBest < 0 ? OverlayColors.Good : OverlayColors.Bad, new RectangleF(150, row.Y, 76, row.Height),
                StringAlignment.Far);
            if (_temps) DrawText(g, Temp(lap.TrackTempC), Regular, OverlayColors.Secondary, new RectangleF(Width - 76, row.Y, 66, row.Height),
                StringAlignment.Far);
        }

        /// <summary>Demo mode: a made-up stint that gains a lap every 8 seconds, back to the start after 20.</summary>
        private LapRecorder DemoLaps()
        {
            DateTime now = DateTime.UtcNow;
            if (_demo == null || now >= _demoNext)
            {
                _demoLaps = _demo == null ? 7 : _demoLaps >= 20 ? 7 : _demoLaps + 1;
                _demo = LapRecorder.Demo(_demoLaps);
                _demoNext = now.AddSeconds(8);
            }
            return _demo;
        }

        private string Temp(double celsius)
        {
            double t = _units.Temperature(celsius);
            return double.IsNaN(t) ? "" : t.ToString("0", CultureInfo.InvariantCulture) + _units.TemperatureLabel;
        }

        internal static string LapTime(double seconds)
        {
            if (seconds <= 0) return "";
            int minutes = (int)(seconds / 60);
            return minutes + ":" + (seconds - minutes * 60).ToString("00.000", CultureInfo.InvariantCulture);
        }
    }
}
