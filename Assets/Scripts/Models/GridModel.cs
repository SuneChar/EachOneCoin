using System;
using System.Collections.Generic;

namespace EachOneCoin
{
    public readonly struct GridPosition : IEquatable<GridPosition>
    {
        public int X { get; }
        public int Y { get; }
        public GridPosition(int x, int y) { X = x; Y = y; }
        public bool Equals(GridPosition other) => X == other.X && Y == other.Y;
        public override bool Equals(object obj) => obj is GridPosition other && Equals(other);
        public override int GetHashCode() => unchecked((X * 397) ^ Y);
    }

    public readonly struct GridEdge
    {
        public GridPosition From { get; }
        public GridPosition To { get; }
        public GridEdge(GridPosition from, GridPosition to) { From = from; To = to; }
    }

    public sealed class GridModel
    {
        private readonly int?[,] owners;
        private readonly bool[,] blocked;
        private bool[,,] blockedEdges;
        private readonly Dictionary<int, GridPosition> spawns = new Dictionary<int, GridPosition>();
        private readonly bool[,] connected;
        private readonly Queue<GridPosition> queue = new Queue<GridPosition>();
        private static readonly int[] Dx = { 1, -1, 0, 0 };
        private static readonly int[] Dy = { 0, 0, 1, -1 };

        public int Width { get; }
        public int Height { get; }
        public uint Revision { get; private set; }

        public GridModel(int width, int height, IReadOnlyList<GridPosition> spawnPositions)
        {
            if (width <= 0) throw new ArgumentOutOfRangeException(nameof(width));
            if (height <= 0) throw new ArgumentOutOfRangeException(nameof(height));
            if (spawnPositions == null) throw new ArgumentNullException(nameof(spawnPositions));
            if (spawnPositions.Count < 1 || spawnPositions.Count > 4) throw new ArgumentOutOfRangeException(nameof(spawnPositions));
            Width = width;
            Height = height;
            owners = new int?[width, height];
            blocked = new bool[width, height];
            connected = new bool[width, height];
            for (int i = 0; i < spawnPositions.Count; i++)
            {
                var position = spawnPositions[i];
                if (!Contains(position) || owners[position.X, position.Y].HasValue)
                    throw new ArgumentException("Spawn positions must be unique and inside the grid.", nameof(spawnPositions));
                spawns.Add(i, position);
                owners[position.X, position.Y] = i;
            }
        }

        public bool Contains(GridPosition position) => position.X >= 0 && position.X < Width && position.Y >= 0 && position.Y < Height;

        public int? OwnerAt(GridPosition position)
        {
            if (!Contains(position)) throw new ArgumentOutOfRangeException(nameof(position));
            return owners[position.X, position.Y];
        }

        public bool IsBlocked(GridPosition position)
        {
            if (!Contains(position)) throw new ArgumentOutOfRangeException(nameof(position));
            return blocked[position.X, position.Y];
        }

        internal void SetBlocked(GridPosition position, bool value)
        {
            if (!Contains(position)) throw new ArgumentOutOfRangeException(nameof(position));
            if (blocked[position.X, position.Y] == value) return;
            blocked[position.X, position.Y] = value;
            unchecked { Revision++; }
        }

        internal void SetEdgeBlocked(GridPosition from, GridPosition to)
        {
            if (!Contains(from) || !Contains(to)) throw new ArgumentOutOfRangeException(nameof(to));
            int dx = to.X - from.X, dy = to.Y - from.Y;
            int direction = dx == 1 && dy == 0 ? 0 : dx == -1 && dy == 0 ? 1 : dx == 0 && dy == 1 ? 2 : dx == 0 && dy == -1 ? 3 : -1;
            if (direction < 0) throw new ArgumentException("Edge endpoints must be cardinal neighbours.", nameof(to));
            if (blockedEdges == null) blockedEdges = new bool[Width, Height, 4];
            int opposite = direction ^ 1;
            if (blockedEdges[from.X, from.Y, direction]) return;
            blockedEdges[from.X, from.Y, direction] = true;
            blockedEdges[to.X, to.Y, opposite] = true;
            unchecked { Revision++; }
        }

