using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;

namespace AlmostFastDash.Overlays
{
    /// <summary>
    /// Made-up racing for the overlays' demo mode and for placing them: the preview field split into two classes, with
    /// gaps that drift each second, a pass every so often, cars in and out of the pits, laps ticking by with their times
    /// and sectors, and the places gained since the start, so an overlay can be seen working without iRacing.
    /// </summary>
    internal sealed class DemoRace
    {
        private const double GtpLap = 79.4, Gt3Lap = 87.5;
        private const int GtpCars = 5;
        private readonly TelemetrySnapshot _snapshot = IRacingTelemetrySource.CreatePreviewSnapshot();
        private readonly Random _random = new Random(7);
        private readonly Dictionary<int, List<double>> _laps = new Dictionary<int, List<double>>();
        private readonly Dictionary<int, double> _lapClock = new Dictionary<int, double>();
        private DateTime _nextUtc = DateTime.MinValue;
        private static DemoRace _shared;

        /// <summary>The one made-up race every overlay shows, so they agree with each other.</summary>
        public static DemoRace Shared => _shared ?? (_shared = new DemoRace());

        public DemoRace()
        {
            StandingsEntry[] rows = _snapshot.Standings;
            for (int i = 0; i < rows.Length; i++)
            {
                StandingsEntry r = rows[i];
                bool gtp = i < GtpCars;
                r.ClassName = gtp ? "GTP" : "GT3";
                r.ClassColor = gtp ? Color.FromArgb(255, 89, 89) : Color.FromArgb(255, 218, 89);
                r.CarName = gtp ? "Cadillac V-Series.R" : r.CarName;
                // You, tenth in GT3: far enough down that the tower shows the leaders, then the cars around you.
                r.IsPlayer = i == GtpCars + 9;
                r.InPits = false;
                double pace = (gtp ? GtpLap : Gt3Lap) + i * 0.03;
                var laps = new List<double>();
                for (int k = 0; k < 10; k++) laps.Add(pace + (_random.NextDouble() - 0.3) * 0.9);
                _laps[r.CarIdx] = laps;
                _lapClock[r.CarIdx] = _random.NextDouble() * pace;
                r.BestLap = laps.Min();
                r.LastLap = laps[0];
                r.PitStops = _random.Next(0, 2);
                r.LastStopSeconds = r.PitStops > 0 ? 30 + _random.NextDouble() * 6 : 0;
                r.StintLaps = 3 + _random.Next(0, 6);
            }
            if (!rows.Any(r => r.IsPlayer) && rows.Length > 0) rows[rows.Length - 1].IsPlayer = true;
            // Re-time the field: the GTP cars lead the road, GT3 behind them.
            for (int i = 0; i < rows.Length; i++)
            {
                // The last car a lap down.
                rows[i].LapsBehind = i == rows.Length - 1 ? 1 : 0;
                rows[i].GapToLeader = i < GtpCars ? i * 2.4 : 20 + (i - GtpCars) * 1.9 + rows[i].LapsBehind * 90;
            }
            Renumber(rows);
            foreach (IGrouping<string, StandingsEntry> cls in rows.GroupBy(r => r.ClassName))
                foreach (StandingsEntry r in cls)
                    r.StartClassPosition = Math.Max(1, r.ClassPosition + _random.Next(-3, 4));
            Fill(rows);
        }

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
            // Each car's lap clock: a lap done adds its time, its sectors and a lap to the count.
            foreach (StandingsEntry r in rows)
            {
                if (r.InPits) continue;
                _lapClock[r.CarIdx] += 1;
                double pace = (r.ClassName == "GTP" ? GtpLap : Gt3Lap) + r.Position * 0.03;
                if (_lapClock[r.CarIdx] < pace) continue;
                _lapClock[r.CarIdx] = 0;
                double lap = pace + (_random.NextDouble() - 0.3) * 0.9;
                List<double> laps = _laps[r.CarIdx];
                laps.Insert(0, lap);
                if (laps.Count > 10) laps.RemoveAt(10);
                r.Laps++;
                r.StintLaps++;
                r.LastLap = lap;
                if (lap < r.BestLap) r.BestLap = lap;
            }
            // Within a class, gaps drift; close enough and a car gets by.
            List<StandingsEntry> order = rows.ToList();
            for (int i = 1; i < order.Count; i++)
                if (order[i].ClassName == order[i - 1].ClassName && order[i].LapsBehind == order[i - 1].LapsBehind)
                {
                    double interval = order[i].GapToLeader - order[i - 1].GapToLeader + (_random.NextDouble() - 0.5) * 0.2;
                    order[i].GapToLeader = order[i - 1].GapToLeader + interval;
                    if (interval < 0.05 && _random.NextDouble() < 0.4)
                    {
                        StandingsEntry passed = order[i - 1];
                        order[i - 1] = order[i];
                        order[i] = passed;
                        order[i].GapToLeader = order[i - 1].GapToLeader + 0.3 + _random.NextDouble() * 0.4;
                    }
                }
            // Now and then a car pits (its stop is timed), and comes out a little later.
            if (_random.NextDouble() < 0.06)
            {
                StandingsEntry car = order[1 + _random.Next(order.Count - 1)];
                if (!car.IsPlayer)
                {
                    if (!car.InPits) car.PitStops++;
                    else
                    {
                        car.LastStopSeconds = 28 + _random.NextDouble() * 8;
                        car.StintLaps = 0;
                    }
                    car.InPits = !car.InPits;
                }
            }
            for (int i = 0; i < order.Count; i++) rows[i] = order[i];
            Renumber(rows);
            Fill(rows);
        }

        /// <summary>Places, class places and intervals from the order.</summary>
        private static void Renumber(StandingsEntry[] rows)
        {
            Array.Sort(rows, (a, b) => a.GapToLeader.CompareTo(b.GapToLeader));
            double lead = rows[0].GapToLeader;
            for (int i = 0; i < rows.Length; i++)
            {
                rows[i].GapToLeader = Math.Max(0, rows[i].GapToLeader - lead);
                rows[i].Position = i + 1;
                rows[i].Interval = i == 0 ? 0 : Math.Max(0, rows[i].GapToLeader - rows[i - 1].GapToLeader);
            }
            foreach (IGrouping<string, StandingsEntry> cls in rows.GroupBy(r => r.ClassName ?? ""))
            {
                int place = 0;
                foreach (StandingsEntry r in cls) r.ClassPosition = ++place;
            }
        }

        /// <summary>Each car's recent laps and sectors, and the classes' strength and iRating estimates.</summary>
        private void Fill(StandingsEntry[] rows)
        {
            foreach (StandingsEntry r in rows)
            {
                double[] laps = _laps[r.CarIdx].ToArray();
                r.RecentLaps = laps;
                double last = laps.Length > 0 ? laps[0] : 0;
                r.LastSectors = last > 0 ? new[] { last * 0.304, last * 0.381, last * 0.315 } : new double[0];
            }
            IRatingEstimate.Fill(rows);
        }
    }
}
