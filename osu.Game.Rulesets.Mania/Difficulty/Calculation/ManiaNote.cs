namespace osu.Game.Rulesets.Mania.Difficulty.Calculation
{
    /// <summary>
    /// A note in real time milliseconds. <paramref name="Tail"/> is -1 for a note that is not held.
    /// </summary>
    public readonly record struct ManiaNote(int Column, int Head, int Tail = -1)
    {
        public bool IsLong => Tail >= 0;
    }
}
