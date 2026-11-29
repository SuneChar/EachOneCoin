namespace EachOneCoin.Gameplay
{
    // Single-player selection persists through a scene reload; network and replay ignore it.
    public static class NpcDifficultySelection
    {
        public static NpcController.Difficulty? Selected { get; set; }
    }
}
