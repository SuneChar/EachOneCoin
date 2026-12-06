namespace EachOneCoin.Gameplay
{
    // Kept across single-player scene reloads; network, tutorials and replay ignore it.
    public static class MatchDifficultySelection
    {
        public static MatchDifficultySettings? Selected { get; set; }
    }
}
