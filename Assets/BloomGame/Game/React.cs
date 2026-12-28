using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>Sound, light, shake and ink for everything the rules report.</summary>
    public sealed partial class Game
    {
        void React(in SimEvent e)
        {
            var h = battle.Hero; float pan = Mathf.Clamp(Vector3.Dot(e.Pos - h.Pos, Cam.transform.right) / 14, -.7f, .7f), far = 1 / (1 + (e.Pos - h.Pos).magnitude * .09f);
            switch (e.Kind)
            {
                case EventKind.StrikeStart: strikeStop = 0; hud.OrbPop(h.Base); sfx.Play(e.Pigment is Pigment.W or Pigment.K ? "swing_big" : h.Base == Pigment.R ? "swing_red" : h.Base == Pigment.G ? "swing_green" : "swing_blue", 1, h.Base == Pigment.R ? .92f : 1); break;
                case EventKind.StrikeActive:
                    strokes.Strike(e, clock); fx.Petals(e.Pos + e.Dir * (e.Size * .5f), e.Size * .55f, e.Pigment == Pigment.K ? Pigment.K : e.Pigment, e.Pigment == Pigment.W ? 60 : 9);
                    if (h.Base == Pigment.B || e.Pigment is Pigment.B or Pigment.C) sfx.Play("water", .8f); if (e.Pigment == Pigment.W) { sfx.Play("white"); rig.Kick(1); rig.Shake(.35f); } if (e.Strike.id is "AirR" or "R3" or "G3" or "WR") rig.Shake(e.Strike.shake); if (e.Strike.id == "AirR") sfx.Play("slam"); break;
                case EventKind.StrikeHit:
                    bool big = e.Strike.stop >= 65; if (strikeStop < 3) { Stop(e.Strike.stop * (strikeStop == 0 ? .6f : .2f)); strikeStop++; }
                    sfx.Play(big ? "hit_big" : "hit", .75f + Mathf.Min(e.Count, 10) * .03f, 1, .055f); sfx.Play("splat", .5f, 1, .07f); rig.Shake(e.Strike.shake * (big ? .9f : .5f)); if (big) rig.Kick(.6f);
                    Rumble(big ? .8f : .3f, big ? .7f : .35f, big ? .18f : .08f); fx.Splash(e.Pos, e.Dir, e.Pigment, Mathf.Min(6 + e.Count * 3, 42), big ? 1.25f : .9f); break;
                case EventKind.Kill:
                    fx.Splash(e.Pos, e.Dir, e.Pigment, 5, 1); strokes.Blot(e.Pos + e.Dir * rng.Range(.4f, 1.8f), Color.Lerp(Look.Of(e.Pigment), Look.Ink, rng.Value < .35f ? .75f : .1f), rng.Range(.55f, 1.35f)); if (e.Count == 3) { sfx.Play("slam"); rig.Shake(.5f); Stop(90); strokes.Blot(e.Pos, Look.Of(e.Pigment), 3.4f); fx.Petals(e.Pos, 2, e.Pigment, 40); } break;
                case EventKind.BodyHit: sfx.Play("body", .6f * far, 1, .07f, pan); fx.Splash(e.Pos, Vector3.zero, e.Pigment, 3, .6f); break;
                case EventKind.GuardBlock: sfx.Play("block", .8f * far, 1, .07f, pan); break;
                case EventKind.Blast: strokes.Burst(e, clock); fx.Petals(e.Pos, 2.5f, e.Pigment, 14); fx.Splash(e.Pos, e.Dir, e.Pigment, 18, 1.1f); sfx.Play("blast", .8f, 1, .08f); rig.Shake(.22f); break;
                case EventKind.HeroHurt: hud.Hurt(); hero.Flash(1); sfx.Play("hurt"); rig.Shake(e.Size > 90 ? .8f : .4f); Stop(e.Size > 90 ? 90 : 40); Rumble(.9f, .4f, .2f); fx.Splash(e.Pos, e.Dir, Pigment.R, 10, .8f); wounds++; break;
                case EventKind.HeroDead: slowT = .6f; hud.Banner("banner.fallen", Look.Ink); sfx.Play("fallen"); if (chapter != null) hud.Line("story.loss"); break;
                case EventKind.HeroRevive: hud.Banner("banner.again", Look.Of(Pigment.R)); hero.Flash(1); fx.Petals(e.Pos, 2, Pigment.R, 50); break;
                case EventKind.Dodge: sfx.Play("dodge", .8f); fx.Splash(e.Pos, -e.Dir, e.Pigment, 6, .5f); break;
                case EventKind.PerfectDodge: slowT = .38f; hud.Banner("banner.perfect", Look.Ink); sfx.Play("perfect"); hero.Flash(.8f); rig.Kick(.8f); Rumble(.2f, .9f, .15f); strokes.Blot(e.Pos, Look.Of(Pigment.K), 2.2f, .7f); break;
                case EventKind.Jump: hero.OneShot("Jump"); sfx.Play("jump", .7f); break;
                case EventKind.Land: if (h.Mode != HeroMode.Strike) hero.OneShot("Land"); sfx.Play("land", .6f); break;
                case EventKind.SurfStart: rig.Kick(.7f); sfx.Play("water"); wake = h.Pos; break;
                case EventKind.SurfHit: sfx.Play("hit", .6f, 1.1f, .05f); sfx.Play("water", .5f, 1.1f, .1f); rig.Shake(.16f); Rumble(.25f, .3f, .07f); fx.Splash(e.Pos + e.Dir, e.Dir, e.Pigment, 10, 1); break;
                case EventKind.WhiteGained: sfx.Play("charge"); hud.Note(Loc.Get(h.White >= 3 ? "note.goddess" : "note.white")); hero.Flash(.5f); fx.Petals(e.Pos, 1, Pigment.W, 14); break;
                case EventKind.Ascend: slowT = .45f; hud.Banner("banner.goddess", new Color(.62f, .42f, .10f)); sfx.Play("ascend"); rig.Kick(1.3f); fx.Petals(e.Pos, 3, Pigment.W, 90); break;
                case EventKind.Descend: hero.Flash(1); fx.Petals(e.Pos, 2.5f, Pigment.W, 60); sfx.Play("charge", .8f, .7f); break;
                case EventKind.EnemyStrike: if (e.Size > 2) { sfx.Play("slam", far); rig.Shake(.35f * far); fx.Splash(e.Pos, Vector3.zero, Pigment.K, 26, 1.1f); strokes.Blot(e.Pos, Look.Ink, 2.6f, .5f); } else sfx.Play("enemy", .5f * far, 1, .08f, pan); break;
                case EventKind.Arrow: fx.Arrow(e, clock); sfx.Play("arrow", .7f * far, 1, .05f, pan); break;
                case EventKind.Echo: strokes.Strike(e, clock); break;
                case EventKind.Zone: strokes.Burst(new SimEvent { Pigment = e.Pigment, Pos = e.Pos, Size = e.Size }, clock); break;

                case EventKind.BossMove: if (e.Foe == "howl") sfx.Play("howl"); else sfx.Play(battle.Boss is Wolf ? "roar_wolf" : battle.Boss is Serpent ? "roar_serpent" : "roar_general", .8f, 1, .6f, pan); break;
                case EventKind.HazardHit:
                    strokes.Slash(e, clock); float weight = Mathf.Clamp01(e.Size / 12) * far; sfx.Play("slam", .5f + weight, 1, .08f, pan); rig.Shake(.25f + .55f * weight); Rumble(.7f * weight, .3f * weight, .15f); bool lane = e.Count == (int)Zone.Lane;
                    for (int n = 0; n < 4; n++) fx.Splash(e.Pos + (lane ? e.Dir * (e.Size * (n + .5f) / 4) : Hero.Dir(n * 90) * (e.Size * .5f)), Vector3.zero, battle.Boss is General ? Pigment.K : Pigment.B, 12, 1.3f); break;
                case EventKind.BossHit: bossView.Paint(h.Pos + h.Forward * 2.5f, e.Pigment); break;
                case EventKind.BossBreak: hud.Banner("banner.broken", Look.Of(Pigment.Y)); slowT = .5f; Stop(110, .2f); sfx.Play("blast"); rig.Shake(.8f); rig.Kick(1); Rumble(1, .8f, .3f); fx.Splash(e.Pos + Vector3.up, Vector3.zero, e.Pigment, 60, 1.8f); fx.Petals(e.Pos, 4, e.Pigment, 60); break;
                case EventKind.BossPhase: slowT = .4f; sfx.Play(battle.Boss is Wolf ? "howl" : battle.Boss is Serpent ? "roar_serpent" : "roar_general"); rig.Shake(.7f); strokes.Blot(e.Pos, Look.Of(e.Pigment), 7, .7f); fx.Petals(e.Pos, 6, e.Pigment, 70); break;
                case EventKind.FinalOffer: slowT = .3f; sfx.Play("perfect"); Rumble(.4f, .4f, .4f); break;
                case EventKind.FinalStroke: slowT = 1.1f; Stop(130, .3f); sfx.Play("white"); sfx.Play("ascend"); if (e.Foe == "wolf") sfx.Play("wolf_end"); rig.Shake(1); rig.Kick(1.5f); Rumble(1, 1, .5f); strokes.Finale(new Vector3(e.Pos.x, 0, e.Pos.z), e.Pigment, clock); fx.Petals(e.Pos + Vector3.up * 2, 7, e.Pigment, 220); fx.Splash(e.Pos + Vector3.up * 2, Vector3.zero, e.Pigment, 90, 2.4f); break;
            }
        }
    }
}
