using Mirror;

namespace EachOneCoin.Networking
{
    public struct PaintProgressEntry
    {
        public bool active;
        public ushort x, y;
        public byte percent;
    }

    public struct PaintProgressMessage : NetworkMessage
    {
        public uint sequence;
        public PaintProgressEntry p0, p1, p2, p3;
        public PaintProgressEntry At(int slot) => slot == 0 ? p0 : slot == 1 ? p1 : slot == 2 ? p2 : p3;
    }
}
