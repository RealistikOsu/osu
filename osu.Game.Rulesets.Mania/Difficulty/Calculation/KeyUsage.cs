using System;
using System.Collections.Generic;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    internal static class KeyUsage
    {
        /// <summary>
        /// The columns with a note within 150ms of each corner.
        /// </summary>
        public static int[][] ActiveColumns(ManiaNote[][] columns, double[] corners, int endTime)
        {
            var active = new List<int>[corners.Length];

            for (int i = 0; i < corners.Length; i++)
                active[i] = new List<int>();

            for (int column = 0; column < columns.Length; column++)
            {
                foreach (var note in columns[column])
                {
                    int from = CornerMath.LowerBound(corners, Math.Max(note.Head - 150, 0));
                    int to = CornerMath.LowerBound(corners, note.IsLong ? Math.Min(note.Tail + 150, endTime - 1) : note.Head + 150);

                    for (int i = from; i < to; i++)
                    {
                        if (active[i].Count == 0 || active[i][^1] != column)
                            active[i].Add(column);
                    }
                }
            }

            return Array.ConvertAll(active, a => a.ToArray());
        }

        /// <summary>
        /// How much the busiest columns dominate the others around each corner.
        /// </summary>
        public static double[] Anchor(ManiaNote[][] columns, double[] corners, int endTime)
        {
            double[][] usage = new double[columns.Length][];

            for (int column = 0; column < columns.Length; column++)
            {
                double[] totals = usage[column] = new double[corners.Length];

                foreach (var note in columns[column])
                {
                    int start = Math.Max(note.Head, 0);
                    int end = note.IsLong ? Math.Min(note.Tail, endTime - 1) : start;

                    int rampStart = CornerMath.LowerBound(corners, start - 400);
                    int bodyStart = CornerMath.LowerBound(corners, start);
                    int bodyEnd = CornerMath.LowerBound(corners, end);
                    int rampEnd = CornerMath.LowerBound(corners, end + 400);

                    for (int i = bodyStart; i < bodyEnd; i++)
                        totals[i] += 3.75 + Math.Min(end - start, 1500) / 150.0;

                    for (int i = rampStart; i < bodyStart; i++)
                        totals[i] += 3.75 - 3.75 / 160000 * Math.Pow(corners[i] - start, 2);

                    for (int i = bodyEnd; i < rampEnd; i++)
                        totals[i] += 3.75 - 3.75 / 160000 * Math.Pow(corners[i] - end, 2);
                }
            }

            double[] anchor = new double[corners.Length];
            double[] counts = new double[columns.Length];

            for (int i = 0; i < corners.Length; i++)
            {
                for (int column = 0; column < columns.Length; column++)
                    counts[column] = usage[column][i];

                Array.Sort(counts);
                Array.Reverse(counts);

                double walk = 0;
                double maxWalk = 0;

                for (int k = 0; k + 1 < counts.Length && counts[k + 1] != 0; k++)
                {
                    walk += counts[k] * (1 - 4 * Math.Pow(0.5 - counts[k + 1] / counts[k], 2));
                    maxWalk += counts[k];
                }

                double ratio = maxWalk > 0 ? walk / maxWalk : 0;
                anchor[i] = 1 + Math.Min(ratio - 0.18, 5 * Math.Pow(ratio - 0.22, 3));
            }

            return anchor;
        }
    }
}
