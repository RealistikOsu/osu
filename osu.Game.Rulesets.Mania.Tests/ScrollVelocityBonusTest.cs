using System.Linq;
using NUnit.Framework;
using osu.Game.Beatmaps.ControlPoints;
using osu.Game.Rulesets.Mania.Difficulty;
using osu.Game.Rulesets.Mania.Difficulty.Calculation;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Mods;

namespace osu.Game.Rulesets.Mania.Tests
{
    [TestFixture]
    public class ScrollVelocityBonusTest
    {
        private static readonly ManiaNote[] notes = Enumerable.Range(0, 200).Select(i => new ManiaNote(i % 4, 1000 + i * 100)).ToArray();

        [Test]
        public void ConstantVelocityGivesNothing()
        {
            var points = new ControlPointInfo();
            points.Add(0, new TimingControlPoint { BeatLength = 500 });
            points.Add(0, new EffectControlPoint { ScrollSpeed = 0.5 });

            var bonus = ScrollVelocityBonus.Create(points, notes, 1);

            Assert.That(notes.Select(n => bonus(n.Head)), Is.All.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void VelocityBeforeTheFirstPointIsTheFirstPoints()
        {
            var points = new ControlPointInfo();
            points.Add(1000, new TimingControlPoint { BeatLength = 500 });
            points.Add(1000, new EffectControlPoint { ScrollSpeed = 0.5 });

            var bonus = ScrollVelocityBonus.Create(points, notes, 1);

            Assert.That(notes.Select(n => bonus(n.Head)), Is.All.EqualTo(1).Within(1e-9));
        }

        [Test]
        public void ChangingVelocityGivesABonusUpToTheCap()
        {
            var points = new ControlPointInfo();
            points.Add(0, new TimingControlPoint { BeatLength = 500 });

            for (int time = 1000; time < 21000; time += 200)
                points.Add(time, new EffectControlPoint { ScrollSpeed = time % 400 == 0 ? 4 : 0.25 });

            var bonus = ScrollVelocityBonus.Create(points, notes, 1);

            Assert.That(bonus(10000), Is.GreaterThan(1).And.LessThanOrEqualTo(1.5));
        }

        [TestCase("polyriddim-sv", "polyriddim-nsv")]
        [TestCase("polyriddim-sv-vip", "polyriddim-nsv-vip")]
        public void SvMapsRateAboveTheirTwins(string sv, string noSv) => Assert.That(stars(sv), Is.GreaterThan(stars(noSv) * 1.05));

        [Test]
        public void ConstantSpeedRemovesTheBonus() =>
            Assert.That(stars("polyriddim-sv", new ManiaModConstantSpeed()), Is.EqualTo(stars("polyriddim-nsv")).Within(0.01));

        private static double stars(string name, params Mod[] mods) =>
            new ManiaDifficultyCalculator(new ManiaRuleset().RulesetInfo, ManiaTestMaps.Working(name)).Calculate(mods).StarRating;
    }
}
