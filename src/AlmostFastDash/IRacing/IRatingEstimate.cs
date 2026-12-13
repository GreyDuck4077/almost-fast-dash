using System;
using System.Collections.Generic;
using System.Linq;

namespace AlmostFastDash.IRacing
{
    /// <summary>
    /// Each class's strength of field, and each driver's estimated iRating change were the race to end in the current
    /// order. The change follows the community's working of iRacing's formula, as in benofficial2's Official Overlays
    /// (IRatingCalculator.cs, GPL-3.0-or-later, Copyright (C) 2025-2026 benofficial2), here for drivers who all started.
    /// </summary>
    internal static class IRatingEstimate
    {
        private static readonly double Factor = 1600 / Math.Log(2);

        public static void Fill(IEnumerable<StandingsEntry> rows)
        {
            foreach (IGrouping<string, StandingsEntry> cls in rows.GroupBy(r => r.ClassName ?? ""))
            {
                List<StandingsEntry> field = cls.ToList();
                int strength = Strength(field.Select(r => r.IRating));
                foreach (StandingsEntry r in field)
                {
                    r.ClassStrength = strength;
                    r.ClassSize = field.Count;
                }
                Changes(field);
            }
        }

        /// <summary>Strength of field: iRacing's average of ratings on its log scale.</summary>
        internal static int Strength(IEnumerable<int> ratings)
        {
            int[] known = ratings.Where(r => r > 0).ToArray();
            if (known.Length == 0) return 0;
            double sum = known.Sum(r => Math.Pow(2, -r / 1600.0));
            return (int)Math.Round(Factor * Math.Log(known.Length / sum));
        }

        private static void Changes(List<StandingsEntry> field)
        {
            int n = field.Count;
            if (n < 2 || field.Any(r => r.IRating <= 0))
            {
                foreach (StandingsEntry r in field) r.IRatingChange = 0;
                return;
            }
            foreach (StandingsEntry r in field)
            {
                double expected = -0.5;
                foreach (StandingsEntry other in field) expected += Chance(r.IRating, other.IRating);
                int rank = Math.Max(1, r.ClassPosition);
                double fudge = (n / 2.0 - rank) / 100.0;
                r.IRatingChange = (n - rank - expected - fudge) * 200 / n;
            }
        }

        private static double Chance(double a, double b)
        {
            double expA = Math.Exp(-a / Factor), expB = Math.Exp(-b / Factor);
            return (1 - expA) * expB / ((1 - expB) * expA + (1 - expA) * expB);
        }
    }
}
