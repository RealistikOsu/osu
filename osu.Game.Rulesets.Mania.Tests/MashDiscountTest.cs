using System.Linq;
using NUnit.Framework;
using osu.Game.Rulesets.Mania.Difficulty.Calculation;
using osu.Game.Rulesets.Mania.Scoring;

namespace osu.Game.Rulesets.Mania.Tests
{
    [TestFixture]
    public class MashDiscountTest
    {
        [Test]
        public void AccuracyRisesAsRowsSpreadOut()
        {
            double accuracyAt(int gap) => MashDiscount.SimulateAccuracy(rows(3, 4, gap), 4, windows());

            Assert.That(accuracyAt(83), Is.LessThan(0.6));
            Assert.That(accuracyAt(111), Is.GreaterThan(accuracyAt(83)));
            Assert.That(accuracyAt(133), Is.GreaterThan(accuracyAt(111)));
            Assert.That(accuracyAt(170), Is.GreaterThanOrEqualTo(accuracyAt(133)).And.GreaterThan(0.99));
        }

        [Test]
        public void DiscountsSlowDenseChords() => Assert.That(multiplierFor(rows(3, 4, 170), 4), Is.EqualTo(0.7).Within(0.01));

        [Test]
        public void LeavesFastDenseChords() => Assert.That(multiplierFor(rows(3, 4, 83), 4), Is.EqualTo(1));

        [Test]
        public void LeavesLongNoteChords()
        {
            var notes = rows(3, 4, 250).Select(n => n with { Tail = n.Head + 200 }).ToArray();

            Assert.That(multiplierFor(notes, 4), Is.EqualTo(1));
        }

        [Test]
        public void StaysInsideItsSection()
        {
            var chords = rows(3, 4, 170);
            var stream = Enumerable.Range(0, 100).Select(i => new ManiaNote(i % 4, 60000 + i * 300)).ToArray();
            var discount = MashDiscount.Create(chords.Concat(stream).ToArray(), 4, windows());

            Assert.That(discount(stream[0].Head), Is.EqualTo(1));
        }

        [Test]
        public void LeavesSingleStreams() => Assert.That(multiplierFor(rows(1, 4, 300), 4), Is.EqualTo(1));

        [Test]
        public void LeavesLowKeyCounts() => Assert.That(multiplierFor(rows(2, 3, 300), 3), Is.EqualTo(1));

        private static double multiplierFor(ManiaNote[] notes, int keyCount) => MashDiscount.Create(notes, keyCount, windows())(notes[notes.Length / 2].Head);

        /// <summary>
        /// 200 rows of <paramref name="size"/> notes, leaving out different columns each time.
        /// </summary>
        private static ManiaNote[] rows(int size, int keyCount, int gap)
        {
            var random = new System.Random(1);

            return Enumerable.Range(0, 200)
                             .SelectMany(row => Enumerable.Range(0, keyCount)
                                                          .OrderBy(_ => random.Next())
                                                          .Take(size)
                                                          .Select(column => new ManiaNote(column, 1000 + row * gap)))
                             .ToArray();
        }

        private static ManiaHitWindows windows()
        {
            var result = new ManiaHitWindows();
            result.SetDifficulty(8);
            return result;
        }
    }
}
