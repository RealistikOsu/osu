using osu.Game.Beatmaps;
using osu.Game.Beatmaps.Formats;
using osu.Game.IO;
using osu.Game.Rulesets.Mania.Beatmaps;
using osu.Game.Tests.Beatmaps;

namespace osu.Game.Rulesets.Mania.Tests
{
    public static class ManiaTestMaps
    {
        public static ManiaBeatmap Load(string name) => (ManiaBeatmap)Working(name).GetPlayableBeatmap(new ManiaRuleset().RulesetInfo);

        public static IWorkingBeatmap Working(string name)
        {
            using var resource = typeof(ManiaTestMaps).Assembly.GetManifestResourceStream($"{typeof(ManiaTestMaps).Assembly.GetName().Name}.Resources.Testing.Beatmaps.{name}.osu")!;
            using var reader = new LineBufferedReader(resource);

            var beatmap = Decoder.GetDecoder<Beatmap>(reader).Decode(reader);
            beatmap.BeatmapInfo.Ruleset = new ManiaRuleset().RulesetInfo;

            return new TestWorkingBeatmap(beatmap);
        }
    }
}
