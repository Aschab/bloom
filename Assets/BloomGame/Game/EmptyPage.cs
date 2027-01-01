using System;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>The second half of the prologue as the player sees it. Blank.cs says what happens there.</summary>
    public sealed partial class Game
    {
        Blank blank; public Blank Blank => blank;

        /// <summary>Opens the empty page, or goes on with it where it was left. What was painted before belongs to the same first painting.</summary>
        public void Unfold(Leaf at)
        {
            string kept = story != null ? log.ToJson() : ""; Fresh(Mode.Prologue, 12, Place(-2, 7)); if (kept != "") log = Chronicle.FromJson(kept); blank = new Blank(plan); blank.Load(at, battle); blank.Equip(battle); from = wake = battle.Hero.Pos; ending = false; born = true; hero.Armed = true; voids.Begin(plan.Def, false, 7, blank.Lights); if (at > Leaf.Gather) voids.Free(); hud.Show(false); hud.Dress(true, 7, false); tabi.Force = null; tabi.Post = null; tabi.Gaze = null; tabi.Size1 = tabi.Care = 1;
            if (at == Leaf.Arrive) rig.Cut(battle.Hero.Pos + new Vector3(0, 1, 6), 24, 40, 30); else rig.Cut(battle.Hero.Pos + Vector3.up * 1.25f, 0, 16, 7.5f); Keep();
        }

        void Keep() { if (again || blank == null) return; Store.Profile.intro = Mathf.Clamp(Store.Profile.intro, 8, Done); Store.Profile.introLeaf = (int)blank.Leaf + 1; Store.SaveProfile(); }

        void Turning(in InputFrame raw)
        {
            from = battle.Hero.Pos; battle.Events.Clear(); battle.Step(blank.Filter(raw, battle)); log.Observe(battle); touches = 0; foreach (var e in battle.Events) React(e); Surfing(); Trails(); blank.Step(battle); foreach (var c in blank.Cues) { if (sfx.Diary != null) sfx.Why = "Blank/" + c; Notice(c); } sfx.Why = ""; if (blank.Leaf == Leaf.Done && !ending) Awake2();
        }

        void Notice(string cue)
        {
            var at = battle.Hero.Pos; var word = cue.Split(' '); var mid = blank.Centre;
            switch (word[0])
            {
                case "save": Keep(); break;
                case "page": tabi.Force = TabiForm.Crane; tabi.Post = at + new Vector3(1.5f, 1.7f, 5.2f); break;
                case "end": hero.Act(null); tabi.Force = null; tabi.Post = null; break;
                case "drawn": sfx.Play("swish", .9f, .7f); sfx.Play("splat", .5f, .8f); rig.Kick(.3f); for (int i = 0; i < battle.Count; i++) if (battle.Agents[i].Group == Blank.Group) signs.Puff(battle.Agents[i].Pos + Vector3.up, Look.Ink, 1.4f, clock, .5f); break;
                case "found": var p = Pigments.Parse(word[1]); Koto("colour", .8f); hud.Banner("colour." + p, Look.Of(p)); fx.Petals(at, 2, p, 40); hero.Flash(.3f); break;
                case "kind": Koto("stream", .9f, Mathf.Clamp(word[1][0] - '1', 0, 2)); hero.Flash(.2f); break;
                case "light": var back = Pigments.Primaries[word[1][0] - '0']; voids.Wave(back, at); Koto("restored"); rig.Kick(.8f); hero.Flash(.5f); fx.Petals(at, 3, back, 70); flock.Butterflies(at + Vector3.up, back, 8, clock); if (word[1] == "2") voids.Free(); break;
                case "dark": tabi.Post = mid + new Vector3(2.4f, 0, -9.4f); tabi.Force = TabiForm.Fox; break;
                case "falls": sfx.Play("roll", at: Sfx.In(Mathf.Max(0, 30 / 60f - Blow))); break;
                case "lands": var d = blank.Doll.Pos; sfx.Play("slam"); rig.Shake(.9f); rig.Kick(1.4f); Stop(60); Rumble(.9f, .6f, .3f); goo.Tear(d + Vector3.up * 1.6f, Vector3.zero, 22, 1.1f); strokes.Foul(d, 9, 1, .9f); for (int k = 0; k < 8; k++) fx.Splash(d + Hero.Dir(k * 45) * 2.4f, Hero.Dir(k * 45) + Vector3.up * .4f, Pigment.K, 20, 1.5f); hud.Banner("name.daruma", Look.Ink, true); break;
                case "mend": ink.Fly(tabi.Position, 10, clock, Pigment.W); gifts.Enqueue((clock + InkView.Time, 1)); break;
                case "rest": tabi.Force = TabiForm.Fox; tabi.Post = mid + new Vector3(1.15f, 0, -6.1f); var r = new Rng(9); for (int k = 0; k < 110; k++) flora.Grow((Pigment)r.Range(1, 7), mid + Vector3.back * 3 + Hero.Dir(r.Range(0f, 360f)) * r.Range(2f, 15f), clock + r.Range(0f, 3f), ref r); break;
                case "sit": tabi.Gaze = 0; break;
                case "rise": Koto("flow", .7f); for (int k = 1; k < 7; k++) flock.Butterflies(mid + Hero.Dir(k * 60) * 4 + Vector3.up, (Pigment)k, 2, clock); break;
                case "look": tabi.Gaze = Hero.YawOf(at - tabi.Position); break;
            }
        }

        void SkipPage()
        {
            int had = blank.Lights; blank.Skip(battle); hero.Act(null); caption.Clear(); for (int k = 0; k < 3; k++) if (((blank.Lights & ~had) >> k & 1) != 0) voids.Wave(Pigments.Primaries[k], battle.Hero.Pos); tabi.Post = null; tabi.Force = null; tabi.Gaze = null; Keep(); from = battle.Hero.Pos; if (blank.Leaf == Leaf.Done && !ending) Awake2(); else rig.Cut(battle.Hero.Pos + Vector3.up * 1.25f, 0, 16, 7.5f);
        }

        void DrawPage(float real)
        {
            bool free = !blank.Busy && blank.Leaf != Leaf.Done && blank.T > 1; hud.Show(free); if (painting.Open) return; if (Playing && caption.Say(blank.Lines, blank.Busy, false, controls, real, bot != null)) blank.Heard();
            var hint = blank.Hint.Split(' '); string press = ""; if (hint.Length > 1) foreach (char c in hint[1]) press += (press == "" ? "" : " ") + (c == 'R' ? "Red" : c == 'Y' ? "Yellow" : "Blue"); caption.Hint(!Playing || !free ? "" : hint[0], hint[0] is "third" or "gather" ? blank.Count : "", false, controls, real, press);
        }

        /// <summary>Composed shots of the empty page. False when the player holds the camera.</summary>
        bool Frame(Vector3 pos, float dt)
        {
            int t = blank.SceneT; float s = t / 60f; var mid = blank.Centre; if (blank.Leaf == Leaf.Done) { rig.Cinema(mid, 0, 69, 70, .8f, dt); return true; }
            switch (blank.Scene)
            {
                case "arrive": if (t < 110) rig.Cinema(pos + new Vector3(0, 1, 6), 24 - s * 6, 40 - s * 8, 30 - s * 5, 1.2f, dt); else rig.Cinema(pos + new Vector3(.5f, 1.35f, 1.6f), -26, 5, 5.6f, 1.3f, dt); return true;
                case "doll": if (t < 90) rig.Cinema(pos + new Vector3(.6f, 1.5f, 2), 12, 2, 6.5f, 1.6f, dt); else rig.Cinema(Vector3.Lerp(pos, mid + Vector3.forward * 4, .62f) + Vector3.up * 1.9f, 22 + s * 3, 6, 12.5f, 2.2f, dt); return true;
                case "tale": if (t < 60) rig.Cinema(pos + Vector3.up * 1.3f, 30, 10, 6.5f, 1.2f, dt); else if (t < 151) rig.Cinema(pos + new Vector3(.5f, .95f, .2f), 198 + s * 3, 4, 3.9f, .9f, dt); else if (t < 250) rig.Cinema(pos + new Vector3(.4f, 1.5f, 4), -8 + s * 2, 9, 11, .8f, dt); else rig.Cinema(Vector3.Lerp(pos + new Vector3(.5f, 1.1f, 0), mid, (t - 330) / 100f), 0, t < 330 ? 7 : 50, t < 330 ? 5 : 40, t < 330 ? 1 : 1.3f, dt); return true;
            }
            return false;
        }

        void Hum()
        {
            string part = blank.Leaf switch { Leaf.Arrive => "deer", Leaf.Thirds => "blue yellow", Leaf.Gather => "all", Leaf.Doll => blank.Doll == null ? "deer" : blank.Doll.Dead ? "hand" : blank.Doll.Bare > 0 ? "white" : "shadows", Leaf.Tale => "hand", _ => "title" }; score.Play(plan.Def.music, part, blank.Leaf >= Leaf.Doll);
        }
    }
}
