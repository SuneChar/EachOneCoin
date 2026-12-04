using System;

namespace EachOneCoin
{
    public enum PaintDifficulty : byte { Easy = 0, Relaxed = 1, Connected = 2, Normal = 3 }
    public enum CoinDifficulty : byte { Easy = 0, Relaxed = 1, Hard = 2 }
    public enum HealthDifficulty : byte { Easy = 0, Relaxed = 1, Normal = 2, Hard = 3 }

    // A value shared by the menus, authoritative match rules, and their consumers.
    [Serializable]
    public struct MatchDifficultySettings
    {
        public PaintDifficulty paint;
        public CoinDifficulty coins;
        public HealthDifficulty health;
        // Matches NpcController.Difficulty's existing serialized and network codes.
        public byte npcDifficulty;

        public static MatchDifficultySettings Default => new MatchDifficultySettings
        {
            paint = PaintDifficulty.Easy,
            coins = CoinDifficulty.Easy,
            health = HealthDifficulty.Easy,
            npcDifficulty = 1
        };

        public bool IsValid => (byte)paint <= 3 && (byte)coins <= 2 && (byte)health <= 3 && npcDifficulty <= 2;
        public float PaintSeconds => PaintDurationFor(paint);
        public static float PaintDurationFor(PaintDifficulty difficulty)
            => difficulty == PaintDifficulty.Relaxed ? 0.2f : difficulty == PaintDifficulty.Easy ? 0.5f : difficulty == PaintDifficulty.Normal ? 1f : 0f;
        public int CoinsPerEvent => coins == CoinDifficulty.Relaxed ? 4 : coins == CoinDifficulty.Easy ? 3 : 2;
        public int InitialHealth => health == HealthDifficulty.Relaxed ? 9 : health == HealthDifficulty.Easy ? 6 : 3;
        public int AttackDamage => InitialHealth / 3;
        public int ObstacleHealthLoss => health == HealthDifficulty.Hard ? 2 : 1;
    }
}
