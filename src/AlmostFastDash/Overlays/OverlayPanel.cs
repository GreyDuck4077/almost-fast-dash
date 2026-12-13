using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;

namespace AlmostFastDash.Overlays
{
    /// <summary>The overlays' colours: iRacing's #1B1B24 panels, its yellow for your own row, and its greens and reds.</summary>
    internal static class OverlayColors
    {
        public static readonly Color HeaderBack = Color.FromArgb(14, 14, 19), RowBack = Color.FromArgb(27, 27, 36),
            RowAlternate = Color.FromArgb(32, 32, 42), Cell = Color.FromArgb(36, 36, 46), Mine = Color.FromArgb(255, 204, 0),
            MineText = Color.FromArgb(18, 18, 24), Accent = Color.FromArgb(61, 123, 247), Text = Color.FromArgb(244, 244, 244),
            Secondary = Color.FromArgb(176, 176, 186), Tertiary = Color.FromArgb(140, 140, 152), Purple = Color.FromArgb(180, 124, 255),
            Good = Color.FromArgb(82, 224, 82), Bad = Color.FromArgb(255, 99, 69);
    }

    /// <summary>
    /// One overlay over the game besides the standings tower (the lap log, data blocks, horizontal standings): what it
    /// is called, where it goes, its shape from Settings, and how it draws. It draws into a see-through bitmap at the size
    /// it shows on screen, so its text stays sharp, and says which part changed, so only that is sent to its window.
    /// <see cref="PanelOverlay"/> gives it a window and calls it.
    /// </summary>
    internal abstract class OverlayPanel : IDisposable
    {
        private float _scale;
        private Bitmap _bitmap;
        protected Font Bold, Regular, Small, Badge, Big;

        /// <summary>The name its place over the game is kept under, which also unlocks it for placing.</summary>
        public abstract string PlaceKey { get; }

        /// <summary>Its window's title.</summary>
        public abstract string Title { get; }

        /// <summary>How often it draws, at most.</summary>
        public virtual int RefreshMilliseconds => 250;

        /// <summary>Its shape at scale 1 for the options it was last given.</summary>
        public abstract Size BaseSize { get; }

        /// <summary>How solid its rows are, 0 to 100.</summary>
        protected int Opacity = 92;

        /// <summary>
        /// Takes the options from Settings. Returns what decides its size: a new value makes a new window. Everything it
        /// shows is drawn again after this.
        /// </summary>
        public string Configure(GeneralSettings general)
        {
            Opacity = Math.Max(0, Math.Min(100, general.TowerOpacity));
            string shape = Apply(general);
            Forget();
            return shape;
        }

        protected abstract string Apply(GeneralSettings general);

        /// <summary>Called on every pass of the dashboard, shown or not, to keep track of what it needs (cheap).</summary>
        public virtual void Observe(TelemetrySnapshot snapshot, bool live) { }

        /// <summary>Whether a real session has something for it to show.</summary>
        public virtual bool HasData(TelemetrySnapshot snapshot) =>
            snapshot != null && snapshot.Connected && !snapshot.IsPreview && snapshot.CarState != CarState.Garage;

        /// <summary>Forgets what's on screen, so the next draw is whole.</summary>
        protected abstract void Forget();

        /// <summary>Draws what's different for <paramref name="data"/>; adds to <paramref name="changed"/> each part redrawn.</summary>
        protected abstract void DrawChanges(Graphics g, TelemetrySnapshot data, bool demo, ref Rectangle changed);

        public Bitmap Frame => _bitmap;

        public Rectangle Changed { get; private set; }

        /// <summary>Draws at <paramref name="width"/> pixels wide; false when nothing changed.</summary>
        public bool Draw(TelemetrySnapshot data, bool demo, int width)
        {
            Size size = BaseSize;
            float scale = Math.Max(0.4f, width / (float)size.Width);
            if (_bitmap == null || Math.Abs(scale - _scale) > 0.001f || _bitmap.Width != (int)Math.Ceiling(size.Width * scale) ||
                _bitmap.Height != (int)Math.Ceiling(size.Height * scale))
                Rebuild(scale, size);
            Rectangle changed = Rectangle.Empty;
            using (Graphics g = Graphics.FromImage(_bitmap))
            {
                g.SmoothingMode = SmoothingMode.AntiAlias;
                g.TextRenderingHint = TextRenderingHint.AntiAliasGridFit;
                g.ScaleTransform(_scale, _scale);
                DrawChanges(g, data, demo, ref changed);
            }
            Changed = changed;
            return !changed.IsEmpty;
        }

        private void Rebuild(float scale, Size size)
        {
            _scale = scale;
            _bitmap?.Dispose();
            _bitmap = new Bitmap((int)Math.Ceiling(size.Width * scale), (int)Math.Ceiling(size.Height * scale), PixelFormat.Format32bppArgb);
            Forget();
            if (Bold == null)
            {
                FontFamily roboto = EmbeddedFonts.Roboto;
                // Sizes in pixels at scale 1; the graphics' scale makes them sharp at any size.
                Bold = new Font(roboto, 13f, FontStyle.Bold, GraphicsUnit.Pixel);
                Regular = new Font(roboto, 12.5f, FontStyle.Regular, GraphicsUnit.Pixel);
                Small = new Font(roboto, 11f, FontStyle.Regular, GraphicsUnit.Pixel);
                Badge = new Font(roboto, 10f, FontStyle.Bold, GraphicsUnit.Pixel);
                Big = new Font(roboto, 22f, FontStyle.Bold, GraphicsUnit.Pixel);
            }
        }

