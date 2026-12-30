using System;
using System.IO;
using System.Text;
using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>Remembers the last minute: what was pressed and what the girl did every tick, and a full copy of the battle every ten seconds. Together they replay it exactly.</summary>
    public sealed class Recorder
    {
        const int Minute = 3600, Gap = 600, Copies = Minute / Gap + 1, Mark = 0x424C4D31;
        struct Line { public InputFrame In; public Vector3 Pos, Vel; public float Yaw, Hp; public HeroMode Mode; public bool Grounded; public string Strike; public int Tick, ModeT, StrikeT, Safe, Ink, White, Divine, Dodges, Count; public ulong Events; }
        sealed class Copy { public int At = -1; public readonly MemoryStream Bytes = new(1 << 18); }

        readonly Line[] lines = new Line[Minute]; readonly Copy[] copies = new Copy[Copies]; readonly State state; readonly string bought; readonly int chapter; readonly uint seed; int at, since, nextCopy, first; bool fresh = true;

        public Recorder(GameData d, Plan plan) { state = new State(d, plan); bought = string.Join(" ", d.Bought); chapter = plan.Def.Index; seed = plan.Seed; for (int k = 0; k < Copies; k++) copies[k] = new Copy(); }

        /// <summary>Something outside the rules changed the battle: a card, a new fight, a test control. Playing on from an older copy would no longer be true.</summary>
        public void Cut() => fresh = true;

        /// <summary>Call before every step.</summary>
        public void Before(Battle b, Chapter c, in InputFrame i)
        {
            if (fresh) { foreach (var x in copies) x.At = -1; first = at; since = 0; fresh = false; }
            if (since++ % Gap == 0) { var x = copies[nextCopy++ % Copies]; x.At = at; x.Bytes.SetLength(0); using var w = new BinaryWriter(x.Bytes, Encoding.UTF8, true); state.Write(w, b, c); }
            lines[at % Minute].In = i;
        }

        /// <summary>Call after every step. Returns what looks impossible, or null.</summary>
        public string After(Battle b)
        {
            ref var l = ref lines[at++ % Minute]; var h = b.Hero; l.Tick = b.Tick; l.Pos = h.Pos; l.Vel = h.Vel; l.Yaw = h.Yaw; l.Hp = h.Hp; l.Mode = h.Mode; l.Grounded = h.Grounded; l.ModeT = h.ModeT; l.Strike = h.Mode == HeroMode.Strike ? h.Strike.id : ""; l.StrikeT = h.StrikeT; l.Safe = h.Safe; l.Ink = h.Ink; l.White = h.White; l.Divine = h.Divine; l.Dodges = h.Dodges; l.Count = b.Count; l.Events = 0; foreach (var e in b.Events) l.Events |= 1ul << (int)e.Kind;
            if (float.IsNaN(h.Pos.x + h.Pos.y + h.Pos.z + h.Hp)) return "the girl is nowhere"; if (h.Grounded && h.Pos.y > .01f) return "she stands in the air"; if (h.Pos.y > 5) return "she is too high"; if (Mathf.Abs(h.Pos.x) > b.Half.x + 1 || Mathf.Abs(h.Pos.z) > b.Half.y + 1) return "she left the map";
            if (h.ModeT > 900 && h.Mode is HeroMode.Strike or HeroMode.Dodge or HeroMode.Hurt) return "she is stuck in one move"; if (b.Count > 0) { ref var a = ref b.Agents[b.Tick % b.Count]; if (float.IsNaN(a.Pos.x + a.Pos.y + a.Pos.z)) return "a soldier is nowhere"; if (a.Pos.y > 30) return "a soldier is too high"; } return null;
        }

        /// <summary>The oldest copy that is still useful, and every input since.</summary>
        public void Save(Stream to)
        {
            Copy from = null; foreach (var x in copies) if (x.At >= Mathf.Max(first, at - Minute) && (from == null || x.At < from.At)) from = x; using var w = new BinaryWriter(to); w.Write(Mark); w.Write(State.Layout); w.Write(bought); w.Write(chapter); w.Write(seed); w.Write(from == null ? 0 : (int)from.Bytes.Length); if (from == null) return;
            w.Write(from.Bytes.GetBuffer(), 0, (int)from.Bytes.Length); w.Write(at - from.At); for (int k = from.At; k < at; k++) { var i = lines[k % Minute].In; w.Write(i.Move.x); w.Write(i.Move.z); w.Write(i.CameraYaw); w.Write((ushort)Bits(i)); }
        }

        static int Bits(in InputFrame i) => (i.R ? 1 : 0) | (i.Y ? 2 : 0) | (i.B ? 4 : 0) | (i.Jump ? 8 : 0) | (i.Dodge ? 16 : 0) | (i.Goddess ? 32 : 0) | (i.HoldR ? 64 : 0) | (i.HoldY ? 128 : 0) | (i.HoldB ? 256 : 0) | (i.HoldDodge ? 512 : 0) | (i.White ? 1024 : 0);

        public static (Battle battle, Chapter chapter, InputFrame[] inputs, Plan plan) Load(Stream from, GameData d, WorldDef world)
        {
            using var r = new BinaryReader(from); if (r.ReadInt32() != Mark) throw new InvalidDataException("Not a Bloom report"); uint layout = r.ReadUInt32(); if (layout != State.Layout) throw new InvalidDataException("This report was written by another version of the game"); d = d.With(r.ReadString().Split(' ', StringSplitOptions.RemoveEmptyEntries)); var def = world.chapters[r.ReadInt32()]; var plan = new Plan(def, r.ReadUInt32(), d); int n = r.ReadInt32(); if (n == 0) throw new InvalidDataException("This report holds no battle");
            using var bytes = new BinaryReader(new MemoryStream(r.ReadBytes(n))); var o = new State(d, plan).Read(bytes, 2); var inputs = new InputFrame[r.ReadInt32()];
            for (int k = 0; k < inputs.Length; k++) { float x = r.ReadSingle(), z = r.ReadSingle(), yaw = r.ReadSingle(); int b = r.ReadUInt16(); bool On(int bit) => (b & bit) != 0; inputs[k] = new InputFrame { Move = new Vector3(x, 0, z), CameraYaw = yaw, R = On(1), Y = On(2), B = On(4), Jump = On(8), Dodge = On(16), Goddess = On(32), HoldR = On(64), HoldY = On(128), HoldB = On(256), HoldDodge = On(512), White = On(1024) }; }
            return ((Battle)o[0], (Chapter)o[1], inputs, plan);
        }

        /// <summary>One line per tick, for reading.</summary>
        public string Table()
        {
            var s = new StringBuilder("tick;x;y;z;vx;vy;vz;yaw;hp;mode;modeT;strike;strikeT;ground;safe;ink;white;divine;dodges;soldiers;stick;pressed;events\n"); var c = System.Globalization.CultureInfo.InvariantCulture; var names = Enum.GetNames(typeof(EventKind));
            for (int k = Mathf.Max(0, at - Minute); k < at; k++)
            {
                var l = lines[k % Minute]; var i = l.In; s.AppendFormat(c, "{0};{1:0.00};{2:0.00};{3:0.00};{4:0.0};{5:0.0};{6:0.0};{7:0};{8:0};{9};{10};{11};{12};{13};{14};{15};{16};{17};{18};{19};{20:0.0} {21:0.0};", l.Tick, l.Pos.x, l.Pos.y, l.Pos.z, l.Vel.x, l.Vel.y, l.Vel.z, l.Yaw, l.Hp, l.Mode, l.ModeT, l.Strike, l.StrikeT, l.Grounded ? 1 : 0, l.Safe, l.Ink, l.White, l.Divine, l.Dodges, l.Count, i.Move.x, i.Move.z);
                s.Append(i.R ? "R" : "").Append(i.Y ? "Y" : "").Append(i.B ? "B" : "").Append(i.Jump ? " jump" : "").Append(i.Dodge ? " dodge" : "").Append(i.HoldDodge ? " surf" : "").Append(i.White ? " white" : "").Append(i.Goddess ? " goddess" : "").Append(';'); for (int e = 0; e < names.Length; e++) if ((l.Events >> e & 1) != 0) s.Append(names[e]).Append(' '); s.Append('\n');
            }
            return s.ToString();
        }
    }
}
