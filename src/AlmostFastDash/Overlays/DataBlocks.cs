using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;

namespace AlmostFastDash.Overlays
{
    /// <summary>One kind of data block: its label, what it's called in the list, and how its value is written.</summary>
    internal sealed class DataBlock
    {
        public string Id, Label, Name, Description;
        public bool DefaultOn;
        /// <summary>The value, and a tone for it (green, red, purple), for a moment of the session.</summary>
        public Func<TelemetrySnapshot, UnitSystem, Cell> Value;
    }

    /// <summary>Every data block there is, in the order the list starts with.</summary>
    internal static class DataBlockCatalog
    {
        private static string N(double value, string format) =>
            double.IsNaN(value) || double.IsInfinity(value) ? "--" : value.ToString(format, CultureInfo.InvariantCulture);

        private static Cell C(string text, CellTone tone = CellTone.Text) => new Cell { Text = text, Tone = tone };

        private static string Lap(double seconds) => seconds > 0 ? LapLogPanel.LapTime(seconds) : "-:--.---";

        private static string Clock(double seconds)
        {
            if (seconds <= 0 || double.IsNaN(seconds)) return "--:--";
            var span = TimeSpan.FromSeconds(seconds);
            return span.TotalHours >= 1 ? ((int)span.TotalHours) + ":" + span.ToString("mm\\:ss") : span.ToString("mm\\:ss");
        }

        private static string Temp(double celsius, UnitSystem u) =>
            double.IsNaN(celsius) ? "--" : N(u.Temperature(celsius), "0") + u.TemperatureLabel;

