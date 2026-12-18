using System;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    internal static class PressingStrain
    {
        /// <summary>
        /// Strain from the rate of presses over all columns.
        /// </summary>
        public static double[] Calculate(ManiaNote[] notes, double[] anchor, double[] corners, int endTime, double leniency)
        {
            double[] longBodies = longNoteBodies(notes, endTime);
            double[] strain = new double[corners.Length];

            for (int n = 0; n + 1 < notes.Length; n++)
            {
                int start = notes[n].Head;
                int end = notes[n + 1].Head;

                if (start == end)
                {
                    double spike = 1000 * Math.Pow(0.02 * (4 / leniency - 24), 0.25);
                    int after = CornerMath.LowerBound(corners, start + 0.5);

                    for (int i = CornerMath.LowerBound(corners, start); i < after; i++)
                        strain[i] += spike;

                    continue;
                }

                double gap = 0.001 * (end - start);
                double held = 1 + 6 * 0.001 * (longBodies[end] - longBodies[start]);
                double spread = gap < 2 * leniency / 3 ? gap - leniency / 2 : leniency / 6;

                double value = 1 / gap
                               * Math.Pow(0.08 / leniency * (1 - 24 / leniency * spread * spread), 0.25)
                               * Math.Max(streamBoost(gap), held);

                int to = CornerMath.LowerBound(corners, end);

                for (int i = CornerMath.LowerBound(corners, start); i < to; i++)
                    strain[i] += Math.Min(value * anchor[i], Math.Max(value, value * 2 - 10));
            }

            return CornerMath.WindowSum(corners, strain, 500, 0.001);
        }

        private static double streamBoost(double gap)
        {
            double rate = 7.5 / gap;

            return rate is > 160 and < 360
                ? 1 + 1.7e-7 * (rate - 160) * Math.Pow(rate - 360, 2)
                : 1;
        }

        /// <summary>
        /// The running total, per millisecond, of the weight of long note bodies being held.
        /// </summary>
        private static double[] longNoteBodies(ManiaNote[] notes, int endTime)
        {
            double[] held = new double[endTime];

            foreach (var note in notes)
            {
                if (!note.IsLong)
                    continue;

                for (int t = Math.Min(note.Head + 60, note.Tail); t < note.Tail; t++)
                    held[t] += t < note.Head + 120 ? 1.3 : 1;
            }

            double[] total = new double[endTime + 1];

            for (int t = 0; t < endTime; t++)
                total[t + 1] = total[t] + Math.Min(held[t], 2.5 + 0.5 * held[t]);

            return total;
        }
    }
}
