using System;
using System.Collections.Generic;
using System.Linq;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    /// <summary>
    /// Star rating from separate jack, cross column, pressing, unevenness and release strains.
    /// Follows sunnyxxy's https://github.com/sunnyxxy/Star-Rating-Rebirth.
    /// </summary>
    public static class ManiaStarRating
    {
        private static readonly double[] high_percentiles = { 0.945, 0.935, 0.925, 0.915 };
        private static readonly double[] mid_percentiles = { 0.845, 0.835, 0.825, 0.815 };

        /// <param name="greatWindow">The great hit window in milliseconds.</param>
        public static double Leniency(double greatWindow)
        {
            double leniency = 0.3 * Math.Sqrt(greatWindow / 500);
            return Math.Min(leniency, 0.6 * (leniency - 0.09) + 0.09);
        }

        /// <param name="notes">Every note of the map.</param>
        /// <param name="keyCount">The number of columns.</param>
        /// <param name="leniency">From <see cref="Leniency"/>.</param>
        /// <param name="classic">Whether long notes are judged once, as with the Classic mod.</param>
        /// <param name="multiplier">Scales the difficulty at a time.</param>
        public static StarRatingResult Calculate(IReadOnlyList<ManiaNote> notes, int keyCount, double leniency, bool classic, Func<double, double>? multiplier = null)
        {
            if (notes.Count == 0)
                return new StarRatingResult(0, 0, 1);

            // Corners start at zero, so a map with earlier notes is moved later.
            int shift = Math.Max(0, -notes.Min(n => n.Head));

            ManiaNote[] sorted = notes.Select(n => n with { Head = n.Head + shift, Tail = n.IsLong ? n.Tail + shift : -1 })
                                      .OrderBy(n => n.Head)
                                      .ThenBy(n => n.Column)
                                      .ToArray();

            ManiaNote[][] columns = Enumerable.Range(0, keyCount).Select(c => sorted.Where(n => n.Column == c).ToArray()).ToArray();
            ManiaNote[] tails = sorted.Where(n => n.IsLong).OrderBy(n => n.Tail).ToArray();

            int endTime = sorted.Max(n => Math.Max(n.Head, n.Tail)) + 1;
            int[] times = sorted.Select(n => n.Head).Concat(tails.Select(n => n.Tail)).ToArray();

            double[] corners = cornersAround(times, endTime, 0, 1, 501, -499);
            double[] wideCorners = cornersAround(times, endTime, 0, 1000, -1000);
            double[] allCorners = corners.Union(wideCorners).Order().ToArray();

            int[][] active = KeyUsage.ActiveColumns(columns, corners, endTime);
            var (jacks, gaps) = JackStrain.Calculate(columns, corners, leniency);

            double[] jack = CornerMath.Linear(allCorners, corners, jacks);
            double[] cross = CornerMath.Linear(allCorners, corners, CrossColumnStrain.Calculate(columns, active, corners, leniency));
            double[] anchor = KeyUsage.Anchor(columns, corners, endTime);
            double[] pressing = CornerMath.Linear(allCorners, corners, PressingStrain.Calculate(sorted, anchor, corners, endTime, leniency));
            double[] unevenness = CornerMath.Linear(allCorners, wideCorners, UnevennessStrain.Calculate(active, gaps, corners, wideCorners));
            double[] release = CornerMath.Linear(allCorners, corners, ReleaseStrain.Calculate(columns, tails, corners, leniency));

            double[] headTimes = sorted.Select(n => (double)n.Head).ToArray();
            double[] tailTimes = tails.Select(n => (double)n.Tail).ToArray();

            int countNear(double[] sortedTimes, double time) => CornerMath.LowerBound(sortedTimes, time + 500) - CornerMath.LowerBound(sortedTimes, time - 500);

            double[] heads = CornerMath.Step(allCorners, corners, Array.ConvertAll(corners, t => (double)countNear(headTimes, t)));
            double[] releases = CornerMath.Step(allCorners, corners, Array.ConvertAll(corners, t => (double)countNear(tailTimes, t)));
            double[] activeKeys = CornerMath.Step(allCorners, corners, Array.ConvertAll(active, a => (double)Math.Max(a.Length, 1)));

            double[] difficulty = new double[allCorners.Length];
            double[] weights = new double[allCorners.Length];

            for (int i = 0; i < allCorners.Length; i++)
            {
                double uneven = Math.Pow(unevenness[i], 3 / activeKeys[i]);
                double jackTerm = uneven * Math.Min(jack[i], 8 + 0.85 * jack[i]);
                double pressTerm = Math.Pow(unevenness[i], 2.0 / 3) * (0.8 * pressing[i] + release[i] * 35 / (heads[i] + 8));

                double strain = Math.Pow(0.4 * Math.Pow(jackTerm, 1.5) + 0.6 * Math.Pow(pressTerm, 1.5), 2.0 / 3);
                double movement = uneven * cross[i] / (cross[i] + strain + 1);

                difficulty[i] = 2.7 * Math.Sqrt(strain) * Math.Pow(movement, 1.5) + 0.27 * strain;

                if (multiplier != null)
                    difficulty[i] *= multiplier(allCorners[i] - shift);

                double span = (allCorners[Math.Min(i + 1, allCorners.Length - 1)] - allCorners[Math.Max(i - 1, 0)]) / 2;
                weights[i] = (classic ? heads[i] : heads[i] + releases[i]) * span;
            }

            double totalWeight = weights.Sum();
            double mean = totalWeight > 0 ? Math.Pow(weighted(difficulty, weights, d => Math.Pow(d, 5)) / totalWeight, 0.2) : 0;

            if (mean <= 0)
                return new StarRatingResult(0, 0, 1);

            double stars = combine(difficulty, weights, totalWeight, mean);

            double length = sorted.Length + 0.5 * tails.Sum(n => Math.Min(n.Tail - n.Head, 1000) / 200.0);
            stars *= length / (length + 60);

            if (stars > 9)
                stars = 9 + (stars - 9) / 1.2;

            stars *= 0.975;

            double spread = weighted(difficulty, weights, d => Math.Pow(Math.Pow(d, 8) - Math.Pow(mean, 8), 2)) / totalWeight;
            double spikiness = Math.Sqrt(Math.Pow(spread, 0.125)) / mean;
            double switches = PatternVariety.Switches(sorted, tails, allCorners, activeKeys, difficulty);

            return new StarRatingResult(stars, PatternVariety.Variety(sorted, columns), 0.5 * spikiness + 0.5 * switches);
        }

        private static double weighted(double[] values, double[] weights, Func<double, double> of)
        {
            double sum = 0;

            for (int i = 0; i < values.Length; i++)
                sum += of(values[i]) * weights[i];

            return sum;
        }

        private static double combine(double[] difficulty, double[] weights, double totalWeight, double mean)
        {
            int[] order = Enumerable.Range(0, difficulty.Length).OrderBy(i => difficulty[i]).ToArray();
            double[] cumulative = new double[order.Length];
            double sum = 0;

            for (int i = 0; i < order.Length; i++)
            {
                sum += weights[order[i]];
                cumulative[i] = sum / totalWeight;
            }

            double at(double percentile) => difficulty[order[Math.Min(CornerMath.LowerBound(cumulative, percentile), order.Length - 1)]];

            return 0.88 * high_percentiles.Average(at) * 0.25
                   + 0.94 * mid_percentiles.Average(at) * 0.2
                   + mean * 0.55;
        }

        private static double[] cornersAround(int[] times, int endTime, params int[] offsets) =>
            times.SelectMany(t => offsets.Select(o => t + o))
                 .Append(0)
                 .Append(endTime)
                 .Where(t => t >= 0 && t <= endTime)
                 .Distinct()
                 .Order()
                 .Select(t => (double)t)
                 .ToArray();
    }
}
