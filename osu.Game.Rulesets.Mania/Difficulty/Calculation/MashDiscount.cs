using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Mania.Scoring;
using osu.Game.Rulesets.Scoring;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    /// <summary>
    /// Lowers the difficulty of chord sections that can be played by pressing every column at once.
    /// A press with no note inside the miss window costs nothing, so no column has to be read.
    /// </summary>
    public static class MashDiscount
    {
        private const double strength = 0.3;
        private const int section_length = 4000;
        private const int offset_step = 4;

        private static readonly (HitResult Result, int Value)[] judgements =
        {
            (HitResult.Perfect, 305),
            (HitResult.Great, 300),
            (HitResult.Good, 200),
            (HitResult.Ok, 100),
            (HitResult.Meh, 50),
        };

        /// <summary>
        /// The multiplier for the difficulty at a time, from the sections either side of it.
        /// </summary>
        public static Func<double, double> Create(IReadOnlyList<ManiaNote> notes, int keyCount, ManiaHitWindows windows)
        {
            if (keyCount < 4 || notes.Count == 0)
                return _ => 1;

            var sections = notes.GroupBy(n => (int)Math.Floor((double)n.Head / section_length))
                                .OrderBy(g => g.Key)
                                .Select(g => (Centre: (g.Key + 0.5) * section_length, Multiplier: multiplierFor(g.ToArray(), keyCount, windows)))
                                .ToArray();

            double[] centres = sections.Select(s => s.Centre).ToArray();
            double[] multipliers = sections.Select(s => s.Multiplier).ToArray();

            return time =>
            {
                int next = CornerMath.LowerBound(centres, time);

                if (next == 0)
                    return multipliers[0];

                if (next == centres.Length)
                    return multipliers[^1];

                double progress = (time - centres[next - 1]) / (centres[next] - centres[next - 1]);
                return multipliers[next - 1] + progress * (multipliers[next] - multipliers[next - 1]);
            };
        }

        /// <summary>
        /// The accuracy of pressing every column once per row, at whichever offset from the rows scores best.
        /// </summary>
        public static double SimulateAccuracy(IReadOnlyList<ManiaNote> notes, int keyCount, ManiaHitWindows windows)
        {
            double[] rows = notes.Select(n => (double)n.Head).Distinct().Order().ToArray();
            double[][] columns = Enumerable.Range(0, keyCount)
                                           .Select(c => notes.Where(n => n.Column == c).Select(n => (double)n.Head).Order().ToArray())
                                           .ToArray();

            double[] limits = judgements.Select(j => windows.WindowFor(j.Result)).ToArray();
            double missWindow = windows.WindowFor(HitResult.Miss);
            int best = 0;

            for (double offset = -missWindow; offset <= limits[^1]; offset += offset_step)
            {
                int score = 0;

                foreach (double[] column in columns)
                {
                    int next = 0;

                    foreach (double row in rows)
                    {
                        double press = row + offset;

                        while (next < column.Length && press - column[next] > limits[^1])
                            next++;

                        if (next == column.Length || column[next] - press > missWindow)
                            continue;

                        double error = Math.Abs(press - column[next]);

                        for (int i = 0; i < limits.Length; i++)
                        {
                            if (error <= limits[i])
                            {
                                score += judgements[i].Value;
                                break;
                            }
                        }

                        next++;
                    }
                }

                best = Math.Max(best, score);
            }

            return best / (305.0 * notes.Count);
        }

        private static double multiplierFor(ManiaNote[] section, int keyCount, ManiaHitWindows windows)
        {
            double notesPerRow = (double)section.Length / section.Select(n => n.Head).Distinct().Count();
            double fill = ramp(notesPerRow / keyCount, 0.4, 0.7);

            if (notesPerRow < 2 || fill == 0)
                return 1;

            return 1 - strength * fill * ramp(SimulateAccuracy(section, keyCount, windows), 0.9, 1);
        }

        private static double ramp(double value, double from, double to) => Math.Clamp((value - from) / (to - from), 0, 1);
    }
}
