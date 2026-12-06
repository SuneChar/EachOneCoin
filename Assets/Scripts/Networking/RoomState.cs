using System;
using System.Security.Cryptography;
using EachOneCoin.Gameplay;

namespace EachOneCoin.Networking
{
    // The server owns seat assignments. Reserved seats remain occupied until reclaimed or expired.
    public sealed class RoomState
    {
        public const int Capacity = 4;
        public const int DefaultAppearanceCount = 5;
        public const byte UnspecifiedAppearance = byte.MaxValue;
        public const double ReconnectSeconds = 15d;
        private sealed class Seat
        {
            public int? Connection;
            public string Token;
            public bool Reserved;
            public double Deadline;
            public byte AppearanceIndex = UnspecifiedAppearance;
            public string PlayerName;
        }
        private readonly Seat[] seats = { new Seat(), new Seat(), new Seat(), new Seat() };
        public int HostSlot { get; private set; }
        public bool FillEmptyWithNpcs { get; private set; }
        public MatchDifficultySettings DifficultySettings { get; private set; } = MatchDifficultySettings.Default;
        public byte NpcDifficulty => DifficultySettings.npcDifficulty;
        public string SelectedMapId { get; private set; } = string.Empty;
        public int CatalogCount { get; private set; } = DefaultAppearanceCount;
        public bool AllowDuplicateAppearances { get; private set; } = true;

        public void ConfigureAppearances(int catalogCount, bool allowDuplicates)
        {
            CatalogCount = catalogCount > 0 ? catalogCount : DefaultAppearanceCount;
            AllowDuplicateAppearances = allowDuplicates;
            for (int i = 0; i < Capacity; i++)
            {
                if (!IsOccupied(i)) continue;
                seats[i].AppearanceIndex = ResolveSeatAppearance(i, seats[i].AppearanceIndex);
            }
        }

        public int Add(int connectionId)
        {
            for (int i = 0; i < Capacity; i++) if (seats[i].Connection == connectionId) return i;
            for (int i = 0; i < Capacity; i++)
                if (!IsOccupied(i))
                {
                    seats[i].Connection = connectionId;
                    seats[i].Token = GenerateToken();
                    seats[i].AppearanceIndex = ResolveSeatAppearance(i, (byte)i);
                    return i;
                }
            return -1;
        }

        public int AddWithAppearance(int connectionId, byte requestedAppearance)
        {
            int existing = SlotOf(connectionId);
            if (existing >= 0) return existing;
            int slot = Add(connectionId);
            if (slot < 0) return -1;
            seats[slot].AppearanceIndex = ResolveSeatAppearance(slot, requestedAppearance);
            return slot;
        }

        public int AddWithProfile(int connectionId, byte requestedAppearance, string playerName)
        {
            int existing = SlotOf(connectionId);
            if (existing >= 0) return existing;
            int slot = AddWithAppearance(connectionId, requestedAppearance);
            if (slot < 0) return -1;
            seats[slot].PlayerName = PlayerNameStore.SanitizeForStorage(playerName);
            return slot;
        }

        public bool SetPlayerName(int connectionId, string playerName)
        {
            int slot = SlotOf(connectionId);
            if (slot < 0) return false;
            seats[slot].PlayerName = PlayerNameStore.SanitizeForStorage(playerName);
            return true;
        }

        public string NameAt(int slot) => slot >= 0 && slot < Capacity && IsOccupied(slot) ? (seats[slot].PlayerName ?? string.Empty) : string.Empty;

        public bool SetAppearance(int connectionId, byte requestedAppearance)
        {
            int slot = SlotOf(connectionId);
            if (slot < 0 || requestedAppearance >= CatalogCount) return false;
            if (!AllowDuplicateAppearances && IsAppearanceTakenByOther(slot, requestedAppearance)) return false;
            seats[slot].AppearanceIndex = requestedAppearance;
            return true;
        }

        public byte AppearanceAt(int slot) => slot >= 0 && slot < Capacity && IsOccupied(slot) ? seats[slot].AppearanceIndex : UnspecifiedAppearance;

        public bool TryMoveOrSwapSeat(int connectionId, int targetSlot)
        {
            if (targetSlot < 0 || targetSlot >= Capacity) return false;
            int fromSlot = SlotOf(connectionId);
            if (fromSlot < 0 || fromSlot == targetSlot) return false;
            if (seats[fromSlot].Reserved || seats[targetSlot].Reserved) return false;

            if (!IsOccupied(targetSlot))
            {
                Seat moving = seats[fromSlot];
                seats[fromSlot] = seats[targetSlot];
                seats[targetSlot] = moving;
                Release(fromSlot);
            }
            else
            {
                Seat temp = seats[fromSlot];
                seats[fromSlot] = seats[targetSlot];
                seats[targetSlot] = temp;
            }

            if (fromSlot == HostSlot) HostSlot = targetSlot;
            else if (targetSlot == HostSlot) HostSlot = fromSlot;
            return true;
        }

