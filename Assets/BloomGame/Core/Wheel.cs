using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace BloomGame.Core
{
    /// <summary>One thing the colour wheel sells. A change reads "stain.bleed*2" or "damage+0.06": a table and a field, or a gift that belongs to the node's own colour. Several costs are several ranks.</summary>
    [Serializable] public sealed class NodeDef
    {
        public string id, colour = ""; public string[] change; public int[] cost; [NonSerialized] public Pigment Pigment;
        /// <summary>Two variations of a colour exclude each other; only one is in use.</summary>
        public bool Variation => id.EndsWith(".a") || id.EndsWith(".b");
        public string Other => id[..^1] + (id.EndsWith("a") ? "b" : "a");
    }

    /// <summary>What the wheel gives to single colours, by the colour shown.</summary>
    public sealed class Gifts
    {
        public readonly float[] Damage = One(), Reach = One(), Heal = new float[Pigments.Count], Pull = new float[Pigments.Count], Fresh = new float[Pigments.Count]; public int Tier = 1;      // Fresh: hits give the dodges back. Tier: colours known when a run starts
        static float[] One() { var a = new float[Pigments.Count]; Array.Fill(a, 1); return a; }
    }

    [Serializable] public sealed class WheelRules { public NodeDef[] nodes; }

    /// <summary>What a player keeps between runs: ink, the wheel, and what Tabi has already explained.</summary>
    [Serializable] public sealed class Profile
    {
        public float ink; public int tier = 1, chapters, lessons, intro, introGot, introDid; public List<string> owned = new(), off = new(), known = new(), falls = new();

        public int Rank(string id) => owned.Count(x => x == id);
        public List<string> InUse => owned.Where(x => !off.Contains(x)).ToList();
        public bool Uses(string id) => owned.Contains(id) && !off.Contains(id);
        public int Price(NodeDef n) => Rank(n.id) is var r && r < n.cost.Length ? n.cost[r] : 0;

        /// <summary>Buys a rank or takes a variation that is already owned into use. False when there is not enough ink or nothing left to buy.</summary>
        public bool Take(NodeDef n)
        {
            int price = Price(n); if (price > ink) return false; if (price == 0 && (!n.Variation || Uses(n.id))) return false; if (price > 0) { ink -= price; owned.Add(n.id); }
            if (n.Variation) { off.Remove(n.id); if (owned.Contains(n.Other) && !off.Contains(n.Other)) off.Add(n.Other); } return true;
        }
    }

    public sealed partial class GameData
    {
        public NodeDef[] Nodes = Array.Empty<NodeDef>(); public Gifts Gift = new(); public string[] Bought = Array.Empty<string>();

        /// <summary>The same rules changed by what was bought. The original stays as it is.</summary>
        public GameData With(IReadOnlyCollection<string> bought)
        {
            if (bought.Count == 0) return this; var d = (GameData)MemberwiseClone(); d.Hero = Hero.Copy(); d.Stain = Stain.Copy(); d.Buff = Buff.Copy(); d.Gift = new Gifts(); d.Bought = bought.ToArray();
            foreach (var id in bought) if (Array.Find(Nodes, n => n.id == id) is { } n) foreach (var c in n.change) d.Change(n.Pigment, c); return d;
        }

        void Change(Pigment p, string text)
        {
            int at = text.IndexOfAny(new[] { '*', '+' }); string name = text[..at]; float v = float.Parse(text[(at + 1)..], CultureInfo.InvariantCulture); float Do(float x) => text[at] == '*' ? x * v : x + v;
            float[] gift = name switch { "damage" => Gift.Damage, "reach" => Gift.Reach, "heal" => Gift.Heal, "pull" => Gift.Pull, "fresh" => Gift.Fresh, _ => null }; if (gift != null) { gift[(int)p] = Do(gift[(int)p]); return; } if (name == "tier") { Gift.Tier = (int)Do(Gift.Tier); return; }
            var part = name.Split('.'); object table = part[0] switch { "stain" => Stain, "buff" => Buff, "hero" => Hero, _ => throw new ArgumentException("Unknown change " + text) }; var f = table.GetType().GetField(part[1]) ?? throw new ArgumentException("Unknown change " + text);
            f.SetValue(table, f.FieldType == typeof(int) ? (object)(int)Do((int)f.GetValue(table)) : Do((float)f.GetValue(table)));
        }
    }
}
