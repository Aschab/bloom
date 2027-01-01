using UnityEngine;

namespace BloomGame.Core
{
    /// <summary>
    /// Plays like somebody who has understood a guardian but is no machine: answers some blows well, dodges others too early, misses the rest, and strikes when it is not the moment.
    /// Good and early are shares of all blows, greed is how often a tick brings a careless stroke. Used for films that should sound like a real fight.
    /// </summary>
    public sealed class Person
    {
        enum Plan : byte { None, Well, Early, Miss }
        readonly Bot bot = new(); readonly float good, early, greed; Rng rng; Plan plan; int quiet, seen;
        public Person(uint seed, float good, float early, float greed) { rng = new Rng(seed * 31 + 5); this.good = good; this.early = early; this.greed = greed; }

        Vector3 Anywhere() => Hero.Dir(rng.Range(0f, 360f));

        public InputFrame Next(Battle b, float yaw)
        {
            var f = bot.Next(b, yaw); var h = b.Hero; if (b.Offers != null) return f; if (f.Dodge && !f.HoldDodge) f.Dodge = false;
            int left = 999; var ask = Ask.Meet; foreach (var t in b.Threats) if (t.Sure && t.Left < left) { left = t.Left; ask = t.Ask; }
            if (left > 60) { if (quiet++ > 6) plan = Plan.None; } else { quiet = 0; if (plan == Plan.None) { float x = rng.Value; plan = x < good ? Plan.Well : x < good + early ? Plan.Early : Plan.Miss; seen = 0; } seen++; }
            bool can = h.Mode is HeroMode.Free or HeroMode.Strike or HeroMode.Dodge && h.Dodges > 0, lost = plan == Plan.Miss || seen < 14, last = left <= 1, rides = plan == Plan.Well && b.Boss is Wave { Sealed: true, Away: false, Band: not Pigment.K };
            if (ask == Ask.Leap && left < 60) { var was = plan; if (last) plan = Plan.None; if (rides) return f; f.Jump = h.Grounded && (was == Plan.Well && left < 20 || was == Plan.Early && left < 40 && rng.Value < .08f); if (f.Jump) return f; }
            if (Bot.Out(b) != Vector3.zero && lost) f.Move = Anywhere() * .3f;
            if (ask == Ask.Leave && left < 60) { if (last) plan = Plan.None; if (!lost && h.Sharp && left < (h.Mode == HeroMode.Free ? 14 : 34)) f.Dodge = true; if (f.Dodge || rng.Value > .012f) return f; }
            if (can && (plan == Plan.Well && left is > 0 and < 7 || plan == Plan.Early && left < 26 && rng.Value < .16f || rng.Value < .006f)) { f.Dodge = true; f.HoldDodge = false; f.Move = Anywhere(); if (left <= 7) plan = Plan.None; return f; }
            if (b.Boss is { Sealed: true } && rng.Value < greed) { int c = rng.Range(0, 3); f.R = c == 0; f.Y = c == 1; f.B = c == 2; } return f;
        }
    }
}
