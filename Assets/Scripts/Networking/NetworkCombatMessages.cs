using Mirror;
using UnityEngine;

namespace EachOneCoin.Networking
{
    public struct AttackRequest : NetworkMessage { public uint sequence; public Vector3 direction; public float charge; }
    // Presentation only. The server identifies the player from the connection.
    public struct HumanAimInput : NetworkMessage { public uint sequence; public bool aiming; public Vector3 direction; public byte charge; }
    public struct AttackEvent : NetworkMessage { public byte slot; public uint requestSequence; public Vector3 direction; public float charge; }
    public struct AttackResponse : NetworkMessage { public uint sequence; public bool accepted; }
    public struct DamageEvent : NetworkMessage { public byte slot; public byte kind; }
    public struct CorpseEvent : NetworkMessage { public byte slot; public Vector3 position; public Vector3 flight; public float distance; public byte reason; }
    public struct CombatHitEvent : NetworkMessage { public byte attacker; public byte target; public float charge; }
    public struct CombatParticipant
    {
        public byte status;
        // Zero for human or unknown; 1-3 identify the server-assigned NPC personality.
        public byte npcPersonality;
        public int health, maxHealth;
        public float stamina;
        public Vector3 position;
        // Replicated during respawn so reconnecting clients can restore hole presentation.
        public bool holeKnockout, falling;
        public byte fallProgress;
        public bool npcWindup;
        public Vector3 npcWindupDirection;
        // 0-100 percent of the NPC windup charge, used to mirror the server's charge feedback.
        public byte npcWindupCharge;
        public bool humanAiming;
        public Vector3 humanAimDirection;
        public byte humanAimCharge;
    }
    public struct CombatStateMessage : NetworkMessage
    {
        public uint sequence;
        public double serverTime;
        public CombatParticipant p0, p1, p2, p3;
        public CombatParticipant Participant(int slot) => slot == 0 ? p0 : slot == 1 ? p1 : slot == 2 ? p2 : p3;
    }
}
