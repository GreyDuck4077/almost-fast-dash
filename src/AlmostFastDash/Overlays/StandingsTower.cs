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
    /// The tower's shape and options, from Settings: its columns in order, its lines, how names and gaps are written and
    /// how solid it is. Two layouts with the same <see cref="Signature"/> draw to the same size.
    /// </summary>
    internal sealed class TowerLayout
    {
        // At scale 1, in pixels.
        public const int HeaderHeight = 30, LabelHeight = 18, LineHeight = 26, LineGap = 1;
        public const int PositionWidth = 30, StripeWidth = 3, NumberWidth = 34, NameWidth = 128, Padding = 8;

        public List<StandingsColumn> Columns = new List<StandingsColumn>();
        public int Lines = 20, OtherLeaders = 3, Decimals = 1, Opacity = 92;
        public bool ClassOnly, Sign = true;
        public string Names = "LAST";

        public static TowerLayout From(GeneralSettings general)
        {
            var layout = new TowerLayout
            {
                Lines = Math.Max(10, Math.Min(40, general.TowerRows)),
                OtherLeaders = Math.Max(1, Math.Min(3, general.TowerOtherLeaders)),
                ClassOnly = general.TowerClassOnly,
                Decimals = general.TowerDecimals >= 2 ? 2 : 1,
                Sign = general.TowerSign,
                Opacity = Math.Max(0, Math.Min(100, general.TowerOpacity)),
                Names = general.TowerNames ?? "LAST"
            };
            foreach (TowerColumn c in StandingsColumns.Normalize(general.TowerColumns))
                if (c.On) layout.Columns.Add(StandingsColumns.Find(c.Id));
            return layout;
        }

        /// <summary>The columns' left edges, after the name.</summary>
        public int ColumnsLeft => PositionWidth + StripeWidth + 4 + NumberWidth + 6 + NameWidth;

        public int Width => ColumnsLeft + Columns.Sum(c => c.Width) + Padding;

        public int Height => HeaderHeight + LabelHeight + Lines * (LineHeight + LineGap);

        /// <summary>What decides its size: the window is made again when this changes.</summary>
        public string Signature => Lines + "|" + string.Join(",", Columns.Select(c => c.Id));
    }

    /// <summary>
    /// The standings tower: the running order down the side of the screen, as on a race broadcast, in iRacing's look
    /// (#1B1B24 rows, Roboto, your row in iRacing yellow): the columns you pick, each class in its own block headed with
    /// its size and strength of field, your class last and your own row always in view. Drawn into a see-through bitmap
    /// at the size it shows on screen, so the text stays sharp; only the lines whose text changed are drawn again.
    /// </summary>
    internal sealed class StandingsTower : IDisposable
    {
        private static readonly Color HeaderBack = Color.FromArgb(14, 14, 19), RowBack = Color.FromArgb(27, 27, 36),
            RowAlternate = Color.FromArgb(32, 32, 42), PositionCell = Color.FromArgb(36, 36, 46), ClassBack = Color.FromArgb(20, 20, 27),
            Mine = Color.FromArgb(255, 204, 0), MineText = Color.FromArgb(18, 18, 24), Accent = Color.FromArgb(61, 123, 247),
            Text = Color.FromArgb(244, 244, 244), Secondary = Color.FromArgb(176, 176, 186), Tertiary = Color.FromArgb(140, 140, 152),
            Purple = Color.FromArgb(180, 124, 255), Good = Color.FromArgb(82, 224, 82), Bad = Color.FromArgb(255, 99, 69);

        private readonly TowerLayout _layout;
        private float _scale;
        private Bitmap _bitmap;
        private Font _bold, _regular, _small, _badge;
        private string _headerDrawn;
        private string[] _linesDrawn;

        public StandingsTower(TowerLayout layout)
        {
            _layout = layout;
            _linesDrawn = new string[layout.Lines];
        }

        /// <summary>The tower's shape at scale 1, which its window keeps.</summary>
        public Size BaseSize => new Size(_layout.Width, _layout.Height);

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
            float scale = Math.Max(0.4f, width / (float)_layout.Width);
            if (_bitmap == null || Math.Abs(scale - _scale) > 0.001f) Rebuild(scale);
            Rectangle changed = Rectangle.Empty;
            using (Graphics g = Graphics.FromImage(_bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(_scale, _scale);
                if (model.Title != _headerDrawn)
                {
                    _headerDrawn = model.Title;
                    changed = Union(changed, Clear(g, new RectangleF(0, 0, _layout.Width, TowerLayout.HeaderHeight + TowerLayout.LabelHeight)));
                    DrawHeader(g, model);
                }
                for (int i = 0; i < _layout.Lines; i++)
                {
                    TowerLine line = i < model.Lines.Count ? model.Lines[i] : null;
                    string key = line?.Key ?? "";
                    if (key == _linesDrawn[i]) continue;
                    _linesDrawn[i] = key;
                    var area = new RectangleF(0, LineTop(i), _layout.Width, TowerLayout.LineHeight);
                    changed = Union(changed, Clear(g, area));
                    if (line == null) continue;
                    if (line.IsClass) DrawClass(g, line, area);
                    else DrawCar(g, line, area, i);
                }
            }
            Changed = changed;
            return !changed.IsEmpty;
        }

        private static float LineTop(int i) => TowerLayout.HeaderHeight + TowerLayout.LabelHeight + i * (TowerLayout.LineHeight + TowerLayout.LineGap);

        private Color Back(Color color, int baseAlpha = 255) =>
            Color.FromArgb((int)Math.Round(baseAlpha * _layout.Opacity / 100.0), color);

        private void Rebuild(float scale)
        {
            _scale = scale;
            _bitmap?.Dispose();
            _bitmap = new Bitmap((int)Math.Ceiling(_layout.Width * scale), (int)Math.Ceiling(_layout.Height * scale),
                PixelFormat.Format32bppArgb);
            _headerDrawn = null;
            _linesDrawn = new string[_layout.Lines];
            if (_bold == null)
            {
                FontFamily roboto = EmbeddedFonts.Roboto;
                // Sizes in pixels at scale 1; the graphics' scale makes them sharp at any size.
                _bold = new Font(roboto, 13f, FontStyle.Bold, GraphicsUnit.Pixel);
                _regular = new Font(roboto, 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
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
            int w = _layout.Width;
            using (var back = new SolidBrush(Back(HeaderBack, 245))) g.FillRectangle(back, 0, 0, w, TowerLayout.HeaderHeight);
            using (var strip = new SolidBrush(Accent)) g.FillRectangle(strip, 0, 0, w, 3);
            DrawText(g, model.Title, _bold, Text, new RectangleF(10, 3, w - 20, TowerLayout.HeaderHeight - 3), StringAlignment.Near);
            // The column labels.
            float y = TowerLayout.HeaderHeight;
            using (var back = new SolidBrush(Back(HeaderBack, 225))) g.FillRectangle(back, 0, y, w, TowerLayout.LabelHeight);
            var labels = new RectangleF(0, y, 0, TowerLayout.LabelHeight);
            DrawText(g, "DRIVER", _badge, Tertiary, new RectangleF(TowerLayout.PositionWidth + TowerLayout.StripeWidth + 4 +
                TowerLayout.NumberWidth + 6, y, TowerLayout.NameWidth, labels.Height), StringAlignment.Near);
            float x = _layout.ColumnsLeft;
            foreach (StandingsColumn c in _layout.Columns)
            {
                DrawText(g, c.Header, _badge, Tertiary, new RectangleF(x, y, c.Width - 4, labels.Height), StringAlignment.Far);
                x += c.Width;
            }
        }

        private void DrawClass(Graphics g, TowerLine line, RectangleF area)
        {
            using (var back = new SolidBrush(Back(ClassBack, 240))) g.FillRectangle(back, area);
            using (var stripe = new SolidBrush(line.ClassColor)) g.FillRectangle(stripe, area.X, area.Y + 5, 4, area.Height - 10);
            DrawText(g, line.Name, _bold, Text, new RectangleF(12, area.Y, _layout.Width - 120, area.Height), StringAlignment.Near);
            DrawText(g, line.Number, _small, Secondary, new RectangleF(_layout.Width - 110, area.Y, 102, area.Height), StringAlignment.Far);
        }

        private void DrawCar(Graphics g, TowerLine line, RectangleF area, int index)
        {
            bool mine = line.IsPlayer;
            Color text = mine ? MineText : Text, muted = mine ? MineText : Secondary;
            using (var brush = new SolidBrush(mine ? Color.FromArgb(240, Mine) : Back(index % 2 == 0 ? RowBack : RowAlternate, 235)))
                g.FillRectangle(brush, area);
            if (!mine)
                using (var cell = new SolidBrush(Back(PositionCell, 245)))
                    g.FillRectangle(cell, area.X, area.Y, TowerLayout.PositionWidth, area.Height);
            DrawText(g, line.Position, _bold, text, new RectangleF(area.X, area.Y, TowerLayout.PositionWidth, area.Height),
                StringAlignment.Center);
            using (var stripe = new SolidBrush(line.ClassColor))
                g.FillRectangle(stripe, TowerLayout.PositionWidth, area.Y, TowerLayout.StripeWidth, area.Height);
            // A jump in places (the leaders, then the cars around you): a line across the top of the row.
            if (line.Jump)
                using (var gapLine = new SolidBrush(Accent)) g.FillRectangle(gapLine, area.X, area.Y, _layout.Width, 2);
            float x = TowerLayout.PositionWidth + TowerLayout.StripeWidth + 4;
            DrawText(g, line.Number, _small, muted, new RectangleF(x, area.Y, TowerLayout.NumberWidth, area.Height), StringAlignment.Far);
            x += TowerLayout.NumberWidth + 6;
            var name = new RectangleF(x, area.Y, TowerLayout.NameWidth - (line.InPits ? 34 : 4), area.Height);
            DrawText(g, line.Name, _bold, text, name, StringAlignment.Near);
            if (line.InPits)
            {
                // In the pits: a blue badge at the end of the name.
                var badge = new RectangleF(x + TowerLayout.NameWidth - 32, area.Y + 6, 28, area.Height - 12);
                using (var fill = new SolidBrush(Accent)) g.FillRectangle(fill, badge);
                DrawText(g, "PIT", _badge, Color.White, badge, StringAlignment.Center);
            }
            x = _layout.ColumnsLeft;
            for (int c = 0; c < _layout.Columns.Count && c < line.Cells.Length; c++)
            {
                StandingsColumn column = _layout.Columns[c];
                var cell = new RectangleF(x, area.Y, column.Width - 4, area.Height);
                if (column.Id == "license" && !string.IsNullOrEmpty(line.License))
                {
                    // The license as a small chip in its color, then the iRating.
                    var chip = new RectangleF(x + 4, area.Y + 6, 14, area.Height - 12);
                    using (var fill = new SolidBrush(line.LicenseColor)) g.FillRectangle(fill, chip);
                    DrawText(g, line.License.Substring(0, 1), _badge, Color.White, chip, StringAlignment.Center);
                }
                Cell value = line.Cells[c];
                DrawText(g, value.Text, column.Id == "license" ? _small : _regular, mine ? MineText : ToneColor(value.Tone), cell,
                    StringAlignment.Far);
                x += column.Width;
            }
        }

        private static Color ToneColor(CellTone tone)
        {
            switch (tone)
            {
                case CellTone.Muted: return Tertiary;
                case CellTone.Purple: return Purple;
                case CellTone.Good: return Good;
                case CellTone.Bad: return Bad;
                default: return Text;
            }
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

    /// <summary>What the tower shows: its header and its lines (class headings and cars), as text ready to draw.</summary>
    internal sealed class TowerModel
    {
        public string Title = "";
        public List<TowerLine> Lines = new List<TowerLine>();

        /// <summary>
        /// The tower for a moment of the session. Each other class gets a heading and its leaders; your class comes last
        /// with the rest of the lines: its leaders, then the cars around you when you're further down than it has room for.
        /// </summary>
        public static TowerModel From(TelemetrySnapshot t, TowerLayout layout)
        {
            var model = new TowerModel();
            StandingsEntry[] all = t?.Standings ?? new StandingsEntry[0];
            if (all.Length == 0) return model;
            StandingsEntry me = all.FirstOrDefault(r => r.IsPlayer);
            bool race = t.ProgressMode == SessionProgressMode.LapRace || t.ProgressMode == SessionProgressMode.TimedRace;
            model.Title = HeaderText(t, all);

            // Classes in order of their leader on the road; yours last.
            List<IGrouping<string, StandingsEntry>> classes = all.GroupBy(r => r.ClassName ?? "")
                .OrderBy(c => c.Min(r => r.Position)).ToList();
            string myClass = me?.ClassName ?? classes[0].Key;
            IGrouping<string, StandingsEntry> mine = classes.First(c => c.Key == myClass);
            List<IGrouping<string, StandingsEntry>> others = layout.ClassOnly ? new List<IGrouping<string, StandingsEntry>>()
                : classes.Where(c => c.Key != myClass).ToList();

            // Room for your class: at least six of its cars. Fewer leaders for the others first, then fewer other classes.
            int leaders = layout.OtherLeaders;
            int Room() => layout.Lines - others.Count * (leaders + 1) - 1;
            while (Room() < 6 && leaders > 1) leaders--;
            while (Room() < 6 && others.Count > 0) others.RemoveAt(others.Count - 1);

            foreach (IGrouping<string, StandingsEntry> cls in others)
                AddClass(model, cls.OrderBy(r => r.ClassPosition).ToArray(), leaders, null, t, layout, race, me);
            AddClass(model, mine.OrderBy(r => r.ClassPosition).ToArray(), Math.Max(1, layout.Lines - model.Lines.Count - 1), me, t,
                layout, race, me);
            return model;
        }

        private static void AddClass(TowerModel model, StandingsEntry[] field, int rows, StandingsEntry me, TelemetrySnapshot t,
            TowerLayout layout, bool race, StandingsEntry player)
        {
            if (field.Length == 0) return;
            StandingsEntry first = field[0];
            string name = string.IsNullOrWhiteSpace(first.ClassName) ? "OVERALL" : first.ClassName.ToUpperInvariant();
            model.Lines.Add(new TowerLine
            {
                IsClass = true,
                Name = name + " · " + field.Length + (field.Length == 1 ? " DRIVER" : " DRIVERS"),
                Number = first.ClassStrength > 0 ? "SOF " + (first.ClassStrength / 1000.0).ToString("0.0", CultureInfo.InvariantCulture) + "k" : "",
                ClassColor = first.ClassColor
            });
            double classBest = field.Where(r => r.BestLap > 0).Select(r => r.BestLap).DefaultIfEmpty(0).Min();
            int last = -1;
            foreach (int i in Pick(field, rows, me == null ? -1 : Array.IndexOf(field, me)))
            {
                StandingsEntry row = field[i];
                var context = new ColumnContext
                {
                    Row = row, Me = player != null && player.ClassName == row.ClassName ? player : null,
                    ClassAhead = i > 0 ? field[i - 1] : null, ClassLeader = field[0], ClassBest = classBest,
                    Decimals = layout.Decimals, Sign = layout.Sign, Race = race
                };
                model.Lines.Add(new TowerLine
                {
                    Position = row.ClassPosition.ToString(CultureInfo.InvariantCulture),
                    Number = string.IsNullOrEmpty(row.CarNumber) ? "" : "#" + row.CarNumber,
                    Name = FormatName(row.Name, layout.Names),
                    ClassColor = row.ClassColor,
                    License = row.License, LicenseColor = row.LicenseColor,
                    IsPlayer = row.IsPlayer,
                    InPits = row.InPits,
                    Jump = last >= 0 && i != last + 1,
                    Cells = layout.Columns.Select(c => c.Value(context)).ToArray()
                });
                last = i;
            }
        }

        /// <summary>
        /// Which places show: everyone when they fit; otherwise the leaders, then the two cars ahead of you, you and the
        /// car behind (or, last in class, the three ahead).
        /// </summary>
        internal static IEnumerable<int> Pick(StandingsEntry[] field, int rows, int mine)
        {
            int count = field.Length;
            if (count <= rows || mine < rows - 1) return Enumerable.Range(0, Math.Min(count, rows));
            int around = Math.Min(4, rows - 1);
            int lastShown = Math.Min(count - 1, mine + 1), firstShown = lastShown - around + 1;
            return Enumerable.Range(0, rows - around).Concat(Enumerable.Range(firstShown, around));
        }

        private static string HeaderText(TelemetrySnapshot t, StandingsEntry[] field)
        {
            switch (t.ProgressMode)
            {
                case SessionProgressMode.LapRace:
                {
                    int leaderLap = field.Length > 0 ? field.Min(r => r.Position) > 0 ? field.OrderBy(r => r.Position).First().Laps + 1 : 1
                        : t.LapsCompleted + 1;
                    return t.TotalLaps > 0 ? "LAP " + Math.Min(leaderLap, t.TotalLaps) + " / " + t.TotalLaps : "LAP " + leaderLap;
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

        /// <summary>
        /// A name as asked: "LAST" (VERSTAPPEN, as on TV), "F. Last" (M. Verstappen), "First L." (Max V.) or "First Last".
        /// A number iRacing adds to tell two people of the same name apart stays with the surname.
        /// </summary>
        internal static string FormatName(string name, string format)
        {
            if (string.IsNullOrWhiteSpace(name)) return "";
            string[] parts = name.Trim().Split(new[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
            string firstName = parts[0], surname = parts[parts.Length - 1];
            if (parts.Length > 2 && surname.All(char.IsDigit)) surname = parts[parts.Length - 2] + " " + surname;
            if (parts.Length == 1) return format == "LAST" ? name.Trim().ToUpperInvariant() : name.Trim();
            switch (format)
            {
                case "F. Last": return firstName.Substring(0, 1) + ". " + surname;
                case "First L.": return firstName + " " + surname.Substring(0, 1) + ".";
                case "First Last": return name.Trim();
                default: return surname.ToUpperInvariant();
            }
        }

        /// <summary>Kept for the old name: a broadcast-style surname.</summary>
        internal static string Surname(string name) => FormatName(name, "LAST");
    }

    /// <summary>One line of the tower: a class heading, or a car.</summary>
    internal sealed class TowerLine
    {
        public bool IsClass, IsPlayer, InPits, Jump;
        public string Position = "", Number = "", Name = "", License = "";
        public Color ClassColor = Color.Gray, LicenseColor = Color.Gray;
        public Cell[] Cells = new Cell[0];

        /// <summary>Everything the line shows: it's drawn again only when this changes.</summary>
        public string Key => string.Join("|", IsClass, Position, Number, Name, License, ClassColor.ToArgb(), LicenseColor.ToArgb(),
            IsPlayer, InPits, Jump, string.Join("¦", Cells.Select(c => c.ToString())));
    }
}
