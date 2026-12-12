using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.Linq;

namespace AlmostFastDash.Overlays
{
    /// <summary>
    /// The standings tower: the running order down the side of the screen, as on a race broadcast, in iRacing's look
    /// (#1B1B24 rows, Roboto, your row in iRacing yellow). Drawn into a see-through bitmap at the size it shows on
    /// screen, so the text stays sharp; only the header and rows whose text changed are drawn again.
    /// </summary>
    internal sealed class StandingsTower : IDisposable
    {
        // The layout at scale 1, in pixels: a header, then one row a car with a pixel between rows.
        public const int BaseWidth = 300;
        private const int HeaderHeight = 34, HeaderGap = 2, RowHeight = 26, RowGap = 1;
        private const int PositionWidth = 32, StripeWidth = 3, NumberLeft = 38, NumberWidth = 30, NameLeft = 74, GapWidth = 70;

        private static readonly Color Header = Color.FromArgb(240, 14, 14, 19), Row = Color.FromArgb(232, 27, 27, 36),
            RowAlternate = Color.FromArgb(232, 32, 32, 42), PositionCell = Color.FromArgb(240, 36, 36, 46),
            Mine = Color.FromArgb(240, 255, 204, 0), MineText = Color.FromArgb(18, 18, 24), Accent = Color.FromArgb(61, 123, 247),
            Text = Color.FromArgb(244, 244, 244), Secondary = Color.FromArgb(176, 176, 186), Tertiary = Color.FromArgb(140, 140, 152);

        private readonly int _rows;
        private float _scale;
        private Bitmap _bitmap;
        private Font _bold, _regular, _small, _badge;
        private string _headerDrawn;
        private string[] _rowsDrawn;

        public StandingsTower(int rows)
        {
            _rows = Math.Max(1, rows);
            _rowsDrawn = new string[_rows];
        }

        /// <summary>The tower's shape at scale 1, which its window keeps.</summary>
        public static Size BaseSize(int rows) => new Size(BaseWidth, HeaderHeight + HeaderGap + rows * (RowHeight + RowGap) - RowGap);

        /// <summary>The last frame drawn; reused, so it's to be copied before the next.</summary>
        public Bitmap Frame => _bitmap;

        /// <summary>What changed in the last frame drawn.</summary>
        public Rectangle Changed { get; private set; }

