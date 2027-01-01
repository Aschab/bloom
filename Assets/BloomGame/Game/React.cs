using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Sound, light, shake and ink for everything the rules report.</summary>
    public sealed partial class Game
    {
        int touches, popN, fords; float popT = -9, pluckT = -9, focusT, focus, impact;

        readonly System.Collections.Generic.Queue<(float at, float hp)> gifts = new();
        /// <summary>The drops of a white kill reach the girl.</summary>
        void Receive() { bool any = false; while (gifts.Count > 0 && gifts.Peek().at <= clock) { gifts.Dequeue(); any = true; } if (!any) return; hud.Mend(); hero.Flash(.4f); sfx.Play("heal", .8f, 1, .09f); }

        FinaleDef Way => battle.Data.Finale(battle.Offers[battle.Chosen].Way);

        void React(in SimEvent e)
        {
            var h = battle.Hero; float pan = Mathf.Clamp(Vector3.Dot(e.Pos - h.Pos, Cam.transform.right) / 14, -.7f, .7f), far = 1 / (1 + (e.Pos - h.Pos).magnitude * .09f); if (sfx.Diary != null) sfx.Why = System.FormattableString.Invariant($"{e.Kind}/{e.Foe}/{e.Count}/{e.Size:0.#}/{e.Pigment}");
            switch (e.Kind)
            {
                case EventKind.StrikeStart: strikeStop = 0; sfx.Play("swish"); if (h.Finisher || e.Pigment is Pigment.W or Pigment.K) sfx.Say("voice_attack", 1, .5f); else if (rng.Value < .3f) sfx.Say("voice_attack", .7f, 1.2f); hud.OrbPop(h.Base); sfx.Play(e.Pigment is Pigment.W or Pigment.K ? "swing_big" : h.Base == Pigment.R ? "swing_red" : h.Base == Pigment.Y ? "swing_yellow" : "swing_blue", 1, h.Base == Pigment.R ? .92f : 1); break;
                case EventKind.StrikeActive:
                    strokes.Strike(e, clock); if (e.Pigment == Pigment.None) break; fx.Petals(e.Pos + e.Dir * (e.Size * .5f), e.Size * .55f, e.Pigment == Pigment.K ? Pigment.K : e.Pigment, e.Pigment == Pigment.W ? 60 : 9);
                    if (h.Base == Pigment.B || e.Pigment is Pigment.B or Pigment.T or Pigment.I) sfx.Play("water", .8f); if (e.Pigment == Pigment.W) { sfx.Play("white"); rig.Kick(1); rig.Shake(.35f); } if (h.Finisher || e.Strike.id is "AirR" or "WR") rig.Shake(e.Strike.shake); if (e.Strike.id is "AirR" or "RestR") sfx.Play("slam"); break;
                case EventKind.StrikeHit:
                    bool big = e.Strike.stop >= 65; if (strikeStop < 3) { Stop(e.Strike.stop * (strikeStop == 0 ? .6f : .2f)); strikeStop++; }
                    sfx.Play(big ? "hit_big" : "hit", .75f + Mathf.Min(e.Count, 10) * .03f, 1, .055f); sfx.Play("splat", .5f, 1, .07f); rig.Shake(e.Strike.shake * (big ? .9f : .5f)); if (big) rig.Kick(.6f);
                    Rumble(big ? .8f : .3f, big ? .7f : .35f, big ? .18f : .08f); fx.Splash(e.Pos, e.Dir, e.Pigment, Mathf.Min(6 + e.Count * 3, 42), big ? 1.25f : .9f); break;
                case EventKind.Touch: if (e.Count >= 0 && battle.Data.Enemies[e.Count].Foul > 0) { goo.Tear(e.Pos + Vector3.up * (.9f * e.Size), e.Dir, 4, .9f); sfx.Play("goo", .4f * far, 1.15f, .09f, pan); } if (touches++ < 14) { signs.Splat(e.Pos + new Vector3(rng.Range(-.3f, .3f), 1.05f * e.Size + rng.Range(-.3f, .4f), rng.Range(-.3f, .3f)), Look.Of(e.Pigment), rng.Range(.75f, 1.25f) * Mathf.Sqrt(e.Size), clock); fx.Splash(e.Pos, e.Dir, e.Pigment, 2, .9f); } break;
                case EventKind.Kill: strokes.Blot(e.Pos + e.Dir * rng.Range(.4f, 1.8f), Color.Lerp(Look.Of(e.Pigment), Look.Ink, rng.Value < .35f ? .75f : .1f), rng.Range(.45f, 1)); if (battle.Data.Enemies[e.Count].Cost > 1) { strokes.Cleanse(e.Pos, 8); goo.Tear(e.Pos + Vector3.up * 1.4f, e.Dir, 18, 1.1f); sfx.Play("goo"); sfx.Play("slam"); rig.Shake(.5f); Stop(90); } break;
                case EventKind.Bloom:      // a beaten soldier becomes ink of the colour that beat it, and the ink flies to Sumi
                    var mid = e.Pos + Vector3.up * (.95f * e.Size); var floor = new Vector3(e.Pos.x, 0, e.Pos.z); flock.Release(mid, e.Dir, e.Pigment, e.Size, clock); if (e.Pigment is not (Pigment.None or Pigment.W)) ink.Fly(mid, e.Size > 1.4f ? 6 : 1, clock, e.Pigment, e.Size > 1.4f ? .10f : .07f); signs.Puff(mid, Look.Of(e.Pigment), 1.15f * e.Size, clock); signs.Splat(mid, Look.Of(e.Pigment), 1.5f * e.Size, clock, .34f); fx.Splash(e.Pos + Vector3.up * (.3f * e.Size), Vector3.zero, e.Pigment, e.Size > 1.4f ? 40 : 5, .8f * e.Size); fx.Petals(mid, .3f, e.Pigment, e.Size > 1.4f ? 40 : 3);
                    strokes.Blot(floor, Look.Of(e.Pigment), rng.Range(.7f, 1.5f) * e.Size); if (rng.Value < .3f) flora.Grow(e.Pigment, floor, clock + .1f, ref rng); Pop(far, pan);
                    if (e.Size > 1.4f) { sfx.Play("blast"); rig.Shake(.3f); } break;
                case EventKind.BodyHit: sfx.Play("body", .6f * far, 1, .07f, pan); fx.Splash(e.Pos, Vector3.zero, e.Pigment, 3, .6f); break;
                case EventKind.GuardBlock: sfx.Play("block", .8f * far, 1, .07f, pan); break;
                case EventKind.Blast: strokes.Burst(e, clock); fx.Petals(e.Pos, 2.5f, e.Pigment, 14); fx.Splash(e.Pos, e.Dir, e.Pigment, 18, 1.1f); sfx.Play("blast", .8f, 1, .08f); rig.Shake(.22f); break;
                case EventKind.HeroHurt: hud.Hurt(Mathf.DeltaAngle(rig.Yaw, Hero.YawOf(-e.Dir))); hero.Flash(1); sfx.Play("hurt"); sfx.Say(e.Size >= 90 ? "voice_hurt" : "voice_hit", 1, .2f, true); rig.Shake(e.Size > 90 ? .8f : .4f); Stop(e.Size > 90 ? 90 : 40); Rumble(.9f, .4f, .2f); fx.Splash(e.Pos, e.Dir, Pigment.R, 10, .8f); wounds++; break;
                case EventKind.HeroDead: slowT = .6f; hud.Banner("banner.fallen", Look.Ink); sfx.Play("fallen"); if (chapter != null) hud.Line("story.loss"); break;
                case EventKind.HeroRevive: hud.Banner("banner.again", Look.Of(Pigment.R)); hero.Flash(1); fx.Petals(e.Pos, 2, Pigment.R, 50); break;
                case EventKind.Splash when e.Count == 1: sfx.Play("water", .6f * far, 1.15f, .07f, pan); fx.Splash(e.Pos + Vector3.up * .2f, Vector3.up, Pigment.B, 14, 1); break;
                case EventKind.Splash: sfx.Play("water", .9f, .8f); fx.Splash(e.Pos + e.Dir, Vector3.up, story != null && !story.Has(Pigment.B) ? Pigment.K : Pigment.B, 26, .9f); hero.Flash(.3f); Rumble(.35f, .2f, .15f); break;
                case EventKind.Crossed: if (story == null && ++fords == 2 && !Store.Profile.known.Contains("river")) { Store.Profile.known.Add("river"); Store.SaveProfile(); } break;
                case EventKind.Dodge: sfx.Play("dodge", .8f); fx.Splash(e.Pos, -e.Dir, e.Pigment, 6, .5f); break;
                case EventKind.Cue: float high = battle.Boss is { Dead: false } bo && (e.Pos - bo.Pos).sqrMagnitude < 1 ? 3.1f : 1.9f; signs.Glint(e.Pos + (h.Pos - e.Pos).normalized * .5f + Vector3.up * high, high * .55f, clock); sfx.Play("cue", .8f, (Ask)e.Count switch { Ask.Dodge => .62f, Ask.Leap => 1.5f, Ask.Leave => .42f, _ => 1 }, .04f, pan); break;
                case EventKind.PerfectDodge when e.Count == 1: sfx.Play("perfect", .6f, 1.25f); slowT = Mathf.Max(slowT, .16f); hero.Trace(Look.Of(Pigment.W), clock, .35f, e.Pos); signs.Puff(e.Pos + Vector3.up, Look.Ink, 2.2f, clock, .3f); Rumble(.2f, .5f, .08f); break;      // too heavy to be answered
                case EventKind.PerfectDodge:      // the blow cuts only the ink she leaves behind; the world loses its colour and waits
                    slowT = focusT = .55f; hud.Banner("banner.perfect", Look.Ink); sfx.Play("perfect"); rig.Kick(.9f); Rumble(.2f, .9f, .15f); hero.Trace(Look.Of(Pigment.K), clock, .60f, e.Pos); strokes.Blot(e.Pos, Look.Of(Pigment.K), 1.8f, .7f); var chest = e.Pos + Vector3.up * 1.05f; var slant = Vector3.Cross(e.Dir, Vector3.up) + Vector3.up * .55f; signs.Cut(chest - slant * 1.7f, chest + slant * 1.7f, .10f, Look.Of(Pigment.W), clock, .22f); signs.Splat(chest, Look.Of(Pigment.K), 2.1f, clock, .4f); signs.Puff(chest, Look.Of(Pigment.K), 2.6f, clock, .5f); flock.Butterflies(chest, Pigment.K, 7, clock + .05f); break;
                case EventKind.Stumble: sfx.Play("body", .7f, .7f, .05f); fx.Splash(e.Pos, e.Dir, Pigment.K, 12, .8f); signs.Puff(e.Pos + Vector3.up * .5f, Look.Ink, 1.3f, clock, .25f); rig.Shake(.08f); Rumble(.3f, 0, .08f); break;
                case EventKind.Cleared: sfx.Play("poised", .8f, 1.4f); fx.Splash(e.Pos * 1, Vector3.up, e.Pigment, 10, 1); signs.Puff(new Vector3(e.Pos.x, .3f, e.Pos.z), Look.Of(Pigment.W), 2.2f, clock, .3f); Rumble(.1f, .5f, .08f); break;
                case EventKind.Spite: Resentment(e, pan); break;
                case EventKind.Counter: slowT = 0; slow = 1; focusT = .30f; hero.Trace(Look.Of(Pigment.K), clock, .35f); sfx.Play("counter"); rig.Kick(.7f); Rumble(.3f, .6f, .1f); if (e.Size > 1) for (int n = -2; n <= 2; n++) { var a = e.Pos + Vector3.Cross(Vector3.up, e.Dir) * (n * .45f) + Vector3.up * (1 + .35f * (n % 2)); signs.Cut(a - e.Dir * .5f, a + e.Dir * (e.Size + 1.5f), .09f, Look.Of(Pigment.K), clock, .26f); } break;
                case EventKind.CounterHit:
                    if (Store.Settings.flashes) impact = .055f; slowT = .20f; focusT = .28f; Stop(150, .28f); rig.Shake(.85f); rig.Kick(1.7f); Rumble(1, 1, .28f); hud.Banner("banner.counter", Look.Of(Pigment.R)); sfx.Play("counter_hit"); sfx.Play("slam", .8f); sfx.Play("birds", .8f); var hub = e.Pos + Vector3.up * 1.1f; var across = Vector3.Cross(e.Dir, Vector3.up) + Vector3.up * .35f;
                    signs.Cut(hub - across * 6, hub + across * 6, .17f, Look.Of(Pigment.K), clock, .34f); signs.Splat(hub, Look.Of(Pigment.K), 3.6f, clock, .42f); signs.Splat(hub, Look.Of(h.Base), 2.5f, clock + .05f, .38f); signs.Puff(hub, Look.Of(Pigment.K), 5.5f, clock, .45f); fx.Splash(e.Pos, e.Dir, Pigment.K, 46, 1.9f); strokes.Blot(e.Pos, Look.Of(Pigment.K), 2.8f); flock.Birds(hub, Pigment.K, 5, clock); flock.Butterflies(hub, h.Base, 6, clock); break;
                case EventKind.Reel: sfx.Play("reel"); rig.Shake(.4f); signs.Splat(e.Pos + Vector3.up * 2.4f, Look.Of(e.Pigment), 3, clock, .45f); fx.Splash(e.Pos + Vector3.up, Vector3.zero, Pigment.K, 40, 1.8f); break;
                case EventKind.Great: slowT = Mathf.Max(slowT, .22f); hud.Shout(Loc.Get("banner.great").Replace("{count}", e.Count.ToString()), Look.Of(e.Pigment == Pigment.W ? Pigment.Y : e.Pigment)); Feat(ref Store.Profile.bestStroke, e.Count, "note.best.stroke"); rig.Kick(.8f); fx.Petals(e.Pos, 4, e.Pigment, 50); break;
                case EventKind.Flow: hud.Milestone(); Feat(ref Store.Profile.bestCombo, e.Count, "note.best.combo"); flock.Butterflies(h.Pos + Vector3.up, e.Pigment, 10, clock); fx.Petals(h.Pos, 1.5f, e.Pigment, 24); break;
                case EventKind.Mend: ink.Fly(e.Pos + Vector3.up, e.Size > 20 ? 8 : 2, clock); gifts.Enqueue((clock + InkView.Time, e.Size)); break;
                case EventKind.Chain: var from = e.Pos + Vector3.up * 1.1f; var till = e.Dir + Vector3.up * 1.1f; var bent = (from + till) * .5f + new Vector3(rng.Range(-.6f, .6f), rng.Range(.1f, .8f), rng.Range(-.6f, .6f)); signs.Cut(from, bent, .09f, Look.Of(Pigment.A), clock, .2f); signs.Cut(bent, till, .09f, Look.Of(Pigment.A), clock + .02f, .2f); break;
                case EventKind.Shield: hero.Flash(.8f); sfx.Play("block"); signs.Puff(h.Pos + Vector3.up, Look.Of(Pigment.T), 2.4f, clock); fx.Splash(h.Pos + Vector3.up, e.Dir, Pigment.T, 14, 1); rig.Shake(.2f); break;
                case EventKind.Learn: if (replay == null) Store.Profile.tier = Mathf.Max(Store.Profile.tier, e.Count); hud.Banner("banner.tertiary", Look.Of(e.Pigment)); hud.Line("learn.tertiary"); Koto("sparkle"); fx.Petals(e.Pos, 3, e.Pigment, 60); flock.Butterflies(e.Pos + Vector3.up, e.Pigment, 12, clock); break;
                case EventKind.Jump: hero.OneShot("Jump"); sfx.Play("jump", .7f); sfx.Say("voice_jump", 1, .3f); break;
                case EventKind.Land: if (h.Mode != HeroMode.Strike) hero.OneShot("Land"); sfx.Play("land", .6f); break;
                case EventKind.SurfStart: rig.Kick(.7f); sfx.Play("water"); wake = h.Pos; break;
                case EventKind.SurfHit: sfx.Play("hit", .6f, 1.1f, .05f); sfx.Play("water", .5f, 1.1f, .1f); rig.Shake(.16f); Rumble(.25f, .3f, .07f); fx.Splash(e.Pos + e.Dir, e.Dir, e.Pigment, 10, 1); break;
                case EventKind.Poised: signs.Glint(hero.Tip, 1.2f, clock); hero.Flash(.35f); fx.Splash(hero.Tip, Vector3.up, e.Pigment, 5, .5f); sfx.Play("poised"); break;
                case EventKind.WhiteGained: sfx.Play("charge"); if (story == null && !Store.Profile.known.Contains("white")) hud.Note(Loc.Get("note.white")); hero.Flash(.5f); fx.Petals(e.Pos, 1, Pigment.W, 14); break;
                case EventKind.Ripe: sfx.Play("poised", 1, .7f); Koto("wake", 1.1f); hud.Note(controls.Fill(Loc.Get("note.goddess"))); hero.Flash(.7f); fx.Petals(e.Pos, 1.4f, Pigment.W, 40); break;
                case EventKind.Ascend: slowT = .45f; hud.Banner("banner.goddess", new Color(.62f, .42f, .10f)); Koto("ascend"); rig.Kick(1.3f); fx.Petals(e.Pos, 3, Pigment.W, 90); break;
                case EventKind.Descend: hero.Flash(1); strokes.Burst(e, clock); fx.Petals(e.Pos, 7, Pigment.W, 120); signs.Puff(e.Pos + Vector3.up, Look.Of(Pigment.W), 9, clock, .6f); rig.Shake(.5f); rig.Kick(1); sfx.Play("descend"); if (e.Count > 0) hud.Note(Loc.Get("note.descend").Replace("{count}", e.Count.ToString())); break;
                case EventKind.Drum: sfx.Play("drum", far, 1, .1f, pan); for (int n = 0; n < 2; n++) signs.Puff(e.Pos + Vector3.up * 1.2f, SignView.Danger, 2.2f + n * 2.4f, clock + n * .08f, .4f); break;
                case EventKind.Summon: sfx.Play("body", far, .6f, .1f, pan); for (int n = 0; n < 4; n++) { var at = e.Pos + Hero.Dir(n * 90) * 1.6f; signs.Puff(at + Vector3.up, Look.Ink, 2.2f, clock, .4f); strokes.Foul(at, 2.6f, 1, .8f); } break;
                case EventKind.EnemyStrike: if (e.Size > 2) { sfx.Play("slam", far); rig.Shake(.35f * far); fx.Splash(e.Pos, Vector3.zero, Pigment.K, 26, 1.1f); if (e.Pigment == Pigment.None) strokes.Foul(e.Pos, e.Size * 1.4f, 1, .85f); else strokes.Blot(e.Pos, Look.Ink, 2.6f, .5f); } else sfx.Play("enemy", .5f * far, 1, .08f, pan); break;
                case EventKind.Arrow: fx.Arrow(e, clock); sfx.Play("arrow", .7f * far, 1, .05f, pan); break;
                case EventKind.Echo: strokes.Strike(e, clock); break;
                case EventKind.Zone: strokes.Burst(new SimEvent { Pigment = e.Pigment, Pos = e.Pos, Size = e.Size }, clock); break;

                case EventKind.BossMove when battle.Boss is Deer: sfx.Play("reel", .7f, e.Foe == "rush" ? .8f : 1.1f, .3f, pan); break;
                case EventKind.Shift:
                    sfx.Play("shift", 1, e.Foe == "" ? 1.25f : 1, .05f, pan); bool back = e.Foe == ""; if (!back) { hud.Banner("guise." + e.Foe, Look.Ink); slowT = .35f; } rig.Shake(back ? .8f : .45f); rig.Kick(.8f); Rumble(.7f, .4f, .25f); goo.Tear(e.Pos + Vector3.up * 2, Vector3.zero, 40, 1.5f); fx.Splash(e.Pos + Vector3.up * 1.5f, Vector3.zero, Pigment.K, 50, 1.8f); strokes.Foul(e.Pos, back ? 9 : 7, 1, .9f); for (int n = 0; n < 3; n++) signs.Puff(e.Pos + Vector3.up * 1.5f, Look.Ink, 4 + n * 2.5f, clock + n * .06f, .45f); break;
                case EventKind.BossMove: if (e.Foe == "sequence") for (int n = 0; n < 3; n++) signs.Cut(e.Pos + new Vector3(-3.2f, 6.6f - n * .9f, 0), e.Pos + new Vector3(3.2f, 7.2f - n * .9f, 0), .42f, Look.Of(battle.Boss.Calls[n]), clock, 1.4f + n * .3f); if (e.Foe == "howl") sfx.Play("howl"); else Roar(.8f, .6f, pan); break;
                case EventKind.HazardHit:
                    if (e.Count == (int)Zone.Wave) { sfx.Play("wave", far, 1, .08f, pan); rig.Shake(.3f); break; }
                    strokes.Slash(e, clock, battle.Boss?.Foul ?? 0); float weight = Mathf.Clamp01(e.Size / 12) * far; sfx.Play("slam", .5f + weight, 1, .08f, pan); rig.Shake(.25f + .55f * weight); Rumble(.7f * weight, .3f * weight, .15f); bool lane = e.Count == (int)Zone.Lane;
                    for (int n = 0; n < 4; n++) fx.Splash(e.Pos + (lane ? e.Dir * (e.Size * (n + .5f) / 4) : Hero.Dir(n * 90) * (e.Size * .5f)), Vector3.zero, e.Pigment != Pigment.None ? e.Pigment : battle.Boss is Deer ? Pigment.B : Pigment.K, 12, 1.3f); break;
                case EventKind.BossHit:
                    if (story != null) deer.Paint(e.Pos + Vector3.up * 1.6f, Look.Of(e.Pigment)); bossView.Paint(h.Pos + h.Forward * 2.5f, e.Pigment); var blow = h.Pos + h.Forward * 2.6f + Vector3.up * rng.Range(1, 2.2f); if (e.Count < 0) { signs.Puff(blow, new Color(.5f, .48f, .5f), 1.2f, clock); sfx.Play("block", .7f, .8f, .06f, pan); break; }
                    if (battle.Boss.Foul is > .03f and var left) { goo.Tear(blow, -h.Forward + Vector3.up * .4f, Mathf.CeilToInt((3 + 5 * e.Count) * (.4f + .6f * left)), .9f + .2f * e.Count); sfx.Play("goo", .45f + .25f * e.Count, 1, .09f, pan); } signs.Splat(blow, Look.Of(e.Pigment), rng.Range(1.5f, 2.2f) * (1 + .35f * e.Count), clock, .28f + .06f * e.Count); fx.Splash(blow, -h.Forward, e.Pigment, 8 + 12 * e.Count, 1.1f + .25f * e.Count); if (e.Count == 1) Pop(.5f, pan); if (e.Count == 2) { sfx.Play("taiko", .75f, 1, Calm); Stop(90, .2f); rig.Kick(.9f); rig.Shake(.5f); Rumble(.9f, .8f, .2f); } break;
                case EventKind.BossPart: if (battle.Boss is not Warden || !Answer(e, pan)) GiveWay(e); break;
                case EventKind.BossBreak: hud.Banner("banner.broken", Look.Of(Pigment.Y)); slowT = .5f; Stop(110, .2f); sfx.Play("blast"); rig.Shake(.8f); rig.Kick(1); Rumble(1, .8f, .3f); fx.Splash(e.Pos + Vector3.up, Vector3.zero, e.Pigment, 60, 1.8f); fx.Petals(e.Pos, 4, e.Pigment, 60); break;
                case EventKind.BossPhase: slowT = .4f; Roar(); rig.Shake(.7f); strokes.Blot(e.Pos, Look.Of(e.Pigment), 7, .7f); goo.Tear(e.Pos + Vector3.up * 2.2f, Vector3.zero, 34, 1.4f); sfx.Play("goo_off"); fx.Petals(e.Pos, 6, e.Pigment, 70); break;
                case EventKind.Blight: Shell(e, pan); break;
                case EventKind.Flurry: Rain(e); break;
                case EventKind.FinalOffer: goo.Tear(e.Pos + Vector3.up * 2.4f, Vector3.zero, 46, 1.2f); sfx.Play("goo_off"); slowT = .3f; Koto("final"); Rumble(.4f, .4f, .4f); break;
                case EventKind.FinalPick: choice.Pick(e.Count); sfx.Play("ui_go"); Koto("chosen"); Rumble(.2f, .5f, .12f); rig.Kick(.4f); deer.Chosen = Look.Of(e.Pigment); if (replay == null && trial == null && !(story != null && again)) { var mine = Store.Profile; Battle.Remember(mine.past, battle.Offers); mine.Remember(e.Foe, e.Pigment, battle.Offers[e.Count].Way); Store.SaveProfile(); } break;
                case EventKind.FinalStroke: last.Begin(Way, e.Pos, e.Dir, battle.Boss.Def.stand, e.Pigment, side == 0 ? 1 : side); last.Amount = Store.Settings.flashes ? 1 : .6f; sfx.Play("swing_big", 1, .8f); sfx.Say("voice_attack", 1, 0); from = h.Pos; break;
                case EventKind.BossDown:      // the stroke lands: everything at once, and then a long quiet
                    last.Land(); side = 0; var under = new Vector3(e.Pos.x, 0, e.Pos.z); float grand = battle.Boss.Def.stand; slowT = .55f; Stop(140, .3f); if (Store.Settings.flashes) impact = .07f; strokes.Last(Way, under, h.Yaw, grand, e.Pigment, clock); Koto("boss_down"); sfx.Play("blast", .7f); sfx.Play("slam", .7f); if (e.Foe == "wolf") sfx.Play("wolf_end"); rig.Shake(1); rig.Kick(1.5f); Rumble(1, 1, .5f);
                    fx.Petals(under + Vector3.up * 2, grand, e.Pigment, 160); fx.Splash(under + Vector3.up * 2, Vector3.zero, e.Pigment, 90, 2.4f); flock.Butterflies(under + Vector3.up * 2, e.Pigment, 12, clock + .4f); break;
            }
            sfx.Why = "";
        }

        /// <summary>One blow on the taiko for something worth a cheer, and two when she never did as much before.</summary>
        void Feat(ref int best, int now, string words) { bool record = now > best && replay == null; if (record) sfx.Play("taiko_double"); else sfx.Play("taiko", 1, 1, Calm); if (!record) return; best = now; hud.Note(Loc.Get(words).Replace("{count}", now.ToString())); }

        /// <summary>The koto, in the key of the song that plays. Take: which of its chords, or any of them.</summary>
        void Koto(string name, float volume = 1, int take = -1) { sfx.Koto(name, volume, take); pluckT = clock; }

        const float Calm = 1.6f;      // seconds between two single blows of the taiko that say "well done"

        /// <summary>The same for what must be heard in a fight: it waits until the last sound of the koto has had its time.</summary>
        void Tell(string name) { float wait = Mathf.Max(0, pluckT + .9f - clock); sfx.Play(name, 1, Mathf.Pow(2, sfx.Key / 12f), .05f, 0, true, -1, wait > 0 ? Sfx.In(wait) : 0); pluckT = clock + wait; }

        /// <summary>A word from the koto in the middle of a fight. It keeps quiet when it has just spoken, and never says the same again before rest seconds are over.</summary>
        bool Pluck(string name, float rest, float volume = 1) { if (clock - pluckT < 1.2f || !sfx.Koto(name, volume, -1, rest)) return false; pluckT = clock; return true; }

        /// <summary>Beaten soldiers pop like bubbles: three at the most, one after the other, and then not again for a while, however many they were.</summary>
        void Pop(float far, float pan)
        {
            if (clock - popT > 1.5f) popN = 0; else if (popN > 2) return; float wait = popN == 0 ? 0 : Mathf.Max(0, popT + .085f - clock); popT = clock + wait; sfx.Play("pop", .75f * far + .15f, 1 + .14f * popN, 0, pan, true, -1, wait > 0 ? Sfx.In(wait) : 0); popN++;
        }

        const float Blow = 1;      // seconds from the beginning of the roll to its last blow
        /// <summary>A fight with a guardian begins: the taiko swells, and on its last blow the guardian roars.</summary>
        void Overture(string roar = null) { sfx.Play("roll"); if (roar == null) Roar(1, .05f, 0, Blow); else sfx.Play(roar, at: Sfx.In(Blow)); }

        void Roar(float volume = 1, float gap = .05f, float pan = 0, float wait = 0) { var (name, pitch) = battle.Boss switch { Wolf => ("roar_wolf", 1f), Serpent => ("roar_serpent", 1), Jade => ("roar_serpent", 1.25f), Moth => ("howl", 1.5f), Weaver => ("roar_serpent", 1.6f), Monk => ("roar_general", .7f), Mountain => ("roar_wolf", .55f), Eraser => ("roar_serpent", .5f), Hill or Lions or Scarab => ("roar_wolf", .7f), Wave or Carp or Lantern or Mother or Dance => ("roar_serpent", .8f), Falcon or Heron or Wind or Bride => ("howl", 1.6f), Fox or Stag => ("roar_wolf", 1.5f), Bell or Sundial or Prism => ("roar_general", .5f), Empress or Gambler => ("roar_general", 1.4f), Brothers or Hand => ("roar_general", .75f), _ => ("roar_general", 1f) }; sfx.Play(name, volume, pitch, gap, pan, false, -1, wait > 0 ? Sfx.In(wait) : 0); }

        /// <summary>The shell of a guardian answers what was tried, and nobody has to read a word: muffled and black for nothing, a torn patch for a little, an eruption of colour for what is right.</summary>
        void Shell(in SimEvent e, float pan)
        {
            var c = Look.Of(e.Pigment); var h = battle.Hero; var o = battle.Boss; switch (e.Count)
            {
                case 0: var toward = (h.Pos - e.Pos).normalized; goo.Tear(e.Pos + toward * 1.2f + Vector3.up * .4f, toward, 3, .7f); fx.Splash(e.Pos + toward * 1.4f, toward, Pigment.K, 9, .9f); signs.Splat(e.Pos + toward * 1.6f, Look.Ink, 1.3f, clock, .2f); if (!Pluck("wrong", 7)) sfx.Play("goo", .5f, .6f, .2f, pan); sfx.Play("body", .9f, .45f, .09f, pan); rig.Shake(.08f); Rumble(.35f, 0, .07f); break;
                case 1: goo.Tear(e.Pos + Vector3.up * .4f, Vector3.up, 4, .9f); fx.Splash(e.Pos + Vector3.up * .4f, Vector3.up, e.Pigment, 7, 1); signs.Splat(e.Pos + Vector3.up * .5f, c, 1.2f, clock, .26f); bossView.Paint(e.Pos, e.Pigment, 1); sfx.Play("goo_off", .45f, 1.5f, .10f, pan); break;
                case 2:
                    var at = e.Pos + Vector3.up * .3f; bool big = Right(e.Size); float much = big ? 1 : .4f; goo.Tear(at, Vector3.zero, big ? 34 : 9, big ? 1.5f : 1); fx.Splash(at, Vector3.zero, e.Pigment, big ? 60 : 16, 1.3f + .6f * much); if (big) { fx.Splash(at, Vector3.up, Pigment.K, 18, 1.4f); fx.Petals(at, 2.2f, e.Pigment, 34); signs.Puff(at, c, 3, clock, .4f); } signs.Splat(at, c, 1.5f + 1.5f * much, clock, .4f); strokes.Blot(new Vector3(e.Pos.x, 0, e.Pos.z), c, 2 + 1.2f * much, .8f); bossView.Paint(e.Pos, e.Pigment, big ? 3 : 1);
                    if (!big) { rig.Kick(.2f); Rumble(.2f, .3f, .06f); break; } rig.Kick(.7f); rig.Shake(.35f); Stop(55); Rumble(.7f, .8f, .16f); break;
                case 3: sfx.Play("taiko_double"); slowT = Mathf.Max(slowT, .35f); rig.Kick(.9f); for (int n = 0; n < 5; n++) signs.Glint(o.Pos + Hero.Dir(n * 72) * 1.6f + Vector3.up * (1 + n * .6f), 1.6f, clock + n * .05f); break;
                case 4:      // the shell bursts, and for a few seconds the fight belongs to the player
                    bool first = o.Round == 0; if (Store.Settings.flashes) impact = .07f; slowT = first ? 1 : .7f; Stop(170, .3f); Swoop(first ? 1.15f : .85f); score.Blaze(); hud.Shout(Loc.Get("banner.unleash"), Color.Lerp(c, Look.Of(Pigment.Y), .3f)); sfx.Play("blast"); sfx.Play("goo_off"); sfx.Play("slam"); sfx.Play("taiko_double"); Tell("sparkle"); rig.Shake(1); rig.Kick(1.6f); Rumble(1, 1, .45f); strokes.Cleanse(e.Pos, 60);
                    var mid = o.Pos + Vector3.up * (o.Def.high * .45f); goo.Tear(mid, Vector3.zero, 110, 2.3f); for (int n = 0; n < 6; n++) { var p = n % 2 == 0 ? Pigments.Primaries[n / 2] : e.Pigment; fx.Splash(mid, Hero.Dir(n * 60) + Vector3.up * .4f, p, 34, 2.5f); strokes.Blot(o.Pos + Hero.Dir(n * 60) * 5, Look.Of(p), 5.5f, .8f); signs.Splat(mid + Hero.Dir(n * 60) * (2 + o.Def.high * .3f) + Vector3.up * (n % 2 * 1.4f), Look.Of(p), 2.8f, clock + n * .025f, .4f); } for (int n = 0; n < 2; n++) signs.Puff(mid, n == 1 ? Look.Of(Pigment.W) : c, 3.5f + n * 2.5f, clock + n * .05f, .3f);
                    strokes.Burst(new SimEvent { Pigment = e.Pigment, Pos = o.Pos, Size = 12 }, clock); fx.Petals(mid, 6, e.Pigment, 170); flock.Butterflies(mid, e.Pigment, 16, clock + .1f); flock.Birds(mid, Pigment.K, 8, clock); break;
                case 5: shell = 1; slowT = .55f; Swoop(.8f); Roar(); sfx.Play("goo", 1, .5f); sfx.Play("shift"); rig.Shake(.7f); Rumble(.9f, .3f, .4f); goo.Tear(o.Pos + Vector3.up * 2, Vector3.zero, 50, 1.4f); strokes.Foul(o.Pos, 14, 1, .95f); for (int n = 0; n < 2; n++) signs.Puff(o.Pos + Vector3.up * 1.5f, Look.Ink, 6 - n * 2, clock + n * .06f, .4f); hud.Line("change." + o.Id + "." + Mathf.Min(o.Round, 2)); break;
            }
        }

        float shell = 1, rightT = -9;
        /// <summary>The one answer to everything a riddle wanted: a short chord of the koto when a good piece of the shell goes, but not one after the other: in between, and when it is only a little, a single beat of the taiko. Nothing yet when the shell bursts, because that has its own.</summary>
        bool Right(float left) { if (left > shell) shell = left; bool big = shell - left > .09f || left <= 0; if (big) shell = left; if (clock - rightT > (big ? .25f : .7f)) { rightT = clock; if (!big) sfx.Play("taiko", .55f, 1.15f, Calm); else if (left > 0 && !Pluck("right", 5)) sfx.Play("taiko", .7f, 1, Calm); } return big; }

        /// <summary>It minds what she does to its shell. First the Blight bristles, then it strikes: a black lash straight at her that nothing stops.</summary>
        void Resentment(in SimEvent e, float pan)
        {
            var o = battle.Boss; var h = battle.Hero; var at = e.Pos + Vector3.up * .5f; if (e.Count > 0) { goo.Tear(at, Vector3.up, 5 + 4 / e.Count, .8f); signs.Mark(at + Vector3.up * 1.2f, .55f, clock, .4f); sfx.Play("goo", .8f, 1.3f - .15f * e.Count, .04f, pan); return; }
            if (e.Count == 0) { signs.Mark(new Vector3(o.Pos.x, o.Def.high + 1, o.Pos.z), 1.7f, clock, .3f); for (int n = 0; n < 3; n++) signs.Puff(at, Look.Ink, 5 - n * 1.2f, clock + n * .04f, .24f); Tell("grudge"); sfx.Play("goo", .8f, .5f); rig.Kick(.5f); return; }
            var to = h.Pos + Vector3.up * 1.1f; var way = to - at; var side = Vector3.Cross(way.normalized, Vector3.up); for (int n = -1; n < 2; n++) { var bend = at + way * .5f + side * (n * 1.4f) + Vector3.up * (.8f + .3f * n); signs.Cut(at, bend, .30f, Look.Ink, clock, .32f); signs.Cut(bend, to + way.normalized * .8f, .26f, Look.Ink, clock, .32f); }
            signs.Splat(to, Look.Ink, 3, clock, .4f); fx.Splash(to, way.normalized, Pigment.K, 34, 1.7f); goo.Tear(to, way.normalized, 14, 1.4f); strokes.Foul(h.Pos, 3.4f, 1, .9f); sfx.Play("slam", .9f, 1.3f); sfx.Play("goo", 1, .7f); rig.Shake(.8f); Stop(90, .2f); Rumble(1, .6f, .3f); hud.Note(Loc.Get("note.spite"));
        }

        /// <summary>One small hit of many: each a dab of colour somewhere on it, and the sound climbs.</summary>
        void Rain(in SimEvent e)
        {
            bool heavy = e.Count % 10 == 0; var p = e.Count % 5 == 0 ? Pigments.Primaries[e.Count / 5 % 3] : e.Pigment; signs.Splat(e.Pos, Look.Of(p), rng.Range(.8f, 1.5f) * (heavy ? 1.9f : 1), clock, .22f); if (e.Count % 2 == 0) fx.Splash(e.Pos, (e.Pos - battle.Boss.Pos).normalized, p, heavy ? 14 : 4, heavy ? 1.7f : 1.2f); sfx.Play(heavy ? "hit_big" : "hit", .5f + (heavy ? .4f : 0), .9f + .012f * (e.Count % 50), .045f); if (!heavy) return;
            var slash = Hero.Dir(e.Count * 47) * 3.4f + Vector3.up * rng.Range(-1.6f, 1.6f); signs.Cut(e.Pos - slash, e.Pos + slash, .13f, Look.Of(p), clock, .22f); rig.Shake(.18f); rig.Kick(.25f); Rumble(.35f, .6f, .06f); strokes.Blot(new Vector3(e.Pos.x + rng.Range(-4f, 4f), 0, e.Pos.z + rng.Range(-4f, 4f)), Look.Of(p), rng.Range(1.2f, 2.8f), .8f); if (e.Count % 50 == 0) { hud.Milestone(); fx.Petals(e.Pos, 3, p, 40); sfx.Play("taiko", .8f, 1 + e.Count / 50 * .05f); }
        }

        /// <summary>A company, a wall, a thread, a coat of paint: something of a guardian gave way.</summary>
        void GiveWay(in SimEvent e)
        {
            var c = Look.Of(e.Pigment); var up = e.Pos + Vector3.up * 2.4f; if (e.Foe == "") { sfx.Play("pop", .8f, 1.5f); fx.Splash(e.Pos + Vector3.up * 1.5f, Vector3.zero, e.Pigment, 10, 1); return; }
            switch (e.Foe)
            {
                case "trail": fx.Splash(e.Pos + Vector3.up * .4f, -e.Dir, Pigment.K, 8, 1); strokes.Foul(e.Pos, 2.6f, 1, .8f); return;
                case "company": case "turned": case "poison": case "choke": case "bound": case "leg": case "filled": case "clean": break;
                case "muster": case "woven": case "tied": sfx.Play("goo", .8f, .7f); hud.Note(Loc.Get("part." + e.Foe)); return;
                case "stream": fx.Splash( ((Serpent)battle.Boss).River[e.Count].At + Vector3.up * .2f, Vector3.up, e.Pigment, 9, 1.1f); strokes.Blot(((Serpent)battle.Boss).River[e.Count].At, c, 2.3f, .8f); return;
                case "dam": sfx.Play("splat"); rig.Shake(.2f); return;
                case "stream2": sfx.Play("goo", .9f, .8f); return;
                case "drop": Pop(.9f, 0); rig.Kick(.3f); return;
                case "returned": case "fed": case "slipped": case "buried": case "poured": if (!Pluck("wrong", 7)) sfx.Play("goo", 1, .6f); hud.Note(Loc.Get("part." + e.Foe)); for (int n = 0; n < 2; n++) signs.Puff(up, Look.Ink, 3 + n * 2, clock + n * .06f, .4f); return;
                case "caught": sfx.Play("body", .8f, .7f); return;
                case "thread": sfx.Play("arrow", .8f, .7f); rig.Shake(.2f); rig.Kick(.4f); fx.Splash(((Weaver)battle.Boss).Knot(e.Count, .6f), Vector3.zero, e.Pigment, 26, 1.3f); return;
                case "gulp": sfx.Play("body", 1, .5f); sfx.Play("slam", .7f, .6f); if (Store.Settings.flashes) impact = .05f; slowT = Mathf.Max(slowT, .35f); rig.Kick(.8f); rig.Shake(.3f); fx.Splash(e.Pos + Vector3.up * 11, Vector3.down, Pigment.Y, 40, 1.8f); return;
                case "swallow": sfx.Play("splat", .6f, .7f, .08f); fx.Splash(up, Vector3.zero, e.Pigment, 5, .7f); return;
                case "thrown": sfx.Play("goo", .7f, .8f); return;
                case "struck": sfx.Play("counter", 1, 1.2f); sfx.Play("hit_big"); Stop(70); rig.Kick(.6f); Rumble(.6f, .6f, .1f); signs.Splat(e.Pos, c, 2.4f, clock, .3f); fx.Splash(e.Pos, e.Dir, e.Pigment, 26, 1.7f); return;
                case "returned2": sfx.Play("counter", 1, .8f); rig.Kick(.4f); signs.Puff(up, c, 3, clock, .3f); return;
                case "spilled": sfx.Play("blast", .8f); sfx.Play("slam", .7f); rig.Shake(.4f + .04f * e.Count); Stop(60); fx.Splash(up, Vector3.zero, e.Pigment, 30 + 5 * e.Count, 1.5f); if (e.Count >= 5) hud.Shout(Loc.Get("part.spilled").Replace("{count}", e.Count.ToString()), c); return;
                case "wet": sfx.Play("water", .9f); fx.Splash(((Mountain)battle.Boss).Foot(e.Count) + Vector3.up * 1.4f, Vector3.zero, Pigment.B, 24, 1.2f); return;
                case "blown": sfx.Play("blast"); sfx.Play("goo_off"); rig.Shake(.5f); rig.Kick(.6f); Stop(60); goo.Tear(((Mountain)battle.Boss).Foot(e.Count) + Vector3.up * 1.3f, Vector3.zero, 24, 1.3f); fx.Splash(((Mountain)battle.Boss).Foot(e.Count) + Vector3.up, Vector3.zero, e.Pigment, 34, 1.6f); return;
                case "choked": sfx.Play("blast"); rig.Shake(.8f); goo.Tear(up, Vector3.zero, 50, 1.6f); hud.Note(Loc.Get("part.choked")); return;
                case "tremor": rig.Shake(.05f); fx.Splash(e.Pos + Vector3.up * .3f, Vector3.up, Pigment.K, 5, .9f); sfx.Play("body", .35f, .5f, .08f); return;
                case "swallowed": Pop(1, 0); ink.Fly(e.Pos + Vector3.up, 1, clock, e.Pigment, .12f, .4f, .2f); fx.Splash(e.Pos + Vector3.up, (battle.Boss.Pos - e.Pos).normalized, e.Pigment, 7, 1.4f); return;
                case "lent": sfx.Play("tabi_warn", 1, 1.3f); ink.Fly(tabi.Position, 4, clock, Pigment.W); return;
                case "covered": if (!Pluck("right", 5, 1.1f)) sfx.Play("taiko", .8f); slowT = .6f; rig.Kick(1); fx.Petals(up, 3, e.Pigment, 40); return;
                case "strain": sfx.Play("taiko", .9f, .9f + .10f * e.Count); guise.Hurt(); var middle = guise.Middle(battle.Boss); signs.Splat(middle, Look.Of(e.Pigment), battle.Boss is Wolf ? 3 : 1.7f, clock, .35f); fx.Splash(middle, Vector3.zero, e.Pigment, 26, 1.4f); return;
                case "burn": sfx.Play("goo", 1, .5f); rig.Kick(.4f); return;
                case "claws": case "legs": case "eyes": case "tail": case "back": sfx.Play("goo_off", .6f, 1.2f); fx.Petals(up, 3, e.Pigment, 24); hud.Note(Loc.Get("part." + e.Foe)); return;
                case "wall": sfx.Play("blast"); rig.Shake(.5f); rig.Kick(.6f); fx.Splash(e.Pos + Vector3.up * 1.4f, (e.Pos - battle.Hero.Pos).normalized, e.Pigment, 46, 1.5f); strokes.Blot(e.Pos, c, 2.2f, .7f); hud.Note(Loc.Get("part.wall")); return;
                case "rush": if (battle.Boss is Serpent s) for (int k = 0; k < Serpent.Links; k += 2) { var at = (Vector3)s.Spine[k]; fx.Splash(at + Vector3.up * .8f, Vector3.zero, e.Pigment, 14, 1.4f); strokes.Blot(new Vector3(at.x, 0, at.z), c, 1.4f, .7f); } break;
                case "shake": sfx.Play("roar_wolf"); for (int k = 0; k < 12; k++) { var way = Hero.Dir(k * 30); fx.Splash(e.Pos + way * 2 + Vector3.up * 2.6f, way, e.Pigment, 16, 2); strokes.Blot(e.Pos + way * rng.Range(4f, 9f), c, rng.Range(.8f, 2), .7f); } break;
                case "sequence": case "heart": fx.Petals(up, 6, e.Pigment, 90); break;
            }
            slowT = Mathf.Max(slowT, .30f); sfx.Play("blast", .9f); rig.Shake(.6f); rig.Kick(1); Rumble(.9f, .7f, .25f); fx.Splash(up, Vector3.zero, e.Pigment, 40, 1.7f); fx.Petals(up, 2.5f, e.Pigment, 30); hud.Banner("part." + e.Foe, c);
        }
    }
}