        public static readonly List<DataBlock> All = new List<DataBlock>
        {
            new DataBlock { Id = "position", Label = "POSITION", Name = "Position", Description = "Your place, and the cars in the session.",
                DefaultOn = true, Value = (t, u) => C(t.Position > 0 ? "P" + t.Position + (t.TotalStarters > 0 ? " / " + t.TotalStarters : "") : "--") },
            new DataBlock { Id = "classpos", Label = "CLASS", Name = "Class position", Description = "Your place in your class.",
                Value = (t, u) => C(t.ClassPosition > 0 ? "P" + t.ClassPosition : "--") },
            new DataBlock { Id = "lap", Label = "LAP", Name = "Lap", Description = "The lap you're on, and of how many in a race of laps.",
                DefaultOn = true, Value = (t, u) => C((t.LapsCompleted + 1) + (t.TotalLaps > 0 && t.TotalLaps < 10000 ? " / " + t.TotalLaps : "")) },
            new DataBlock { Id = "remaining", Label = "REMAINING", Name = "Time left", Description = "Time left in the session, or laps left in a race of laps.",
                DefaultOn = true, Value = (t, u) => C(t.ProgressMode == SessionProgressMode.LapRace && t.TotalLaps > 0
                    ? Math.Max(0, t.TotalLaps - t.LapsCompleted) + " LAPS" : Clock(t.SessionSecondsRemaining)) },
            new DataBlock { Id = "current", Label = "CURRENT", Name = "Current lap", Description = "The time on the lap you're on.",
                Value = (t, u) => C(Lap(t.CurrentLapSeconds)) },
            new DataBlock { Id = "last", Label = "LAST LAP", Name = "Last lap", Description = "Your last lap: purple when it was your best.",
                DefaultOn = true, Value = (t, u) => C(Lap(t.LastLapSeconds),
                    t.LastLapSeconds > 0 && Math.Abs(t.LastLapSeconds - t.BestLapSeconds) < 0.0005 ? CellTone.Purple : CellTone.Text) },
            new DataBlock { Id = "best", Label = "BEST LAP", Name = "Best lap", Description = "Your best lap this session.",
                DefaultOn = true, Value = (t, u) => C(Lap(t.BestLapSeconds), CellTone.Purple) },
            new DataBlock { Id = "delta", Label = "DELTA", Name = "Delta", Description = "This lap against your best so far: green when you're quicker.",
                Value = (t, u) => C((t.LapDeltaSeconds >= 0 ? "+" : "-") + N(Math.Abs(t.LapDeltaSeconds), "0.00"),
                    t.LapDeltaSeconds < 0 ? CellTone.Good : CellTone.Bad) },
            new DataBlock { Id = "sessionbest", Label = "SESSION BEST", Name = "Session best", Description = "The fastest lap of anyone in your class.",
                Value = (t, u) => C(Lap(t.ClassBestLapSeconds > 0 ? t.ClassBestLapSeconds : t.SessionBestLapSeconds), CellTone.Purple) },
            new DataBlock { Id = "fuel", Label = "FUEL", Name = "Fuel", Description = "Fuel in the tank.",
                DefaultOn = true, Value = (t, u) => C(N(u.Fuel(t.FuelLiters), "0.0") + " " + u.FuelSuffix) },
            new DataBlock { Id = "fuellap", Label = "PER LAP", Name = "Fuel per lap", Description = "Fuel used a lap, on average.",
                Value = (t, u) => C(t.FuelPerLapAverage > 0 ? N(u.Fuel(t.FuelPerLapAverage), "0.00") + " " + u.FuelSuffix : "--") },
            new DataBlock { Id = "fuellaps", Label = "FUEL LAPS", Name = "Laps of fuel", Description = "Laps the fuel in the tank lasts at that rate.",
                DefaultOn = true, Value = (t, u) => C(t.FuelPerLapAverage > 0 ? N(t.FuelLapsLeft, "0.0") : "--",
                    t.FuelPerLapAverage > 0 && t.FuelLapsLeft < t.LapsToGo ? CellTone.Bad : CellTone.Text) },
            new DataBlock { Id = "fueladd", Label = "FUEL TO ADD", Name = "Fuel to add", Description = "Fuel to add to finish the race; 0 when you have enough.",
                Value = (t, u) => C(t.FuelToFinish >= 0 ? N(u.Fuel(t.FuelToFinish), "0.0") + " " + u.FuelSuffix : "--",
                    t.FuelToFinish > 0 ? CellTone.Bad : CellTone.Good) },
            new DataBlock { Id = "speed", Label = "SPEED", Name = "Speed", Description = "Your speed.",
                Value = (t, u) => C(N(u.Speed(t.SpeedMph), "0") + " " + u.SpeedLabel) },
            new DataBlock { Id = "gear", Label = "GEAR", Name = "Gear", Description = "Your gear.",
                Value = (t, u) => C(t.Gear < 0 ? "R" : t.Gear == 0 ? "N" : t.Gear.ToString(CultureInfo.InvariantCulture)) },
            new DataBlock { Id = "rpm", Label = "RPM", Name = "RPM", Description = "Engine speed.",
                Value = (t, u) => C(N(t.EngineRpm, "0")) },
            new DataBlock { Id = "incidents", Label = "INCIDENTS", Name = "Incidents", Description = "Your incident points this session.",
                DefaultOn = true, Value = (t, u) => C(t.IncidentPoints + "x", t.IncidentPoints > 0 ? CellTone.Bad : CellTone.Text) },
            new DataBlock { Id = "tracktemp", Label = "TRACK", Name = "Track temperature", Description = "The track's temperature.",
                DefaultOn = true, Value = (t, u) => C(Temp(t.TrackTempC, u)) },
            new DataBlock { Id = "airtemp", Label = "AIR", Name = "Air temperature", Description = "The air's temperature.",
                Value = (t, u) => C(Temp(t.AirTempC, u)) },
            new DataBlock { Id = "oil", Label = "OIL", Name = "Oil temperature", Description = "The engine oil's temperature.",
                Value = (t, u) => C(Temp(t.OilTempC, u)) },
            new DataBlock { Id = "water", Label = "WATER", Name = "Water temperature", Description = "The engine water's temperature.",
                Value = (t, u) => C(Temp(t.WaterTempC, u)) },
            new DataBlock { Id = "bias", Label = "BRAKE BIAS", Name = "Brake bias", Description = "Brake bias to the front.",
                Value = (t, u) => C(t.BrakeBias > 0 ? N(t.BrakeBias, "0.0") + "%" : "--") },
            new DataBlock { Id = "tc", Label = "TC", Name = "Traction control", Description = "The traction control setting, in cars with one.",
                Value = (t, u) => C(t.TractionControl >= 0 ? N(t.TractionControl, "0") : "--") },
            new DataBlock { Id = "abs", Label = "ABS", Name = "ABS", Description = "The ABS setting, in cars with one.",
                Value = (t, u) => C(t.Abs >= 0 ? N(t.Abs, "0") : "--") },
            new DataBlock { Id = "irating", Label = "IRATING", Name = "iRating", Description = "Your iRating, and its estimated change were the race to end now.",
                Value = (t, u) =>
                {
                    StandingsEntry me = t.Standings.FirstOrDefault(r => r.IsPlayer);
                    double change = me?.IRatingChange ?? 0;
                    string text = t.PlayerIRating > 0 ? t.PlayerIRating.ToString(CultureInfo.InvariantCulture) : "--";
                    if (me != null && Math.Abs(change) >= 0.5) text += (change > 0 ? " +" : " ") + change.ToString("0", CultureInfo.InvariantCulture);
                    return C(text, change > 0.5 ? CellTone.Good : change < -0.5 ? CellTone.Bad : CellTone.Text);
                } },
        };

