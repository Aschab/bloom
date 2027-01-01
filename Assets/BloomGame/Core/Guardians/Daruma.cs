using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// A wishing doll that has forgotten its wish, and with it both eyes. It is the guardian every other one is learned from: it shows one kind of blow after the other and repeats it until it has been answered, and every answer cracks the Blight.
    /// The first opening gives it back one eye. From then on it mixes what it has shown. The last stroke paints the second eye.
    /// </summary>
    public sealed class Daruma : Warden
    {
        /// <summary>What it shows, in this order: one to meet and strike back at, one to dodge, one to leave, one to leap over, and orbs of one, two and three colours.</summary>
        public static readonly string[] Steps = { "nod", "roll", "drop", "quake", "wish", "wish2", "wish3" };
        static readonly float[] worth = { .15f, .14f, .14f, .14f, .13f, .14f, .16f };
        public int Lesson, Tries, Hush; public float Spin; bool hurt, met; Vector3 stood, back; string shown = "";      // Lesson: which step it is at, all of them once it has been open. Tries: how often this one went wrong. Hush: ticks it still waits because somebody is talking. Spin: how far it has rolled, for the eye
        public Daruma(BossDef d, Vector3 home, uint seed) : base(d, home, seed) { }
        public override bool Gentle => true;
        public bool Teaching => Lesson < Steps.Length;
        protected override float Near => 7.5f; protected override float Pace => 2.4f; protected override float Leash => 13; protected override int Flight => 46; protected override float Peak => 9; protected override float Crown => 4.7f;
        public override float Foul => base.Foul * .6f;      // who it is stays visible under the Blight
        protected override bool Ready(Battle b) => Hush <= 0;

        protected override string Choose(string move) => Teaching ? Steps[Lesson] : move;
        public override Aid Help(Battle b) => Orb is { Hot: true } ? new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 9 } : Orb is { } t ? new Aid { Any = true, At = Flat(t.At), Near = 2.6f, Press = Pigments.Of(t.Mask & -t.Mask), Now = Flat(t.At - b.Hero.Pos).magnitude < 3.4f && b.Tick % 9 == 0 } : b.Hero.Ink > 0 ? new Aid { Any = true, At = Flat(Pos), Near = 6 } : new Aid { Any = true, Hold = true, At = Flat(Pos), Near = 7 };

        protected override void Open(Battle b, string move) { base.Open(b, move); hurt = met = false; shown = move; if (move[0] == 'w') Retreat(b); Say(b, "shows", Pigment.K, Pos + Vector3.up * 2, System.Array.IndexOf(Steps, move)); }

        protected override void Play(Battle b)
        {
            if (Hush > 0) Hush--; if (Move != null && shown[0] == 'w' && T <= 40) { float u = Mathf.SmoothStep(0, 1, T / 40f); Pos = Vector3.Lerp(stood, back, u); Hop = Mathf.Sin(u * Mathf.PI) * 3; }
            if (shown == "nod") for (int k = 0, n = b.Events.Count; k < n; k++) if (b.Events[k] is { Kind: EventKind.CounterHit } e && e.Foe == Id) { Right(b, "nod", b.Hero.Base); break; }      // the counter has already knocked it out of its move
            if (Move == null) return; hurt |= T >= Move.W && b.Hero.Mercy > 0; int end = Move.W + Move.A; bool wish = Move.id[0] == 'w'; if (rushes && T >= Move.W && T < end) Spin += 11;
            if (T == end + 8 && !hurt && Move.id is ("roll" or "drop")) { Right(b, Move.id, Ink(b)); return; } if (wish && T == end + Move.R - 20 && Many(Kind.Orb) > 0) T--;      // it waits for its orb
            if (T == end + Move.R - 2 && !met) Tries++;
        }

        /// <summary>Before it lets go of an orb it hops to where she can see it coming.</summary>
        void Retreat(Battle b) { stood = back = Flat(Pos); float best = 1e9f; for (int k = 0; k < 16; k++) { var p = Flat(b.Hero.Pos) + Hero.Dir(k * 22.5f) * 10.5f; if (Flat(p - Home).magnitude > Leash - .5f || (p - stood).sqrMagnitude >= best) continue; best = (p - stood).sqrMagnitude; back = p; } }

        /// <summary>She leapt over the ring, or slipped through it.</summary>
        protected override void Dodged(Battle b, Hazard h) { if (h.Ask == Ask.Leap && shown == "quake") Right(b, "quake", Ink(b)); }

        /// <summary>The blow was met as it has to be met.</summary>
        void Right(Battle b, string what, Pigment tint)
        {
            if (met && what != "wish") return; met = true; bool lesson = Teaching && what == Steps[Lesson]; float by = !Teaching ? .22f : lesson ? worth[Lesson] : 0; if (by == 0) return; if (lesson) { Lesson++; Tries = 0; } Say(b, lesson ? "learned" : "met", tint, Pos + Vector3.up * 2.4f, Lesson); Crack(b, by, tint, Pos + Vector3.up * 2); 
        }

        protected override void Answered(Battle b, Thing orb) { if (Teaching && Steps[Lesson][0] == 'w') Right(b, Steps[Lesson], orb.Tone); else { met = false; Right(b, "wish", orb.Tone); } }
        protected override void Opened(Battle b) { base.Opened(b); Lesson = Steps.Length; }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 1.9f, Pos.z, 2.1f)); }
    }
}
