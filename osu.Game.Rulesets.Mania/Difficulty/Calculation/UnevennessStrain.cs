using System;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    internal static class UnevennessStrain
    {
        /// <summary>
        /// A factor at or below 1 that falls when neighbouring columns move at nearly the same speed.
        /// </summary>
        public static double[] Calculate(int[][] activeColumns, double[][] gaps, double[] corners, double[] wideCorners)
        {
            double[] factor = new double[wideCorners.Length];

            for (int i = 0; i < wideCorners.Length; i++)
            {
                int index = Math.Min(CornerMath.LowerBound(corners, wideCorners[i]), corners.Length - 1);
                int[] active = activeColumns[index];
                factor[i] = 1;

                for (int c = 0; c + 1 < active.Length; c++)
                {
                    double first = gaps[active[c]][index];
                    double second = gaps[active[c + 1]][index];
                    double slower = Math.Max(first, second);
                    double difference = Math.Abs(first - second) + 0.4 * Math.Max(0, slower - 0.11);

                    if (difference < 0.02)
                        factor[i] *= Math.Min(0.75 + 0.5 * slower, 1);
                    else if (difference < 0.07)
                        factor[i] *= Math.Min(0.65 + 5 * difference + 0.5 * slower, 1);
                }
            }

            return CornerMath.WindowMean(wideCorners, factor, 250);
        }
    }
}