        public static DataBlock Find(string id) => All.FirstOrDefault(b => b.Id == id);

        /// <summary>The saved list with any block it doesn't have added at the end, and any it no longer knows taken out.</summary>
        public static List<TowerColumn> Normalize(List<TowerColumn> saved)
        {
            var list = (saved ?? new List<TowerColumn>()).Where(c => c != null && Find(c.Id) != null)
                .GroupBy(c => c.Id).Select(g => g.First()).ToList();
            foreach (DataBlock b in All)
                if (list.All(c => c.Id != b.Id)) list.Add(new TowerColumn { Id = b.Id, On = (saved == null || saved.Count == 0) && b.DefaultOn });
            return list;
        }
    }

    /// <summary>
    /// Data blocks over the game: the numbers you pick as tiles, a small label over each value, as many to a row as you
    /// choose. Ten times a second, only the tiles whose value changed are drawn again.
    /// </summary>
    internal sealed class DataBlocksPanel : OverlayPanel
    {
        private const int TileWidth = 104, TileHeight = 48, Gap = 2;
        private readonly List<DataBlock> _blocks = new List<DataBlock>();
        private int _perRow = 4;
        private UnitSystem _units = UnitSystem.Default;
        private string[] _drawn = new string[0];

        public override string PlaceKey => "DataBlocks";
        public override string Title => "Data blocks";
        public override int RefreshMilliseconds => 100;

        private int Columns => Math.Max(1, Math.Min(_perRow, _blocks.Count));
        private int Rows => Math.Max(1, (_blocks.Count + _perRow - 1) / _perRow);

        public override Size BaseSize => new Size(Columns * (TileWidth + Gap) - Gap, Rows * (TileHeight + Gap) - Gap);

        protected override string Apply(GeneralSettings general)
        {
            _perRow = Math.Max(1, Math.Min(8, general.DataBlocksPerRow));
            _units = new UnitSystem(general);
            _blocks.Clear();
            foreach (TowerColumn c in DataBlockCatalog.Normalize(general.DataBlocks))
                if (c.On) _blocks.Add(DataBlockCatalog.Find(c.Id));
            if (_blocks.Count == 0) _blocks.Add(DataBlockCatalog.Find("position"));
            return _perRow + "|" + string.Join(",", _blocks.Select(b => b.Id));
        }