        /// <summary>
        /// Draws what's different from last time for <paramref name="model"/> at <paramref name="width"/> pixels wide.
        /// False when nothing changed: the frame on screen is still right.
        /// </summary>
        public bool Draw(TowerModel model, int width)
        {
            float scale = Math.Max(0.4f, width / (float)BaseWidth);
            if (_bitmap == null || Math.Abs(scale - _scale) > 0.001f) Rebuild(scale);
            Rectangle changed = Rectangle.Empty;
            using (Graphics g = Graphics.FromImage(_bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(_scale, _scale);
                string header = model.Title + "|" + model.GapLabel;
                if (header != _headerDrawn)
                {
                    _headerDrawn = header;
                    changed = Union(changed, Clear(g, new RectangleF(0, 0, BaseWidth, HeaderHeight)));
                    DrawHeader(g, model);
                }
                for (int i = 0; i < _rows; i++)
                {
                    TowerRow row = i < model.Rows.Count ? model.Rows[i] : null;
                    string key = row?.Key ?? "";
                    if (key == _rowsDrawn[i]) continue;
                    _rowsDrawn[i] = key;
                    var area = new RectangleF(0, RowTop(i), BaseWidth, RowHeight);
                    changed = Union(changed, Clear(g, area));
                    if (row != null) DrawRow(g, row, area, i, model.Multiclass);
                }
            }
            Changed = changed;
            return !changed.IsEmpty;
        }

        private static float RowTop(int i) => HeaderHeight + HeaderGap + i * (RowHeight + RowGap);

        private void Rebuild(float scale)
        {
            _scale = scale;
            _bitmap?.Dispose();
            Size size = BaseSize(_rows);
            _bitmap = new Bitmap((int)Math.Ceiling(size.Width * scale), (int)Math.Ceiling(size.Height * scale), PixelFormat.Format32bppArgb);
            _headerDrawn = null;
            _rowsDrawn = new string[_rows];
            if (_bold == null)
            {
                FontFamily roboto = EmbeddedFonts.Roboto;
                // Sizes in pixels at scale 1; the graphics' scale makes them sharp at any size.
                _bold = new Font(roboto, 13f, FontStyle.Bold, GraphicsUnit.Pixel);
                _regular = new Font(roboto, 13f, FontStyle.Regular, GraphicsUnit.Pixel);
                _small = new Font(roboto, 11f, FontStyle.Regular, GraphicsUnit.Pixel);
                _badge = new Font(roboto, 10f, FontStyle.Bold, GraphicsUnit.Pixel);
            }
        }

        /// <summary>Clears an area to see-through; returns it in the bitmap's pixels.</summary>
        private Rectangle Clear(Graphics g, RectangleF area)
        {
            var pixels = Rectangle.FromLTRB((int)Math.Floor(area.Left * _scale), (int)Math.Floor(area.Top * _scale),
                (int)Math.Ceiling(area.Right * _scale), (int)Math.Ceiling(area.Bottom * _scale));
            pixels.Intersect(new Rectangle(Point.Empty, _bitmap.Size));
            GraphicsState state = g.Save();
            g.ResetTransform();
            g.CompositingMode = CompositingMode.SourceCopy;
            using (var clear = new SolidBrush(Color.Transparent)) g.FillRectangle(clear, pixels);
            g.Restore(state);
            return pixels;
        }

        private static Rectangle Union(Rectangle a, Rectangle b) => a.IsEmpty ? b : b.IsEmpty ? a : Rectangle.Union(a, b);

        private void DrawHeader(Graphics g, TowerModel model)
        {
            using (var back = new SolidBrush(Header)) g.FillRectangle(back, 0, 0, BaseWidth, HeaderHeight);
            using (var strip = new SolidBrush(Accent)) g.FillRectangle(strip, 0, 0, BaseWidth, 3);
            DrawText(g, model.Title, _bold, Text, new RectangleF(10, 3, BaseWidth - 100, HeaderHeight - 3), StringAlignment.Near);
            DrawText(g, model.GapLabel, _small, Tertiary, new RectangleF(BaseWidth - 100, 3, 92, HeaderHeight - 3), StringAlignment.Far);
        }

        private void DrawRow(Graphics g, TowerRow row, RectangleF area, int index, bool multiclass)
        {
            Color back = row.IsPlayer ? Mine : index % 2 == 0 ? Row : RowAlternate;
            Color text = row.IsPlayer ? MineText : Text, muted = row.IsPlayer ? MineText : Secondary;
            using (var brush = new SolidBrush(back)) g.FillRectangle(brush, area);
            if (!row.IsPlayer)
                using (var cell = new SolidBrush(PositionCell)) g.FillRectangle(cell, area.X, area.Y, PositionWidth, area.Height);
            DrawText(g, row.Position, _bold, text, new RectangleF(area.X, area.Y, PositionWidth, area.Height), StringAlignment.Center);
            if (multiclass)
                using (var stripe = new SolidBrush(row.ClassColor)) g.FillRectangle(stripe, PositionWidth, area.Y, StripeWidth, area.Height);
            // A jump in places (the leaders, then the cars around you): a line across the top of the row.
            if (row.Jump)
                using (var line = new SolidBrush(Accent)) g.FillRectangle(line, area.X, area.Y, BaseWidth, 2);
            DrawText(g, row.Number, _small, muted, new RectangleF(NumberLeft, area.Y, NumberWidth, area.Height), StringAlignment.Far);
            DrawText(g, row.Name, _bold, text, new RectangleF(NameLeft, area.Y, BaseWidth - NameLeft - GapWidth - 4, area.Height),
                StringAlignment.Near);
            var gap = new RectangleF(BaseWidth - GapWidth - 6, area.Y, GapWidth, area.Height);
            if (row.InPits)
            {
                // In the pits: a blue badge where the gap goes.
                var badge = new RectangleF(gap.Right - 30, area.Y + 6, 30, area.Height - 12);
                using (var fill = new SolidBrush(Accent)) g.FillRectangle(fill, badge);
                DrawText(g, "PIT", _badge, Color.White, badge, StringAlignment.Center);
            }
            else DrawText(g, row.Gap, _regular, row.GapMuted ? muted : text, gap, StringAlignment.Far);
        }

        private static void DrawText(Graphics g, string value, Font font, Color color, RectangleF area, StringAlignment align)
        {
            if (string.IsNullOrEmpty(value)) return;
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat(StringFormatFlags.NoWrap)
                { Alignment = align, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(value, font, brush, area, format);
        }

        public void Dispose()
        {
            _bitmap?.Dispose();
            _bold?.Dispose();
            _regular?.Dispose();
            _small?.Dispose();
            _badge?.Dispose();
        }
    }

    /// <summary>What the tower shows: its header and its rows, as text ready to draw.</summary>
    internal sealed class TowerModel
    {
        public string Title = "", GapLabel = "";
        public bool Multiclass;
        public List<TowerRow> Rows = new List<TowerRow>();

        /// <summary>
        /// The tower for a moment of the session: the field (your class only, if asked), cut to <paramref name="rows"/>
        /// with the leaders and the cars around you when it's longer, and each car's gap to the car ahead or the leader.
        /// </summary>
        public static TowerModel From(TelemetrySnapshot t, int rows, bool interval, bool classOnly)
        {
            var model = new TowerModel();
            StandingsEntry[] all = t?.Standings ?? new StandingsEntry[0];
            StandingsEntry me = all.FirstOrDefault(r => r.IsPlayer);
            model.Multiclass = !classOnly && all.Select(r => r.ClassName ?? "").Distinct().Count() > 1;
            StandingsEntry[] field = classOnly && me != null
                ? all.Where(r => r.ClassName == me.ClassName).OrderBy(r => r.ClassPosition).ToArray() : all;
            bool race = t != null && (t.ProgressMode == SessionProgressMode.LapRace || t.ProgressMode == SessionProgressMode.TimedRace);
            model.Title = HeaderText(t, field);
            model.GapLabel = race ? (interval ? "INTERVAL" : "GAP") : "BEST LAP";

            foreach (int i in Pick(field, rows, Array.IndexOf(field, me)))
            {
                StandingsEntry row = field[i];
                var shown = new TowerRow
                {
                    Position = (classOnly ? row.ClassPosition : row.Position).ToString(CultureInfo.InvariantCulture),
                    Number = string.IsNullOrEmpty(row.CarNumber) ? "" : "#" + row.CarNumber,
                    Name = Surname(row.Name),
                    ClassColor = row.ClassColor,
                    IsPlayer = row.IsPlayer,
                    InPits = row.InPits && race,
                    Jump = model.Rows.Count > 0 && i != model._lastIndex + 1
                };
                if (race) shown.Gap = RaceGap(field, i, interval, out shown.GapMuted);
                else shown.Gap = LapGap(field, i, out shown.GapMuted);
                model._lastIndex = i;
                model.Rows.Add(shown);
            }
            return model;
        }

        // The field index of the last row added, to see a jump in places.
        private int _lastIndex = -1;

        /// <summary>
        /// Which places show: everyone when they fit; otherwise the leaders, then the car ahead of you, you and the car
        /// behind (or, last, the two ahead of you).
        /// </summary>
        internal static IEnumerable<int> Pick(StandingsEntry[] field, int rows, int mine)
        {
            int count = field.Length;
            if (count <= rows || mine < rows - 1) return Enumerable.Range(0, Math.Min(count, rows));
            int around = Math.Min(3, rows - 1);
            int last = Math.Min(count - 1, mine + 1), first = last - around + 1;
            return Enumerable.Range(0, rows - around).Concat(Enumerable.Range(first, around));
        }

        private static string HeaderText(TelemetrySnapshot t, StandingsEntry[] field)
        {
            if (t == null) return "";
            switch (t.ProgressMode)
            {
                case SessionProgressMode.LapRace:
                {
                    int leaderLap = field.Length > 0 ? field[0].Laps + 1 : t.LapsCompleted + 1;
                    return t.TotalLaps > 0
                        ? "LAP " + Math.Min(leaderLap, t.TotalLaps) + " / " + t.TotalLaps
                        : "LAP " + leaderLap;
                }
                case SessionProgressMode.TimedRace:
                    return Clock(t.SessionSecondsRemaining) + " LEFT";
                default:
                    return t.SessionSecondsRemaining > 0 && t.SessionSecondsRemaining < 86400
                        ? "SESSION · " + Clock(t.SessionSecondsRemaining) : "SESSION";
            }
        }

        private static string Clock(double seconds)
        {
            var span = TimeSpan.FromSeconds(Math.Max(0, Math.Floor(seconds)));
            return span.TotalHours >= 1 ? ((int)span.TotalHours).ToString(CultureInfo.InvariantCulture) + span.ToString("\\:mm\\:ss")
                : span.ToString("m\\:ss");
        }

        /// <summary>In a race: the interval to the car ahead (or the gap to the leader), or laps down.</summary>
        private static string RaceGap(StandingsEntry[] field, int i, bool interval, out bool muted)
        {
            muted = false;
            StandingsEntry row = field[i], leader = field[0];
            if (i == 0)
            {
                muted = true;
                return interval ? "LEADER" : "";
            }
            int lapsDown = row.LapsBehind - leader.LapsBehind;
            int lapsToAhead = row.LapsBehind - field[i - 1].LapsBehind;
            if (interval ? lapsToAhead > 0 : lapsDown > 0)
            {
                int laps = interval ? lapsToAhead : lapsDown;
                return "+" + laps + (laps == 1 ? " LAP" : " LAPS");
            }
            double gap = interval ? row.GapToLeader - field[i - 1].GapToLeader : row.GapToLeader - leader.GapToLeader;
            if (gap <= 0) return "";
            return "+" + gap.ToString(gap >= 60 ? "0" : "0.0", CultureInfo.InvariantCulture);
        }

        /// <summary>Outside a race: the leader's best lap, and everyone else's distance from it.</summary>
        private static string LapGap(StandingsEntry[] field, int i, out bool muted)
        {
            muted = false;
            StandingsEntry row = field[i], leader = field[0];
            if (row.BestLap <= 0)
            {
                muted = true;
                return "NO TIME";
            }
            if (i == 0 || leader.BestLap <= 0)
            {
                var span = TimeSpan.FromSeconds(row.BestLap);
                return ((int)span.TotalMinutes).ToString(CultureInfo.InvariantCulture) + ":" +
                    (row.BestLap % 60).ToString("00.000", CultureInfo.InvariantCulture);
            }
            return "+" + (row.BestLap - leader.BestLap).ToString("0.000", CultureInfo.InvariantCulture);
        }

        /// <summary>A broadcast-style name: the surname in capitals ("Max Verstappen" → VERSTAPPEN).</summary>
        internal static string Surname(string name)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            string[] parts = name.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string last = parts[parts.Length - 1];
            // A trailing number iRacing adds to tell two people of the same name apart stays with the surname.
            if (parts.Length > 1 && last.All(char.IsDigit)) last = parts[parts.Length - 2] + " " + last;
            return last.ToUpperInvariant();
        }
    }

    internal sealed class TowerRow
    {
        public string Position = "", Number = "", Name = "", Gap = "";
        public Color ClassColor = Color.Gray;
        public bool IsPlayer, InPits, Jump, GapMuted;

        /// <summary>Everything the row shows: it's drawn again only when this changes.</summary>
        public string Key => string.Join("|", Position, Number, Name, Gap, ClassColor.ToArgb(), IsPlayer, InPits, Jump, GapMuted);
    }
}
