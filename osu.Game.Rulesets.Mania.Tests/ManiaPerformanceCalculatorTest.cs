using System;
using System.Linq;
using NUnit.Framework;
using osu.Game.Online.API.Requests.Responses;
using osu.Game.Rulesets.Mania.Difficulty;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Scoring;
using osu.Game.Scoring;

namespace osu.Game.Rulesets.Mania.Tests
{
    [TestFixture]
    public class ManiaPerformanceCalculatorTest
    {
        [Test]
        public void AttributesSurviveDatabaseRoundTrip()
        {
            var beatmap = ManiaTestMaps.Working("seven-key");
            var original = (ManiaDifficultyAttributes)new ManiaDifficultyCalculator(new ManiaRuleset().RulesetInfo, beatmap).Calculate();

            var rebuilt = new ManiaDifficultyAttributes();
            rebuilt.FromDatabaseAttributes(original.ToDatabaseAttributes().ToDictionary(a => a.attributeId, a => Convert.ToDouble(a.value)), new APIBeatmap());

            var score = new ScoreInfo(beatmap.Beatmap.BeatmapInfo, new ManiaRuleset().RulesetInfo)
            {
                Statistics = { [HitResult.Perfect] = 3000, [HitResult.Great] = 400, [HitResult.Good] = 71 }
            };

            Assert.That(performanceOf(score, rebuilt), Is.EqualTo(performanceOf(score, original)).Within(1e-9));
        }

        [Test]
        public void DifficultyAdjustOverallDifficultyCounts()
        {
            double stars(float od) => new ManiaDifficultyCalculator(new ManiaRuleset().RulesetInfo, ManiaTestMaps.Working("seven-key"))
                                      .Calculate(new[] { new ManiaModDifficultyAdjust { OverallDifficulty = { Value = od } } }).StarRating;

            Assert.That(stars(10), Is.GreaterThan(stars(0)));
        }

        [Test]
        public void EmptyMapGivesZeroPp()
        {
            var score = new ScoreInfo { Ruleset = new ManiaRuleset().RulesetInfo };

            Assert.That(performanceOf(score, new ManiaDifficultyAttributes()), Is.Zero);
        }

        private static double performanceOf(ScoreInfo score, ManiaDifficultyAttributes attributes) =>
            new ManiaRuleset().CreatePerformanceCalculator().Calculate(score, attributes).Total;
    }
}
