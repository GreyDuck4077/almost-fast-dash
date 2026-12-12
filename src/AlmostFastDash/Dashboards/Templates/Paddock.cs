namespace AlmostFastDash.Dashboards
{
    internal static partial class DesignTemplates
    {
        // ------------------------------------------------------------------ Paddock

        /// <summary>
        /// In the look of iRacing's own UI: flat #1B1B24 panels on near-black, Roboto, small grey capitals over white
        /// numbers, a blue accent and your row in iRacing yellow. LEDs across the top, a big gear and speed in the
        /// middle, timing on the left, race and fuel on the right, the relative underneath; a wheel button pages to
        /// the leaderboard.
        /// </summary>
        private static DashLayout Paddock()
        {
            var b = new Builder(t =>
            {
                t.BackgroundStyle = "Solid";
                t.Background = "#0E0E13";
                t.Background2 = "#0E0E13";
                t.Font = "Roboto";
                t.Panel = "#FF1B1B24";
                t.PanelTop = "#FF24242E";
                t.Border = "#2C2C37";
                t.Track = "#24242E";
                t.Text = "#F4F4F4";
                t.Muted = "#B0B0BA";
                t.Dim = "#3A3A46";
                t.Good = "#52E052";
                t.Bad = "#FF6345";
                t.Warn = "#FFCC00";
                t.Info = "#3D7BF7";
                t.Purple = "#B47CFF";
            });
            const string box = "Solid", radius = "4";
            string[] metric = { "labelSize", "12", "labelTracking", "1.5", "valueSize", "34", "inset", "14" };

            b.Screen("Race");
            b.Add("shiftlights", "LEDs", 120, 8, 614, 26, "count", "15", "shape", "Bar", "fill", FillOrder.EdgesToCenter, "glow", "6");

            // The middle: gear and speed, with the accent strip iRacing puts along the top of its panels.
            b.Panel("Gear box", 292, 44, 270, 300, "style", box, "radius", radius);
            b.Panel("Gear strip", 292, 44, 270, 3, "style", box, "radius", "0", "fill", "accent");
            b.Add("gear", "Gear", 302, 54, 250, 210, "size", "190", "neighbors", "false", "color", "text", "flashColor", "warn");
            b.Text("Speed", 302, 262, 250, 52, "=format(Speed, \"0\")", "size", "44", "weight", "Bold");
            b.Text("Speed unit", 302, 312, 250, 18, "=SpeedUnit", "size", "12", "tracking", "2", "weight", "Regular", "color", "muted");

            // Left: delta, last and best.
            b.Panel("Delta box", 10, 44, 272, 92, "style", box, "radius", radius, "edge", "Left", "edgeColor", "=deltacolor(Delta)");
            b.Metric("Delta", 10, 44, 272, 80, "DELTA TO BEST", "=signed(Delta, 2)",
                new[] { "valueColor", "=deltacolor(Delta)" }.Concat2(metric));
            b.Add("bar", "Delta bar", 24, 122, 244, 5, "value", "=Delta", "min", "-1", "max", "1", "mode", "Center", "color", "good",
                "negColor", "bad");
            b.Panel("Last box", 10, 144, 272, 96, "style", box, "radius", radius);
            b.Metric("Last", 10, 144, 272, 96, "LAST LAP", "=laptime(LastLap)",
                new[] { "valueColor", "=LastLapIsBest ? $purple : $text" }.Concat2(metric));
            b.Panel("Best box", 10, 248, 272, 96, "style", box, "radius", radius);
            b.Metric("Best", 10, 248, 272, 96, "BEST LAP", "=laptime(BestLap)", new[] { "valueColor", "purple" }.Concat2(metric));

            // Right: position, lap, fuel.
            b.Panel("Position box", 572, 44, 272, 92, "style", box, "radius", radius);
            b.Metric("Position", 572, 44, 132, 92, "POSITION", PositionText, metric);
            b.Metric("Lap", 704, 44, 140, 92, "LAP", "=TotalLaps > 0 ? (LapsCompleted + 1) + \"/\" + TotalLaps : \"\" + (LapsCompleted + 1)",
                metric);
            b.Panel("Fuel box", 572, 144, 272, 96, "style", box, "radius", radius);
            b.Metric("Fuel", 572, 144, 132, 96, "FUEL", "=fuel(Fuel)", new[] { "unit", "=FuelUnit" }.Concat2(metric));
            b.Metric("Fuel laps", 704, 144, 140, 96, "LAPS LEFT", FuelLaps, new[] { "valueColor", FuelTone }.Concat2(metric));
            b.Panel("Add box", 572, 248, 272, 96, "style", box, "radius", radius);
            b.Metric("Fuel to add", 572, 248, 272, 96, FuelToAddLabel, FuelToAdd,
                new[] { "unit", FuelToAddUnit, "valueColor", FuelToAddTone }.Concat2(metric));

            // Underneath: the cars around you.
            b.Panel("Relative box", 10, 352, 834, 118, "style", box, "radius", radius);
            b.Add("relative", "Relative", 18, 356, 818, 110, "rows", "3", "size", "16", "highlight", "warn");
            Notice(b, 292, 44, 270, 30);

            // Page 2: the leaderboard.
            b.Screen("Leaderboard");
            b.Panel("Board box", 10, 10, 834, 460, "style", box, "radius", radius);
            b.Panel("Board strip", 10, 10, 834, 3, "style", box, "radius", "0", "fill", "accent");
            b.Label("Board label", 26, 22, 300, "STANDINGS");
            b.Add("standings", "Leaderboard", 18, 46, 818, 416, "rows", "12", "focus", "Top and me", "column", "Interval",
                "showIRating", "true", "size", "17");

            PitLane(b, box);
            return b.Layout;
        }

        /// <summary>One option list after another, for a metric's own options plus the shared ones.</summary>
        private static string[] Concat2(this string[] first, string[] second)
        {
            var all = new string[first.Length + second.Length];
            first.CopyTo(all, 0);
            second.CopyTo(all, first.Length);
            return all;
        }
    }
}
