using NUnit.Framework;

namespace EachOneCoin.Tests
{
    public class MovementInputQueueTests
    {
        [Test]
        public void Acknowledgement_AdvancesOnlyAfterStepCompletes()
        {
            var queue = new MovementInputQueue<int>(2);
            Assert.That(queue.TryEnqueue(1, 10), Is.True);
            Assert.That(queue.LastCompleted, Is.Zero);
            Assert.That(queue.TryBegin(out int value), Is.True);
            Assert.That(value, Is.EqualTo(10));
            Assert.That(queue.LastCompleted, Is.Zero);
            Assert.That(queue.TryBegin(out _), Is.False);
            Assert.That(queue.Complete(), Is.True);
            Assert.That(queue.LastCompleted, Is.EqualTo(1));
            Assert.That(queue.Complete(), Is.False);
        }

        [Test]
        public void Queue_RejectsGapsDuplicatesAndOverflow_ThenAcceptsNextAfterCompletion()
        {
            var queue = new MovementInputQueue<int>(2);
            Assert.That(queue.TryEnqueue(2, 20), Is.False);
            Assert.That(queue.TryEnqueue(1, 10), Is.True);
            Assert.That(queue.TryEnqueue(1, 10), Is.False);
            Assert.That(queue.TryEnqueue(2, 20), Is.True);
            Assert.That(queue.TryEnqueue(3, 30), Is.False);
            Assert.That(queue.TryBegin(out _), Is.True);
            Assert.That(queue.Complete(), Is.True);
            Assert.That(queue.TryEnqueue(3, 30), Is.True);
            Assert.That(queue.TryBegin(out int second), Is.True);
            Assert.That(second, Is.EqualTo(20));
            Assert.That(queue.Complete(), Is.True);
            Assert.That(queue.TryBegin(out int third), Is.True);
            Assert.That(third, Is.EqualTo(30));
        }

        [Test]
        public void Reset_DiscardsPendingAndInProgressInputAndRestartsSequence()
        {
            var queue = new MovementInputQueue<int>(2);
            queue.TryEnqueue(1, 10);
            queue.TryBegin(out _);
            queue.Reset();
            Assert.That(queue.Complete(), Is.False);
            Assert.That(queue.Count, Is.Zero);
            Assert.That(queue.LastCompleted, Is.Zero);
            Assert.That(queue.TryEnqueue(1, 20), Is.True);
            Assert.That(queue.TryBegin(out int value), Is.True);
            Assert.That(value, Is.EqualTo(20));
        }
    }
}
