// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;

namespace osu.Game.Rulesets.Mania.Difficulty
{
    public class ManiaPerformanceCalculator : PerformanceCalculator
    {
        private int countPerfect;
        private int countGreat;
        private int countGood;
        private int countOk;
        private int countMeh;
        private int countMiss;
        private double scoreAccuracy;

        public ManiaPerformanceCalculator()
            : base(new ManiaRuleset())
        {
        }

        protected override PerformanceAttributes CreatePerformanceAttributes(ScoreInfo score, DifficultyAttributes attributes)
        {
            var maniaAttributes = (ManiaDifficultyAttributes)attributes;

            countPerfect = score.Statistics.GetValueOrDefault(HitResult.Perfect);
            countGreat = score.Statistics.GetValueOrDefault(HitResult.Great);
            countGood = score.Statistics.GetValueOrDefault(HitResult.Good);
            countOk = score.Statistics.GetValueOrDefault(HitResult.Ok);
            countMeh = score.Statistics.GetValueOrDefault(HitResult.Meh);
            countMiss = Math.Max(0, score.Statistics.GetValueOrDefault(HitResult.Miss));
            scoreAccuracy = Math.Clamp(calculateCustomAccuracy(), 0, 1);

            double multiplier = 1.0;

            if (score.Mods.Any(m => m is ModNoFail))
                multiplier *= 0.75;
            if (score.Mods.Any(m => m is ModEasy))
                multiplier *= 0.9;

            double difficultyValue = computeDifficultyValue(maniaAttributes);
            double totalValue = difficultyValue
                                * multiplier
                                * varietyMultiplier(maniaAttributes.Variety)
                                * accuracyMultiplier(maniaAttributes.AccScalar)
                                * lengthMultiplier(maniaAttributes);

            return new ManiaPerformanceAttributes
            {
                Difficulty = difficultyValue,
                Total = totalValue
            };
        }

        private double computeDifficultyValue(ManiaDifficultyAttributes attributes)
        {
            // Nothing is awarded at 80% accuracy or below.
            double proportion = scoreAccuracy > 0.8
                ? 4.5 * (scoreAccuracy - 0.8) / Math.Pow(100 * (1 - scoreAccuracy) + Math.Pow(0.9, 20), 0.05)
                : 0;

            return 9.8 * Math.Pow(Math.Max(attributes.StarRating - 0.15, 0.05), 2.2) * proportion;
        }

        private static double varietyMultiplier(double variety) => 0.945 + 0.11 / (1 + Math.Exp(-3 * (variety - 3.25)));

        private double accuracyMultiplier(double accScalar)
        {
            double scale = 0.87 + 0.26 / (1 + Math.Exp(-20 * (accScalar - 1)));
            double weight = Math.Pow(scoreAccuracy, 20);

            return scale * (2 * weight - 1) + 2 - 2 * weight;
        }

        private static double lengthMultiplier(ManiaDifficultyAttributes attributes) =>
            1.1 / (1 + Math.Sqrt(attributes.StarRating / (2 * Math.Max(1, attributes.TotalNotes))));

        private double totalHits => countPerfect + countOk + countGreat + countGood + countMeh + countMiss;

        /// <summary>
        /// Accuracy used to weight judgements independently from the score's actual accuracy.
        /// </summary>
        private double calculateCustomAccuracy()
        {
            if (totalHits == 0)
                return 0;

            return (countPerfect * 305 + countGreat * 300 + countGood * 200 + countOk * 100 + countMeh * 50) / (totalHits * 305);
        }
    }
}
