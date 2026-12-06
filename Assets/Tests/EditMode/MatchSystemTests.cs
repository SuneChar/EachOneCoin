using System;
using NUnit.Framework;

namespace EachOneCoin.Tests
{
    public class MatchSystemTests
    {
        private MatchSessionModel session;
        private MatchSystem rules;
        private static readonly GridPosition[] Spawns = { new GridPosition(0, 0), new GridPosition(2, 2) };

        [SetUp]
        public void SetUp()
        {
            TestMatchArchitecture.Interface.Deinit();
            session = TestMatchArchitecture.Interface.GetModel<MatchSessionModel>();
            rules = TestMatchArchitecture.Interface.GetSystem<MatchSystem>();
        }

        [TearDown]
        public void TearDown() => TestMatchArchitecture.Interface.Deinit();

        [Test]
        public void StartMatch_TransitionsOnlyOnce()
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            Assert.That(rules.StartMatch(), Is.True);
            Assert.That(match.Status, Is.EqualTo(MatchStatus.Playing));
            Assert.That(rules.StartMatch(), Is.False);
        }

        [Test]
        public void Rules_ForwardMatchOperationsAndDamageResult()
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            rules.StartMatch();
            var cell = new GridPosition(1, 0);
            Assert.That(rules.TryPaint(0, cell), Is.True);
            Assert.That(rules.TryCollectCoin(0, cell), Is.True);
            Assert.That(rules.TryObstacleContact(0), Is.True);
            Assert.That(rules.TryDamage(0, 2, 3, out int dropped), Is.True);
            Assert.That(dropped, Is.EqualTo(1));
            Assert.That(match.Participants[0].Status, Is.EqualTo(ParticipantStatus.Respawning));
            Assert.That(rules.TryRespawn(0), Is.True);
            Assert.That(match.Participants[0].Health, Is.EqualTo(2));
            rules.AdvanceTime(1f);
            Assert.That(match.RemainingTime, Is.EqualTo(59f));
        }

        [TestCase(0, 0)]
        [TestCase(1, 1)]
        [TestCase(2, 1)]
        public void Fall_DropsAtMostOneCoinAndRespawnsAtCurrentMaximumHealth(int startingCoins, int expectedDrop)
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            rules.StartMatch();
            for (int i = 0; i < startingCoins; i++)
                Assert.That(rules.TryCollectCoin(0, Spawns[0]), Is.True);
            Assert.That(rules.TryObstacleContact(0), Is.True);
            Assert.That(rules.TryFall(0, out int dropped), Is.True);
            Assert.That(dropped, Is.EqualTo(expectedDrop));
            Assert.That(match.Participants[0].Coins, Is.EqualTo(startingCoins - expectedDrop));
            Assert.That(match.Participants[0].Health, Is.Zero);
            Assert.That(match.Participants[0].MaxHealth, Is.EqualTo(2));
            Assert.That(match.Participants[0].Status, Is.EqualTo(ParticipantStatus.Respawning));
            Assert.That(rules.TryFall(0, out int secondDrop), Is.False);
            Assert.That(secondDrop, Is.Zero);
            Assert.That(rules.TryRespawn(0), Is.True);
            Assert.That(match.Participants[0].Health, Is.EqualTo(2));
        }

        [Test]
        public void BlockedEdges_StopTerritoryConnectivityAcrossHeightCliff()
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            rules.ConfigureBlockedEdges(new[]
            {
                new GridEdge(new GridPosition(0, 0), new GridPosition(1, 0)),
                new GridEdge(new GridPosition(0, 1), new GridPosition(1, 1)),
                new GridEdge(new GridPosition(0, 2), new GridPosition(1, 2))
            });
            rules.StartMatch();
            Assert.That(rules.TryPaint(0, new GridPosition(1, 0)), Is.True);
            Assert.That(match.Grid.IsConnected(0, new GridPosition(1, 0)), Is.False);
        }

        [Test]
        public void ConnectedNeighbor_RespectsBlockedEdgesAndDisconnectedTerritory()
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            rules.ConfigureBlockedEdges(new[] { new GridEdge(new GridPosition(0, 0), new GridPosition(1, 0)) });
            rules.StartMatch();
            var target = new GridPosition(1, 0);
            Assert.That(match.Grid.HasConnectedNeighbor(0, target), Is.False);
            Assert.That(rules.TryPaint(0, new GridPosition(1, 1)), Is.True);
            Assert.That(match.Grid.HasConnectedNeighbor(0, target), Is.False);
            Assert.That(rules.TryPaint(0, new GridPosition(0, 1)), Is.True);
            Assert.That(match.Grid.HasConnectedNeighbor(0, target), Is.True);
            Assert.That(match.Grid.HasConnectedNeighbor(1, new GridPosition(-1, 0)), Is.False);
        }

        [Test]
        public void IndependentPaintProgress_FirstFinishesThenSecondOverwritesSameCell()
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            Assert.That(rules.ConfigurePaintBeforeStart(PaintDifficulty.Easy), Is.True);
            rules.StartMatch();
            var target = new GridPosition(1, 1);
            var first = new PaintProgress();
            var second = new PaintProgress();
            Assert.That(first.Tick(target, rules.CanPaint(0, target), match.Grid.HasConnectedNeighbor(0, target), 1f, 0.6f), Is.False);
            Assert.That(second.Tick(target, rules.CanPaint(1, target), match.Grid.HasConnectedNeighbor(1, target), 1f, 0.2f), Is.False);
            Assert.That(first.Tick(target, rules.CanPaint(0, target), match.Grid.HasConnectedNeighbor(0, target), 1f, 0.4f), Is.True);
            Assert.That(rules.TryPaint(0, target), Is.True);
            Assert.That(match.Grid.OwnerAt(target), Is.EqualTo(0));
            Assert.That(second.IsActive, Is.True);
            Assert.That(second.Tick(target, rules.CanPaint(1, target), match.Grid.HasConnectedNeighbor(1, target), 1f, 0.8f), Is.True);
            Assert.That(rules.TryPaint(1, target), Is.True);
            Assert.That(match.Grid.OwnerAt(target), Is.EqualTo(1));
        }

        [Test]
        public void ObstacleContactWithLoss_ClampsToZeroAndEliminates()
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            rules.StartMatch();
            Assert.That(rules.TryObstacleContactWithLoss(0, 0), Is.False);
            Assert.That(rules.TryObstacleContactWithLoss(0, 2), Is.True);
            Assert.That(match.Participants[0].MaxHealth, Is.EqualTo(1));
            Assert.That(rules.TryObstacleContactWithLoss(0, 2), Is.True);
            Assert.That(match.Participants[0].MaxHealth, Is.Zero);
            Assert.That(match.Participants[0].Health, Is.Zero);
            Assert.That(match.Participants[0].Status, Is.EqualTo(ParticipantStatus.Lost));
        }

        [Test]
        public void BlockedEdges_RejectInvalidInputBeforeChangingGrid()
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            uint revision = match.Grid.Revision;
            Assert.Throws<ArgumentException>(() => rules.ConfigureBlockedEdges(new[]
            {
                new GridEdge(new GridPosition(0, 0), new GridPosition(1, 0)),
                new GridEdge(new GridPosition(0, 0), new GridPosition(2, 0))
            }));
            Assert.That(match.Grid.Revision, Is.EqualTo(revision));
        }

        [TestCase(HealthDifficulty.Relaxed, 9, 3, 1)]
        [TestCase(HealthDifficulty.Easy, 6, 2, 1)]
        [TestCase(HealthDifficulty.Normal, 3, 1, 1)]
        [TestCase(HealthDifficulty.Hard, 3, 1, 2)]
        public void ConfigureHealth_SetsEveryParticipantAndFreezesAfterStart(HealthDifficulty difficulty, int health, int damage, int loss)
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            Assert.That(rules.ConfigureHealthBeforeStart(difficulty), Is.True);
            foreach (var participant in match.Participants)
            {
                Assert.That(participant.MaxHealth, Is.EqualTo(health));
                Assert.That(participant.Health, Is.EqualTo(health));
            }
            Assert.That(match.AttackDamageOverride, Is.EqualTo(damage));
            Assert.That(match.ObstacleHealthLoss, Is.EqualTo(loss));
            rules.StartMatch();
            Assert.That(rules.ConfigureHealthBeforeStart(HealthDifficulty.Relaxed), Is.False);
            Assert.That(rules.TryObstacleContact(0), Is.True);
            Assert.That(match.Participants[0].MaxHealth, Is.EqualTo(health - loss));
            Assert.That(match.AttackDamageOverride, Is.EqualTo(damage));
        }

        [Test]
        public void ConfigureHealth_RejectsInvalidDifficulty()
        {
            var match = session.CreateMatch(3, 3, Spawns, 3, 100f);
            Assert.That(rules.ConfigureHealthBeforeStart((HealthDifficulty)255), Is.False);
            Assert.That(match.Participants[0].MaxHealth, Is.EqualTo(3));
            Assert.That(match.AttackDamageOverride, Is.Null);
        }

        [Test]
        public void Rules_UseNewMatchAndRejectClearedSession()
        {
            var first = session.CreateMatch(3, 3, Spawns, 3, 100f);
            rules.StartMatch();
            var next = session.CreateMatch(3, 3, Spawns, 3, 100f);
            rules.StartMatch();
            Assert.That(rules.TryCollectCoin(0, Spawns[0]), Is.True);
            Assert.That(first.Participants[0].Coins, Is.Zero);
            Assert.That(next.Participants[0].Coins, Is.EqualTo(1));
            session.ClearMatch(next);
            Assert.Throws<InvalidOperationException>(() => rules.AdvanceTime(1f));
        }

        [Test]
        public void Rules_AfterArchitectureDeinitRejectsCalls()
        {
            session.CreateMatch(3, 3, Spawns, 3, 100f);
            TestMatchArchitecture.Interface.Deinit();
            Assert.Throws<InvalidOperationException>(() => rules.TryPaint(0, Spawns[0]));
        }
    }
}
