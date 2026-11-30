using System;

namespace EachOneCoin.Gameplay.Replay
{
    // Version 3 stores five owner values in three bits each, with fixed-length, bounded decoding.
    internal static class ReplayGridCodec
    {
        public static string Encode(byte[] owners)
        {
            if (owners == null) throw new ArgumentNullException(nameof(owners));
            var packed = new byte[(owners.Length * 3 + 7) / 8];
            for (int i = 0; i < owners.Length; i++)
            {
                if (owners[i] > 4) throw new ArgumentException("Invalid grid owner.", nameof(owners));
                int bit = i * 3, index = bit >> 3, shift = bit & 7;
                packed[index] |= (byte)(owners[i] << shift);
                if (shift > 5) packed[index + 1] |= (byte)(owners[i] >> (8 - shift));
            }
            return Convert.ToBase64String(packed);
        }

        public static bool TryDecode(string encoded, int count, out byte[] owners)
        {
            owners = null;
            if (count <= 0 || count > ReplayStorage.MaximumGridCells || encoded == null) return false;
            int bytes = (count * 3 + 7) / 8;
            if (encoded.Length != ((bytes + 2) / 3) * 4) return false;
            byte[] packed;
            try { packed = Convert.FromBase64String(encoded); }
            catch (FormatException) { return false; }
            if (packed.Length != bytes) return false;
            var decoded = new byte[count];
            for (int i = 0; i < count; i++)
            {
                int bit = i * 3, index = bit >> 3, shift = bit & 7;
                int value = packed[index] >> shift;
                if (shift > 5) value |= packed[index + 1] << (8 - shift);
                decoded[i] = (byte)(value & 7);
                if (decoded[i] > 4) return false;
            }
            owners = decoded;
            return true;
        }
    }
}
