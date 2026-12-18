using System;
using System.Collections.Generic;
using System.Linq;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    internal static class PressingStrain
    {
        /// <summary>
        /// Strain from the rate of presses over all columns.
        /// </summary>
        public static double[] Calculate(ManiaNote[] notes, double[] anchor, double[] corners, double leniency)
        {
            var heldBetween = longNoteBodies(notes);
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
                double held = 1 + 6 * 0.001 * heldBetween(start, end);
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
        /// The weight of long note bodies held between two times.
        /// </summary>
        private static Func<int, int, double> longNoteBodies(ManiaNote[] notes)
        {
            var changes = new SortedDictionary<int, double> { [0] = 0 };

            void change(int time, double amount) => changes[time] = changes.GetValueOrDefault(time) + amount;

            foreach (var note in notes)
            {
                if (!note.IsLong)
                    continue;

                change(Math.Min(note.Head + 60, note.Tail), 1.3);
                change(Math.Min(note.Head + 120, note.Tail), -0.3);
                change(note.Tail, -1);
            }

            double[] times = changes.Keys.Select(t => (double)t).ToArray();
            double[] weights = new double[times.Length];
            double[] totals = new double[times.Length];
            double held = 0;

            for (int i = 0; i < times.Length; i++)
            {
                held += changes[(int)times[i]];
                weights[i] = Math.Min(held, 2.5 + 0.5 * held);

                if (i > 0)
                    totals[i] = totals[i - 1] + weights[i - 1] * (times[i] - times[i - 1]);
            }

            double totalTo(int time)
            {
                int index = CornerMath.LowerBound(times, time + 0.5) - 1;
                return index < 0 ? 0 : totals[index] + weights[index] * (time - times[index]);
            }

            return (start, end) => totalTo(end) - totalTo(start);
        }
    }
}
