using System;
using System.IO;
using System.Linq;
using NUnit.Framework;
using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Formats;
using osu.Game.IO;
using osu.Game.Rulesets.Mania.Difficulty;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Mods;
using osu.Game.Tests.Beatmaps;

namespace osu.Game.Rulesets.Mania.Tests
{
    [TestFixture]
    public class StarReportTest
    {
        [Test]
        [Explicit("Set MANIA_MAPS to a folder of .osu files to compare star ratings while tuning.")]
        public void Report()
        {
            foreach (string path in Directory.GetFiles(Environment.GetEnvironmentVariable("MANIA_MAPS")!, "*.osu").Order())
            {
                using var reader = new LineBufferedReader(File.OpenRead(path));

                var beatmap = Decoder.GetDecoder<Beatmap>(reader).Decode(reader);
                beatmap.BeatmapInfo.Ruleset = new ManiaRuleset().RulesetInfo;

                var calculator = new ManiaDifficultyCalculator(beatmap.BeatmapInfo.Ruleset, new TestWorkingBeatmap(beatmap));
                double stars(params Mod[] mods) => calculator.Calculate(mods).StarRating;

                TestContext.Progress.WriteLine(
                    $"ROW|{Path.GetFileNameWithoutExtension(path)}|{beatmap.Difficulty.CircleSize}K|{stars():0.00}|{stars(new ManiaModHalfTime()):0.00}|{stars(new ManiaModDoubleTime()):0.00}");
            }
        }
    }
}
