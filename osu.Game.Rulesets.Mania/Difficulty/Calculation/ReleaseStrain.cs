using System;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    internal static class ReleaseStrain
    {
        /// <summary>
        /// Strain from letting go of long notes.
        /// </summary>
        public static double[] Calculate(ManiaNote[][] columns, ManiaNote[] tails, double[] corners, double leniency)
        {
            double[] independence = Array.ConvertAll(tails, note =>
            {
                var column = columns[note.Column];
                int index = Array.FindIndex(column, n => n.Head >= note.Head);
                double nextHead = index + 1 < column.Length ? column[index + 1].Head : 1e9;

                double held = 0.001 * Math.Abs(note.Tail - note.Head - 80) / leniency;
                double released = 0.001 * Math.Abs(nextHead - note.Tail - 80) / leniency;

                return 2 / (2 + Math.Exp(-5 * (held - 0.75)) + Math.Exp(-5 * (released - 0.75)));
            });

            double[] strain = new double[corners.Length];

            for (int n = 0; n + 1 < tails.Length; n++)
            {
                double gap = 0.001 * (tails[n + 1].Tail - tails[n].Tail);
                int to = CornerMath.LowerBound(corners, tails[n + 1].Tail);

                for (int i = CornerMath.LowerBound(corners, tails[n].Tail); i < to; i++)
                    strain[i] = 0.08 * Math.Pow(gap, -0.5) / leniency * (1 + 0.8 * (independence[n] + independence[n + 1]));
            }

            return CornerMath.WindowSum(corners, strain, 500, 0.001);
        }
    }
}
