using System.Collections.Generic;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>What the player sees and hears when something of a riddle happens (Warden.Say). Every answer is one of a few feelings, so that all guardians speak the same language: grand is an eruption, good is right, small counts a little, bad feeds the Blight, an omen says something is coming.</summary>
    public sealed partial class Game
    {
        enum Feel : byte { Tick, Small, Good, Grand, Bad, Omen }
        /// <summary>Text: whether "part.{name}" is shown. Climbs: the sound rises with the count.</summary>
        readonly struct Reply { public readonly Feel Feel; public readonly string Sound; public readonly float Pitch; public readonly bool Text, Climbs; public Reply(Feel f, string s, float p, bool t, bool c = false) { Feel = f; Sound = s; Pitch = p; Text = t; Climbs = c; } }
        static readonly Dictionary<string, Reply> replies = new(); string noted = ""; float notedT = -99;

        static Game()
        {
            void On(Feel f, string sound, float pitch, bool text, string names, bool climbs = false) { foreach (var n in names.Split(' ')) replies[n] = new Reply(f, sound, pitch, text, climbs); }
            On(Feel.Grand, "blast", 1, true, "sluice caught2 stone found hull trap unmasked behind deep yawns bumps pulled hour ownball crash wagon rammed thaw melts collide hithim bruised visible answered regained bites cut snaps wins");
            On(Feel.Good, "hit_big", 1.1f, false, "peck petal chip curled bitten below out warmed shards pinned torn flung stretch tears pays quiet opens flank dented", true); On(Feel.Good, "hit_big", .9f, true, "branch", true); On(Feel.Good, "", 1, false, "chime", true); On(Feel.Good, "counter", .55f, false, "rang", true); On(Feel.Good, "splat", 1, true, "freed wears revealed drawn"); On(Feel.Good, "hit_big", 1, false, "pushed fired");
            On(Feel.Good, "splat", 1.1f, false, "rode"); On(Feel.Small, "splat", 1.1f, false, "sent pollen rider bumped choke2 manned bud grown lulled shaded wheel sticks gives shatters light limp"); On(Feel.Small, "pop", .8f, false, "lamp turnedto loaded caught3", true); On(Feel.Grand, "blast", .9f, true, "rolled"); On(Feel.Good, "hit_big", .9f, true, "ripples"); On(Feel.Good, "splat", .8f, false, "swallowed");
            On(Feel.Bad, "goo", .7f, true, "hollow missed ate lured drank taken planted thrives wrongway woken late twisted cold passed washed known feeds pulledup toohigh loses rises steals"); On(Feel.Bad, "goo", .8f, false, "stab knock paper lands flares guarded slack twang wrongcloth"); On(Feel.Bad, "goo", .8f, true, "baited");
            On(Feel.Tick, "", 1, false, "shows orbgone"); On(Feel.Good, "hit_big", 1.1f, false, "met learned orbhit"); On(Feel.Good, "counter", .8f, false, "orbback"); On(Feel.Bad, "block", .8f, true, "orbwrong");
            On(Feel.Omen, "goo", .55f, true, "gape drummer lures turns choose freezes strung leashed dealt staked"); On(Feel.Omen, "goo", .6f, false, "closed false salvo masks ticks grabs paints inhales stranded pants"); On(Feel.Tick, "body", .8f, false, "uncurled stirs rolledup heard thawed forgets copied"); On(Feel.Tick, "pop", 1.2f, false, "warmth"); On(Feel.Tick, "", 1, false, "gust beat"); On(Feel.Tick, "pop", .7f, true, "over");
        }

        /// <summary>False when the table has no answer.</summary>
        bool Answer(in SimEvent e, float pan)
        {
            if (!replies.TryGetValue(e.Foe, out var r)) return false; var c = Look.Of(e.Pigment); var at = e.Pos; if (at.y < .5f) at.y += .9f; if (r.Sound == "pop") Pop(.8f, pan); else if (r.Sound != "" && !(r.Feel is Feel.Bad && r.Text && Pluck("wrong", 7, .9f))) sfx.Play(r.Sound, r.Feel is Feel.Tick ? .5f : .85f, r.Pitch * (r.Climbs ? 1 + .07f * Mathf.Min(e.Count, 8) : 1), .05f, pan);
            if (e.Foe == "beat") { bool heavy = e.Count == 1; sfx.Play("drum", heavy ? 1 : .7f, heavy ? .8f : 1.2f, .05f, pan); sfx.Play("counter", heavy ? .5f : .3f, heavy ? .4f : .5f, .05f, pan); signs.Puff(battle.Boss.Pos + Vector3.up * 2.4f, Look.Of(heavy ? Pigment.R : Pigment.Y), heavy ? 6 : 4, clock, .35f); rig.Shake(heavy ? .22f : .1f); }
            switch (r.Feel)
            {
                case Feel.Tick: if (e.Foe is not ("beat" or "gust" or "heard")) fx.Splash(at, Vector3.up, e.Pigment, 3, .7f); break;
                case Feel.Small: fx.Splash(at, e.Dir, e.Pigment, 12, 1.1f); signs.Splat(at, c, 1.2f, clock, .24f); break;
                case Feel.Good: fx.Splash(at, Vector3.zero, e.Pigment, 24, 1.5f); signs.Splat(at, c, 2.1f, clock, .32f); strokes.Blot(new Vector3(at.x, 0, at.z), c, 1.8f, .7f); rig.Kick(.4f); Stop(35); Rumble(.5f, .6f, .1f); break;
                case Feel.Grand: slowT = Mathf.Max(slowT, .30f); rig.Shake(.6f); rig.Kick(1); Stop(70); Rumble(.9f, .7f, .25f); fx.Splash(at, Vector3.zero, e.Pigment, 44, 1.8f); fx.Petals(at, 2.5f, e.Pigment, 34); signs.Splat(at, c, 3.2f, clock, .4f); signs.Puff(at, c, 4, clock, .35f); strokes.Blot(new Vector3(at.x, 0, at.z), c, 3, .8f); hud.Banner("part." + e.Foe, c); return true;
                case Feel.Bad: goo.Tear(at, Vector3.up, 5, .8f); signs.Puff(at, Look.Ink, 2.4f, clock, .35f); Rumble(.3f, 0, .08f); break;
                case Feel.Omen: signs.Glint(at + Vector3.up * .4f, 1.2f, clock); signs.Puff(at, e.Pigment == Pigment.K ? Look.Ink : c, 2.6f, clock, .4f); break;
            }
            if (r.Text && (noted != e.Foe || clock - notedT > 9)) { noted = e.Foe; notedT = clock; hud.Note(Loc.Get("part." + e.Foe)); } return true;
        }
    }
}
