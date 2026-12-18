// Copyright (c) ppy Pty Ltd <contact@ppy.sh>. Licensed under the MIT Licence.
// See the LICENCE file in the repository root for full licence text.

using System;
using System.Collections.Generic;
using System.Linq;
using osu.Game.Beatmaps;
using osu.Game.Extensions;
using osu.Game.Rulesets.Difficulty;
using osu.Game.Rulesets.Difficulty.Preprocessing;
using osu.Game.Rulesets.Difficulty.Skills;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Rulesets.Mania.Difficulty.Calculation;
using osu.Game.Rulesets.Mania.Mods;
using osu.Game.Rulesets.Mania.Objects;
using osu.Game.Rulesets.Mania.Scoring;
using osu.Game.Rulesets.Mods;
using osu.Game.Rulesets.Objects;
using osu.Game.Utils;

namespace osu.Game.Rulesets.Mania.Difficulty
{
    public class ManiaDifficultyCalculator : DifficultyCalculator
    {
        private const int timed_steps = 20;

        // Times this far out only come from broken maps, and would overflow the calculation.
        private const double time_limit = 1e9;

        private readonly bool isForCurrentRuleset;

        private ManiaDifficultyAttributes? latestTimed;

        public override int Version => 20261218;

        public ManiaDifficultyCalculator(IRulesetInfo ruleset, IWorkingBeatmap beatmap)
            : base(ruleset, beatmap)
        {
            isForCurrentRuleset = beatmap.BeatmapInfo.Ruleset.MatchesOnlineID(ruleset);
        }

        protected override DifficultyAttributes CreateDifficultyAttributes(IBeatmap beatmap, Mod[] mods, Skill[] skills)
        {
            if (beatmap == Beatmap)
                return rate(beatmap, mods);

            // CalculateTimed asks after every object, and each answer reads the whole map so far, so only some are worked out.
            int count = beatmap.HitObjects.Count;
            int step = Math.Max(1, Beatmap.HitObjects.Count / timed_steps);

            if (count == 1 || count == Beatmap.HitObjects.Count || count % step == 0)
                latestTimed = rate(beatmap, mods);

            return new ManiaDifficultyAttributes
            {
                StarRating = latestTimed!.StarRating,
                Variety = latestTimed.Variety,
                AccScalar = latestTimed.AccScalar,
                TotalNotes = count,
                Mods = mods,
                MaxCombo = beatmap.HitObjects.Sum(maxComboForObject),
            };
        }

        private ManiaDifficultyAttributes rate(IBeatmap beatmap, Mod[] mods)
        {
            if (beatmap.HitObjects.Count == 0)
                return new ManiaDifficultyAttributes { Mods = mods };

            double clockRate = ModUtils.CalculateRateWithMods(mods);
            int realTime(double time) => (int)Math.Clamp(Math.Floor(time / clockRate), -time_limit, time_limit);

            ManiaNote[] notes = beatmap.HitObjects
                                       .Cast<ManiaHitObject>()
                                       .Select(h => new ManiaNote(h.Column, realTime(h.StartTime), h is HoldNote hold ? realTime(hold.EndTime) : -1))
                                       .ToArray();

            int keyCount = ((ManiaBeatmap)Beatmap).TotalColumns;

            var result = ManiaStarRating.Calculate(notes,
                keyCount,
                ManiaStarRating.Leniency(greatWindow(mods)),
                mods.Any(m => m is ModClassic),
                difficultyMultiplier(notes, keyCount, mods));

            return new ManiaDifficultyAttributes
            {
                StarRating = result.Stars,
                Variety = result.Variety,
                AccScalar = result.AccScalar,
                TotalNotes = notes.Length,
                Mods = mods,
                MaxCombo = beatmap.HitObjects.Sum(maxComboForObject),
            };
        }

        private Func<double, double> difficultyMultiplier(ManiaNote[] notes, int keyCount, Mod[] mods)
        {
            var mashing = MashDiscount.Create(notes, keyCount, hitWindows(mods));

            // Converts carry the scroll velocity of a map made for another ruleset.
            if (!isForCurrentRuleset || mods.Any(m => m is ManiaModConstantSpeed))
                return mashing;

            var scrolling = ScrollVelocityBonus.Create(Beatmap.ControlPointInfo, notes, ModUtils.CalculateRateWithMods(mods));
            return time => mashing(time) * scrolling(time);
        }

        /// <summary>
        /// Stable's great window in real time, which is what the star rating was tuned against.
        /// </summary>
        private double greatWindow(Mod[] mods)
        {
            double od = Beatmap.Difficulty.OverallDifficulty;

            double window = isForCurrentRuleset
                ? 64 - Math.Ceiling(3 * od)
                : Math.Round(od) > 4 ? 34 : 47;

            if (mods.Any(m => m is ManiaModHardRock))
                window = Math.Floor(window / 1.4);
            else if (mods.Any(m => m is ManiaModEasy))
                window = Math.Floor(window * 1.4);

            return window + 0.5;
        }

        /// <summary>
        /// The windows a player is judged by, in real time.
        /// </summary>
        private ManiaHitWindows hitWindows(Mod[] mods)
        {
            var windows = new ManiaHitWindows
            {
                ClassicModActive = mods.Any(m => m is ManiaModClassic),
                ScoreV2Active = mods.Any(m => m is ManiaModScoreV2),
                IsConvert = !isForCurrentRuleset,
            };

            if (mods.Any(m => m is ManiaModHardRock))
                windows.DifficultyMultiplier = ManiaModHardRock.HIT_WINDOW_DIFFICULTY_MULTIPLIER;
            else if (mods.Any(m => m is ManiaModEasy))
                windows.DifficultyMultiplier = ManiaModEasy.HIT_WINDOW_DIFFICULTY_MULTIPLIER;

            windows.SetDifficulty(Beatmap.Difficulty.OverallDifficulty);
            return windows;
        }

        private static int maxComboForObject(HitObject hitObject)
        {
            if (hitObject is HoldNote hold)
                return 1 + (int)((hold.EndTime - hold.StartTime) / 100);

            return 1;
        }

        protected override IEnumerable<DifficultyHitObject> CreateDifficultyHitObjects(IBeatmap beatmap, Mod[] mods) => Enumerable.Empty<DifficultyHitObject>();

        protected override Skill[] CreateSkills(IBeatmap beatmap, Mod[] mods) => Array.Empty<Skill>();

        protected override Mod[] DifficultyAdjustmentMods
        {
            get
            {
                var mods = new Mod[]
                {
                    new ManiaModDoubleTime(),
                    new ManiaModHalfTime(),
                    new ManiaModEasy(),
                    new ManiaModHardRock(),
                };

                if (isForCurrentRuleset)
                    return mods;

                // if we are a convert, we can be played in any key mod.
                return mods.Concat(new Mod[]
                {
                    new ManiaModKey1(),
                    new ManiaModKey2(),
                    new ManiaModKey3(),
                    new ManiaModKey4(),
                    new ManiaModKey5(),
                    new MultiMod(new ManiaModKey5(), new ManiaModDualStages()),
                    new ManiaModKey6(),
                    new MultiMod(new ManiaModKey6(), new ManiaModDualStages()),
                    new ManiaModKey7(),
                    new MultiMod(new ManiaModKey7(), new ManiaModDualStages()),
                    new ManiaModKey8(),
                    new MultiMod(new ManiaModKey8(), new ManiaModDualStages()),
                    new ManiaModKey9(),
                    new MultiMod(new ManiaModKey9(), new ManiaModDualStages()),
                }).ToArray();
            }
        }
    }
}
