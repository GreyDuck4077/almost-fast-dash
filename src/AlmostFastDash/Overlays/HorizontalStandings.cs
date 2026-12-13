using System;
using System.Collections.Generic;
using System.Drawing;
using System.Globalization;
using System.Linq;

namespace AlmostFastDash.Overlays
{
    /// <summary>One car in the horizontal standings, as text ready to draw.</summary>
    internal sealed class TickerCar
    {
        public string Position = "", Number = "", Name = "", Gap = "";
        public Color ClassColor = Color.Gray;
        public bool IsPlayer, InPits;
        public CellTone GapTone;

        public string Key => string.Join("|", Position, Number, Name, Gap, ClassColor.ToArgb(), IsPlayer, InPits, GapTone);

        /// <summary>
        /// The cars to show for a moment of the session: your class (or everyone), in order, <paramref name="count"/> of
        /// them with you in the middle where there's room. Gaps are to the car ahead, or to you (+ for a car ahead of you).
        /// </summary>
        public static List<TickerCar> Pick(TelemetrySnapshot t, int count, bool classOnly, bool toYou, out string label)
        {
            label = "";
            var cars = new List<TickerCar>();
            StandingsEntry[] all = t?.Standings ?? new StandingsEntry[0];
            if (all.Length == 0) return cars;
            StandingsEntry me = all.FirstOrDefault(r => r.IsPlayer);
            List<StandingsEntry> field = (classOnly && me != null ? all.Where(r => r.ClassName == me.ClassName) : all)
                .OrderBy(r => r.Position).ToList();
            bool byClass = classOnly && me != null && all.Any(r => r.ClassName != me.ClassName);
            label = byClass ? (me.ClassName ?? "").ToUpperInvariant() : "LAP " + (t.LapsCompleted + 1) +
                (t.TotalLaps > 0 && t.TotalLaps < 10000 ? "/" + t.TotalLaps : "");
            int mine = me == null ? 0 : field.IndexOf(me);
            int first = Math.Max(0, Math.Min(field.Count - count, mine - count / 2));
            for (int i = first; i < Math.Min(field.Count, first + count); i++)
            {
                StandingsEntry r = field[i];
                var car = new TickerCar
                {
                    Position = (byClass ? r.ClassPosition : r.Position).ToString(CultureInfo.InvariantCulture),
                    Number = "#" + r.CarNumber,
                    Name = TowerModel.FormatName(r.Name, "LAST"),
                    ClassColor = r.ClassColor,
                    IsPlayer = r.IsPlayer,
                    InPits = r.InPits
                };
                if (toYou && me != null)
                {
                    if (r.IsPlayer) car.Gap = "";
                    else
                    {
                        int laps = r.LapsBehind - me.LapsBehind;
                        double gap = me.GapToLeader - r.GapToLeader;
                        car.Gap = laps != 0 ? (laps < 0 ? "+" : "-") + Math.Abs(laps) + "L" : (gap >= 0 ? "+" : "-") + Math.Abs(gap).ToString("0.0", CultureInfo.InvariantCulture);
                        car.GapTone = CellTone.Muted;
                    }
                }
                else
                {
                    StandingsEntry ahead = field.IndexOf(r) > 0 ? field[field.IndexOf(r) - 1] : null;
                    if (ahead == null) car.Gap = "LEADER";
                    else if (r.LapsBehind > ahead.LapsBehind) car.Gap = "+" + (r.LapsBehind - ahead.LapsBehind) + "L";
                    else car.Gap = "+" + Math.Max(0, r.GapToLeader - ahead.GapToLeader).ToString("0.0", CultureInfo.InvariantCulture);
                    car.GapTone = CellTone.Muted;
                }
                cars.Add(car);
            }
            return cars;
        }
    }

    /// <summary>
    /// The horizontal standings over the game: the cars around you as a strip of tiles, as along the top of a race
    /// broadcast, each with its place, class colour, name and gap; yours in iRacing yellow.
    /// </summary>
    internal sealed class HorizontalStandingsPanel : OverlayPanel
    {
        private const int LabelWidth = 78, CarWidth = 122, Height = 44, Gap = 2, PositionWidth = 26;
        private int _count = 9;
        private bool _classOnly = true, _toYou;
        private string _labelDrawn;
        private string[] _drawn = new string[0];

