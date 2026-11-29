using NUnit.Framework;

namespace EachOneCoin.Tests
{
    public class MovementPredictionHistoryTests
    {
        [Test]
        public void Acknowledge_RemovesOnlyConfirmedInputsAndPreservesReplayOrder()
        {
            var history = new MovementPredictionHistory<int>(3);
            Assert.That(history.TryAppend(10, out uint first), Is.True);
            Assert.That(first, Is.EqualTo(1));
            history.TryAppend(20, out _);
            history.TryAppend(30, out _);
            Assert.That(history.TryAppend(40, out _), Is.False);
            Assert.That(history.Acknowledge(1), Is.True);
            Assert.That(history.TryAppend(40, out uint fourth), Is.True);
            Assert.That(fourth, Is.EqualTo(4));
            Assert.That(history.Count, Is.EqualTo(3));
            Assert.That(history[0], Is.EqualTo(20));
            Assert.That(history[1], Is.EqualTo(30));
            Assert.That(history[2], Is.EqualTo(40));
        }

        [Test]
        public void InvalidAcknowledgements_DoNotDiscardInputs()
        {
            var history = new MovementPredictionHistory<int>(3);
            history.TryAppend(10, out _);
            history.TryAppend(20, out _);
            Assert.That(history.Acknowledge(1), Is.True);
            Assert.That(history.Acknowledge(0), Is.False);
            Assert.That(history.Acknowledge(3), Is.False);
            Assert.That(history.Acknowledge(1), Is.True);
            Assert.That(history.Count, Is.EqualTo(1));
            Assert.That(history[0], Is.EqualTo(20));
        }

        [Test]
        public void Reset_ClearsHistoryAndUsesNewBaselineWithoutSequenceWrap()
        {
            var history = new MovementPredictionHistory<int>(2);
            history.TryAppend(10, out _);
            history.Reset(uint.MaxValue - 1);
            Assert.That(history.Count, Is.Zero);
            Assert.That(history.TryAppend(20, out uint sequence), Is.True);
            Assert.That(sequence, Is.EqualTo(uint.MaxValue));
            Assert.That(history.TryAppend(30, out _), Is.False);
            Assert.That(history.Acknowledge(uint.MaxValue), Is.True);
            Assert.That(history.TryAppend(30, out _), Is.False);
            history.Reset();
            Assert.That(history.TryAppend(40, out sequence), Is.True);
            Assert.That(sequence, Is.EqualTo(1));
        }
    }
}