        protected override void Forget() => _drawn = new string[_blocks.Count];

        protected override void DrawChanges(Graphics g, TelemetrySnapshot data, bool demo, ref Rectangle changed)
        {
            TelemetrySnapshot t = demo ? DemoDriving.Now(data) : data;
            for (int i = 0; i < _blocks.Count; i++)
            {
                DataBlock block = _blocks[i];
                Cell value = block.Value(t, _units);
                string key = value.Text + "|" + value.Tone + "|" + Opacity;
                if (key == _drawn[i]) continue;
                _drawn[i] = key;
                var tile = new RectangleF(i % _perRow * (TileWidth + Gap), i / _perRow * (TileHeight + Gap), TileWidth, TileHeight);
                changed = Union(changed, Clear(g, tile));
                Fill(g, Back(OverlayColors.RowBack, 240), tile);
                Fill(g, Back(OverlayColors.Accent, 255), new RectangleF(tile.X, tile.Y, tile.Width, 2));
                DrawText(g, block.Label, Badge, OverlayColors.Tertiary, new RectangleF(tile.X + 8, tile.Y + 4, tile.Width - 16, 14),
                    StringAlignment.Near);
                DrawText(g, value.Text, Value, Tone(value.Tone), new RectangleF(tile.X + 8, tile.Y + 18, tile.Width - 12, 26),
                    StringAlignment.Near);
            }
        }

        private Font _value;
        private Font Value => _value ?? (_value = new Font(EmbeddedFonts.Roboto, 18f, FontStyle.Bold, GraphicsUnit.Pixel));

        private static Color Tone(CellTone tone)
        {
            switch (tone)
            {
                case CellTone.Muted: return OverlayColors.Tertiary;
                case CellTone.Purple: return OverlayColors.Purple;
                case CellTone.Good: return OverlayColors.Good;
                case CellTone.Bad: return OverlayColors.Bad;
                default: return OverlayColors.Text;
            }
        }

        public override void Dispose()
        {
            base.Dispose();
            _value?.Dispose();
        }
    }

    /// <summary>
    /// Demo mode's driving for the data blocks: the demo race with speed, gear, revs and the lap clock moving through a
    /// made-up lap, so the tiles can be seen changing.
    /// </summary>
    internal static class DemoDriving
    {
        private static TelemetrySnapshot _snapshot;

        public static TelemetrySnapshot Now(TelemetrySnapshot race)
        {
            double clock = Environment.TickCount / 1000.0;
            double lap = clock % 87.5;
            // Speed rising down a straight and falling into a corner, about every 12 seconds.
            double phase = clock % 12 / 12;
            double mph = phase < 0.7 ? 70 + 80 * phase / 0.7 : 150 - 80 * (phase - 0.7) / 0.3;
            int gear = Math.Max(2, Math.Min(6, (int)(mph / 25)));
            double rpm = 4200 + (mph - gear * 25) / 25 * 3000;
            int laps = (int)(clock / 87.5) % 18;
            var t = new TelemetrySnapshot(true, gear, mph, RacingFlag.None, BlindSpotZone.None, BlindSpotZone.None, 0.4,
                SessionProgressMode.LapRace, 0, 0, laps, 18, 10, 2, 24.3 - laps * 0.6, lap, -0.18 + phase * 0.3,
                "", 0, "", 0, 22, false, 87.932, 87.521, 88.204, new bool[18], 0, 6, rpm);
            IRacingTelemetrySource.WithPreviewExtras(t);
            t.Standings = race?.Standings ?? new StandingsEntry[0];
            t.TrackTempC = 31.4;
            t.AirTempC = 22.1;
            t.OilTempC = 104;
            t.WaterTempC = 88;
            t.ClassPosition = 10;
            t.ClassBestLapSeconds = 87.454;
            _snapshot = t;
            return _snapshot;
        }
    }
}
