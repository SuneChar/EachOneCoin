using System;

namespace EachOneCoin
{
    // One instance per participant. The caller supplies the authoritative cell and connectivity.
    public sealed class PaintProgress
    {
        public bool IsActive { get; private set; }
        public GridPosition Cell { get; private set; }
        public float Elapsed { get; private set; }

        public void Cancel()
        {
            IsActive = false;
            Elapsed = 0f;
        }

        // Returns true when the caller should attempt to paint this cell. Passing canPaint=false
        // represents a participant who left play or a cell that is already owned or unpaintable.
        public bool Tick(GridPosition cell, bool canPaint, bool hasConnectedNeighbor, float delaySeconds, float deltaTime)
        {
            if (float.IsNaN(delaySeconds) || float.IsInfinity(delaySeconds) || delaySeconds < 0f)
                throw new ArgumentOutOfRangeException(nameof(delaySeconds));
            if (float.IsNaN(deltaTime) || float.IsInfinity(deltaTime) || deltaTime < 0f)
                throw new ArgumentOutOfRangeException(nameof(deltaTime));
            if (!canPaint)
            {
                Cancel();
                return false;
            }
            if (!IsActive || !Cell.Equals(cell))
            {
                Cell = cell;
                Elapsed = 0f;
                IsActive = true;
            }
            if (hasConnectedNeighbor || delaySeconds == 0f)
            {
                Cancel();
                return true;
            }
            Elapsed = Math.Min(delaySeconds, Elapsed + deltaTime);
            if (Elapsed < delaySeconds) return false;
            Cancel();
            return true;
        }
    }
}