        internal void SetOwner(GridPosition position, int participantId)
        {
            owners[position.X, position.Y] = participantId;
            unchecked { Revision++; }
        }

        // Replica data is validated completely before any cell is changed. 0 = empty, 1..4 = owner + 1.
        public bool ApplyReplicaSnapshot(byte[] values)
        {
            if (values == null || values.Length != Width * Height) return false;
            for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++)
                if (!ValidReplicaOwner(new GridPosition(x, y), values[x * Height + y])) return false;
            bool changed = false;
            for (int x = 0; x < Width; x++) for (int y = 0; y < Height; y++)
            {
                byte encoded = values[x * Height + y];
                int? owner = encoded == 0 ? (int?)null : encoded - 1;
                if (owners[x, y] == owner) continue;
                owners[x, y] = owner;
                changed = true;
            }
            if (changed) unchecked { Revision++; }
            return true;
        }

        public bool ApplyReplicaOwner(GridPosition position, byte encoded)
        {
            if (!ValidReplicaOwner(position, encoded)) return false;
            int? owner = encoded == 0 ? (int?)null : encoded - 1;
            if (owners[position.X, position.Y] != owner)
            {
                owners[position.X, position.Y] = owner;
                unchecked { Revision++; }
            }
            return true;
        }

        private bool ValidReplicaOwner(GridPosition position, byte encoded)
        {
            if (!Contains(position) || encoded > spawns.Count || (blocked[position.X, position.Y] && encoded != 0)) return false;
            foreach (var spawn in spawns)
                if (spawn.Value.Equals(position)) return encoded == spawn.Key + 1;
            return true;
        }

        public bool IsConnected(int participantId, GridPosition target)
        {
            if (!Contains(target) || blocked[target.X, target.Y] || owners[target.X, target.Y] != participantId) return false;
            BuildConnected(participantId);
            return connected[target.X, target.Y];
        }

        // Tests an unpainted target against the current spawn-connected region and the intervening edge.
        public bool HasConnectedNeighbor(int participantId, GridPosition target)
        {
            if (!Contains(target) || blocked[target.X, target.Y]) return false;
            BuildConnected(participantId);
            for (int i = 0; i < Dx.Length; i++)
            {
                var neighbor = new GridPosition(target.X + Dx[i], target.Y + Dy[i]);
                if (!Contains(neighbor) || (blockedEdges != null && blockedEdges[target.X, target.Y, i])) continue;
                if (connected[neighbor.X, neighbor.Y]) return true;
            }
            return false;
        }

        // Copies the entire connected region so renderers need only one search per participant.
        public void CopyConnectedTo(int participantId, bool[,] destination)
        {
            if (destination == null) throw new ArgumentNullException(nameof(destination));
            if (destination.GetLength(0) != Width || destination.GetLength(1) != Height)
                throw new ArgumentException("Destination must match grid dimensions.", nameof(destination));
            BuildConnected(participantId);
            Array.Copy(connected, destination, connected.Length);
        }

        private void BuildConnected(int participantId)
        {
            Array.Clear(connected, 0, connected.Length);
            queue.Clear();
            if (!spawns.TryGetValue(participantId, out var spawn) || blocked[spawn.X, spawn.Y]) return;
            connected[spawn.X, spawn.Y] = true;
            queue.Enqueue(spawn);
            while (queue.Count > 0)
            {
                var current = queue.Dequeue();
                for (int i = 0; i < Dx.Length; i++)
                {
                    var next = new GridPosition(current.X + Dx[i], current.Y + Dy[i]);
                    if (!Contains(next) || (blockedEdges != null && blockedEdges[current.X, current.Y, i]) || blocked[next.X, next.Y] || connected[next.X, next.Y] || owners[next.X, next.Y] != participantId) continue;
                    connected[next.X, next.Y] = true;
                    queue.Enqueue(next);
                }
            }
        }
    }
}
