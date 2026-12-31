using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// The Blight fills it like dirty water fills a glass, and strokes slide off. Only light gets in. A mirror throws light where the brush points, in the colour of the button.
    /// First one beam in the colour of its heart. Then soldiers with parasols step into the light. At last its heart is mixed, and two beams have to meet in it.
    /// </summary>
    public sealed class Prism : Warden
    {
        public const int Mirrors = 3; const byte First = Battle.Guards + 1; const int Lasts = 400; public Pigment Chest = Pigment.R; public float Glow; int lit, guard = 100; float given;      // given: how much light it has taken in this colour
        public Prism(BossDef d, Vector3 home, uint seed) : base(d, home, seed) => Chest = Primary(ref rng);
        protected override float Leash => 4.5f; protected override float Pace => .8f; protected override float Near => 9;
        public override int Spots(Spot[] into) { into[0] = new Spot { Name = "chest", Colour = Chest, Fill = 1, Wanted = true }; int n = 1; foreach (var t in Things) if (t.Is == Kind.Mirror && n < 4) into[n++] = new Spot { Name = "mirror", Colour = t.On ? t.Tone : Pigment.W, Fill = t.On ? 1 - t.T / (float)Lasts : .1f }; return n; }

        public override Aid Help(Battle b)
        {
            Pigment want = Chest; if (Phase == 2) { string s = Chest.Recipe(); want = Pigments.Parse(s[0].ToString()); foreach (var t in Things) if (t.Is == Kind.Mirror && t.Hot && t.T < Lasts - 60 && t.Tone == want) { want = Pigments.Parse(s[^1].ToString()); break; } }
            Thing best = null, shut = null; float near = 1e9f; foreach (var t in Things) { if (t.Is != Kind.Mirror) continue; if (t.Hot && t.T < Lasts - 60 && t.Tone == want) return new Aid { Any = true, Hold = true, At = Flat(b.Hero.Pos), Near = 1 }; if (t.On && !t.Hot && t.Fill < 1 && t.Tone == want && t.T > 20) shut = t; if (t.Hot && t.T < Lasts - 60 && Phase == 2) continue; float m = Flat(t.At - b.Hero.Pos).sqrMagnitude; if (m < near) { near = m; best = t; } }
            best ??= shut; if (best == null) return new Aid { Any = true, Hold = true, At = Flat(b.Hero.Pos), Near = 1 }; if (Phase == 1) { int man = -1; near = 1e9f; var from = shut ?? best; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (!a.Black || !Battle.Hittable(a) || Beside(from.At, Flat(Pos - from.At).normalized, a.Pos, 12) > 1.6f) continue; float m = Flat(a.Pos - b.Hero.Pos).sqrMagnitude; if (m < near) { near = m; man = i; } } if (man >= 0) return new Aid { Any = true, At = b.Agents[man].Pos, Near = 2 }; }
            var way = Flat(Pos - best.At).normalized; return new Aid { Any = true, At = Flat(best.At) - way * 1.7f, Face = way, Near = 1.1f, Press = want };
        }

        protected override void Play(Battle b)
        {
            if (Many(Kind.Mirror) == 0) for (int k = 0; k < Mirrors; k++) Put(Kind.Mirror, Home + Hero.Dir(k * 120 + 60) * 9 + Vector3.up * 1.4f, 1.1f, Pigment.W, k * 120 + 150).Step = k; Glow = Mathf.Max(0, Glow - .03f); int parts = 0; bool pure = false; string mix = Chest.Recipe(); if (Phase == 1) Shield(b);
            foreach (var t in Things)
            {
                if (t.Is != Kind.Mirror) continue; if (Struck(b, t, .3f)) { var way_ = Sent(b, t.At, Pos, 22); t.Yaw = Hero.YawOf(way_); t.Tone = b.Hero.Base.Primary() ? b.Hero.Base : Pigment.R; t.On = true; t.T = 0; Say(b, "turnedto", t.Tone, t.At); } if (!t.On) { t.Hot = false; continue; } if (t.T > Lasts) { t.On = t.Hot = false; continue; }
                if (Level > 0 && t.T == 200 && rng.Value < .35f * Level) { t.Yaw += 55; Say(b, "twisted", Pigment.K, t.At); } var way = Hero.Dir(t.Yaw); float far = Flat(Pos - t.At).magnitude, reach = 26; bool shut = false; if (Phase == 1) for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Black && Battle.Hittable(a) && a.State != AgentState.Air && Beside(t.At, way, a.Pos, Mathf.Min(reach, far)) < .95f) { shut = true; reach = Flat(a.Pos - t.At).magnitude; } }
                t.Fill = shut ? 0 : 1; t.Size = 1.1f; t.Way = way * Mathf.Min(reach, !shut && Beside(t.At, way, Pos, 26) < 1.9f ? far : reach); t.Hot = !shut && Beside(t.At, way, Pos, 26) < 1.9f; if (!t.Hot) continue; if (t.Tone == Chest) pure = true; for (int n = 0; n < mix.Length; n++) if (Phase == 2 && Pigments.Parse(mix[n].ToString()) == t.Tone) parts |= 1 << n;
            }
            if (Phase == 2 ? parts != 3 : !pure) { lit = 0; return; } Glow = 1; Stuck = Mathf.Min(Stuck, 200); if (++lit % 26 != 0) return; float by = Phase == 2 ? .085f : .055f; given += by; Say(b, "light", Chest, Pos + Vector3.up * 2.4f); Crack(b, by, Chest, Pos + Vector3.up * 2.4f); if (given < .3f || !Sealed) return; given = 0; Halt(b, 60); Change();
        }
        void Change() { var old = Chest; do Chest = Phase == 2 ? Mixtures[rng.Range(0, 3)] : Primary(ref rng); while (Chest == old); }

        /// <summary>Parasols stand in the light of every mirror.</summary>
        void Shield(Battle b) { bool more = --guard <= 0; if (more) guard = 520 - 60 * Level; foreach (var t in Things) { if (t.Is != Kind.Mirror) continue; byte g = (byte)(First + t.Step); int n = 0; var way = Flat(Pos - t.At).normalized; var stand = Flat(t.At) + way * 3.4f; for (int i = 0; i < b.Count; i++) { ref var a = ref b.Agents[i]; if (a.Group != g || !Battle.Hittable(a)) continue; Battle.Send(ref a, stand + Hero.Dir(Hero.YawOf(way) + 90) * ((n % 3 - 1) * .9f), 1.2f); n++; } if (more && n < 2) b.Muster("Parasol", stand + way * -6, Hero.YawOf(way), 3 - n, g, true, 3); } }
        public override void Felled(Battle b, in Agent a) { if (Phase == 1 && a.Black) Crack(b, .012f, a.Tint, a.Pos, false); }
        protected override void Turned(Battle b) { given = 0; lit = 0; guard = 60; Change(); }
        protected override void Shape(Battle b) { Pos.y = 0; Body.Clear(); Body.Add(new Vector4(Pos.x, Hop + 2, Pos.z, Bare > 0 ? 2.4f : 1.6f)); }
    }
}
