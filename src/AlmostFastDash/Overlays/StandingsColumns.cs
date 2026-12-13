using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace AlmostFastDash.Overlays
{
    /// <summary>How a cell's text is colored: plain, quieter, or meaning something.</summary>
    internal enum CellTone { Text, Muted, Purple, Good, Bad }

    /// <summary>A cell's text and color.</summary>
    internal struct Cell
    {
        public string Text;
        public CellTone Tone;
        public Cell(string text, CellTone tone = CellTone.Text) { Text = text ?? ""; Tone = tone; }
        public override string ToString() => Text + "~" + (int)Tone;
    }

    /// <summary>What a column needs to work out one car's cell.</summary>
    internal sealed class ColumnContext
    {
        public StandingsEntry Row, Me, ClassAhead, ClassLeader;
        public double ClassBest;
        public int Decimals = 1;
        public bool Sign = true, Race;
        public int SectorCount;
    }

    /// <summary>One column the standings tower can show.</summary>
    internal sealed class StandingsColumn
    {
        public string Id, Header, Name, Description;
        public int Width;
        public bool DefaultOn;
        public Func<ColumnContext, Cell> Value;
    }

    /// <summary>
    /// Every column the standings tower can show, in their default order. Each can be turned on or off and moved, in the
    /// Overlays page; a column with nothing to show yet (no laps done, no stops) shows a dash.
    /// </summary>
    internal static class StandingsColumns
    {
        private const string None = "-";

        public static readonly List<StandingsColumn> All = new List<StandingsColumn>
        {
            Make("license", "LIC", "License and iRating", "The driver's license class and iRating.", 62, true, c =>
                new Cell(c.Row.IRating > 0 ? Rating(c.Row.IRating) : "", CellTone.Muted)),
            Make("gained", "+/-", "Places gained", "Places gained or lost in class since the start.", 36, true, Gained),
            Make("irchange", "IR", "iRating change", "An estimate of each driver's iRating change, were the race to end now.", 40, false, c =>
                !c.Race || c.Row.ClassSize < 2 ? new Cell(None, CellTone.Muted)
                    : new Cell((c.Row.IRatingChange >= 0 ? "+" : "") + Math.Round(c.Row.IRatingChange).ToString("0", Inv),
                        c.Row.IRatingChange >= 0.5 ? CellTone.Good : c.Row.IRatingChange <= -0.5 ? CellTone.Bad : CellTone.Muted)),
            Make("last", "LAST", "Last lap", "Last lap: purple for the class's fastest, green for a personal best.", 66, true, LastLap),
            Make("best", "BEST", "Best lap", "Best lap: purple for the class's fastest.", 66, true, c =>
                c.Row.BestLap <= 0 ? new Cell(None, CellTone.Muted)
                    : new Cell(LapTime(c.Row.BestLap), IsClassBest(c, c.Row.BestLap) ? CellTone.Purple : CellTone.Text)),
            Make("avg5", "5 AVG", "Average of 5 laps", "The average of its last five laps.", 66, false, c => Average(c, 5)),
            Make("avg10", "10 AVG", "Average of 10 laps", "The average of its last ten laps.", 66, false, c => Average(c, 10)),
            Make("s1", "S1", "Sector 1", "Its first sector on its last lap.", 50, false, c => Sector(c, 0)),
            Make("s2", "S2", "Sector 2", "Its second sector on its last lap.", 50, false, c => Sector(c, 1)),
            Make("s3", "S3", "Sector 3", "The rest of its last lap (on tracks with more than three sectors, all of the rest).", 50,
                false, c => Sector(c, 2)),
            Make("pit", "PIT", "Pit stops", "Pit stops so far.", 34, false, c => new Cell(c.Row.PitStops.ToString(Inv),
                c.Row.PitStops == 0 ? CellTone.Muted : CellTone.Text)),
            Make("stint", "STINT", "Stint", "Laps since it last left the pits.", 40, false, c => new Cell(c.Row.StintLaps.ToString(Inv))),
            Make("stop", "STOP", "Last stop", "How long its last stop took, pit lane in to out.", 44, false, c =>
                c.Row.LastStopSeconds <= 0 ? new Cell(None, CellTone.Muted)
                    : new Cell(c.Row.LastStopSeconds.ToString("0.0", Inv))),
            Make("lap", "LAP", "Laps", "Laps done.", 34, false, c => new Cell(c.Row.Laps.ToString(Inv), CellTone.Muted)),
            Make("int", "INT", "Interval", "The gap to the car ahead in class; the class leader shows its laps.", 56, true, Interval),
            Make("leader", "LDR", "Gap to leader", "The gap to the class leader.", 56, false, ToLeader),
            Make("gap", "GAP", "Gap to you", "The gap to you: + for a car ahead, - for one behind.", 56, false, ToMe),
            Make("delta", "Δ", "Delta", "Its last lap against yours: green when yours was quicker.", 46, false, c => Delta(c, 0)),
            Make("delta1", "Δ-1", "Delta, lap before", "The same, one lap further back.", 46, false, c => Delta(c, 1)),
            Make("delta2", "Δ-2", "Delta, two laps back", "The same, two laps further back.", 46, false, c => Delta(c, 2)),
        };

        private static readonly CultureInfo Inv = CultureInfo.InvariantCulture;

        public static StandingsColumn Find(string id) => All.FirstOrDefault(c => c.Id == id);

        /// <summary>The saved columns brought up to date: unknown ones dropped, new ones added at the end, off.</summary>
        public static List<TowerColumn> Normalize(List<TowerColumn> saved)
        {
            var list = new List<TowerColumn>();
            if (saved == null || saved.Count == 0)
                return All.Select(c => new TowerColumn { Id = c.Id, On = c.DefaultOn }).ToList();
            foreach (TowerColumn c in saved)
                if (Find(c.Id) != null && list.All(x => x.Id != c.Id)) list.Add(new TowerColumn { Id = c.Id, On = c.On });
            foreach (StandingsColumn c in All)
                if (list.All(x => x.Id != c.Id)) list.Add(new TowerColumn { Id = c.Id, On = false });
            return list;
        }

        private static StandingsColumn Make(string id, string header, string name, string description, int width, bool on,
            Func<ColumnContext, Cell> value) =>
            new StandingsColumn { Id = id, Header = header, Name = name, Description = description, Width = width, DefaultOn = on,
                Value = value };

        internal static string LapTime(double seconds)
        {
            if (seconds <= 0) return None;
            int minutes = (int)(seconds / 60);
            return minutes + ":" + (seconds - minutes * 60).ToString("00.000", Inv);
        }

        private static string Rating(int rating) => (rating / 1000.0).ToString("0.0", Inv) + "k";

        private static bool IsClassBest(ColumnContext c, double lap) => c.ClassBest > 0 && Math.Abs(lap - c.ClassBest) < 0.0005;

        private static Cell LastLap(ColumnContext c)
        {
            double last = c.Row.LastLap;
            if (last <= 0) return new Cell(None, CellTone.Muted);
            CellTone tone = IsClassBest(c, last) ? CellTone.Purple
                : c.Row.BestLap > 0 && Math.Abs(last - c.Row.BestLap) < 0.0005 ? CellTone.Good : CellTone.Text;
            return new Cell(LapTime(last), tone);
        }

        private static Cell Gained(ColumnContext c)
        {
            if (!c.Race || c.Row.StartClassPosition <= 0) return new Cell(None, CellTone.Muted);
            int gained = c.Row.StartClassPosition - c.Row.ClassPosition;
            return gained > 0 ? new Cell("▲" + gained, CellTone.Good) : gained < 0 ? new Cell("▼" + -gained, CellTone.Bad)
                : new Cell(None, CellTone.Muted);
        }

        private static Cell Average(ColumnContext c, int laps)
        {
            double[] recent = c.Row.RecentLaps;
            if (recent == null || recent.Length < Math.Min(3, laps)) return new Cell(None, CellTone.Muted);
            return new Cell(LapTime(recent.Take(laps).Average()));
        }

        private static Cell Sector(ColumnContext c, int index)
        {
            double[] sectors = c.Row.LastSectors;
            if (sectors == null || sectors.Length <= index) return new Cell(None, CellTone.Muted);
            // The third column holds the rest of the lap on tracks with more sectors.
            double time = index == 2 ? sectors.Skip(2).Sum() : sectors[index];
            if (time <= 0 || (index == 2 && sectors.Skip(2).Any(s => s <= 0))) return new Cell(None, CellTone.Muted);
            return new Cell(time.ToString("0.000", Inv));
        }

        private static string Seconds(double value, ColumnContext c, bool sign)
        {
            string text = Math.Abs(value).ToString(c.Decimals >= 2 ? "0.00" : "0.0", Inv);
            if (value < 0) return "-" + text;
            return (sign && c.Sign ? "+" : "") + text;
        }

        private static Cell Interval(ColumnContext c)
        {
            if (c.ClassAhead == null)
                return c.Race ? new Cell(c.Row.Laps + "L", CellTone.Muted)
                    : new Cell(c.Row.BestLap > 0 ? LapTime(c.Row.BestLap) : None, CellTone.Muted);
            if (!c.Race)
            {
                double gap = c.Row.BestLap - c.ClassAhead.BestLap;
                return c.Row.BestLap > 0 && c.ClassAhead.BestLap > 0 ? new Cell(Seconds(gap, c, true)) : new Cell(None, CellTone.Muted);
            }
            int laps = c.Row.LapsBehind - c.ClassAhead.LapsBehind;
            if (laps > 0) return new Cell("+" + laps + "L", CellTone.Muted);
            double interval = c.Row.GapToLeader - c.ClassAhead.GapToLeader;
            return interval > 0 ? new Cell(Seconds(interval, c, true)) : new Cell(None, CellTone.Muted);
        }

        private static Cell ToLeader(ColumnContext c)
        {
            StandingsEntry leader = c.ClassLeader;
            if (leader == null || leader == c.Row) return new Cell(c.Race ? "LEADER" : None, CellTone.Muted);
            if (!c.Race)
                return c.Row.BestLap > 0 && leader.BestLap > 0 ? new Cell(Seconds(c.Row.BestLap - leader.BestLap, c, true))
                    : new Cell(None, CellTone.Muted);
            int laps = c.Row.LapsBehind - leader.LapsBehind;
            if (laps > 0) return new Cell("+" + laps + "L", CellTone.Muted);
            return new Cell(Seconds(c.Row.GapToLeader - leader.GapToLeader, c, true));
        }

        private static Cell ToMe(ColumnContext c)
        {
            if (c.Me == null || c.Row == c.Me) return new Cell(None, CellTone.Muted);
            if (!c.Race)
                return c.Row.BestLap > 0 && c.Me.BestLap > 0 ? new Cell(Seconds(c.Me.BestLap - c.Row.BestLap, c, true))
                    : new Cell(None, CellTone.Muted);
            int laps = c.Me.LapsBehind - c.Row.LapsBehind;
            if (laps != 0) return new Cell((laps > 0 ? "+" : "-") + Math.Abs(laps) + "L", CellTone.Muted);
            return new Cell(Seconds(c.Me.GapToLeader - c.Row.GapToLeader, c, true));
        }

        /// <summary>Their lap <paramref name="back"/> laps ago against yours: positive (green) when yours was quicker.</summary>
        private static Cell Delta(ColumnContext c, int back)
        {
            if (c.Me == null || c.Row == c.Me) return new Cell("", CellTone.Muted);
            double[] theirs = c.Row.RecentLaps, mine = c.Me.RecentLaps;
            if (theirs == null || mine == null || theirs.Length <= back || mine.Length <= back) return new Cell(None, CellTone.Muted);
            double delta = theirs[back] - mine[back];
            return new Cell(Seconds(delta, c, true), delta > 0.05 ? CellTone.Good : delta < -0.05 ? CellTone.Bad : CellTone.Muted);
        }
    }
}
