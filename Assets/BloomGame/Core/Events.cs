using UnityEngine;

namespace BloomGame.Core
{
    public struct InputFrame
    {
        public Vector3 Move;          // camera-relative, world XZ, length 0..1
        public float CameraYaw;
        public bool R, G, B, Jump, Dodge, Goddess;               // pressed this tick
        public bool HoldR, HoldG, HoldB, HoldDodge, White;       // held
        public bool Held(Pigment p) => p == Pigment.R ? HoldR : p == Pigment.G ? HoldG : HoldB;
    }

    public enum EventKind : byte
    {
        StrikeStart, StrikeActive, StrikeHit, Kill, Blast, HeroHurt, HeroDead, HeroRevive, Dodge, PerfectDodge, Jump, Land,
        SurfStart, SurfEnd, SurfHit, WhiteGained, Ascend, Descend, EnemyStrike, Arrow, BodyHit, GuardBlock,
        Warn, HazardHit, BossHit, BossBreak, BossPhase, BossMove, FinalOffer, FinalStroke, BossDown, Zone, Echo
    }

    public struct SimEvent
    {
        public EventKind Kind;
        public Pigment Pigment;
        public Vector3 Pos, Dir;
        public float Yaw, Size;
        public int Count, StrikeId, Pulses;
        public string Foe;            // strike hits: a heavy foe or boss among the targets. Boss events: the boss or its move
        public StrikeDef Strike;
    }
}
