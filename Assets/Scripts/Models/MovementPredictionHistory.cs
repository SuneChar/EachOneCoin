namespace EachOneCoin
{
    /// <summary>Bounded, ordered client inputs retained until authoritative acknowledgement.</summary>
    public sealed class MovementPredictionHistory<T>
    {
        private readonly T[] entries;
        private int head;
        private int count;
        private uint acknowledged;

        public MovementPredictionHistory(int capacity)
        {
            if (capacity <= 0) throw new System.ArgumentOutOfRangeException(nameof(capacity));
            entries = new T[capacity];
        }

        public int Count => count;
        public uint Acknowledged => acknowledged;
        public uint LastSequence => (uint)((ulong)acknowledged + (uint)count);

        // Sequence numbers do not wrap within a session.
        public bool TryAppend(T input, out uint sequence)
        {
            sequence = 0;
            ulong next = (ulong)acknowledged + (uint)count + 1UL;
            if (count == entries.Length || next > uint.MaxValue) return false;
            entries[(head + count) % entries.Length] = input;
            count++;
            sequence = (uint)next;
            return true;
        }

        // A stale or future acknowledgement must never discard pending inputs.
        public bool Acknowledge(uint sequence)
        {
            if (sequence < acknowledged || sequence > LastSequence) return false;
            int remove = (int)(sequence - acknowledged);
            for (int i = 0; i < remove; i++)
            {
                entries[head] = default;
                head = (head + 1) % entries.Length;
            }
            count -= remove;
            acknowledged = sequence;
            return true;
        }

        public T this[int index]
        {
            get
            {
                if (index < 0 || index >= count) throw new System.ArgumentOutOfRangeException(nameof(index));
                return entries[(head + index) % entries.Length];
            }
        }

        public void Reset(uint baseline = 0)
        {
            System.Array.Clear(entries, 0, entries.Length);
            head = 0;
            count = 0;
            acknowledged = baseline;
        }
    }
}
