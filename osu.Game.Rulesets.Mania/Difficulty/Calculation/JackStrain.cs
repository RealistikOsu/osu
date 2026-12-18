using System;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    internal static class JackStrain
    {
        /// <summary>
        /// Strain from repeated presses of the same column, and the time between those presses per column.
        /// </summary>
        public static (double[] Strain, double[][] Gaps) Calculate(ManiaNote[][] columns, double[] corners, double leniency)
        {
            double[][] strains = new double[columns.Length][];
            double[][] gaps = new double[columns.Length][];

            for (int column = 0; column < columns.Length; column++)
            {
                double[] strain = new double[corners.Length];
                gaps[column] = new double[corners.Length];
                Array.Fill(gaps[column], 1e9);

                var notes = columns[column];

                for (int n = 0; n + 1 < notes.Length; n++)
                {
                    double gap = 0.001 * (notes[n + 1].Head - notes[n].Head);
                    double value = 1 / gap / (gap + 0.11 * Math.Pow(leniency, 0.25));
                    double nerf = 1 - 7e-5 * Math.Pow(0.15 + Math.Abs(gap - 0.08), -4);

                    int to = CornerMath.LowerBound(corners, notes[n + 1].Head);

                    for (int i = CornerMath.LowerBound(corners, notes[n].Head); i < to; i++)
                    {
                        strain[i] = value * nerf;
                        gaps[column][i] = gap;
                    }
                }

                strains[column] = CornerMath.WindowSum(corners, strain, 500, 0.001);
            }

            double[] combined = new double[corners.Length];

            for (int i = 0; i < corners.Length; i++)
            {
                double sum = 0;
                double weights = 0;

                for (int column = 0; column < columns.Length; column++)
                {
                    double weight = 1 / gaps[column][i];
                    sum += Math.Pow(Math.Max(strains[column][i], 0), 5) * weight;
                    weights += weight;
                }

                combined[i] = Math.Pow(sum / Math.Max(1e-9, weights), 0.2);
            }

            return (combined, gaps);
        }
    }
}
