using System;
using System.Collections.Generic;

namespace AlmostFastDash.IRacing
{
    /// <summary>
    /// What iRacing doesn't keep for every car but the leaderboard shows: each car's last ten laps, its sectors on the
    /// last lap, its pit stops, how long the last one took, laps since it left the pits, and where it started the race.
    /// Fed every telemetry sample; starts again with each session.
    /// </summary>
    internal sealed class FieldHistory
    {
        public const int LapsKept = 10;

        internal sealed class Car
        {
            /// <summary>Completed laps, newest first, up to ten.</summary>
            public readonly List<double> Laps = new List<double>();
            /// <summary>Sector times on the last complete lap (0 where one wasn't seen).</summary>
            public double[] LastSectors = new double[0];
            public double[] CurrentSectors = new double[0];
            public int PitStops, LapLeftPits, LastLap = -1, CurrentSector = -1, StartPosition, StartClassPosition;
            public double LastStopSeconds, LapDoneAt = -1, PitEnteredAt = -1, SectorStartedAt = -1, LastPct = -1, LastTime;
            public bool InPits;
        }

        private readonly Dictionary<int, Car> _cars = new Dictionary<int, Car>();
        private int _session = int.MinValue;
        private bool _started;

        public Car Of(int carIdx) => _cars.TryGetValue(carIdx, out Car car) ? car : null;

        /// <summary>Follows every car through one telemetry sample.</summary>
        public void Update(int session, double now, bool race, bool green, int[] lapsDone, float[] lastLaps, float[] pct,
            bool[] pits, double[] sectorStarts)
        {
            if (session != _session)
            {
                _session = session;
                _cars.Clear();
                _started = false;
            }
            if (lapsDone == null || pct == null) return;
            int sectors = sectorStarts?.Length ?? 0;
            for (int i = 0; i < lapsDone.Length && i < pct.Length; i++)
            {
                float p = pct[i];
                if (p < 0) continue;
                if (!_cars.TryGetValue(i, out Car car)) _cars[i] = car = new Car { LastLap = lapsDone[i] };
                if (car.CurrentSectors.Length != sectors)
                {
                    car.CurrentSectors = new double[sectors];
                    car.LastSectors = new double[sectors];
                }

                // A lap done: its time goes on the list. iRacing fills the last lap time a moment later, so wait for it to
                // change (or, for a lap the same to the thousandth, a few seconds).
                if (lapsDone[i] > car.LastLap && car.LapDoneAt < 0) car.LapDoneAt = now;
                if (lapsDone[i] > car.LastLap && lastLaps != null && i < lastLaps.Length)
                {
                    double time = lastLaps[i];
                    if (time > 0 && (car.Laps.Count == 0 || Math.Abs(car.Laps[0] - time) > 0.0005 || lapsDone[i] > car.LastLap + 1 ||
                        now - car.LapDoneAt > 3))
                    {
                        car.Laps.Insert(0, time);
                        if (car.Laps.Count > LapsKept) car.Laps.RemoveAt(LapsKept);
                        car.LastLap = lapsDone[i];
                        car.LapDoneAt = -1;
                    }
                    else if (time <= 0 && now - car.LapDoneAt > 3)
                    {
                        car.LastLap = lapsDone[i];
                        car.LapDoneAt = -1;
                    }
                }

                // Sectors: the moment the car crosses each sector line, worked out between two samples.
                if (sectors > 0 && car.LastPct >= 0 && now > car.LastTime)
                {
                    double from = car.LastPct, to = p;
                    if (to < from - 0.5) to += 1; // across the line
                    if (to > from && to - from < 0.2)
                        for (int s = 0; s < sectors; s++)
                        {
                            double line = sectorStarts[s];
                            if (line <= from) line += 1;
                            if (line > to || line <= from) continue;
                            double at = car.LastTime + (now - car.LastTime) * (line - from) / (to - from);
                            int ended = (s + sectors - 1) % sectors;
                            if (car.CurrentSector == ended && car.SectorStartedAt >= 0)
                            {
                                car.CurrentSectors[ended] = at - car.SectorStartedAt;
                                if (ended == sectors - 1)
                                {
                                    Array.Copy(car.CurrentSectors, car.LastSectors, sectors);
                                    Array.Clear(car.CurrentSectors, 0, sectors);
                                }
                            }
                            car.CurrentSector = s;
                            car.SectorStartedAt = at;
                        }
                }
                car.LastPct = p;
                car.LastTime = now;

                // Pit stops: counted on the way in, timed lane in to lane out.
                bool inPits = pits != null && i < pits.Length && pits[i];
                if (inPits && !car.InPits && lapsDone[i] > 0)
                {
                    car.PitStops++;
                    car.PitEnteredAt = now;
                }
                if (!inPits && car.InPits)
                {
                    if (car.PitEnteredAt >= 0) car.LastStopSeconds = now - car.PitEnteredAt;
                    car.PitEnteredAt = -1;
                    car.LapLeftPits = lapsDone[i];
                }
                car.InPits = inPits;
            }
            if (race && green && !_started) _started = true;
        }

        /// <summary>Notes where each car starts, the first time the race is green with standings to read.</summary>
        public void NoteStart(IEnumerable<StandingsEntry> rows, bool raceGreen)
        {
            if (!raceGreen) return;
            foreach (StandingsEntry r in rows)
                if (_cars.TryGetValue(r.CarIdx, out Car car) && car.StartPosition == 0 && r.Position > 0)
                {
                    car.StartPosition = r.Position;
                    car.StartClassPosition = r.ClassPosition;
                }
        }
    }
}
