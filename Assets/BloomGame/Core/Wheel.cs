using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BloomGame.Core
{
    /// <summary>
    /// One thing the colour wheel sells. A change reads "stain.bleed*2" or "damage+0.06": a table and a field, or a gift that belongs to the node's own colour; "style", "hold" and "dash" give a colour the stroke of that name. Several costs are several ranks.
    /// Group: of everything a colour has in one group only one is in use, "ink" for what the colour leaves on enemies and "style" for how its strokes move. Without a group it is a strength or a move and always works.
    /// </summary>
    [Serializable] public sealed class NodeDef
    {
        public string id, colour = "", group = "", after = ""; public string[] change; public int[] cost; [NonSerialized] public Pigment Pigment; [NonSerialized] public float Grow;      // after: which guardian has to be beaten first, "wolf:2" in the second wash. Grow: how much dearer it gets with everything that is owned
        public bool Choice => group != ""; public bool Rivals(NodeDef o) => Choice && o.id != id && o.group == group && o.colour == colour;
    }

    /// <summary>What the wheel gives beyond numbers in the tables: to single colours, by the colour shown, and new things to do.</summary>
    public sealed class Gifts
    {
        public readonly float[] Damage = One(), Reach = One(), Heal = new float[Pigments.Count], Pull = new float[Pigments.Count], Fresh = new float[Pigments.Count];      // Fresh: hits give the dodges back
        public readonly StyleDef[] Style = new StyleDef[Pigments.Count]; public int Hold = 1, Dash;      // Style: by the button pressed. Hold, Dash: the primaries with a heavy stroke or a stroke out of a dodge, as bits
        public int Wings, Breath, Ghost, Choir; public float Splash, Echo, Garden;      // Wings: more strokes in one jump. Breath: finishers after a pause. Ghost: every so many strokes strikes twice. Choir: a white stroke that lands leaves red, yellow and blue ink on her. Splash: thrown soldiers burst where they hit someone. Echo: share of a mixed stroke that comes back. Garden: seconds a finisher of one colour grows
        public StyleDef For(Pigment p, int stroke) => Style[(int)p] is { } s && (s.step == 0 || s.step == stroke) ? s : null;
        public static int Bit(Pigment p) => 1 << p.Digit() - 1;
        static float[] One() { var a = new float[Pigments.Count]; Array.Fill(a, 1); return a; }
    }

    [Serializable] public sealed class WheelRules { public float grow; public NodeDef[] nodes; }

    /// <summary>What a player keeps between runs: ink, the wheel, and what Tabi has already explained.</summary>
    /// <summary>One fight against a single guardian from the menu, with what is needed to tell whether its idea works. Found: seconds until its shell burst for the first time. Lost: the longest time without getting anywhere. Verdict: 0 none yet, 1 keep, 2 work on it, 3 drop.</summary>
    [Serializable] public sealed class Fight { public string who = "", when = ""; public int wash, opened, hurt, combo, verdict; public bool won; public float seconds, found, lost, left; public List<float> damage = new(); }

    [Serializable] public sealed class Profile
    {
        public float ink; public int bestStroke, bestCombo, tier = 1, chapters, wash, lessons, intro, introGot, introDid, introLeaf; public List<string> owned = new(), off = new(), known = new(), falls = new(), beaten = new();      // wash: the hardest one that is open. beaten: guardian:wash
        public List<string> past = new(), memories = new();      // past: what the latest last strokes offered (Battle.Past). memories: guardian:colour:way, how each guardian was painted the last time

        public bool free;      // debug: ink never runs out, every colour is known and every chapter open. What was really earned stays as it is
        public int Learned => free ? 3 : tier;
        public bool Affords(int price) => free || price <= ink;

        public bool Remembered(string who, out Pigment colour, out string way) { foreach (var m in memories) if (m.StartsWith(who + ":", StringComparison.Ordinal)) { var w = m.Split(':'); colour = Pigments.Parse(w[1]); way = w[2]; return true; } colour = Pigment.None; way = ""; return false; }
        public void Remember(string who, Pigment colour, string way) { memories.RemoveAll(m => m.StartsWith(who + ":", StringComparison.Ordinal)); memories.Add($"{who}:{colour}:{way}"); }

        public int Rank(string id) => owned.Count(x => x == id);
        public List<string> InUse => owned.Where(x => !off.Contains(x)).ToList();
        public bool Uses(string id) => owned.Contains(id) && !off.Contains(id);
        /// <summary>What the next rank costs, 0 if there is none. The more colours she holds, the more ink the next one drinks.</summary>
        public int Price(NodeDef n) => Rank(n.id) is var r && r < n.cost.Length ? (int)Math.Round(n.cost[r] * (1 + n.Grow * owned.Count) / 10) * 10 : 0;

        /// <summary>Whether this guardian fell, "wolf:2" for the second wash or a later one.</summary>
        public bool Beaten(string who) { int at = who.IndexOf(':'), least = at < 0 ? 0 : who[at + 1] - '1'; string id = at < 0 ? who : who[..at]; return beaten.Exists(b => b.StartsWith(id + ":", StringComparison.Ordinal) && b[^1] - '0' >= least); }
        /// <summary>Not for sale yet. What is owned already stays open.</summary>
        public bool Shut(NodeDef n) => n.after != "" && !free && Rank(n.id) == 0 && !Beaten(n.after);
        /// <summary>A guardian fell in this wash. Returns how many things that puts on the wheel.</summary>
        public int Beat(string who, int inWash, NodeDef[] all) { int was = all.Count(Shut), old = beaten.FindIndex(b => b.StartsWith(who + ":", StringComparison.Ordinal)); if (old >= 0) { inWash = Math.Max(inWash, beaten[old][^1] - '0'); beaten.RemoveAt(old); } beaten.Add(who + ":" + inWash); return was - all.Count(Shut); }

        /// <summary>Buys a rank, or takes a choice that is already owned into use and out of it again. False when there is not enough ink or nothing left to do.</summary>
        public bool Take(NodeDef n, NodeDef[] all)
        {
            int price = Price(n); if (Shut(n) || !Affords(price) || price == 0 && !n.Choice) return false; if (price > 0) { if (!free) ink -= price; owned.Add(n.id); } else if (Uses(n.id)) { off.Add(n.id); return true; }
            if (n.Choice) { off.Remove(n.id); foreach (var o in all) if (n.Rivals(o) && Uses(o.id)) off.Add(o.id); } return true;
        }

        /// <summary>Brings an older profile up to date: gives the ink back for what the wheel no longer sells, and the wings of a Serpent that was beaten before it had any to give.</summary>
        public void Tidy(NodeDef[] all) { foreach (var m in memories) if (m[..m.IndexOf(':')] is var who && who != "deer" && !Beaten(who)) Beat(who, 0, all); if (chapters > 0) foreach (var who in new[] { "general", "serpent", "wolf" }) if (!Beaten(who)) Beat(who, 0, all); ink += 900 * Rank("memory"); if (chapters > 0 && Rank("wings") == 0) owned.Add("wings"); owned.RemoveAll(id => !Array.Exists(all, n => n.id == id)); off.RemoveAll(id => !owned.Contains(id)); }
    }

    public sealed partial class GameData
    {
        public NodeDef[] Nodes = Array.Empty<NodeDef>(); public Gifts Gift = new(); public string[] Bought = Array.Empty<string>();

        /// <summary>The same rules changed by what was bought. The original stays as it is.</summary>
        public GameData With(IReadOnlyCollection<string> bought)
        {
            if (bought.Count == 0) return this; var d = (GameData)MemberwiseClone(); d.Hero = Hero.Copy(); d.Stain = Stain.Copy(); d.Buff = Buff.Copy(); d.Gift = new Gifts(); d.Bought = bought.ToArray();
            foreach (var id in bought) if (Array.Find(Nodes, n => n.id == id) is { } n) foreach (var c in n.change) d.Change(n, c); return d;
        }

        void Change(NodeDef n, string text)
        {
            var p = n.Pigment; switch (text) { case "style": Gift.Style[(int)p] = Array.Find(Styles, s => s.id == n.id) ?? throw new ArgumentException("No style " + n.id); return; case "hold": Gift.Hold |= Gifts.Bit(p); return; case "dash": Gift.Dash |= Gifts.Bit(p); return; }
            int at = text.IndexOfAny(new[] { '*', '+' }); string name = text[..at]; float v = float.Parse(text[(at + 1)..], CultureInfo.InvariantCulture); float Do(float x) => text[at] == '*' ? x * v : x + v;
            float[] gift = name switch { "damage" => Gift.Damage, "reach" => Gift.Reach, "heal" => Gift.Heal, "pull" => Gift.Pull, "fresh" => Gift.Fresh, _ => null }; if (gift != null) { gift[(int)p] = Do(gift[(int)p]); return; }
            var part = name.Split('.'); object table = part[0] switch { "stain" => Stain, "buff" => Buff, "hero" => Hero, "new" => Gift, _ => throw new ArgumentException("Unknown change " + text) }; var f = table.GetType().GetField(part[1]) ?? throw new ArgumentException("Unknown change " + text);
            f.SetValue(table, f.FieldType == typeof(int) ? (object)(int)Do((int)f.GetValue(table)) : Do((float)f.GetValue(table)));
        }
    }
}
