using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>Rivers. Only the brush carries her over deep water; soldiers stop at the bank, and whoever is thrown in is washed away.</summary>
    public sealed partial class Battle
    {
        const float Jumps = 3;      // how far over deep water a jump carries
        public Banks Banks; public bool Fordable = true;      // Fordable: riding the brush carries her. In the prologue the stream has to be painted first
        /// <summary>Ticks she has been held up by a river, for a hint.</summary>
        public int Barred { get; private set; }
        Vector3 landing; bool over, rode; float deepest;      // landing: the last dry place under her feet. over: she left it in the air, in a dodge or on the brush. rode: on the brush
        public bool Deep(Vector3 p) => Banks != null && Banks.Dry(p) < 0;
        /// <summary>As near to a place as somebody from there gets without a swim.</summary>
        public Vector3 Ashore(Vector3 from, Vector3 to) => Banks == null ? to : Banks.Reach(from, to);

        void Ford(in InputFrame i)
        {
            var h = Hero; if (Banks == null || h.Mode == HeroMode.Dead) return; float d = Banks.Dry(h.Pos); bool rides = h.Mode == HeroMode.Surf; if (rides) Barred = 0;
            if (d > Banks.Edge)
            {
                if (h.Grounded && (!rides || Banks.Shore(h.Pos) > Banks.Edge)) { if (deepest < -2 && rode) Emit(EventKind.Crossed, h.LastPigment, h.Pos, h.Forward); deepest = 0; landing = h.Pos; } over = !h.Grounded || rides; rode = rides || rode && !h.Grounded; if (Barred > 0 && d > 2) Barred--; return;
            }
            deepest = Mathf.Min(deepest, d); if (!h.Grounded) { if (!rode && d < -Jumps) h.Sink(); over = true; return; }
            if (Fordable && (rides || h.Mode == HeroMode.Dodge && (over || i.HoldDodge)) || rode && h.Mode == HeroMode.Strike) { over = true; rode |= rides; return; }
            if (over && d < -.9f || rides)
            {
                if (rode && Fordable && i.HoldDodge && h.Mode == HeroMode.Free) { h.Ride(this); return; }      // after a stroke from the brush she rides on
                Emit(EventKind.Splash, Pigment.None, h.Pos, h.Forward); h.Pos = landing; h.Rest(); over = rode = false; Barred = Mathf.Max(Barred, 60); return;
            }
            if (Vector3.Dot(i.Move, Banks.Inland(h.Pos)) < -.4f) Barred = Mathf.Min(Barred + 1, 240); h.Pos = d > -1.2f ? Banks.Out(h.Pos) : Banks.Reach(landing, h.Pos);
        }

        /// <summary>Keeps a soldier on dry land.</summary>
        void Shore(ref Agent a, EnemyDef d)
        {
            if (Banks == null || d.Swims || a.State is AgentState.Air or AgentState.Float or AgentState.Dead || Banks.Dry(a.Pos) >= Banks.Edge) return; float y = a.Pos.y; a.Pos = Banks.Out(a.Pos); a.Pos.y = y;
        }

        /// <summary>Thrown into the river: that is the end of a soldier made of ink.</summary>
        bool Drown(ref Agent a)
        {
            if (Banks == null || Def(a).Swims || Banks.Dry(a.Pos) > -.3f) return false; if (a.Tint == Pigment.None) a.Tint = Pigment.B; if (a.Hp > 0) { a.Hp = 0; Kills++; Emit(EventKind.Kill, a.Tint, a.Pos, Flat(a.Vel).normalized, count: a.Type); }
            Emit(EventKind.Splash, Pigment.B, a.Pos, count: 1); a.StainT = a.Bodies = 0; a.Stain = Pigment.None; a.Vel = Vector3.zero; a.Fuse = 14; Set(ref a, AgentState.Float); return true;
        }

        /// <summary>On the other side of a river from her, and no swimmer.</summary>
        bool CutOff(in Agent a) => Banks != null && !Def(a).Swims && Banks.Between(a.Pos, Hero.Pos);
    }
}