        public bool Reserve(int connectionId, double now)
        {
            int slot = SlotOf(connectionId);
            if (slot < 0 || slot == HostSlot || double.IsNaN(now) || double.IsInfinity(now)) return false;
            seats[slot].Connection = null;
            seats[slot].Reserved = true;
            if (seats[slot].Deadline <= 0d) seats[slot].Deadline = now + ReconnectSeconds;
            return true;
        }

        public int Reclaim(int connectionId, string token, double now)
        {
            if (string.IsNullOrEmpty(token) || double.IsNaN(now) || double.IsInfinity(now) || SlotOf(connectionId) >= 0) return -1;
            for (int i = 0; i < Capacity; i++)
            {
                if (i == HostSlot) continue;
                var seat = seats[i];
                if (!seat.Reserved || now >= seat.Deadline || !TokenEquals(seat.Token, token)) continue;
                seat.Connection = connectionId; seat.Reserved = false;
                return i;
            }
            return -1;
        }

        public bool IsTokenConnected(string token)
        {
            if (string.IsNullOrEmpty(token)) return false;
            for (int i = 0; i < Capacity; i++) if (i != HostSlot && seats[i].Connection.HasValue && TokenEquals(seats[i].Token, token)) return true;
            return false;
        }

        public bool IsExpired(int slot, double now) => slot >= 0 && slot < Capacity && slot != HostSlot && seats[slot].Reserved && now >= seats[slot].Deadline;
        public bool IsReclaimExpired(int slot, double now) => slot >= 0 && slot < Capacity && slot != HostSlot && seats[slot].Deadline > 0d && now >= seats[slot].Deadline;
        public double RemainingSeconds(int slot, double now) => slot >= 0 && slot < Capacity && slot != HostSlot && seats[slot].Deadline > 0d ? Math.Max(0d, seats[slot].Deadline - now) : 0d;
        public void CommitReclaim(int slot) { if (slot >= 0 && slot < Capacity && slot != HostSlot && seats[slot].Connection.HasValue) seats[slot].Deadline = 0d; }
        public bool IsReserved(int slot) => slot >= 0 && slot < Capacity && seats[slot].Reserved;
        public bool IsConnected(int slot) => slot >= 0 && slot < Capacity && seats[slot].Connection.HasValue;
        public string TokenAt(int slot) => slot >= 0 && slot < Capacity ? seats[slot].Token : null;

        public void Remove(int connectionId) { int slot = SlotOf(connectionId); if (slot >= 0) Release(slot); }
        public void Release(int slot)
        {
            if (slot < 0 || slot >= Capacity) return;
            seats[slot].Connection = null; seats[slot].Reserved = false; seats[slot].Deadline = 0; seats[slot].Token = null;
            seats[slot].AppearanceIndex = UnspecifiedAppearance;
            seats[slot].PlayerName = null;
        }
        public bool IsOccupied(int index) => seats[index].Connection.HasValue || seats[index].Reserved;
        public int SlotOf(int connectionId)
        {
            for (int i = 0; i < Capacity; i++) if (seats[i].Connection == connectionId) return i;
            return -1;
        }
        public int? ConnectionAt(int index) => seats[index].Connection;
        public void SetNpcFill(bool enabled) { FillEmptyWithNpcs = enabled; }
        public void SetNpcDifficulty(byte difficulty)
        {
            var settings = DifficultySettings;
            settings.npcDifficulty = difficulty <= 2 ? difficulty : (byte)0;
            DifficultySettings = settings;
        }
        public bool SetDifficultySettings(MatchDifficultySettings settings)
        {
            if (!settings.IsValid) return false;
            DifficultySettings = settings;
            return true;
        }
        public void SetSelectedMapId(string mapId) { SelectedMapId = string.IsNullOrWhiteSpace(mapId) ? string.Empty : mapId.Trim(); }

        private byte ResolveSeatAppearance(int slot, byte requested)
        {
            int count = CatalogCount > 0 ? CatalogCount : DefaultAppearanceCount;
            byte candidate = requested < count ? requested : (byte)(slot % count);
            if (AllowDuplicateAppearances || !IsAppearanceTakenByOther(slot, candidate)) return candidate;
            for (int i = 0; i < count; i++)
            {
                byte option = (byte)i;
                if (!IsAppearanceTakenByOther(slot, option)) return option;
            }
            return candidate;
        }

        private bool IsAppearanceTakenByOther(int slot, byte appearance)
        {
            for (int i = 0; i < Capacity; i++)
                if (i != slot && IsOccupied(i) && seats[i].AppearanceIndex == appearance) return true;
            return false;
        }

        private static string GenerateToken()
        {
            var bytes = new byte[32];
            using (var rng = RandomNumberGenerator.Create()) rng.GetBytes(bytes);
            return Convert.ToBase64String(bytes);
        }
        private static bool TokenEquals(string expected, string supplied)
        {
            if (expected == null || supplied == null || expected.Length != supplied.Length) return false;
            int difference = 0;
            for (int i = 0; i < expected.Length; i++) difference |= expected[i] ^ supplied[i];
            return difference == 0;
        }
    }
}
