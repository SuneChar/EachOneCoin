using System;
using EachOneCoin.Networking;

namespace EachOneCoin.Gameplay.Boot
{
    public enum BootPlayMode
    {
        Solo = 0,
        Lan = 1
    }

    public readonly struct BootOrbitNodeInfo
    {
        public readonly int SlotIndex;
        public readonly string DisplayName;
        public readonly string RoleTag;
        public readonly bool IsHuman;
        public readonly bool IsOccupied;
        public readonly int FactionIndex;

        public BootOrbitNodeInfo(int slotIndex, string displayName, string roleTag, bool isHuman, bool isOccupied, int factionIndex)
        {
            SlotIndex = slotIndex;
            DisplayName = displayName ?? string.Empty;
            RoleTag = roleTag ?? string.Empty;
            IsHuman = isHuman;
            IsOccupied = isOccupied;
            FactionIndex = factionIndex;
        }
    }

    public static class BootOrbitRosterService
    {
        public const int SlotCount = 4;
        private static readonly string[] DefaultSoloBotNames = { "AI·蓝方", "AI·绿方", "AI·金方" };
        private static readonly string[] DefaultSlotLabels = { "P1", "P2", "P3", "P4" };

        public static void BuildRoster(BootPlayMode mode, LanNetworkManager network, BootOrbitNodeInfo[] buffer)
        {
            if (buffer == null || buffer.Length < SlotCount)
            {
                throw new ArgumentException("buffer must have at least 4 elements.", nameof(buffer));
            }

            string localName = ResolveLocalName(network);
            if (mode == BootPlayMode.Solo || network == null || !network.HasSnapshot)
            {
                BuildSoloOrOfflineRoster(mode, localName, buffer);
                return;
            }

            var snapshot = network.Snapshot;
            for (int i = 0; i < SlotCount; i++)
            {
                bool occupied = (snapshot.occupiedMask & (1 << i)) != 0;
                string tag = DefaultSlotLabels[i];
                if (occupied)
                {
                    string remoteName = PlayerNameStore.SanitizeForStorage(snapshot.NameAt(i));
                    if (string.IsNullOrEmpty(remoteName))
                    {
                        remoteName = i == snapshot.ownSlot ? localName : ("玩家" + (i + 1));
                    }
                    buffer[i] = new BootOrbitNodeInfo(i, remoteName, tag, true, true, i);
                }
                else
                {
                    string emptyName = snapshot.fillNpcs ? "AI候补" : "等待加入";
                    buffer[i] = new BootOrbitNodeInfo(i, emptyName, tag, false, false, i);
                }
            }
        }

        public static void BuildSoloOrOfflineRoster(BootPlayMode mode, string localPlayerName, BootOrbitNodeInfo[] buffer)
        {
            if (buffer == null || buffer.Length < SlotCount)
            {
                throw new ArgumentException("buffer must have at least 4 elements.", nameof(buffer));
            }

            string safeLocal = PlayerNameStore.SanitizeForStorage(localPlayerName);
            if (string.IsNullOrEmpty(safeLocal)) safeLocal = "玩家1";

            buffer[0] = new BootOrbitNodeInfo(0, safeLocal, mode == BootPlayMode.Lan ? "P1" : "YOU", true, true, 0);
            for (int i = 1; i < SlotCount; i++)
            {
                if (mode == BootPlayMode.Solo)
                {
                    buffer[i] = new BootOrbitNodeInfo(i, DefaultSoloBotNames[i - 1], "BOT", false, true, i);
                }
                else
                {
                    buffer[i] = new BootOrbitNodeInfo(i, "等待加入", DefaultSlotLabels[i], false, false, i);
                }
            }
        }

        private static string ResolveLocalName(LanNetworkManager network)
        {
            if (network != null && !string.IsNullOrWhiteSpace(network.LocalPlayerName))
            {
                return PlayerNameStore.SanitizeForStorage(network.LocalPlayerName);
            }
            string loaded = PlayerNameStore.LoadPlayerName("玩家1");
            return string.IsNullOrEmpty(loaded) ? "玩家1" : loaded;
        }
    }
}
