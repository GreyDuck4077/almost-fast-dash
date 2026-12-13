using System;
using System.Linq;

namespace AlmostFastDash.Overlays
{
    /// <summary>
    /// Made-up racing for the overlays' demo mode: the preview field, with gaps that drift each second, a pass every
    /// so often, cars in and out of the pits and the laps ticking by, so an overlay can be seen working without iRacing.
    /// </summary>
    internal sealed class DemoRace
    {
        private const double LapSeconds = 87.5;
        private readonly TelemetrySnapshot _snapshot = IRacingTelemetrySource.CreatePreviewSnapshot();
        private readonly Random _random = new Random(7);
        private DateTime _nextUtc = DateTime.MinValue;
        private double _raceSeconds;

        /// <summary>The demo race as it stands, moved on once a second.</summary>
        public TelemetrySnapshot Now()
        {
            DateTime now = DateTime.UtcNow;
            if (now >= _nextUtc)
            {
                _nextUtc = now.AddSeconds(1);
                Step();
            }
            return _snapshot;
        }

        private void Step()
        {
            StandingsEntry[] rows = _snapshot.Standings;
            if (rows == null || rows.Length < 2) return;
            _raceSeconds += 1;
            // The leader's pace sets the laps; everyone else gains or loses a little on the car ahead.
            if (_raceSeconds >= LapSeconds)
            {
                _raceSeconds = 0;
                foreach (StandingsEntry r in rows) r.Laps++;
                if (_snapshot.TotalLaps > 0 && rows[0].Laps >= _snapshot.TotalLaps)
                    foreach (StandingsEntry r in rows) r.Laps -= _snapshot.TotalLaps - 2;
            }
            for (int i = 1; i < rows.Length; i++)
            {
                if (rows[i].LapsBehind > 0) continue;
                double interval = rows[i].GapToLeader - rows[i - 1].GapToLeader + (_random.NextDouble() - 0.5) * 0.18;
                rows[i].GapToLeader = rows[i - 1].GapToLeader + interval;
            }
            // Close enough and it gets by.
            for (int i = rows.Length - 1; i >= 1; i--)
                if (rows[i].LapsBehind == rows[i - 1].LapsBehind && rows[i].GapToLeader <= rows[i - 1].GapToLeader + 0.05 &&
                    _random.NextDouble() < 0.35)
                {
                    StandingsEntry passed = rows[i - 1];
                    rows[i - 1] = rows[i];
                    rows[i] = passed;
                    rows[i].GapToLeader = rows[i - 1].GapToLeader + 0.3 + _random.NextDouble() * 0.4;
                }
            // Now and then a car pits, and comes out a little later.
            if (_random.NextDouble() < 0.05)
            {
                StandingsEntry car = rows[1 + _random.Next(rows.Length - 1)];
                if (!car.IsPlayer) car.InPits = !car.InPits;
            }
            // Gaps measured from the leader again, and places renumbered.
            double lead = rows[0].GapToLeader;
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].GapToLeader = Math.Max(0, rows[i].GapToLeader - lead);
                rows[i].Position = i + 1;
                rows[i].Interval = i == 0 ? 0 : Math.Max(0, rows[i].GapToLeader - rows[i - 1].GapToLeader);
            }
            foreach (var cls in rows.GroupBy(r => r.ClassName ?? ""))
            {
                int place = 0;
                foreach (StandingsEntry r in cls) r.ClassPosition = ++place;
            }
        }
    }
}
