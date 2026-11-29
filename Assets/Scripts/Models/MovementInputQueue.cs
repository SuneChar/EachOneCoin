namespace EachOneCoin
{
    /// <summary>
    /// Ordered, bounded input storage. A sequence is acknowledged only after its
    /// simulation step completes; receiving or starting a step is not an acknowledgement.
    /// The owner is responsible for pacing simulation against server time.
    /// </summary>
    public sealed class MovementInputQueue<T>
    {
        private readonly T[] entries;
        private int head;
        private int count;
        private bool inProgress;
        private uint lastCompleted;

        public MovementInputQueue(int capacity)
        {
            if (capacity <= 0) throw new System.ArgumentOutOfRangeException(nameof(capacity));
            entries = new T[capacity];
        }

        public int Count => count;
        public uint LastCompleted => lastCompleted;

        // Sequences start at one after Reset. Wrapping requires a fresh session.
        public bool TryEnqueue(uint sequence, T input)
        {
            if (count == entries.Length || lastCompleted == uint.MaxValue ||
                (ulong)lastCompleted + (uint)count + 1UL != sequence) return false;
            entries[(head + count) % entries.Length] = input;
            count++;
            return true;
        }

        public bool TryBegin(out T input)
        {
            if (inProgress || count == 0) { input = default; return false; }
            inProgress = true;
            input = entries[head];
            return true;
        }

        public bool Complete()
        {
            if (!inProgress) return false;
            entries[head] = default;
            head = (head + 1) % entries.Length;
            count--;
            lastCompleted++;
            inProgress = false;
            return true;
        }

        public void Reset()
        {
            System.Array.Clear(entries, 0, entries.Length);
            head = 0;
            count = 0;
            inProgress = false;
            lastCompleted = 0;
        }
    }
}
