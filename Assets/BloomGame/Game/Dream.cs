using System;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>The prologue as the player sees it: Prologue.cs says what happens, this turns it into light, sound, camera and words.</summary>
    public sealed partial class Game
    {
        VoidView voids; PrologueView scene; DeerView deer; InkView ink; Caption caption; Prologue story; float strode, heartT; bool ending, again; Vector3 trod;
        public Prologue Story => story;

        /// <summary>Plays the prologue from the start, or goes on where it was left. Seeing it again changes nothing that was saved.</summary>
        public void Dream(bool anew, int from = 0, int got = 0, int did = 0)
        {
            var p = Store.Profile; again = anew && p.intro >= Done; if (anew && !again) { p.intro = from; p.introGot = got; p.introDid = did; } Fresh(Mode.Prologue, 11, Place(-1, 7)); story = new Prologue(plan); bool later = p.intro > 0 && !again; if (later) { story.Load(p.introGot, p.introDid, battle); this.from = wake = battle.Hero.Pos; }
            voids.Begin(plan.Def, !later, story.Got); scene.Reset(story); hero.Armed = story.Armed; trod = battle.Hero.Pos; strode = heartT = 0; ending = false; Dress();
            if (!later) { tabi.Appear(TabiForm.Tree, story["tree"], 180); tabi.Size1 = 2.7f; rig.Cut(battle.Hero.Pos + new Vector3(1.05f, 1.12f, 0), 0, 4, 3.4f); veil.Hold(Color.black, 2); } else { Meadow(); rig.Cut(battle.Hero.Pos + Vector3.up * 1.25f, 0, 16, 7.2f); }
        }

        void Dress() { hud.Show(story.Armed); hud.Dress(story.Beat >= Beat.Fight, story.Got, false); }

        /// <summary>Flowers in the clearing, which the deer has begun to rub out.</summary>
        void Meadow() { var r = new Rng(5); var at = story["deer"]; for (int k = 0; k < 90; k++) { var q = at + Hero.Dir(r.Range(0f, 360f)) * r.Range(3.6f, 11f); flora.Grow((Pigment)r.Range(1, 7), q, clock - 5, ref r); } }

        void Dreaming(in InputFrame raw)
        {
            from = battle.Hero.Pos; battle.Events.Clear(); battle.Step(story.Filter(raw, battle)); log.Observe(battle); touches = 0; foreach (var e in battle.Events) React(e); Surfing(); Trails(); story.Step(battle); foreach (var c in story.Cues) Heed(c); Tread(); if (story.Beat == Beat.Done && !ending) Awake2();
        }

        /// <summary>Every step leaves a ring on black water, and the walk itself leaves white paper.</summary>
        void Tread()
        {
            var at = battle.Hero.Pos; if (!voids.Dark || !battle.Hero.Grounded) return; var d = at - trod; d.y = 0; strode += d.magnitude; trod = at; heartT += Dt; if (strode > .68f) { strode = 0; voids.Ring(at + Vector3.Cross(Vector3.up, battle.Hero.Forward) * (rng.Value < .5f ? .1f : -.1f), .55f, clock); heartT = 0; } else if (heartT > 2.6f) { heartT = 0; voids.Ring(at, .40f, clock); }
            if (story.Beat is Beat.Follow or Beat.Brush) { voids.Walk(0, at, 1.2f, 13); if (tabi.Form == TabiForm.Fox) voids.Walk(1, tabi.Foot, .42f, 6); }
        }

        void Heed(string cue)
        {
            var h = battle.Hero; var at = h.Pos; var word = cue.Split(' '); var p = word.Length > 1 && word[1].Length == 1 && char.IsLetter(word[1][0]) ? Pigments.Parse(word[1]) : Pigment.None; int n = p == Pigment.None && word.Length > 1 && int.TryParse(word[1], out int num) ? num : 0; var brush = story["brush"];
            switch (word[0])
            {
                case "beat": Dress(); if (story.Beat == Beat.Paths) { tabi.Force = null; tabi.Post = null; Meadow(); } if (story.Beat == Beat.Fight) { tabi.Force = null; tabi.Post = null; } break;
                case "reach": tabi.Post = story["tree"] + (at - story["tree"]).normalized * .12f; break;
                case "her": hero.Act("Reach"); break;
                case "touch": voids.Ring(at, 1.1f, clock); sfx.Play("find", .35f, .8f); break;
                case "fold": hero.Act(null); tabi.Force = TabiForm.Fox; tabi.Post = null; break;
                case "grasp": hero.Act("Grasp"); break;
                case "loose": hero.Armed = true; hero.Act("Loosen"); hud.Show(true); sfx.Play("swing_big", .7f, .8f); voids.Ring(brush, 1.4f, clock); rig.Kick(.4f); break;
                case "drop": sfx.Play("charge", 1, .7f); fx.Splash(brush + Vector3.down * .4f, Vector3.zero, Pigment.K, 6, .35f); strokes.Blot(brush, Look.Ink, 1.1f); break;
                case "wash": voids.Wash(brush); sfx.Play("white", .8f, .8f); rig.Kick(1.2f); rig.Shake(.25f); Rumble(.3f, .5f, .5f); break;
                case "ways": hero.Act(null); break;
                case "save": Remember(); break;
                case "scatter": scene.Scatter(); break;
                case "call": hero.Act(p == Pigment.B ? "Dip" : "Offer"); sfx.Play(p == Pigment.B ? "water" : p == Pigment.Y ? "find" : "splat", .6f); break;
                case "ribbon": var source = p == Pigment.B ? new Vector3(at.x, .1f, at.z) + h.Forward * 2.4f : p == Pigment.Y ? at + h.Forward * 1.2f + Vector3.up * .5f : scene.LeafAt; ink.Pour(source, at + Vector3.up * .9f, clock, p); ink.Fly(source, 5, clock + .3f, p, .035f, 1.7f, 1.1f, .6f, .4f); sfx.Play(p == Pigment.B ? "swing_blue" : p == Pigment.Y ? "swing_yellow" : "swing_red", .7f, .7f); break;
                case "got": voids.Wave(p, at); hero.Act("Offer"); hero.Flash(.5f); sfx.Play("ascend", .75f, p == Pigment.R ? .9f : p == Pigment.Y ? 1.12f : 1); rig.Kick(1.1f); rig.Shake(.2f); Rumble(.4f, .6f, .4f); fx.Petals(at, 2, p, 70); strokes.Blot(at, Look.Of(p), 5, .8f); log.Do(p == Pigment.B ? "river" : p == Pigment.Y ? "lanterns" : "grove", p, at, 10); Dress(); break;
                case "end": hero.Act(null); break;
                case "current": strokes.Current(story["deckA"], story["deckB"], clock); sfx.Play("water"); sfx.Play("blast", .5f); rig.Kick(.6f); break;
                case "splash": sfx.Play("water", .8f, .8f); fx.Splash(at + h.Forward, Vector3.up, story.Has(Pigment.B) ? Pigment.B : Pigment.K, 26, .9f); break;
                case "lit": var lamp = story["lantern" + n] + Vector3.up * 1.4f; sfx.Play("pop", 1, Mathf.Pow(2, new[] { 0, 4, 7 }[Lit() - 1] / 12f)); fx.Petals(lamp, .3f, Pigment.Y, 14); signs.Puff(lamp, Look.Of(Pigment.Y), 1.8f, clock); break;
                case "dark": sfx.Play("dodge", .6f, .6f); break;
                case "nick": sfx.Play("body", 1, .7f); fx.Splash(story["root" + n] + Vector3.up * .6f, Vector3.up, Pigment.K, 12, .9f); break;
                case "cut": var root = story["root" + n]; sfx.Play("blast"); sfx.Play("splat"); rig.Shake(.5f); rig.Kick(1); Stop(90, .2f); fx.Splash(root + Vector3.up * .7f, Vector3.up, Pigment.K, 50, 1.6f); fx.Splash(root + Vector3.up * .5f, Vector3.up, Pigment.R, 26, 1.3f); strokes.Blot(root, Look.Of(Pigment.R), 3.2f); fx.Petals(root, 2, Pigment.R, 40); break;
                case "did": sfx.Play("flow"); fx.Petals(at, 2.5f, p, 50); flock.Butterflies(at + Vector3.up, p, 8, clock); break;
                case "breathe": voids.Free(); deer.Reset(); tabi.Force = TabiForm.Fox; tabi.Post = brush + new Vector3(1.7f, 0, -6.4f); if (Store.Profile.intro < 8) { Store.Profile.intro = 8; Remember(); } break;
                case "rub": for (int k = 0; k < 7; k++) strokes.Blot(story["deer"] + Hero.Dir(k * 51) * rng.Range(.6f, 2.4f), Color.white, rng.Range(1.2f, 2.2f), 1); sfx.Play("splat", .4f, .7f); break;
                case "outline": tabi.Post = story["deer"] + new Vector3(2.2f, 0, -5.6f); sfx.Play("splat", .5f, .6f); break;
                case "crane": tabi.Post = null; tabi.Force = TabiForm.Crane; sfx.Play("reel", .4f, .7f); break;
                case "swell": sfx.Play("white", .7f, .6f); rig.Shake(.5f); fx.Splash(story["deer"] + Vector3.up, Vector3.zero, Pigment.K, 80, 1.6f); Rumble(.7f, .3f, .8f); break;
                case "shed": sfx.Play("slam"); rig.Shake(.8f); rig.Kick(1.3f); tabi.Force = null; strokes.Blot(story["deer"], Look.Ink, 6, .8f); for (int k = 0; k < 6; k++) fx.Splash(story["deer"] + Hero.Dir(k * 60) * 3 + Vector3.up, Hero.Dir(k * 60), Pigment.K, 20, 1.4f); hud.Banner("name.deer", Look.Ink, true); break;
                case "kneel": hero.Act("Touch"); tabi.Force = TabiForm.Fox; tabi.Post = at - h.Forward * 1.4f + Vector3.Cross(Vector3.up, h.Forward) * .9f; break;
                case "hand": sfx.Play("heal"); hero.Flash(.25f); fx.Petals(story.Calf, .8f, Pigment.W, 14); break;
                case "lift": hud.Show(false); break;
            }
        }

        /// <summary>Runs the scene to its end and shows at once what it changed.</summary>
        void SkipScene()
        {
            int got = story.Got; story.Skip(battle); hero.Act(null); caption.Clear(); if (story.Armed && !hero.Armed) { hero.Armed = true; voids.Wash(story["brush"]); } foreach (var p in Pigments.Primaries) if ((story.Got & ~got & Prologue.Bit(p)) != 0) voids.Wave(p, battle.Hero.Pos); if (story.Beat >= Beat.Deer) voids.Free(); if (story.Beat == Beat.Follow) tabi.Appear(TabiForm.Fox, story.Guide, 0);
            tabi.Post = null; tabi.Force = null; tabi.Size1 = 1; Dress(); Remember(); from = battle.Hero.Pos; if (story.Beat == Beat.Done && !ending) Awake2(); else rig.Cut(battle.Hero.Pos + Vector3.up * 1.25f, story.Beat == Beat.Paths ? 0 : battle.Hero.Yaw, 16, 7.2f);
        }

        /// <summary>The player has seen enough of the prologue, or knows it already.</summary>
        void Leave() { var p = Store.Profile; p.intro = Done; p.tier = Mathf.Max(p.tier, 2); Store.SaveProfile(); veil.Through(Title); }

        int Lit() { int n = 0; foreach (int l in story.Light) if (l > 0) n++; return Mathf.Clamp(n, 1, 3); }
        void Remember() { if (again) return; var p = Store.Profile; p.intro = Mathf.Max(p.intro, 1); p.introGot = story.Got; p.introDid = story.Did; Store.SaveProfile(); }

        /// <summary>The prologue is over: the first painting, and then the game.</summary>
        void Awake2()
        {
            ending = true; log.Stats["won"] = log.Stats["prologue"] = 1; var p = Store.Profile; p.intro = Done; p.tier = Mathf.Max(p.tier, 2); foreach (var l in Taught) if (!p.known.Contains(l)) p.known.Add(l); Store.SaveProfile(); painting.Again = false; Show(() => { caption.Clear(); Title(); }); painting.Hang();
        }
        const int Done = 9; public static readonly string[] Taught = { "move", "strokes", "surf", "mix", "dodge", "black", "harmony", "white" };      // lessons that need no card after the prologue

        /// <summary>Everything of the prologue that moves between two steps of the rules.</summary>
        void DrawDream(Vector3 pos, float real, float dt, bool still)
        {
            hero.Mirror = voids.Glass; tabi.Mirror = voids.Glass; voids.Draw(dt); if (Playing && story == null) caption.Call(teacher?.Tip ?? "", controls, still ? 0 : real); if (caption.Letters && clock > lipT) { lipT = clock + .085f; sfx.Play("tabi_warn", .10f, rng.Range(1.25f, 1.6f), .05f); } if (story == null) return; float feet = story.Beat == Beat.Dark ? .8f : 0; voids.Lamp(story["tree"], story.Beat == Beat.Dark && !(story.Scene == "tree" && story.SceneT > 310) ? .9f : 0, feet); hud.Show(story.Armed && !story.Busy && story.Beat < Beat.Hand); if (story.Scene == "deer" && story.SceneT is > 150 and < 530) Shader.SetGlobalVector("_BloomHero", (Vector4)(story["deer"] + Vector3.up * .7f) + new Vector4(0, 0, 0, 1)); bool dark = voids.Dark;
            if (!painting.Open && Playing) { if (caption.Say(story.Lines, story.Busy, dark, controls, real, bot != null)) story.Heard(); } caption.Hint(!Playing || painting.Open || story.Busy ? "" : story.Hint, dark, controls, real);
            scene.Draw(story, hero, pos, Cam, clock, dt); Post();
            Herd(dt);
        }
        float lipT, hand = -90;

        /// <summary>From which side two people can be seen: the one with fewer trees and lanterns before the lens.</summary>
        float Open(Vector3 a, Vector3 b)
        {
            var d = (b - a).normalized; var right = new Vector3(d.z, 0, -d.x); int left = 0, other = 0; foreach (var q in plan.Props) { if (q.r <= 0 && q.id is not ("Bamboo" or "Lantern" or "Susuki")) continue; var o = new Vector3(q.x, 0, q.z) - (a + b) * .5f; float across = Vector3.Dot(o, right), along = Mathf.Abs(Vector3.Dot(o, d)); if (along < 5 && Mathf.Abs(across) < 9) if (across > 0) left++; else other++; }
            return left <= other ? -90 : 90;
        }

        /// <summary>Where Tabi is and what he is, while the story leads him.</summary>
        void Post()
        {
            switch (story.Beat)
            {
                case Beat.Dark: if (story.Scene != "tree" || story.SceneT < 310) { tabi.Force = TabiForm.Tree; tabi.Size1 = Mathf.Lerp(tabi.Size1, Mathf.Lerp(1.5f, 2.7f, ((story["tree"] - battle.Hero.Pos).magnitude - 4) / 20), .1f); } break;
                case Beat.Hand: tabi.Force = TabiForm.Fox; break;
                case Beat.Follow: tabi.Size1 = Mathf.MoveTowards(tabi.Size1, 1, .02f); tabi.Force = TabiForm.Fox; tabi.Post = story.Guide; break;
                case Beat.Brush: tabi.Force = TabiForm.Fox; tabi.Post = story["brush"] + new Vector3(2.6f, 0, -4.6f); break;
                case Beat.Paths when story.Scene is "yellow": tabi.Force = TabiForm.Butterfly; tabi.Post = hero.Tip + Vector3.up * .1f; break;
                case Beat.Paths:
                    float Off(string mark) { var d = story[mark] - battle.Hero.Pos; d.y = 0; return d.magnitude; } bool river = !story.Knows(Pigment.B) && Off("ripple") < 20, fire = !story.Knows(Pigment.Y) && Off("fire") < 16;
                    if (river) { tabi.Force = TabiForm.Koi; tabi.Post = battle.Hero.Mode == HeroMode.Surf ? null : story["ripple"]; } else if (fire) { tabi.Force = TabiForm.Butterfly; tabi.Post = battle.Hero.Pos + Quaternion.Euler(0, rig.Yaw, 0) * new Vector3(1.1f, 1.9f, .4f); } else { tabi.Force = null; tabi.Post = null; } break;
            }
        }

        void Herd(float dt)
        {
            if (story.Beat < Beat.Deer || story.Beat > Beat.Done) return; var home = story["deer"]; int t = story.SceneT;
            if (story.Beat == Beat.Deer) { bool sees = t > 330; float big = Mathf.Clamp01((t - 560) / 80f); var p = new DeerPose { Head = sees ? .1f : 1, Scrape = sees ? 0 : 1, Shake = t > 530 ? .8f : 0 }; deer.Young(home, 205, p, clock, dt, big < .35f); deer.Shell(home, Mathf.LerpAngle(205, 180, big), big, new DeerPose { Rear = big > .3f && big < 1 ? 1 : 0, Shake = 1 - big }, clock, dt); return; }
            if (story.Beat == Beat.Fight) { deer.Fight(story.Deer, clock, dt); return; }
            var to = battle.Hero.Pos - story.Calf; to.y = 0; bool walks = story.Scene == "hand" && t < 100 && to.magnitude > 1.3f; deer.Young(story.Calf, Hero.YawOf(to), new DeerPose { Speed = walks ? 1.6f : 0, Head = walks ? .1f : .22f }, clock, dt, true); deer.Shell(default, 0, 0, default, clock, 0);
        }

        /// <summary>Composed shots of the prologue. False when the player holds the camera.</summary>
        bool Shoot(Vector3 pos, float dt)
        {
            float Way(Vector3 a, Vector3 b) { b -= a; b.y = 0; return Hero.YawOf(b); } int t = story.SceneT; float s = t / 60f; var h = battle.Hero;
            if (story.Beat == Beat.Dark && !story.Busy) { float yaw = Way(pos, story["tree"]), far = (story["tree"] - pos).magnitude; var side = Hero.Dir(yaw + 90); rig.Cinema(pos + side * Mathf.Lerp(.55f, 1.05f, far / 14) + Vector3.up * Mathf.Lerp(1.3f, 1.12f, far / 14), yaw, 4, Mathf.Lerp(4.4f, 3.4f, far / 22), 1.5f, dt); return true; }
            if (story.Beat == Beat.Done) { rig.Cinema(new Vector3(0, 0, 44), 0, 69, 90, .8f, dt); return true; }
            switch (story.Scene)
            {
                case "tree": if (t < 312) { var tree = story["tree"]; rig.Cinema(Vector3.Lerp(pos, tree, .5f) + Vector3.up * 1.18f, Way(pos, tree) - 90, 2.5f, t < 200 ? 4.5f : 3.5f, 1.5f, dt); } else rig.Cinema(pos + Vector3.up * 1.5f, Way(pos, story.Guide + Vector3.forward * 4), 8, 6.8f, 1.6f, dt); return true;
                case "take": var pool = story["brush"]; if (t < 112) rig.Cinema(pool + Vector3.up * 1.25f, 38 + s * 5, 5, 4.6f, 1.8f, dt); else if (t < 164) rig.Cinema(pos + Vector3.up * 1.35f, 150, 1, 3.9f, 3.2f, dt); else if (t < 182) rig.Cinema(pool + Vector3.up * .5f, 158, 7, 3, 5, dt); else if (t < 300) rig.Cinema(pool + Vector3.up * 2.2f, 0, 17, 12, 1.1f, dt); else rig.Cinema(pool + new Vector3(0, 0, 12), 0, t < 380 ? 38 : 22, t < 380 ? 44 : 14, 1.2f, dt); return true;
                case "blue": case "yellow": case "red": float turn = h.Yaw + 145 + s * 17; if (t < 205) rig.Cinema(pos + Vector3.up * (story.Scene == "blue" ? .95f : 1.3f), turn, 7, t < 60 ? 4.4f : 3.4f, 1.9f, dt); else rig.Cinema(pos + Vector3.up * 1.5f, turn, 15, 9.5f, 2.2f, dt); return true;
                case "deer": var d = story["deer"]; if (t < 150) rig.Cinema(pos + Vector3.up * 1.4f, Way(pos, d), 8, 6, 1.4f, dt); else if (t < 330) rig.Cinema(d + new Vector3(0, .75f, 0), 50 + s * 4, 7, 4.4f, 1.1f, dt); else if (t < 400) rig.Cinema(deer.Nose + Vector3.down * .1f, 62 + s * 3, 4, 2.9f, 1.8f, dt); else if (t < 530) rig.Cinema(Vector3.Lerp(pos, d, .55f) + Vector3.up * 1.2f, Way(pos, d) - 72, 5, Mathf.Max(5, (d - pos).magnitude * .95f), 1.1f, dt); else rig.Cinema(Vector3.Lerp(pos, d, .6f) + Vector3.up * 1.7f, Way(pos, d) - 14, 3, 11, 1.8f, dt); return true;
                case "hand": if (t < 3) hand = Open(pos, story.Calf); float gap = (story.Calf - pos).magnitude; if (t < 340) rig.Cinema(Vector3.Lerp(pos, story.Calf, .5f) + Vector3.up * (t > 100 ? .95f : 1.15f), Way(pos, story.Calf) + hand, 2.5f, t > 100 ? 3.4f : Mathf.Clamp(gap * 1.15f, 4.2f, 9), 1.4f, dt); else rig.Cinema(Vector3.Lerp(pos, new Vector3(0, 0, 44), (t - 340) / 120f), Mathf.LerpAngle(rig.Yaw, 0, .02f), Mathf.Lerp(8, 69, (t - 340) / 130f), Mathf.Lerp(6, 90, Mathf.Pow(Mathf.Clamp01((t - 340) / 230f), 1.4f)), 2.4f, dt); return true;
            }
            return false;
        }

        /// <summary>The song of the prologue: silence until she touches the branch, then one more voice with everything that comes back.</summary>
        void Sing()
        {
            string part = story.Beat switch { Beat.Dark => story.Scene == "tree" && story.SceneT > 249 ? "koto" : "", Beat.Follow => "run", Beat.Brush => story.Scene == "take" && story.SceneT > 175 ? "brush" : "run", Beat.Paths => story.Got == 7 ? "all" : story.Got == 0 ? "brush" : story.Colours, Beat.Deer => story.SceneT > 610 ? "shadows" : "deer", Beat.Fight => story.Deer.Covered ? "white" : "shadows", Beat.Hand => "hand", _ => "title" };
            score.Play(part == "" ? "" : "goddess", part, story.Beat is Beat.Fight or Beat.Hand);
        }
    }
}
