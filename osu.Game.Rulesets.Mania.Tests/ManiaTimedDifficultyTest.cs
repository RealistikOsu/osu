using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mania.Difficulty;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Tests.Beatmaps;

namespace osu.Game.Rulesets.Mania.Tests
{
    [TestFixture]
    public class ManiaTimedDifficultyTest
    {
        [Test]
        public void LongMapIsQuickAndEndsOnTheFullDifficulty()
        {
            var beatmap = new ManiaBeatmap(new StageDefinition(4));
            beatmap.BeatmapInfo.Ruleset = new ManiaRuleset().RulesetInfo;
            beatmap.HitObjects.AddRange(Enumerable.Range(0, 6000).Select(i => new Note { Column = i % 4, StartTime = i * 100 }));

            var calculator = new ManiaDifficultyCalculator(beatmap.BeatmapInfo.Ruleset, new TestWorkingBeatmap(beatmap));
            var full = calculator.Calculate();
            var watch = Stopwatch.StartNew();

            var timed = calculator.CalculateTimed();

            Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(20)));
            Assert.That(timed, Has.Count.EqualTo(6000));
            Assert.That(timed[^1].Attributes.StarRating, Is.EqualTo(full.StarRating));
            Assert.That(timed[0].Attributes.StarRating, Is.LessThan(timed[^1].Attributes.StarRating));
            Assert.That(timed.Select((t, i) => ((ManiaDifficultyAttributes)t.Attributes).TotalNotes == i + 1), Is.All.True);
        }
    }
}
