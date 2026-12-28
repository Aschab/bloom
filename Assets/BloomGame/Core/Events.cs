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
        SurfStart, SurfEnd, SurfHit, WhiteGained, Ascend, Descend, EnemyStrike, Arrow, BodyHit, GuardBlock
    }

    public struct SimEvent
    {
        public EventKind Kind;
        public Pigment Pigment;
        public Vector3 Pos, Dir;
        public float Yaw, Size;
        public int Count, StrikeId;
        public int Heavy;             // strike hits: 1 + type of a heavy foe among the targets, 0 for none
        public StrikeDef Strike;
    }
}
