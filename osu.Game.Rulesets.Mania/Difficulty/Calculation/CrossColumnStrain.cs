using System;
using System.Linq;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    internal static class CrossColumnStrain
    {
        // Weight of each boundary between neighbouring columns, indexed by key count.
        private static readonly double[][] boundary_weights =
        {
            new[] { -1.0 },
            new[] { 0.075, 0.075 },
            new[] { 0.125, 0.05, 0.125 },
            new[] { 0.125, 0.125, 0.125, 0.125 },
            new[] { 0.175, 0.25, 0.05, 0.25, 0.175 },
            new[] { 0.175, 0.25, 0.175, 0.175, 0.25, 0.175 },
            new[] { 0.225, 0.35, 0.25, 0.05, 0.25, 0.35, 0.225 },
            new[] { 0.225, 0.35, 0.25, 0.225, 0.225, 0.25, 0.35, 0.225 },
            new[] { 0.275, 0.45, 0.35, 0.25, 0.05, 0.25, 0.35, 0.45, 0.275 },
            new[] { 0.275, 0.45, 0.35, 0.25, 0.275, 0.275, 0.25, 0.35, 0.45, 0.275 },
            new[] { 0.325, 0.55, 0.45, 0.35, 0.25, 0.05, 0.25, 0.35, 0.45, 0.55, 0.325 },
        };

        /// <summary>
        /// Strain from moving between neighbouring columns.
        /// </summary>
        public static double[] Calculate(ManiaNote[][] columns, int[][] activeColumns, double[] corners, double leniency)
        {
            int keyCount = columns.Length;
            double weightOf(int boundary) => keyCount < boundary_weights.Length ? boundary_weights[keyCount][boundary] : 0.4;

            double[][] strains = new double[keyCount + 1][];
            double[][] fast = new double[keyCount + 1][];

            for (int boundary = 0; boundary <= keyCount; boundary++)
            {
                strains[boundary] = new double[corners.Length];
                fast[boundary] = new double[corners.Length];

                var left = boundary > 0 ? columns[boundary - 1] : Array.Empty<ManiaNote>();
                var right = boundary < keyCount ? columns[boundary] : Array.Empty<ManiaNote>();
                var notes = left.Concat(right).OrderBy(n => n.Head).ToArray();

                for (int n = 1; n < notes.Length; n++)
                {
                    int from = CornerMath.LowerBound(corners, notes[n - 1].Head);
                    int to = CornerMath.LowerBound(corners, notes[n].Head);

                    if (from == to)
                        continue;

                    double gap = 0.001 * (notes[n].Head - notes[n - 1].Head);
                    double value = 0.16 * Math.Pow(Math.Max(leniency, gap), -2);

                    bool isIdle(int column) => !activeColumns[from].Contains(column) && !activeColumns[to].Contains(column);

                    if (isIdle(boundary - 1) || isIdle(boundary))
                        value *= 1 - weightOf(boundary);

                    double fastValue = Math.Max(0, 0.4 * Math.Pow(Math.Max(Math.Max(gap, 0.06), 0.75 * leniency), -2) - 80);

                    for (int i = from; i < to; i++)
                    {
                        strains[boundary][i] = value;
                        fast[boundary][i] = fastValue;
                    }
                }
            }

            double[] combined = new double[corners.Length];

            for (int i = 0; i < corners.Length; i++)
            {
                for (int boundary = 0; boundary <= keyCount; boundary++)
                    combined[i] += strains[boundary][i] * weightOf(boundary);

                for (int column = 0; column < keyCount; column++)
                    combined[i] += Math.Sqrt(fast[column][i] * weightOf(column) * fast[column + 1][i] * weightOf(column + 1));
            }

            return CornerMath.WindowSum(corners, combined, 500, 0.001);
        }
    }
}
