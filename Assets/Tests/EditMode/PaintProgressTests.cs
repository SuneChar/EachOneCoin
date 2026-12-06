using NUnit.Framework;

namespace EachOneCoin.Tests
{
    public class PaintProgressTests
    {
        [TestCase(0.5f)]
        [TestCase(1f)]
        public void DisconnectedCell_RequiresContinuousDelay(float delay)
        {
            var progress = new PaintProgress();
            var cell = new GridPosition(1, 1);
            Assert.That(progress.Tick(cell, true, false, delay, delay * 0.6f), Is.False);
            Assert.That(progress.IsActive, Is.True);
            Assert.That(progress.Tick(cell, true, false, delay, delay * 0.4f), Is.True);
            Assert.That(progress.IsActive, Is.False);
        }

        [Test]
        public void ChangedCellOrInactive_CancelsPreviousProgress()
        {
            var progress = new PaintProgress();
            var first = new GridPosition(1, 1);
            var next = new GridPosition(2, 1);
            Assert.That(progress.Tick(first, true, false, 1f, 0.6f), Is.False);
            Assert.That(progress.Tick(next, true, false, 1f, 0.1f), Is.False);
            Assert.That(progress.Elapsed, Is.EqualTo(0.1f).Within(0.0001f));
            Assert.That(progress.Tick(next, false, false, 1f, 0.1f), Is.False);
            Assert.That(progress.IsActive, Is.False);
            Assert.That(progress.Tick(next, true, false, 1f, 0.5f), Is.False);
        }

        [Test]
        public void ConnectedNeighbor_FinishesImmediatelyWhileWaiting()
        {
            var progress = new PaintProgress();
            var cell = new GridPosition(1, 1);
            Assert.That(progress.Tick(cell, true, false, 1f, 0.2f), Is.False);
            Assert.That(progress.Tick(cell, true, true, 1f, 0f), Is.True);
            Assert.That(progress.IsActive, Is.False);
        }

        [Test]
        public void SeparateParticipants_KeepIndependentProgressOnSameCell()
        {
            var first = new PaintProgress();
            var second = new PaintProgress();
            var cell = new GridPosition(1, 1);
            Assert.That(first.Tick(cell, true, false, 1f, 0.8f), Is.False);
            Assert.That(second.Tick(cell, true, false, 1f, 0.2f), Is.False);
            Assert.That(first.Tick(cell, true, false, 1f, 0.2f), Is.True);
            Assert.That(second.IsActive, Is.True);
            Assert.That(second.Tick(cell, true, false, 1f, 0.8f), Is.True);
        }
    }
}
