using NUnit.Framework;

namespace EachOneCoin.Tests
{
    public class MatchDifficultySettingsTests
    {
        [Test]
        public void Default_UsesEasyForAllFourSettings()
        {
            var rules = MatchDifficultySettings.Default;
            Assert.That(rules.IsValid, Is.True);
            Assert.That(rules.PaintSeconds, Is.EqualTo(0.5f));
            Assert.That(rules.CoinsPerEvent, Is.EqualTo(3));
            Assert.That(rules.InitialHealth, Is.EqualTo(6));
            Assert.That(rules.AttackDamage, Is.EqualTo(2));
            Assert.That(rules.ObstacleHealthLoss, Is.EqualTo(1));
            Assert.That(rules.npcDifficulty, Is.EqualTo(1));
        }

        [TestCase(HealthDifficulty.Relaxed, 9, 3, 1)]
        [TestCase(HealthDifficulty.Easy, 6, 2, 1)]
        [TestCase(HealthDifficulty.Normal, 3, 1, 1)]
        [TestCase(HealthDifficulty.Hard, 3, 1, 2)]
        public void HealthSettings_ResolveExpectedRules(HealthDifficulty health, int maximum, int damage, int obstacleLoss)
        {
            var rules = MatchDifficultySettings.Default;
            rules.health = health;
            Assert.That(rules.InitialHealth, Is.EqualTo(maximum));
            Assert.That(rules.AttackDamage, Is.EqualTo(damage));
            Assert.That(rules.ObstacleHealthLoss, Is.EqualTo(obstacleLoss));
        }

        [TestCase(CoinDifficulty.Relaxed, 4)]
        [TestCase(CoinDifficulty.Easy, 3)]
        [TestCase(CoinDifficulty.Hard, 2)]
        public void CoinSettings_ResolveExpectedCount(CoinDifficulty difficulty, int count)
        {
            var rules = MatchDifficultySettings.Default;
            rules.coins = difficulty;
            Assert.That(rules.CoinsPerEvent, Is.EqualTo(count));
        }

        [TestCase(PaintDifficulty.Relaxed, 0.2f)]
        [TestCase(PaintDifficulty.Easy, 0.5f)]
        [TestCase(PaintDifficulty.Normal, 1f)]
        [TestCase(PaintDifficulty.Connected, 0f)]
        public void PaintSettings_ResolveExpectedDelay(PaintDifficulty difficulty, float seconds)
        {
            var rules = MatchDifficultySettings.Default;
            rules.paint = difficulty;
            Assert.That(rules.PaintSeconds, Is.EqualTo(seconds));
        }

        [Test]
        public void InvalidCodes_AreRejected()
        {
            var rules = MatchDifficultySettings.Default;
            rules.paint = (PaintDifficulty)4;
            Assert.That(rules.IsValid, Is.False);
            rules = MatchDifficultySettings.Default;
            rules.coins = (CoinDifficulty)3;
            Assert.That(rules.IsValid, Is.False);
            rules = MatchDifficultySettings.Default;
            rules.health = (HealthDifficulty)4;
            Assert.That(rules.IsValid, Is.False);
            rules = MatchDifficultySettings.Default;
            rules.npcDifficulty = 3;
            Assert.That(rules.IsValid, Is.False);
        }
    }
}
