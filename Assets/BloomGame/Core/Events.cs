using UnityEngine;

namespace BloomGame.Core
{
    public struct InputFrame
    {
        public Vector3 Move;          // camera-relative, world XZ, length 0..1
        public float CameraYaw;
        public bool R, Y, B, Jump, Dodge, Goddess;               // pressed this tick
        public bool HoldR, HoldY, HoldB, HoldDodge;              // held
        public bool Held(Pigment p) => p == Pigment.R ? HoldR : p == Pigment.Y ? HoldY : HoldB;
    }

    public enum EventKind : byte
    {
        StrikeStart, StrikeActive, StrikeHit, Kill, Blast, HeroHurt, HeroDead, HeroRevive, Dodge, PerfectDodge, Jump, Land,
        SurfStart, SurfEnd, SurfHit, WhiteGained, Ascend, Descend, EnemyStrike, Arrow, BodyHit, GuardBlock,
        Warn, HazardHit, BossHit, BossBreak, BossPhase, BossMove, FinalOffer, FinalStroke, BossDown, Zone, Echo,
        Cue, Touch, Bloom, Counter, CounterHit, Reel, Great, Flow, Mend, Chain, Shield, Learn, BossPart, Drum, Summon, Poised, FinalPick, Splash, Crossed, Ripe, Shift, Blight, Flurry, Stumble, Spite, Cleared
        // FinalOffer: a guardian has no strength left. FinalPick: the player chose offer number Count. FinalStroke: the brush moves, and lands Size ticks later.
        // Splash: she has fallen into deep water and is back on the bank, or with Count 1 a soldier was washed away. Crossed: her brush carried her over a river.
        // Ripe: the Goddess would answer now. Shift: a guardian turns into paint, Foe says into what, or back when Foe is empty.
        // Blight: something happened to the shell of a guardian, Size is how much is left. Count: 0 nothing gave way, 1 a patch dissolved, 2 that was right, 3 it shows its first cracks, 4 it bursts, 5 it grows back.
        // Stumble: a dodge that got away from nothing leaves her open. Cleared: she leapt over something no dodge gets through.
        // Spite: a guardian minds what she does to its shell. Count: how many more times it will let that pass, 0 it strikes back now and nothing stops it, -1 it has struck.
        // HeroHurt: Count 1 for a blow of spite, 2 for a heavy one, 3 for one no dodge gets through. PerfectDodge: Count 1 when the blow was too heavy to be answered.
        // Flurry: one of the many small hits on a guardian that lies open, Count is the how manieth.
        // Poised: the brush has rested long enough for a finisher of its own. Drum: soldiers within Size are driven on. Summon: a guardian calls soldiers of type Count.
        // Chain: lightning from Pos to Dir. Shield: teal ink takes a blow. Learn: Count colours of a phrase mix from now on.
        // BossHit: Count is 1 for a fitting colour, 2 for a perfect one, -1 for one that is resisted. BossPart: something on a guardian gave way, Foe says what.
        // Cue: dodge now. Bloom: a beaten soldier bursts into colour. Reel: a counter knocks a boss out of its move. Great: many beaten with one stroke. Flow: a long combo. Mend: life back from a white kill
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
