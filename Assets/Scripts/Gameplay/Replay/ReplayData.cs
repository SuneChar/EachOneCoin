using System;
using UnityEngine;

namespace EachOneCoin.Gameplay.Replay
{
    // Replay records are independent of Mirror messages and live Unity objects.
    [Serializable]
    public sealed class ReplayData
    {
        public const int CurrentFormat = 3;
        public const int LegacyFormat = 2;
        public int formatVersion;
        public string mapFingerprint;
        public int mapWidth, mapHeight;
        public string gameVersion;
        public string matchId;
        public string recordedUtc;
        public bool networkMatch;
        public bool complete;
        public bool hasRecordedAudio;
        public int coinsToWin;
        // Optional in format 3 recordings made before difficulty settings were introduced.
        public int initialMaxHealth;
        public float duration;
        public ReplayFrame[] frames;
        public ReplayEvent[] events;
    }

    [Serializable]
    public sealed class ReplayFrame
    {
        public float time;
        public float remaining;
        public int matchStatus;
        public ReplayParticipant[] participants;
        public byte[] gridOwners;
        public string packedGridOwners;
        public ReplayCoin[] coins;
        public Vector3[] patrolPositions;
        public ReplaySpike[] spikes;
        public double mineElapsed;
        public int nextMineEvent, warningMine;
        public ushort[] warningX, warningY;
        // Null for recordings created before paint-progress visualization was added.
        public ReplayPaintProgress[] paintProgress;
    }

    [Serializable]
    public struct ReplayPaintProgress
    {
        public bool active;
        public int x, y;
        public byte percent;
    }

    [Serializable]
    public struct ReplayParticipant
    {
        public bool participating;
        public bool visible;
        public string displayName;
        public Vector3 position;
        public Vector3 facing;
        public bool aiming;
        public Vector3 aimDirection;
        public float aimCharge;
        public int health, maxHealth, coins, finishOrder, status;
        public float stamina;
    }

    [Serializable]
    public struct ReplayCoin
    {
        public uint id;
        public byte kind;
        public int x, y;
    }

    [Serializable]
    public struct ReplaySpike
    {
        public bool active;
        public float remainingFraction, height;
    }

    [Serializable]
    public struct ReplayEvent
    {
        public float time;
        public int sequence;
        public string type;
        public int actor, target, value, detail;
        public Vector3 direction;
        public Vector3 corpsePosition;
        // Swing charge 0-1; older recordings deserialize 0 and replay as a full-force swing.
        public float charge;
    }
}
