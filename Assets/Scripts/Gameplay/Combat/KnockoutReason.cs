namespace EachOneCoin.Gameplay
{
    // Why a participant was knocked out; drives the message shown on the local player's death.
    public enum KnockoutReason
    {
        Swing,
        Hole,
        Spike,
        Obstacle,
        Wall
    }

    public static class KnockoutReasonText
    {
        public static string Describe(KnockoutReason reason)
        {
            switch (reason)
            {
                case KnockoutReason.Hole: return "你淹死了";
                case KnockoutReason.Spike: return "你被扎死了";
                case KnockoutReason.Obstacle: return "你被撞死了";
                case KnockoutReason.Wall: return "你被撞死了";
                default: return "你被打死了";
            }
        }
    }
}
