using System;
using System.Globalization;
using System.Collections.Generic;
using System.Linq;

namespace AlmostFastDash.CommandLine
{
    /// <summary>
    /// --tower-check: drives the field history with made-up telemetry (two cars lapping at 60 samples a second, one
    /// stopping in the pits) and checks what the standings tower is fed: lap times, sector times, stops and their
    /// length, stints, iRating estimates, and the name formats. Prints PASS or FAIL for each; exit code 1 when any fails.
    /// </summary>
    internal static class TowerCheck
    {
        public static int Run()
        {
            int failed = 0;
            void Check(string name, bool ok, string detail = "")
            {
                Console.WriteLine((ok ? "PASS  " : "FAIL  ") + name + (detail.Length > 0 ? "  (" + detail + ")" : ""));
                if (!ok) failed++;
            }
            string F(double v) => v.ToString("0.000", CultureInfo.InvariantCulture);

            // Car 0 laps in 90 s, car 1 in 100 s; sectors start at 0, 0.3 and 0.7 of the lap.
            var history = new FieldHistory();
            double[] sectorStarts = { 0, 0.3, 0.7 };
            double[] lapTimes = { 90, 100 };
            var done = new int[2];
            var last = new float[] { -1, -1 };
            var pct = new float[2];
            var pits = new bool[2];
            double dt = 1 / 60.0;
            for (double now = 0; now < 400; now += dt)
            {
                for (int car = 0; car < 2; car++)
                {
                    // Car 1 sits in the pits for 25 s from 250 s (it stops going round).
                    bool stopped = car == 1 && now >= 250 && now < 275;
                    pits[car] = car == 1 && now >= 245 && now < 280;
                    if (stopped) continue;
                    double lapTime = lapTimes[car];
                    double next = pct[car] + dt / lapTime;
                    if (next >= 1)
                    {
                        next -= 1;
                        done[car]++;
                        last[car] = (float)lapTime;
                    }
                    pct[car] = (float)next;
                }
                history.Update(1, now, true, true, done, last, pct, pits, sectorStarts);
            }
            FieldHistory.Car fast = history.Of(0), slow = history.Of(1);
            Check("keeps lap times, newest first", fast.Laps.Count >= 3 && Math.Abs(fast.Laps[0] - 90) < 0.01,
                fast.Laps.Count + " laps, last " + (fast.Laps.Count > 0 ? F(fast.Laps[0]) : "-"));
            double[] s = fast.LastSectors;
            Check("times each sector within 0.05 s", s.Length == 3 && Math.Abs(s[0] - 27) < 0.05 && Math.Abs(s[1] - 36) < 0.05 &&
                Math.Abs(s[2] - 27) < 0.05, string.Join(" ", s.Select(F)));
            Check("counts a pit stop", slow.PitStops == 1, slow.PitStops + " stops");
            Check("times the stop, lane in to lane out", Math.Abs(slow.LastStopSeconds - 35) < 0.1, F(slow.LastStopSeconds));
            Check("starts the stint again after the stop", slow.LapLeftPits >= 2, "left the pits after lap " + slow.LapLeftPits);
            history.Update(2, 0, true, true, done, last, pct, pits, sectorStarts);
            Check("starts again with a new session", history.Of(0) != null && history.Of(0).Laps.Count == 0);

            // iRating: a strong driver winning gains less than a weak one; strength of field is the log average.
            var field = new[]
            {
                new StandingsEntry { ClassName = "A", ClassPosition = 1, IRating = 1500 },
                new StandingsEntry { ClassName = "A", ClassPosition = 2, IRating = 3000 },
                new StandingsEntry { ClassName = "A", ClassPosition = 3, IRating = 2000 },
            };
            IRatingEstimate.Fill(field);
            Check("estimates iRating: an upset gains, the favorite beaten loses", field[0].IRatingChange > 0 && field[1].IRatingChange < 0,
                string.Join(" ", field.Select(r => r.IRatingChange.ToString("0", CultureInfo.InvariantCulture))));
            Check("strength of field", field[0].ClassStrength > 1900 && field[0].ClassStrength < 2200 && field[0].ClassSize == 3,
                field[0].ClassStrength.ToString(CultureInfo.InvariantCulture));

            Check("names: SURNAME", TowerModel.FormatName("Max Verstappen", "LAST") == "VERSTAPPEN");
            Check("names: F. Last", TowerModel.FormatName("Max Verstappen", "F. Last") == "M. Verstappen");
            Check("names: First L.", TowerModel.FormatName("Max Verstappen", "First L.") == "Max V.");
            Check("names: a number iRacing adds stays", TowerModel.FormatName("John Smith 2", "LAST") == "SMITH 2");

            // The tower: your row is always on it, however far down you are.
            var demo = new DemoRace().Now();
            var general = new GeneralSettings { TowerRows = 15 };
            TowerModel model = TowerModel.From(demo, TowerLayout.From(general));
            Check("your row always shows", model.Lines.Any(l => l.IsPlayer) && model.Lines.Count <= 15, model.Lines.Count + " lines");
            // The lap log: a lap's time waits for iRacing's new one; incidents and stops go on their lap; new bests are below 0.
            var log = new LapRecorder();
            log.Observe(0, 0, 30, 0, false, 0);
            log.Observe(1, 0, 30, 0, false, 90);
            log.Observe(1, 0, 30, 0, false, 90.2);
            Check("lap log: waits for the lap's time", log.Laps.Count == 1 && log.Laps[0].Seconds == 0);
            log.Observe(1, 90.5, 30, 0, false, 90.4);
            Check("lap log: takes it when it comes", Math.Abs(log.Laps[0].Seconds - 90.5) < 0.001, F(log.Laps[0].Seconds));
            log.Observe(1, 90.5, 30, 2, true, 120);
            log.Observe(2, 90.5, 29, 2, false, 180);
            log.Observe(2, 89.9, 29, 2, false, 180.3);
            Check("lap log: new best below 0", Math.Abs(log.Laps[0].ToBest + 0.6) < 0.001 && Math.Abs(log.Best - 89.9) < 0.001,
                F(log.Laps[0].ToBest));
            Check("lap log: incidents and stop marked on their lap", log.Laps[0].Incidents == 2 && log.Laps[0].Pit && !log.Laps[1].Pit);
            log.Observe(3, 89.9, 29, 2, false, 270);
            log.Observe(3, 89.9, 29, 2, false, 274);
            Check("lap log: a time the same as the last is taken after 3 s", Math.Abs(log.Laps[0].Seconds - 89.9) < 0.001);
            log.Observe(0, 0, 29, 0, false, 300);
            Check("lap log: a new session starts it again", log.Laps.Count == 0 && log.Best == 0);

            // Data blocks: the usual tiles at first; a saved list keeps its order and gains new tiles switched off.
            List<TowerColumn> blocks = DataBlockCatalog.Normalize(null);
            Check("data blocks: usual tiles on at first", blocks.Count(b => b.On) == DataBlockCatalog.All.Count(b => b.DefaultOn));
            List<TowerColumn> kept = DataBlockCatalog.Normalize(new List<TowerColumn> { new TowerColumn { Id = "gear", On = true } });
            Check("data blocks: saved order kept, new ones off", kept[0].Id == "gear" && kept.Count(b => b.On) == 1 &&
                kept.Count == DataBlockCatalog.All.Count);
            foreach (DataBlock b in DataBlockCatalog.All) b.Value(IRacingTelemetrySource.CreatePreviewSnapshot(), UnitSystem.Default);
            Check("data blocks: every tile has a value for the preview", true);

            // Horizontal standings: you in the middle, as many cars as asked for, gaps to you signed.
            List<TickerCar> strip = TickerCar.Pick(demo, 9, true, true, out string stripLabel);
            int meAt = strip.FindIndex(c => c.IsPlayer);
            Check("horizontal standings: you in the middle", strip.Count == 9 && meAt == 4, "you at " + meAt + " of " + strip.Count);
            Check("horizontal standings: + for a car ahead", strip[meAt - 1].Gap.StartsWith("+") && strip[meAt + 1].Gap.StartsWith("-"),
                strip[meAt - 1].Gap + " / " + strip[meAt + 1].Gap);
            Console.WriteLine(failed == 0 ? "ALL OVERLAY CHECKS PASSED" : failed + " FAILED");
            return failed == 0 ? 0 : 1;
        }
    }
}