        public override string PlaceKey => "Ticker";
        public override string Title => "Horizontal standings";
        public override Size BaseSize => new Size(LabelWidth + _count * (CarWidth + Gap), Height);

        public override bool HasData(TelemetrySnapshot snapshot) => base.HasData(snapshot) && snapshot.Standings.Length > 0;

        protected override string Apply(GeneralSettings general)
        {
            _count = Math.Max(5, Math.Min(13, general.TickerCars));
            _classOnly = general.TickerClassOnly;
            _toYou = general.TickerGap == "You";
            return _count.ToString(CultureInfo.InvariantCulture);
        }

        protected override void Forget()
        {
            _labelDrawn = null;
            _drawn = new string[_count];
        }

        protected override void DrawChanges(Graphics g, TelemetrySnapshot data, bool demo, ref Rectangle changed)
        {
            List<TickerCar> cars = TickerCar.Pick(data, _count, _classOnly, _toYou, out string label);
            if (label + Opacity != _labelDrawn)
            {
                _labelDrawn = label + Opacity;
                var area = new RectangleF(0, 0, LabelWidth, Height);
                changed = Union(changed, Clear(g, area));
                Fill(g, Back(OverlayColors.HeaderBack, 245), area);
                Fill(g, OverlayColors.Accent, new RectangleF(0, 0, 3, Height));
                DrawText(g, label, Bold, OverlayColors.Text, new RectangleF(8, 0, LabelWidth - 12, Height), StringAlignment.Center);
            }
            for (int i = 0; i < _count; i++)
            {
                TickerCar car = i < cars.Count ? cars[i] : null;
                string key = car == null ? "" : car.Key + Opacity;
                if (key == _drawn[i]) continue;
                _drawn[i] = key;
                var tile = new RectangleF(LabelWidth + Gap + i * (CarWidth + Gap), 0, CarWidth, Height);
                changed = Union(changed, Clear(g, tile));
                if (car != null) DrawCar(g, car, tile);
            }
        }

        private void DrawCar(Graphics g, TickerCar car, RectangleF tile)
        {
            bool mine = car.IsPlayer;
            Color text = mine ? OverlayColors.MineText : OverlayColors.Text, muted = mine ? OverlayColors.MineText : OverlayColors.Secondary;
            Fill(g, mine ? Color.FromArgb(240, OverlayColors.Mine) : Back(OverlayColors.RowBack, 235), tile);
            if (!mine) Fill(g, Back(OverlayColors.Cell, 245), new RectangleF(tile.X, tile.Y, PositionWidth, tile.Height));
            DrawText(g, car.Position, Bold, text, new RectangleF(tile.X, tile.Y, PositionWidth, tile.Height), StringAlignment.Center);
            Fill(g, car.ClassColor, new RectangleF(tile.X + PositionWidth, tile.Y, 3, tile.Height));
            float x = tile.X + PositionWidth + 8, w = tile.Right - x - 6;
            DrawText(g, car.Name, Bold, text, new RectangleF(x, tile.Y + 3, w, 20), StringAlignment.Near);
            DrawText(g, car.Number, Small, muted, new RectangleF(x, tile.Y + 22, 40, 18), StringAlignment.Near);
            if (car.InPits)
            {
                var badge = new RectangleF(x + 38, tile.Y + 25, 26, 13);
                Fill(g, OverlayColors.Accent, badge);
                DrawText(g, "PIT", Badge, Color.White, badge, StringAlignment.Center);
            }
            Color gap = mine ? OverlayColors.MineText : car.GapTone == CellTone.Good ? OverlayColors.Good
                : car.GapTone == CellTone.Bad ? OverlayColors.Bad : OverlayColors.Secondary;
            DrawText(g, car.Gap, Regular, gap, new RectangleF(x + 40, tile.Y + 22, w - 40, 18), StringAlignment.Far);
        }
    }
}
