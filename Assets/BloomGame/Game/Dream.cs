using System;
using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>The prologue as the player sees it: Prologue.cs says what happens, this turns it into light, sound, camera and words.</summary>
    public sealed partial class Game
    {
        VoidView voids; BirthView birth; PrologueView scene; DeerView deer; InkView ink; Caption caption; Prologue story; float heartT; int steps, pointed, waded; double wadedAt; bool ending, again, born;
        public Prologue Story => story;

        /// <summary>Plays the prologue from the start, or goes on where it was left. Seeing it again changes nothing that was saved.</summary>
        public void Dream(bool anew, int from = 0, int got = 0, int did = 0)
        {
            var p = Store.Profile; again = anew && p.intro >= Done; if (anew && !again) { p.intro = from; p.introGot = got; p.introDid = did; p.introLeaf = 0; } if (!again && p.introLeaf > 0) { Unfold((Leaf)(p.introLeaf - 1)); return; } Fresh(Mode.Prologue, 11, Place(-1, 7)); story = new Prologue(plan); bool later = p.intro > 0 && !again; born = later; if (later) { story.Load(p.introGot, p.introDid, battle); this.from = wake = battle.Hero.Pos; }
            voids.Begin(plan.Def, !later, story.Got, story.Did); scene.Reset(story); hero.Armed = story.Armed; heartT = 0; steps = hero.Steps; ending = false; Dress();
            if (!later) { tabi.Appear(TabiForm.Tree, story["tree"], 180); tabi.Size1 = .02f; rig.Cut(battle.Hero.Pos + new Vector3(.52f, .98f, 0), 0, 3, 3.1f); veil.Hold(Color.black, .4f); } else { Meadow(); rig.Cut(battle.Hero.Pos + Vector3.up * 1.25f, battle.Hero.Yaw, 16, 7.2f); }
        }

        void Dress() { hud.Show(story.Armed); hud.Dress(story.Beat >= Beat.Fight, story.Got, false); }

        /// <summary>Flowers in the clearing, which the deer has begun to rub out.</summary>
        void Meadow() { var r = new Rng(5); var at = story["deer"]; for (int k = 0; k < 90; k++) { var q = at + Hero.Dir(r.Range(0f, 360f)) * r.Range(3.6f, 11f); flora.Grow((Pigment)r.Range(1, 7), q, clock - 5, ref r); } flora.Wild(); }

        void Dreaming(in InputFrame raw)
        {
            from = battle.Hero.Pos; battle.Events.Clear(); battle.Step(story.Filter(raw, battle)); log.Observe(battle); touches = 0; foreach (var e in battle.Events) React(e); Surfing(); Trails(); story.Step(battle); foreach (var c in story.Cues) { if (sfx.Diary != null) sfx.Why = "Dream/" + c; Heed(c); } sfx.Why = ""; if (!born) Paint(); if (story.Slows) slowT = Mathf.Max(slowT, .05f); Tread(); if (story.Task != Pigment.None && !story.Busy && ++pointed % 80 == 0) Point(); if (story.Beat == Beat.Done && !ending) Below();
        }

        /// <summary>The land remembers itself, and there is another page below it.</summary>
        void Below() { ending = true; veil.Through(() => Unfold(Leaf.Arrive)); }

        /// <summary>A ring opens around everything that waits to be painted.</summary>
        void Point() { for (int k = 0; k < 3; k++) if (story.Target(k, out var goal)) signs.Puff(goal + Vector3.up * (story.Task == Pigment.Y ? 1.5f : .8f), Look.Of(story.Task), 2.8f, clock, .8f); }

        /// <summary>Stroke after stroke she is painted, and with the last one the far light goes on.</summary>
        void Paint()
        {
            var at = battle.Hero.Pos; int t = story.T; for (int k = 0; k < BirthView.Count; k++) if (t == BirthView.Falls(k)) { bool red = BirthView.Red(k); sfx.Play("swish", red ? 1.7f : 1.5f, red ? 1.15f : .66f + .05f * (k % 3), 0, 0, true, k); if (k == BirthView.Count - 2) { voids.Ring(at, 1.3f, clock); sfx.Play("step_water", .8f, 1, 0, 0, true, 0); } } else if (t == BirthView.Falls(k) + 24) fx.Splash(at + Vector3.right * BirthView.Leaves(k).x + Vector3.down * .4f, Vector3.zero, BirthView.Red(k) ? Pigment.R : Pigment.W, 2, .22f);
            if (t < Prologue.Born) return; born = true; heartT = 0; Koto("flow", .7f); voids.Ring(at, .9f, clock);
        }

        /// <summary>Her steps on the water are a slow drum: the left foot deep, the right one light. Each is planned a moment ahead and leans on the one before it, so that neither frames nor the sound card make it stumble.</summary>
        void Wade()
        {
            int next = hero.Steps + 1; if (hero.Due > .07f || next == waded || !battle.Hero.Grounded || !(story.Beat == Beat.Dark || story.Beat > Beat.Follow && plan.Wades(battle.Hero.Pos))) return;
            waded = next; double at = Sfx.In(hero.Due), even = wadedAt + hero.Stride; if (Math.Abs(at - even) < .04) at = even + (at - even) * .2; wadedAt = at; sfx.Play("step_water", story.Beat == Beat.Dark ? 1 : .6f, 1, 0, 0, true, next & 3, at);
        }

        /// <summary>Every step leaves a ring on black water, and the walk itself leaves white paper.</summary>
        void Tread()
        {
            var at = battle.Hero.Pos; bool stepped = hero.Steps != steps; steps = hero.Steps; if (!battle.Hero.Grounded || !voids.Dark || !born) return; heartT += Dt; if (stepped) { voids.Ring(at + Vector3.Cross(Vector3.up, battle.Hero.Forward) * ((steps & 1) == 0 ? -.1f : .1f), .55f, clock); heartT = 0; } else if (heartT > 2.6f) { heartT = 0; voids.Ring(at, .40f, clock); }
            if (story.Beat is Beat.Follow or Beat.Brush) { voids.Walk(0, at, 1.2f, 13); if (story.Beat == Beat.Follow) voids.Walk(1, story.Guide, .42f, 6); else if (tabi.Form == TabiForm.Fox) voids.Walk(1, tabi.Foot, .42f, 6); }
        }

        void Heed(string cue)
        {
            var h = battle.Hero; var at = h.Pos; var word = cue.Split(' '); var p = word.Length > 1 && word[1].Length == 1 && char.IsLetter(word[1][0]) ? Pigments.Parse(word[1]) : Pigment.None; int n = p == Pigment.None && word.Length > 1 && int.TryParse(word[1], out int num) ? num : 0; var brush = story["brush"];
            switch (word[0])
            {
                case "beat": Dress(); if (story.Beat == Beat.Paths) { tabi.Force = null; tabi.Post = null; Meadow(); } if (story.Beat == Beat.Fight) { tabi.Force = null; tabi.Post = null; } break;
                case "reach": tabi.Post = story["tree"] + (at - story["tree"]).normalized * .12f; break;
                case "her": hero.Act("Reach"); break;
                case "touch": voids.Ring(at, 1.1f, clock); Koto("find", .6f); break;
                case "fold": hero.Act(null); tabi.Care = 1.9f; tabi.Force = TabiForm.Crane; tabi.Gaze = Hero.YawOf(at - story["tree"]); voids.Ring(story["tree"], .8f, clock); break;      // a tree, a trembling packet, a crane
                case "rise": voids.Ring(story["tree"], .5f, clock); break;
                case "fox": tabi.Care = 1.3f; tabi.Force = TabiForm.Fox; voids.Ring(Perch, 1.1f, clock); break;
                case "run": tabi.Gaze = null; break;
                case "grasp": hero.Act("Grasp"); break;
                case "loose": hero.Armed = true; hero.Act("Loosen"); hud.Show(true); sfx.Play("swing_big", .7f, .8f); voids.Ring(brush, 1.4f, clock); rig.Kick(.4f); break;
                case "drop": sfx.Play("charge", 1, .7f); fx.Splash(brush + Vector3.down * .4f, Vector3.zero, Pigment.K, 6, .35f); strokes.Blot(brush, Look.Ink, 1.1f); break;
                case "wash": voids.Wash(brush); sfx.Play("white", .8f, .8f); rig.Kick(1.2f); rig.Shake(.25f); Rumble(.3f, .5f, .5f); break;
                case "ways": hero.Act(null); break;
                case "save": Remember(); break;
                case "scatter": scene.Scatter(); break;
                case "face": drunk = 0; break;
                case "target": sfx.Play("cue", .7f); Point(); break;
                case "call": hero.Act(p == Pigment.B ? "Dip" : "Offer"); Koto("wake"); if (p == Pigment.B) { sfx.Play("water", .6f); fx.Splash(story.Source, Vector3.up, p, 26, .8f); voids.Ring(story.Source, 1.2f, clock); } else fx.Petals(story.Source, p == Pigment.R ? 2.6f : .8f, p, p == Pigment.R ? 60 : 24); break;
                case "ribbon":      // three streams, each from another spot of the same water, swarm or crown
                    var spot = story.Source + Hero.Dir(rng.Range(0f, 360f)) * (p == Pigment.R ? 1.7f : .7f) + (p == Pigment.R ? Vector3.up * rng.Range(-.6f, 1.2f) : default); ink.Pour(spot, at + Vector3.up * .9f, clock, p, 2.7f); ink.Fly(spot, 6, clock + .5f, p, .045f, 2.1f, 1.1f, .6f, p == Pigment.R ? 1.4f : .5f); sfx.Play(p == Pigment.B ? "swing_blue" : p == Pigment.Y ? "swing_yellow" : "swing_red", .3f, .66f); Koto("stream", 1, word[2][0] - '0'); if (p == Pigment.B) { fx.Splash(spot, Vector3.up, p, 16, .7f); sfx.Play("water", .5f, .8f); } else fx.Petals(spot, 1, p, 26); break;
                case "drink": drunk++; strokes.Blot(at + Hero.Dir(drunk * 137) * .25f * drunk, Look.Of(p), .7f + .28f * drunk, .5f); hero.Flash(.10f + .03f * drunk); rig.Kick(.12f + .05f * drunk); sfx.Play("charge", .30f + .06f * drunk, .7f + .07f * drunk); Rumble(.05f * drunk, .08f * drunk, .12f); break;
                case "got": voids.Take(p); hero.Act("Offer"); hero.Flash(.5f); Koto("colour"); rig.Kick(1.1f); rig.Shake(.2f); Rumble(.4f, .6f, .4f); fx.Petals(at, 2, p, 70); strokes.Blot(at, Look.Of(p), 5, .8f); log.Do(p == Pigment.B ? "river" : p == Pigment.Y ? "lanterns" : "grove", p, at, 10); Dress(); break;
                case "end": hero.Act(null); break;
                case "current": strokes.Current(story["deckA"], story["deckB"], clock); sfx.Play("water"); sfx.Play("blast", .5f); rig.Kick(.6f); break;
                case "lit": var lamp = story["lantern" + n] + Vector3.up * 1.4f; Koto("stream", .8f, Lit() - 1); fx.Petals(lamp, .3f, Pigment.Y, 14); signs.Puff(lamp, Look.Of(Pigment.Y), 1.8f, clock); break;
                case "dark": sfx.Play("dodge", .6f, .6f); break;
                case "nick": sfx.Play("body", 1, .7f); fx.Splash(story["root" + n] + Vector3.up * .6f, Vector3.up, Pigment.K, 12, .9f); break;
                case "cut": var root = story["root" + n]; sfx.Play("blast"); sfx.Play("splat"); rig.Shake(.5f); rig.Kick(1); Stop(90, .2f); fx.Splash(root + Vector3.up * .7f, Vector3.up, Pigment.K, 50, 1.6f); fx.Splash(root + Vector3.up * .5f, Vector3.up, Pigment.R, 26, 1.3f); strokes.Blot(root, Look.Of(Pigment.R), 3.2f); fx.Petals(root, 2, Pigment.R, 40); break;
                case "did": voids.Wave(p, at); hero.Flash(.6f); rig.Kick(.8f); Koto("restored"); fx.Petals(at, 2.5f, p, 50); foreach (var g in story.Gates) if (Prologue.Leads(g.When) == p) for (int k = -1; k < 2; k++) fx.Petals(g.Pos + Hero.Dir(g.Way + 90) * 3 * k + Vector3.up, 2, p, 40); flock.Butterflies(at + Vector3.up, p, 8, clock); break;
                case "breathe": voids.Free(); deer.Reset(); tabi.Force = TabiForm.Fox; tabi.Post = brush + new Vector3(1.7f, 0, -6.4f); if (Store.Profile.intro < 8) { Store.Profile.intro = 8; Remember(); } break;
                case "rub": for (int k = 0; k < 7; k++) strokes.Foul(story["deer"] + Hero.Dir(k * 51) * rng.Range(.6f, 2.4f), rng.Range(2f, 3.4f), 1, .3f); sfx.Play("splat", .4f, .7f); break;
                case "outline": tabi.Post = story["deer"] + new Vector3(2.2f, 0, -5.6f); sfx.Play("splat", .5f, .6f); break;
                case "crane": tabi.Post = null; tabi.Force = TabiForm.Crane; sfx.Play("reel", .4f, .7f); break;
                case "swell": sfx.Play("roll", at: Sfx.In(80 / 60f - Blow)); sfx.Play("white", .7f, .6f);      // its last blow falls when the deer sheds the black
                    rig.Shake(.5f); fx.Splash(story["deer"] + Vector3.up, Vector3.zero, Pigment.K, 80, 1.6f); Rumble(.7f, .3f, .8f); break;
                case "shed": sfx.Play("slam"); rig.Shake(.8f); rig.Kick(1.3f); tabi.Force = null; strokes.Foul(story["deer"], 11, 1, .9f); goo.Tear(story["deer"] + Vector3.up * 1.6f, Vector3.zero, 26, 1.1f); sfx.Play("goo"); for (int k = 0; k < 6; k++) fx.Splash(story["deer"] + Hero.Dir(k * 60) * 3 + Vector3.up, Hero.Dir(k * 60), Pigment.K, 20, 1.4f); hud.Banner("name.deer", Look.Ink, true); break;
                case "mend": ink.Fly(tabi.Position, 10, clock, Pigment.W); gifts.Enqueue((clock + InkView.Time, 1)); break;
                case "blots": sfx.Play("goo"); sfx.Play("splat"); rig.Shake(.4f); strokes.Foul(story.Deer.Pos, 9, 1, .9f); for (int k = 0; k < 6; k++) fx.Splash(story.Deer.Pos + Hero.Dir(k * 60 + 30) * 3.5f, Vector3.up, Pigment.K, 24, 1.3f); break;
                case "kneel": hero.Act("Touch"); tabi.Force = TabiForm.Fox; tabi.Post = at - h.Forward * 1.4f + Vector3.Cross(Vector3.up, h.Forward) * .9f; break;
                case "hand": sfx.Play("heal"); Koto("restored"); hero.Flash(.25f); for (int k = 0; k < 6; k++) { var tone = (Pigment)(k + 1); fx.Petals(story.Calf + Hero.Dir(k * 60) * 1.4f + Vector3.up * 2, 2, tone, 26); flock.Butterflies(story.Calf + Hero.Dir(k * 60 + 30) * 2 + Vector3.up * 2.4f, tone, 2, clock); var q = new Rng((uint)k + 3); for (int m = 0; m < 14; m++) flora.Grow(blooms[k], (at + story.Calf) * .5f + Hero.Dir(q.Range(0f, 360f)) * q.Range(2.4f, 9f), clock + q.Range(0f, 1.2f), ref q); } break;      // the meadow blossoms around the two
            }
        }

        /// <summary>Runs the scene to its end and shows at once what it changed.</summary>
        void SkipScene()
        {
            int got = story.Got; story.Skip(battle); hero.Act(null); caption.Clear(); if (story.Armed && !hero.Armed) { hero.Armed = true; voids.Wash(story["brush"]); } foreach (var p in Pigments.Primaries) if ((story.Got & ~got & Prologue.Bit(p)) != 0) voids.Take(p); if (story.Beat >= Beat.Deer) voids.Free(); if (story.Beat == Beat.Follow) { tabi.Gaze = null; tabi.Appear(TabiForm.Fox, story.Guide, 0); }
            tabi.Post = null; tabi.Force = null; tabi.Care = tabi.Size1 = 1; Dress(); Remember(); from = battle.Hero.Pos; if (story.Beat == Beat.Done && !ending) Below(); else rig.Cut(battle.Hero.Pos + Vector3.up * 1.25f, story.Beat == Beat.Paths && story.Task == Pigment.None ? 0 : battle.Hero.Yaw, 16, 7.2f);
        }

        /// <summary>The player has seen enough of the prologue, or knows it already.</summary>
        void Leave() { var p = Store.Profile; p.intro = Done; p.introLeaf = 0; p.tier = 3; Store.SaveProfile(); Onto(true); }

        int Lit() { int n = 0; foreach (int l in story.Light) if (l > 0) n++; return Mathf.Clamp(n, 1, 3); }
        void Remember() { if (again) return; var p = Store.Profile; p.intro = Mathf.Max(p.intro, 1); p.introGot = story.Got; p.introDid = story.Did; Store.SaveProfile(); }

        /// <summary>The prologue is over: the first painting, and then the game.</summary>
        void Awake2()
        {
            ending = true; log.Stats["won"] = log.Stats["prologue"] = 1; var p = Store.Profile; bool first = p.intro < Done; p.intro = Done; p.introLeaf = 0; p.tier = 3; if (first) p.ink = Mathf.Max(p.ink, Gift); foreach (var l in Taught) if (!p.known.Contains(l)) p.known.Add(l); Store.SaveProfile(); painting.Again = false; Bank(); Show(() => { caption.Clear(); void On() { Title(); Journey(true); } veil.Through(() => { if (first) Wheel(() => veil.Through(On)); else On(); }); }); painting.Hang();
        }
        const int Done = 9; const float Gift = 200;      // enough ink for the first colour on the wheel, so that spending is learned right away
        public static readonly string[] Taught = { "move", "strokes", "surf", "mix", "dodge", "black", "white", "third", "ink" };      // lessons that need no card after the prologue

        /// <summary>Everything of the prologue that moves between two steps of the rules.</summary>
        void DrawDream(Vector3 pos, float real, float dt, bool still)
        {
            hero.Mirror = voids.Glass; tabi.Mirror = voids.Glass; tabi.Spray = story == null || story.Has(Pigment.B) ? Pigment.B : Pigment.W; voids.Draw(dt); birth.Draw(story is { Beat: Beat.Dark } && !(born && story.T < Prologue.Born) ? story.T / 60f : -1, battle.Hero.Pos); valley.Dim(voids.Blind); if (Playing && story == null && blank == null) caption.Call((teacher?.Tip ?? trial?.Tip) is { Length: > 0 } tip ? tip : battle.Barred > (Store.Profile.known.Contains("river") ? 200 : 40) ? "tip.river" : "", controls, still ? 0 : real); if (caption.Letters && clock > lipT) { lipT = clock + .085f; sfx.Play("tabi_warn", .10f, rng.Range(1.25f, 1.6f), .05f); } if (blank != null) DrawPage(real); if (story == null) return; voids.Lamp(story["tree"], story.Beat == Beat.Dark ? .9f * Dawning * (story.Scene == "tree" ? Mathf.SmoothStep(1, 0, (story.SceneT - Prologue.Runs + 40) / 70f) : 1) : 0); hud.Show(story.Armed && !story.Busy && story.Beat < Beat.Hand); if (story.Scene == "deer" && story.SceneT is > 150 and < 530) Shader.SetGlobalVector("_BloomHero", (Vector4)(story["deer"] + Vector3.up * .7f) + new Vector4(0, 0, 0, 1)); bool dark = voids.Dark;
            if (!painting.Open && Playing) { if (caption.Say(story.Lines, story.Busy, dark, controls, real, bot != null)) story.Heard(); } caption.Hint(!Playing || painting.Open || story.Busy ? "" : story.Hint, story.Hint is "yellow" or "hold" ? story.Count : "", dark, controls, real);
            scene.Draw(story, hero, voids, pos, Cam, clock, dt); Post();
            Herd(dt);
        }
        /// <summary>The far light goes on when she is complete.</summary>
        float Dawning => Mathf.SmoothStep(0, 1, (story.T - Prologue.Born + 20) / 90f);
        float lipT, hand = -90; int drunk;

        /// <summary>From which side two people can be seen: the one with fewer trees and lanterns before the lens.</summary>
        float Open(Vector3 a, Vector3 b, float turn = 90, float far = 6)
        {
            var mid = (a + b) * .5f; var flat = b - a; flat.y = 0; float way = Hero.YawOf(flat); var hidden = new float[2]; static Vector2 On(Vector3 v) => new(v.x, v.z);
            for (int k = 0; k < 2; k++) { var eye = On(mid - Hero.Dir(way + (k == 0 ? -turn : turn)) * far); foreach (var q in plan.Props) { float r = q.id is "Bamboo" or "Lantern" or "Susuki" ? .3f : q.r <= 0 ? 0 : q.id == "Cedar" ? q.r + 1 : q.r; if (r > 0 && Mathf.Min(Plan.Segment(new Vector2(q.x, q.z), eye, On(a), out _), Plan.Segment(new Vector2(q.x, q.z), eye, On(b), out _)) < r + .3f) hidden[k] += r; } }
            return hidden[0] <= hidden[1] ? -90 : 90;
        }

        /// <summary>Where the crane comes down to become a fox: beside the tree it was, on the way they will take.</summary>
        Vector3 Perch => story["tree"] + (story.On(0, 3) - story["tree"]).normalized * .5f;

        /// <summary>Where Tabi is and what he is, while the story leads him.</summary>
        void Post()
        {
            switch (story.Beat)
            {
                case Beat.Dark: if (story.Scene == "tree" && story.SceneT >= Prologue.Folds) { bool fox = story.SceneT >= Prologue.Foxes; tabi.Force = fox ? TabiForm.Fox : TabiForm.Crane; tabi.Size1 = Mathf.MoveTowards(tabi.Size1, 1.15f, .01f); tabi.Post = story.SceneT < Prologue.Folds + 50 ? story["tree"] : !fox ? story["tree"] + Vector3.up * (.72f + .05f * Mathf.Sin(clock * 2.1f)) : story.SceneT < Prologue.Runs ? Perch : story.On(0, 7); } else { tabi.Force = TabiForm.Tree; tabi.Size1 = Mathf.Lerp(tabi.Size1, Mathf.Lerp(1.5f, 2.7f, ((story["tree"] - battle.Hero.Pos).magnitude - 4) / 20) * Mathf.Max(.01f, story.Busy ? 1 : Dawning), .1f); } break;
                case Beat.Hand: tabi.Force = TabiForm.Fox; break;
                case Beat.Follow: tabi.Size1 = Mathf.MoveTowards(tabi.Size1, 1.15f, .02f); tabi.Care = 1; tabi.Force = TabiForm.Fox; tabi.Post = story.Guide; break;      // runs ahead and waits for her
                case Beat.Brush: tabi.Size1 = Mathf.MoveTowards(tabi.Size1, 1, .01f); tabi.Force = TabiForm.Fox; tabi.Post = story["brush"] + new Vector3(2.6f, 0, -4.6f); break;
                case Beat.Paths when story.Scene is "yellow": tabi.Force = TabiForm.Butterfly; tabi.Post = hero.Tip + Vector3.up * .1f; break;
                case Beat.Paths:
                    if (!story.Busy && Lead() is { } ahead) { tabi.Force = TabiForm.Fox; tabi.Post = ahead; break; }
                    float Off(string mark) { var d = story[mark] - battle.Hero.Pos; d.y = 0; return d.magnitude; } bool river = !story.Knows(Pigment.B) && Off("ripple") < 20, fire = !story.Knows(Pigment.Y) && Off("fire") < 16;
                    if (river) { tabi.Force = TabiForm.Koi; tabi.Post = battle.Hero.Mode == HeroMode.Surf ? null : story["ripple"]; } else if (story.Task != Pigment.None) { bool wings = story.Task == Pigment.Y; var goal = story.Aim(battle.Hero.Pos); var back = battle.Hero.Pos - goal; back.y = 0; tabi.Force = wings ? TabiForm.Butterfly : TabiForm.Fox; tabi.Post = goal + (wings ? Vector3.up * 2.3f : back.normalized * 2.6f + Vector3.Cross(Vector3.up, back.normalized) * 1.4f); }
                    else if (fire) { tabi.Force = TabiForm.Butterfly; tabi.Post = battle.Hero.Pos + Quaternion.Euler(0, rig.Yaw, 0) * new Vector3(1.1f, 1.9f, .4f); } else { tabi.Force = null; tabi.Post = null; } break;
            }
        }

        /// <summary>On a path the fox runs ahead: out to a pigment that is still missing, or home on the way that has just opened.</summary>
        Vector3? Lead()
        {
            var at = battle.Hero.Pos; foreach (var p in Pigments.Primaries) { int r = Prologue.Road(p); if (!story.Has(p)) { float far = story.Along(r, at, out float off); if (off < 5 && far > 8 && far < story.Length(r) - 24) return story.On(r, far + 7); } else if (story.Knows(p)) { float far = story.Along(r + 1, at, out float off); if (off < 14 && far < story.Length(r + 1) - 8) return story.On(r + 1, far + 7); } } return null;
        }

        void Herd(float dt)
        {
            if (story.Beat < Beat.Deer || story.Beat > Beat.Done) return; var home = story["deer"]; int t = story.SceneT;
            if (story.Beat == Beat.Deer) { bool sees = t > 330; float big = Mathf.Clamp01((t - 560) / 80f); var p = new DeerPose { Head = sees ? .1f : 1, Scrape = sees ? 0 : 1, Shake = t > 530 ? .8f : 0 }; deer.Young(home, 205, p, clock, dt, big < .35f); deer.Shell(home, Mathf.LerpAngle(205, 180, big), big, new DeerPose { Rear = big > .3f && big < 1 ? 1 : 0, Shake = 1 - big }, clock, dt); return; }
            if (story.Beat == Beat.Fight) { deer.Fight(story.Deer, clock, dt); return; }
            var to = battle.Hero.Pos - story.Calf; to.y = 0; bool walks = story.Scene == "hand" && t is > 60 and < 100 && to.magnitude > Prologue.Reach + .05f, kneels = story.Scene != "hand" || t >= 100; deer.Stag(story.Calf, Hero.YawOf(to), new DeerPose { Speed = walks ? 2.3f : 0, Head = kneels ? .62f : walks ? .06f : -.12f, Kneel = kneels ? 1 : 0, Rear = story.Scene == "hand" && t < 60 ? .55f * Mathf.Sin(t / 60f * Mathf.PI) : 0 }, 1, clock, dt); deer.Shell(default, 0, 0, default, clock, 0);
        }

        static readonly Pigment[] blooms = { Pigment.R, Pigment.O, Pigment.V, Pigment.M, Pigment.P, Pigment.W };      // those that flower; the others would grow bamboo and waves
        /// <summary>Composed shots of the prologue. False when the player holds the camera.</summary>
        bool Shoot(Vector3 pos, float dt)
        {
            float Way(Vector3 a, Vector3 b) { b -= a; b.y = 0; return Hero.YawOf(b); } int t = story.SceneT; float s = t / 60f; var h = battle.Hero;
            if (story.Beat == Beat.Dark && story.T < Prologue.Born - 10) { rig.Cinema(pos + new Vector3(.52f, .98f, 0), 0, 3, Mathf.Lerp(3.1f, 2.8f, story.T / (float)Prologue.Born), 2, dt); return true; }      // the painter steps closer
            if (story.Beat == Beat.Dark && !story.Busy) { float yaw = Way(pos, story["tree"]), far = (story["tree"] - pos).magnitude; var side = Hero.Dir(yaw + 90); rig.Cinema(pos + side * Mathf.Lerp(.55f, 1.05f, far / 14) + Vector3.up * Mathf.Lerp(1.3f, 1.12f, far / 14), yaw, 4, Mathf.Lerp(4.4f, 3.4f, far / 22), 1.5f, dt); return true; }
            if (story.Beat == Beat.Done) { rig.Cinema(Vector3.Lerp(pos, story.Calf, .5f) + Vector3.up * 1.8f, rig.Yaw, 10, 14, .5f, dt); return true; }
            switch (story.Scene)
            {
                case "tree": if (t >= Prologue.Folds + 20 && t < Prologue.Runs + 6) { var fold = story["tree"]; rig.Cinema(Vector3.Lerp(pos, fold, .62f) + Vector3.up * 1.2f, Way(pos, fold) - 78, 2, 3.1f, 1.5f, dt); } else if (t < Prologue.Runs) { var tree = story["tree"]; rig.Cinema(Vector3.Lerp(pos, tree, .5f) + Vector3.up * 1.18f, Way(pos, tree) - 90, 2.5f, t < 200 ? 4.5f : 3.5f, 1.5f, dt); } else rig.Cinema(pos + Vector3.up * 1.5f, Way(pos, story.Guide + Vector3.forward * 4), 8, 6.8f, 1.6f, dt); return true;
                case "take": var pool = story["brush"]; if (t < 3) hand = Open(pos, pool); if (t < 60) rig.Cinema(Vector3.Lerp(pos, pool, .5f) + Vector3.up * 1.25f, Way(pos, pool) + hand * .7f, 5, 3.2f + (pool - pos).magnitude * .9f, 2.4f, dt); else if (t < 157) rig.Cinema(pool + Vector3.up * 1.25f, 38 + s * 5, 5, 4.6f, 1.8f, dt); else if (t < 209) rig.Cinema(pos + Vector3.up * 1.35f, 150, 1, 3.9f, 3.2f, dt); else if (t < 227) rig.Cinema(pool + Vector3.up * .5f, 158, 7, 3, 5, dt); else if (t < 345) rig.Cinema(pool + Vector3.up * 2.2f, 0, 17, 12, 1.1f, dt); else rig.Cinema(pool + new Vector3(0, 0, 12), 0, t < 435 ? 52 : 22, t < 435 ? 43 : 14, 1.2f, dt); return true;
                case "blue": case "yellow": case "red":      // both in the picture before anything happens; then the camera follows the ink to her
                    var from = story.Source; from.y = 0; bool tall = story.Scene == "red"; float apart = (from - pos).magnitude, wide = tall ? 9.5f : 2.4f + apart * .95f; if (t < 4) hand = Open(pos, from, tall ? 50 : 104, wide); float u = Mathf.SmoothStep(0, 1, (t - Prologue.Flows) / (float)(Prologue.Filled - Prologue.Flows)), aside = Way(pos, from) + hand * (tall ? Mathf.Lerp(.55f, 1.1f, u) : Mathf.Lerp(1.16f, 1.5f, u));
                    if (t < Prologue.Filled) rig.Cinema(Vector3.Lerp(pos, from, Mathf.Lerp(.5f, .14f, u)) + Vector3.up * Mathf.Lerp(tall ? 2.5f : 1.1f, 1.2f, u), aside, Mathf.Lerp(tall ? 1 : 7, 5, u), Mathf.Lerp(wide, 4.4f, u), 2.3f, dt); else if (t < Prologue.Turns) rig.Cinema(pos + Vector3.up * 1.5f, aside, 15, 11, 1.7f, dt); else rig.Cinema(pos + Vector3.up * 1.7f, Way(pos, story.Aim(pos)), 12, 7.6f, 2.4f, dt); return true;
                case "deer": var d = story["deer"]; if (t < 150) rig.Cinema(pos + Vector3.up * 1.4f, Way(pos, d), 8, 6, 1.4f, dt); else if (t < 330) rig.Cinema(d + new Vector3(0, .75f, 0), 50 + s * 4, 7, 4.4f, 1.1f, dt); else if (t < 400) rig.Cinema(deer.Nose + Vector3.down * .1f, 62 + s * 3, 4, 2.9f, 1.8f, dt); else if (t < 530) rig.Cinema(Vector3.Lerp(pos, d, .55f) + Vector3.up * 1.2f, Way(pos, d) - 72, 5, Mathf.Max(5, (d - pos).magnitude * .95f), 1.1f, dt); else rig.Cinema(Vector3.Lerp(pos, d, .6f) + Vector3.up * 1.7f, Way(pos, d) - 14, 3, 11, 1.8f, dt); return true;
                case "hand":      // it comes to her, they kneel, and the picture opens around the two
                    if (t < 3) hand = Open(pos, story.Calf, 90, 11); flora.Bow(Vector3.Lerp(pos, story.Calf, .5f), 7.5f, .34f, dt); var mid = Vector3.Lerp(pos, story.Calf, .5f); float gap = (story.Calf - pos).magnitude, view = Way(pos, story.Calf) + hand;
                    if (t < 100) rig.Cinema(mid + Vector3.up * 2.3f, view, 3, Mathf.Clamp(gap * 1.1f + 5, 10, 14), 1.4f, dt); else if (t < 330) rig.Cinema(mid + Vector3.up * 1.5f, view + (t - 100) * .03f, 4, 7.4f, .9f, dt); else rig.Cinema(mid + Vector3.up * 1.8f, view + 7, 8, 11.5f, .5f, dt); return true;
            }
            return false;
        }

        /// <summary>The song of the prologue: silence until she touches the branch, then one more voice with everything that comes back.</summary>
        void Sing()
        {
            string part = story.Beat switch { Beat.Dark => story.Scene == "tree" && story.SceneT > 249 ? "koto" : "", Beat.Follow => "run", Beat.Brush => story.Scene == "take" && story.SceneT > 220 ? "brush" : "run", Beat.Paths => story.Got == 7 ? "all" : story.Got == 0 ? "brush" : story.Colours, Beat.Deer => story.SceneT > 610 ? "shadows" : "deer", Beat.Fight => story.Deer.Covered ? "white" : "shadows", Beat.Hand => "hand", _ => "title" };
            score.Play(part == "" ? "" : plan.Def.music, part, story.Beat is Beat.Fight or Beat.Hand);
        }
    }
}