        /// <summary>A colour at its alpha times the overlay's opacity.</summary>
        protected Color Back(Color color, int baseAlpha = 255) => Color.FromArgb((int)Math.Round(baseAlpha * Opacity / 100.0), color);

        /// <summary>Clears an area to see-through; returns it in the bitmap's pixels.</summary>
        protected Rectangle Clear(Graphics g, RectangleF area)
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

        protected static Rectangle Union(Rectangle a, Rectangle b) => a.IsEmpty ? b : b.IsEmpty ? a : Rectangle.Union(a, b);

        protected static void Fill(Graphics g, Color color, RectangleF area)
        {
            using (var brush = new SolidBrush(color)) g.FillRectangle(brush, area);
        }

        protected static void DrawText(Graphics g, string value, Font font, Color color, RectangleF area, StringAlignment align)
        {
            if (string.IsNullOrEmpty(value)) return;
            using (var brush = new SolidBrush(color))
            using (var format = new StringFormat(StringFormatFlags.NoWrap)
                { Alignment = align, LineAlignment = StringAlignment.Center, Trimming = StringTrimming.EllipsisCharacter })
                g.DrawString(value, font, brush, area, format);
        }

        /// <summary>The header every overlay has: a dark strip with iRacing's blue line along its top, and a title.</summary>
        protected void DrawHeader(Graphics g, RectangleF area, string title, string right = null)
        {
            Fill(g, Back(OverlayColors.HeaderBack, 245), area);
            Fill(g, OverlayColors.Accent, new RectangleF(area.X, area.Y, area.Width, 3));
            DrawText(g, title, Bold, OverlayColors.Text, new RectangleF(area.X + 10, area.Y + 3, area.Width - 20, area.Height - 3),
                StringAlignment.Near);
            if (!string.IsNullOrEmpty(right))
                DrawText(g, right, Small, OverlayColors.Secondary, new RectangleF(area.X + 10, area.Y + 3, area.Width - 20, area.Height - 3),
                    StringAlignment.Far);
        }

        public virtual void Dispose()
        {
            _bitmap?.Dispose();
            Bold?.Dispose();
            Regular?.Dispose();
            Small?.Dispose();
            Badge?.Dispose();
            Big?.Dispose();
        }
    }

    /// <summary>
    /// A <see cref="OverlayPanel"/> over the game, run by the dashboard while it's turned on: its own see-through,
    /// clicked-through window, shown in a session, in demo mode or while it's being placed.
    /// </summary>
    internal sealed class PanelOverlay : IDisposable
    {
        private readonly OverlayPanel _panel;
        private MonitorOutput _window;
        private GeneralSettings _general;
        private string _shape;
        private int _generation = -1, _width;
        private long _due;
        private bool _wasDemo;

        public PanelOverlay(OverlayPanel panel) => _panel = panel;

        public void Update(TelemetrySnapshot snapshot, GeneralSettings general)
        {
            FollowSettings(general);
            bool unlocked = OverlayUnlock.Requested(_panel.PlaceKey);
            bool live = _panel.HasData(snapshot);
            bool demo = !live && (general.OverlayDemo || unlocked);
            _panel.Observe(live ? snapshot : null, live);
            _window.Update(100, live || demo, unlocked);
            if (!_window.Showing || !_window.Ready) return;

            long now = System.Diagnostics.Stopwatch.GetTimestamp();
            bool whole = _window.Generation != _generation || _window.PlaceSize.Width != _width || demo != _wasDemo;
            if (!whole && now < _due) return;
            _due = now + _panel.RefreshMilliseconds * System.Diagnostics.Stopwatch.Frequency / 1000;
            _generation = _window.Generation;
            _width = _window.PlaceSize.Width;
            _wasDemo = demo;
            TelemetrySnapshot data = live ? snapshot : DemoRace.Shared.Now();
            bool changed = _panel.Draw(data, demo, _width);
            if (changed || whole)
                _window.Submit(_panel.Frame, whole ? new Rectangle(Point.Empty, _panel.Frame.Size) : _panel.Changed);
        }

        /// <summary>
        /// Follows its options when the settings are new (the dashboard reads them again when they change): a new shape
        /// makes a new window, any other change a new drawing.
        /// </summary>
        private void FollowSettings(GeneralSettings general)
        {
            if (_window != null && ReferenceEquals(general, _general)) return;
            _general = general;
            string shape = _panel.Configure(general);
            _generation = -1;
            if (_window != null && shape == _shape) return;
            _window?.Dispose();
            _window = MonitorOutput.OverGame(_panel.PlaceKey, _panel.BaseSize, _panel.Title);
            _shape = shape;
            Console.WriteLine(_panel.Title + " on.");
        }

        public void Dispose()
        {
            _window?.Dispose();
            _window = null;
            _panel.Dispose();
        }
    }
}
