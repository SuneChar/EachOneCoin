using Mirror;
using UnityEngine;

namespace EachOneCoin.Networking
{
    public struct MovementReady : NetworkMessage { public ushort protocolVersion; }
    public struct MovementCover : NetworkMessage { public bool enteringArena; }
    public struct MovementReveal : NetworkMessage { public double revealAt; }
    public struct MovementRevealReady : NetworkMessage { }
    public struct MatchRulesMessage : NetworkMessage { public ushort protocolVersion; public int coinsToWin; public float durationSeconds; public string mapFingerprint; public byte paintDifficulty, coinDifficulty, healthDifficulty, npcDifficulty; }
    public struct MatchRulesAcknowledged : NetworkMessage { public ushort protocolVersion; public int coinsToWin; public float durationSeconds; public string mapFingerprint; public byte paintDifficulty, coinDifficulty, healthDifficulty, npcDifficulty; }
    public struct MatchRulesRejected : NetworkMessage { }

    public static class MatchRulesProtocol
    {
        // 18: merge 4-axis match difficulty (4 paint levels) with 4-seat free move/swap and authoritative hostSlot.
        public const ushort Version = 18;
        public const int MaximumCoinsToWin = 10000;
        public const float MaximumDurationSeconds = 86400f;

        public static bool IsValid(MatchRulesMessage rules)
        {
            return rules.protocolVersion == Version && rules.coinsToWin > 0 && rules.coinsToWin <= MaximumCoinsToWin &&
                !float.IsNaN(rules.durationSeconds) && !float.IsInfinity(rules.durationSeconds) &&
                rules.durationSeconds > 0f && rules.durationSeconds <= MaximumDurationSeconds && ValidFingerprint(rules.mapFingerprint) &&
                rules.paintDifficulty <= 3 && rules.coinDifficulty <= 2 && rules.healthDifficulty <= 3 && rules.npcDifficulty <= 2;
        }

        public static bool Matches(MatchRulesMessage rules, MatchRulesAcknowledged acknowledgement)
        {
            return IsValid(rules) && acknowledgement.protocolVersion == rules.protocolVersion &&
                acknowledgement.coinsToWin == rules.coinsToWin && acknowledgement.durationSeconds == rules.durationSeconds &&
                acknowledgement.mapFingerprint == rules.mapFingerprint && acknowledgement.paintDifficulty == rules.paintDifficulty &&
                acknowledgement.coinDifficulty == rules.coinDifficulty && acknowledgement.healthDifficulty == rules.healthDifficulty &&
                acknowledgement.npcDifficulty == rules.npcDifficulty;
        }

        private static bool ValidFingerprint(string value)
        {
            if (value == null || value.Length != 64) return false;
            foreach (char c in value) if (!((c >= '0' && c <= '9') || (c >= 'a' && c <= 'f'))) return false;
            return true;
        }
    }
    public struct SelectAppearanceRequest : NetworkMessage { public byte appearanceIndex; }
    public struct SelectPlayerNameRequest : NetworkMessage { public string playerName; }
    public struct MoveSeatRequest : NetworkMessage { public byte targetSlot; }
    public struct ReturnRoomRequest : NetworkMessage { }
    public struct ReturnRoomState : NetworkMessage { public byte returnedMask; }
    public struct MovementBegin : NetworkMessage
    {
        public byte occupied;
        public bool fillNpcs;
        public double startTime;
        public byte appearance0, appearance1, appearance2, appearance3;
        public byte AppearanceAt(int slot) => slot == 0 ? appearance0 : slot == 1 ? appearance1 : slot == 2 ? appearance2 : appearance3;
    }
    public struct MovementInput : NetworkMessage { public uint sequence; public Vector2 direction; public bool sprint; public float deltaTime; }
    public struct MovementAuthority
    {
        public uint processedInput;
        public Vector3 velocity;
        public float stamina;
        public bool exhausted, knockedBack;
    }
    public struct MovementSnapshot : NetworkMessage
    {
        public byte visible;
        public double serverTime;
        public Vector3 p0, p1, p2, p3;
        public MovementAuthority a0, a1, a2, a3;
        public MovementAuthority Authority(int i) { return i == 0 ? a0 : i == 1 ? a1 : i == 2 ? a2 : a3; }
        public Vector3 Position(int i) { return i == 0 ? p0 : i == 1 ? p1 : i == 2 ? p2 : p3; }
    }
}
