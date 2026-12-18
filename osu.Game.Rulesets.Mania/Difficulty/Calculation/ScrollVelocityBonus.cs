using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Beatmaps.ControlPoints;

namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    /// <summary>
    /// Raises the difficulty where notes approach at a speed unlike the one the player has been reading.
    /// </summary>
    public static class ScrollVelocityBonus
    {
        private const double strength = 0.5;
        private const double cap = 1.5;
        private const double adaptation = 3000;
        private const double smoothing = 1000;

        private static readonly double[] lookbacks = { 150, 300, 450 };

        public static Func<double, double> Create(ControlPointInfo points, IReadOnlyList<ManiaNote> notes, double clockRate)
        {
            var position = scrollPosition(points);

            double speedOver(double end, double realDuration)
            {
                double duration = realDuration * clockRate;
                return (position(end) - position(end - duration)) / duration;
            }

            double irregularity(double time)
            {
                double usual = speedOver(time, adaptation);
                return lookbacks.Average(l => Math.Abs(Math.Log(Math.Clamp(speedOver(time, l) / usual, 0.25, 4))));
            }

            double[] times = notes.Select(n => (double)n.Head).Order().ToArray();
            double[] total = new double[times.Length + 1];

            for (int i = 0; i < times.Length; i++)
                total[i + 1] = total[i] + irregularity(times[i] * clockRate);

            return time =>
            {
                int from = CornerMath.LowerBound(times, time - smoothing);
                int to = CornerMath.LowerBound(times, time + smoothing);

                return from == to ? 1 : Math.Min(cap, 1 + strength * (total[to] - total[from]) / (to - from));
            };
        }

        /// <summary>
        /// How far the playfield has scrolled by a time, in arbitrary units.
        /// </summary>
        private static Func<double, double> scrollPosition(ControlPointInfo points)
        {
            double[] changes = points.TimingPoints.Select(p => p.Time)
                                     .Concat(points.EffectPoints.Select(p => p.Time))
                                     .Append(0)
                                     .Distinct()
                                     .Order()
                                     .ToArray();

            // Before the first point the playfield already scrolls at that point's speed.
            EffectControlPoint effectAt(double time) => points.EffectPoints.Count > 0 && time < points.EffectPoints[0].Time ? points.EffectPoints[0] : points.EffectPointAt(time);

            double[] speeds = Array.ConvertAll(changes, t => effectAt(t).ScrollSpeed / points.TimingPointAt(t).BeatLength);
            double[] positions = new double[changes.Length];

            for (int i = 1; i < changes.Length; i++)
                positions[i] = positions[i - 1] + speeds[i - 1] * (changes[i] - changes[i - 1]);

            return time =>
            {
                int index = Math.Max(0, CornerMath.LowerBound(changes, time) - 1);
                return positions[index] + speeds[index] * (time - changes[index]);
            };
        }
    }
}
