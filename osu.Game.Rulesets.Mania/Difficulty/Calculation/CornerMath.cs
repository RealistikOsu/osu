using System;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    /// <summary>
    /// Functions sampled at "corners", the sorted times at which they may change.
    /// </summary>
    internal static class CornerMath
    {
        /// <summary>
        /// The index of the first corner at or after <paramref name="value"/>.
        /// </summary>
        public static int LowerBound(double[] corners, double value)
        {
            int low = 0;
            int high = corners.Length;

            while (low < high)
            {
                int mid = (low + high) / 2;

                if (corners[mid] < value)
                    low = mid + 1;
                else
                    high = mid;
            }

            return low;
        }

        /// <summary>
        /// The integral of a step function over a window either side of each corner, times <paramref name="scale"/>.
        /// </summary>
        public static double[] WindowSum(double[] corners, double[] values, double window, double scale)
        {
            double[] result = slide(corners, values, window, out _);

            for (int i = 0; i < result.Length; i++)
                result[i] *= scale;

            return result;
        }

        /// <summary>
        /// The mean of a step function over a window either side of each corner.
        /// </summary>
        public static double[] WindowMean(double[] corners, double[] values, double window)
        {
            double[] result = slide(corners, values, window, out double[] widths);

            for (int i = 0; i < result.Length; i++)
                result[i] = widths[i] > 0 ? result[i] / widths[i] : 0;

            return result;
        }

        public static double[] Linear(double[] targets, double[] corners, double[] values)
        {
            double[] result = new double[targets.Length];

            for (int i = 0; i < targets.Length; i++)
            {
                double target = targets[i];

                if (target <= corners[0])
                    result[i] = values[0];
                else if (target >= corners[^1])
                    result[i] = values[^1];
                else
                {
                    int next = LowerBound(corners, target);
                    double progress = (target - corners[next - 1]) / (corners[next] - corners[next - 1]);
                    result[i] = values[next - 1] + progress * (values[next] - values[next - 1]);
                }
            }

            return result;
        }

        public static double[] Step(double[] targets, double[] corners, double[] values)
        {
            double[] result = new double[targets.Length];

            for (int i = 0; i < targets.Length; i++)
            {
                int index = Array.BinarySearch(corners, targets[i]);

                if (index < 0)
                    index = ~index - 1;

                result[i] = values[Math.Clamp(index, 0, values.Length - 1)];
            }

            return result;
        }

        private static double[] slide(double[] corners, double[] values, double window, out double[] widths)
        {
            double[] integral = new double[corners.Length];

            for (int i = 1; i < corners.Length; i++)
                integral[i] = integral[i - 1] + values[i - 1] * (corners[i] - corners[i - 1]);

            double integralTo(double time)
            {
                if (time <= corners[0])
                    return 0;

                if (time >= corners[^1])
                    return integral[^1];

                int index = LowerBound(corners, time) - 1;
                return integral[index] + values[index] * (time - corners[index]);
            }

            double[] result = new double[corners.Length];
            widths = new double[corners.Length];

            for (int i = 0; i < corners.Length; i++)
            {
                double from = Math.Max(corners[i] - window, corners[0]);
                double to = Math.Min(corners[i] + window, corners[^1]);

                result[i] = integralTo(to) - integralTo(from);
                widths[i] = to - from;
            }

            return result;
        }
    }
}
