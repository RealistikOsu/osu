using System;
using System.Diagnostics;
using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets.Mania.Difficulty.Calculation;
using osu.Game.Rulesets.Mania.Objects;

namespace osu.Game.Rulesets.Mania.Tests
{
    [TestFixture]
    public class ManiaStarRatingTest
    {
        // Values from algorithm.py of sunnyxxy/Star-Rating-Rebirth at b6c1d89.
        [TestCase("polyriddim-nsv", 1.0, 4.444536565233295)]
        [TestCase("polyriddim-nsv", 1.5, 6.913498456539786)]
        [TestCase("polyriddim-nsv", 0.75, 3.091152699445408)]
        [TestCase("polyriddim-nsv-vip", 1.0, 3.710393869713272)]
        [TestCase("polyriddim-nsv-vip", 1.5, 5.91275845808976)]
        [TestCase("polyriddim-nsv-vip", 0.75, 2.639428261905271)]
        [TestCase("long-notes", 1.0, 5.471514645588951)]
        [TestCase("long-notes", 1.5, 7.344545134414147)]
        [TestCase("long-notes", 0.75, 4.877651495928422)]
        [TestCase("seven-key", 1.0, 4.1160969907142)]
        [TestCase("seven-key", 1.5, 6.429303685123307)]
        [TestCase("seven-key", 0.75, 3.0275958613895955)]
        public void MatchesReference(string name, double rate, double expected)
        {
            var beatmap = ManiaTestMaps.Load(name);
            var notes = beatmap.HitObjects.Select(h => new ManiaNote(
                h.Column,
                (int)Math.Floor(h.StartTime / rate),
                h is HoldNote hold ? (int)Math.Floor(hold.EndTime / rate) : -1)).ToArray();

            double greatWindow = 64.5 - Math.Ceiling(3.0 * beatmap.Difficulty.OverallDifficulty);
            var result = ManiaStarRating.Calculate(notes, beatmap.TotalColumns, ManiaStarRating.Leniency(greatWindow), true);

            Assert.That(result.Stars, Is.EqualTo(expected).Within(0.01));
        }

        [Test]
        public void NoNotesGiveNoStars() => Assert.That(calculate(Array.Empty<ManiaNote>(), 4).Stars, Is.Zero);

        [TestCase(4, new[] { 0 })]
        [TestCase(7, new[] { 0, 6, 0, 6 })]
        [TestCase(18, new[] { 0, 17, 9 })]
        public void SparseColumnsAreFinite(int keyCount, int[] columns)
        {
            var result = calculate(columns.Select((c, i) => new ManiaNote(c, 1000 + i * 100)).ToArray(), keyCount);

            Assert.That(double.IsFinite(result.Stars));
            Assert.That(double.IsFinite(result.Variety));
            Assert.That(double.IsFinite(result.AccScalar));
        }

        [Test]
        public void NotesBeforeZeroAreAccepted()
        {
            var early = calculate(Enumerable.Range(0, 200).Select(i => new ManiaNote(i % 4, -5000 + i * 100)).ToArray(), 4);
            var late = calculate(Enumerable.Range(0, 200).Select(i => new ManiaNote(i % 4, i * 100)).ToArray(), 4);

            Assert.That(early.Stars, Is.EqualTo(late.Stars).Within(1e-9));
        }

        [TestCase(2_000_000_000)]
        [TestCase(-2_000_000_000)]
        public void FarAwayNoteIsQuick(int time)
        {
            var notes = Enumerable.Range(0, 200).Select(i => new ManiaNote(i % 4, i * 100)).Append(new ManiaNote(0, time)).ToArray();
            var watch = Stopwatch.StartNew();

            Assert.That(double.IsFinite(calculate(notes, 4).Stars));
            Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(2)));
        }

        [Test]
        public void LongDenseMapIsQuick()
        {
            var notes = Enumerable.Range(0, 24000).Select(i => new ManiaNote(i % 4, i * 25, i % 8 == 0 ? i * 25 + 60 : -1)).ToArray();
            var watch = Stopwatch.StartNew();

            calculate(notes, 4);

            Assert.That(watch.Elapsed, Is.LessThan(TimeSpan.FromSeconds(3)));
        }

        private static StarRatingResult calculate(ManiaNote[] notes, int keyCount) =>
            ManiaStarRating.Calculate(notes, keyCount, ManiaStarRating.Leniency(40.5), true);
    }
}
