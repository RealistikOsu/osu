using System;
using System.Collections.Generic;
using System.Linq;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    /// <summary>
    /// How varied the timing of a map is. Only used to adjust performance points.
    /// </summary>
    internal static class PatternVariety
    {
        public static double Variety(ManiaNote[] notes, ManiaNote[][] columns)
        {
            int[] tails = notes.Select(n => n.Tail).Order().ToArray();

            double heads = entropy(gapsBetween(notes.Select(n => n.Head).ToArray()), 1);
            double releases = entropy(gapsBetween(tails), 1);
            double perColumn = entropy(columns.SelectMany(c => gapsBetween(c.Select(n => n.Head).ToArray())), 2);

            return 0.5 * heads + 0.11 * releases + 0.45 * 2.5 * perColumn;
        }

        /// <summary>
        /// How often the speed of the map changes, where 1 means never.
        /// </summary>
        public static double Switches(ManiaNote[] notes, ManiaNote[] tails, double[] corners, double[] activeKeys, double[] difficulty)
        {
            var heads = signature(notes.Select(n => n.Head).ToArray(), corners, activeKeys, difficulty);
            var releases = tails.Length > 0 && tails[^1].Tail > tails[0].Tail
                ? signature(tails.Select(n => n.Tail).ToArray(), corners, activeKeys, difficulty)
                : (Actual: 0, Reference: 0, Count: 0);

            double actual = heads.Actual * heads.Count + releases.Actual * releases.Count;
            double reference = heads.Reference * heads.Count + releases.Reference * releases.Count;

            return reference > 0 ? actual / reference / 2 + 0.5 : 1;
        }

        private static (double Actual, double Reference, int Count) signature(int[] times, double[] corners, double[] activeKeys, double[] difficulty)
        {
            double[] gaps = gapsBetween(times).Select(g => (double)g).ToArray();
            double actual = 0;
            double reference = 0;

            for (int i = 0; i < gaps.Length; i++)
            {
                int from = Math.Max(0, i - 50);
                int to = Math.Min(i + 50, gaps.Length - 1);
                double mean = 0;

                for (int j = from; j <= to; j++)
                    mean += gaps[j];

                mean /= to - from + 1;

                if (mean <= 0)
                    continue;

                int corner = CornerMath.LowerBound(corners, times[i]);

                actual += Math.Sqrt(gaps[i] / mean / gaps.Length * difficulty[corner]) * Math.Pow(activeKeys[corner], 0.25);
                reference += gaps[i] / mean * difficulty[corner];
            }

            return (actual, Math.Sqrt(reference), gaps.Length);
        }

        private static IEnumerable<int> gapsBetween(int[] times) => times.Skip(1).Zip(times, (next, previous) => next - previous);

        /// <summary>
        /// Rao's quadratic entropy, with distances flattened by repeated logarithms.
        /// </summary>
        private static double entropy(IEnumerable<int> values, int logarithms)
        {
            var groups = values.CountBy(v => v).ToArray();
            double total = groups.Sum(g => g.Value);
            double result = 0;

            foreach (var first in groups)
            {
                foreach (var second in groups)
                {
                    double distance = Math.Abs(first.Key - second.Key);

                    for (int i = 0; i < logarithms; i++)
                        distance = Math.Log(1 + distance);

                    result += first.Value / total * (second.Value / total) * distance;
                }
            }

            return result;
        }
    }
}
