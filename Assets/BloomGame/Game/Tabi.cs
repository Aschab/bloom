using BloomGame.Core;
using UnityEngine;

namespace BloomGame
{
    /// <summary>
    /// The companion. Tabi watches the fight and refolds into whatever the moment needs. It only looks and points: no rule ever depends on it.
    /// </summary>
    public sealed class Tabi
    {
        const float Closing = .42f, Ball = .36f, Opening = .56f, Patience = 75;      // Ball: how long he stays a folded packet in between
        readonly PaperView paper; readonly Sfx sfx; readonly FxView fx; readonly SignView signs; Rng rng = new(77);
        TabiForm form = TabiForm.Crane, next = TabiForm.Crane, wish; float change, since = 9, wished, clock, idle, astray, phase, look, alarm, called = 9, act, still, planted, petal, flap; Vector3 pos, vel, root, goal, trailing; int rustle; float yaw, goalFar, front, ball = Ball, opening = Opening, whole = 9; bool placed, had, wet;
        readonly Vector3[] path = new Vector3[64]; int head; readonly Vector4[] spine = new Vector4[72]; const float Step = .22f, Size = 1.55f, Long = 4.21f;

        public Tabi(ArtCatalog a, Sfx s, FxView f, SignView g) { paper = new PaperView(a); sfx = s; fx = f; signs = g; }
        public Vector3 Position => pos + Vector3.up * .8f;
        public TabiForm Form => next;
        /// <summary>For captures: this form, whatever happens.</summary>
        public TabiForm? Force;
        /// <summary>A scene says where he is, which way he looks (degrees) and how large he is. Null and 1 leave that to him.</summary>
        /// <summary>1 for a change in passing. More for one that should be watched: he takes that much longer, most of all as a packet.</summary>
        public float Care = 1;
        public Vector3? Post; public float? Gaze; public float Size1 = 1; public Pigment Spray = Pigment.B; public bool Mirror { get => paper.Mirror; set => paper.Mirror = value; }
        /// <summary>Puts him somewhere at once, already in this form.</summary>
        public void Appear(TabiForm f, Vector3 at, float turn) { placed = true; pos = root = at; vel = Vector3.zero; yaw = turn; form = next = wish = f; change = 0; planted = 99; since = 9; for (int k = 0; k < path.Length; k++) path[k] = at + Vector3.up; }
        public Vector3 Foot => pos;
        /// <summary>True once when Tabi has seen enough wandering and starts to lead the way.</summary>
        public bool Calls { get { bool c = calls; calls = false; return c; } } bool calls, leads; int count;

        /// <summary>A new battle: Tabi starts as a folded sheet beside Sumi.</summary>
        public void Reset() { placed = false; Force = null; Post = null; Gaze = null; Size1 = 1; change = Closing; form = next = TabiForm.Crane; since = 0; Care = 1; ball = Ball; opening = Opening; whole = Closing + Opening; idle = astray = 0; leads = calls = false; count = -1; }

        TabiForm Want(Battle b, float speed)
        {
            if (Force != null) return Force.Value; var h = b.Hero; if (h.Mode == HeroMode.Dead) return TabiForm.Lotus; if (h.IsDivine) return TabiForm.Dragon; if (h.Mode == HeroMode.Surf) return TabiForm.Koi;
            bool fight = b.Boss is { Dead: false }; for (int k = 0; k < b.Count && !fight; k++) fight = !b.Agents[k].Asleep && (b.Agents[k].Pos - h.Pos).sqrMagnitude < 170; if (fight) return TabiForm.Crane;
            if (had && leads) return TabiForm.Lantern; if (idle > 2.4f) return TabiForm.Tree; if (speed > 2) return TabiForm.Fox; return next is TabiForm.Koi or TabiForm.Lotus or TabiForm.Dragon or TabiForm.Crane ? TabiForm.Fox : next;
        }

        public void Update(Battle b, Chapter c, Vector3 hero, Camera cam, float dt)
        {
            var h = b.Hero; var flat = new Vector3(h.Vel.x, 0, h.Vel.z); float speed = flat.magnitude; clock += dt; since += dt; called += dt; idle = speed < .5f && h.Mode == HeroMode.Free ? idle + dt : 0; Goal(b, c, dt);
            front = cam.transform.eulerAngles.y + 170; var side = cam.transform.right; side.y = 0; side.Normalize(); if (!placed || (pos - hero).sqrMagnitude > 900) { placed = true; pos = hero + side * 1.6f; vel = Vector3.zero; yaw = h.Yaw; for (int k = 0; k < path.Length; k++) path[k] = pos + Vector3.up - Hero.Dir(yaw) * (k * Step); }
            var want = Want(b, speed); wished = want == wish ? wished + dt : 0; wish = want; bool urgent = want is TabiForm.Lotus or TabiForm.Dragon or TabiForm.Koi or TabiForm.Crane;
            if (want != next && change <= 0 && wished > (urgent ? .12f : .40f) && since > (urgent ? .5f : 1.6f)) { next = want; ball = Ball * (Care > 1 ? Care * 1.5f : urgent ? .4f : 1); opening = Opening * Care; change = whole = Closing * Care + ball + opening; since = 0; rustle = 0; act = 0; planted = 0; trailing = hero; sfx.Play("tabi_fold", .55f); if (want == TabiForm.Tree) root = hero + side * 1.7f; if (want == TabiForm.Dragon) for (int k = 0; k < path.Length; k++) path[k] = pos + Vector3.up; }
            float was = change; change = Mathf.Max(0, change - dt); if (Care > 1 && change > 0 && rustle < 2 && change < (rustle == 0 ? opening + ball * .8f : opening)) { sfx.Play("tabi_fold", rustle == 0 ? .3f : .6f, rustle == 0 ? .8f : 1.1f); rustle++; } if (was > opening && change <= opening) { form = next; signs.Puff(pos + PaperView.Centre, Look.Paper, 1.1f, clock, .2f); fx.Petals(pos + Vector3.up * .5f, .4f, Pigment.W, 3); }

            var target = Place(b, hero, side, flat, speed, dt, out float stiff, out float aimYaw); vel = Vector3.Lerp(vel, (target - pos) * stiff, 1 - Mathf.Exp(-dt * 11)); vel = Vector3.ClampMagnitude(vel, 34); pos += vel * dt; yaw = Mathf.LerpAngle(yaw, aimYaw, 1 - Mathf.Exp(-dt * 8));
            Draw(b, hero, dt);
        }

        /// <summary>Counts how long Sumi has been looking without finding anything. Only after a good while does Tabi become a lantern and lead her to the nearest place that matters.</summary>
        void Goal(Battle b, Chapter c, float dt)
        {
            had = false; if (c == null || c.Finished || !c.Arrived || c.Active != null || b.Boss is { Dead: false }) { astray = 0; leads = false; return; } float best = 1e9f;
            foreach (var s in c.Sites) if (s.State == SiteState.Open && !s.Find && (!c.Ready || s == c.Gate)) { float d = (s.Pos - b.Hero.Pos).sqrMagnitude; if (d < best) { best = d; goal = s.Pos; had = true; } }
            goalFar = Mathf.Sqrt(best); if (c.Cleared.Count != count) { count = c.Cleared.Count; astray = 0; leads = false; } if (!had || goalFar < 24) { astray = 0; leads = false; return; }
            astray += dt * (next == TabiForm.Crane ? .35f : 1); if (astray > Patience && !leads) leads = calls = true;
        }

        Vector3 Place(Battle b, Vector3 hero, Vector3 side, Vector3 flat, float speed, float dt, out float stiff, out float face)
        {
            var h = b.Hero; stiff = 7; face = vel.sqrMagnitude > 1.5f ? Hero.YawOf(vel) : yaw; if (Post is { } post) { look = Mathf.MoveTowards(look, next == TabiForm.Fox && Gaze == null ? Mathf.Clamp(Mathf.DeltaAngle(yaw, Hero.YawOf(hero - pos)), -80, 80) * Mathf.Deg2Rad * (speed < 2 || Mathf.Repeat(clock, 3) < 1.1f ? 1 : 0) : 0, dt * 6); act = 1; alarm = 0; if (Gaze is { } g) face = g; stiff = next is TabiForm.Fox ? 6 : 5; flap = 8; planted += dt; if (next == TabiForm.Koi) { float jump = Mathf.Sin(clock * 3.1f), y = jump > .2f ? (jump - .2f) * 1.5f : -.45f; bool low = y < 0; if (low != wet) { wet = low; fx.Splash(new Vector3(pos.x, .1f, pos.z), Vector3.up, Spray, 10, .7f); } return post + new Vector3(Mathf.Cos(clock * 1.5f) * 2.1f, y, Mathf.Sin(clock * 1.5f) * 1.6f); } return next is TabiForm.Butterfly or TabiForm.Crane ? post + new Vector3(Mathf.Sin(clock * 1.3f) * .35f, .16f * Mathf.Sin(clock * 2.3f), Mathf.Cos(clock * 1.1f) * .35f) : post; } look = Mathf.MoveTowards(look, 0, dt * 3); alarm = Mathf.MoveTowards(alarm, 0, dt * 3); act = Mathf.MoveTowards(act, 1, dt * 1.4f);
            switch (next)
            {
                case TabiForm.Crane:      // circles above, and dives towards whoever is about to strike
                    Threat first = default; bool any = false; foreach (var t in b.Threats) if (t.Sure && t.Left is > 4 and < 58 && (!any || t.Left < first.Left)) { first = t; any = true; }
                    if (any) { var from = first.From - hero; from.y = 0; if (called > 1.4f) sfx.Play("tabi_warn", .5f, 1, .08f); called = 0; alarm = Mathf.MoveTowards(alarm, 1, dt * 9); flap = 21; stiff = 11; face = Hero.YawOf(from); return hero + from.normalized * 1.9f + Vector3.up * 2.35f; }
                    flap = Mathf.Lerp(flap, 7.5f, dt * 3); float a = clock * 1.15f; return hero + new Vector3(Mathf.Cos(a), 0, Mathf.Sin(a)) * 2.5f + Vector3.up * (2.75f + .25f * Mathf.Sin(clock * 1.9f)) + flat * .10f;
                case TabiForm.Fox:        // runs a little ahead and looks back
                    stiff = 8; var run = speed > 1 ? flat / speed : Hero.Dir(h.Yaw); bool back = Mathf.Repeat(clock, 5.2f) < 1.3f || speed < 1; float toHer = Mathf.DeltaAngle(yaw, Hero.YawOf(hero - pos)); look = Mathf.MoveTowards(look, back ? Mathf.Clamp(toHer, -95, 95) * Mathf.Deg2Rad : 0, dt * 8); if (speed > 1) face = Hero.YawOf(flat);
                    return new Vector3(hero.x, Mathf.Max(0, hero.y * .8f), hero.z) + side * 1.7f + run * (speed > 1 ? 1.3f : .2f);
                case TabiForm.Tree: stiff = 9; planted += dt; face = front; petal -= dt; if (planted > 6 && petal <= 0) { petal = 1.6f; fx.Petals(root + Vector3.up * (1.1f * Size1), .4f, Mirror ? Pigment.W : Pigment.R, Mirror ? 1 : 2); } return root;
                case TabiForm.Koi:        // swims in the wet paint behind her and leaps out of it
                    trailing = Vector3.Lerp(trailing, hero, 1 - Mathf.Exp(-dt * 9)); float leap = Mathf.Sin(clock * 4.6f), high = leap > 0 ? leap * 1.25f : leap * .5f; bool under = leap < 0; if (under != wet) { wet = under; fx.Splash(new Vector3(pos.x, .1f, pos.z), Vector3.up, h.LastPigment == Pigment.None ? Spray : h.LastPigment, 9, .7f); }
                    stiff = 14; return new Vector3(trailing.x, high, trailing.z) + side * (1.9f + .4f * Mathf.Sin(clock * 2.1f)) + h.Forward * 1.6f;
                case TabiForm.Lantern: stiff = 5; var way = goal - hero; way.y = 0; face = Hero.YawOf(-way); return hero + way.normalized * Mathf.Min(3.4f, goalFar) + Vector3.up * (1.35f + .12f * Mathf.Sin(clock * 1.7f));
                case TabiForm.Lotus: stiff = 6; face = h.Yaw; var fallen = h.Pos + Hero.Dir(h.Yaw + 62) * 1.25f; fallen.y = 0; return fallen;
                case TabiForm.Dragon:     // weaves round her, and along her strokes
                    stiff = 10; float w = clock * 2.6f; if (h.Mode == HeroMode.Strike && h.StrikeT > h.S * .5f) return hero + Hero.Dir(h.Yaw) * Mathf.Min(6, h.Strike.reach * .75f) + side * Mathf.Sin(clock * 9) * 1.6f + Vector3.up * 1.2f; var far = Hero.Dir(front - 170); return hero + far * (2.2f + Mathf.Sin(w) * 1.7f) + side * (Mathf.Cos(w) * 3.4f) + Vector3.up * (1.9f + 1.1f * Mathf.Sin(w * .7f));
            }
            return hero;
        }

        void Draw(Battle b, Vector3 hero, float dt)
        {
            float fold = change <= 0 ? 0 : change > opening ? Mathf.Clamp01((whole - change) / (whole - ball - opening)) : change / opening, stir = change > opening && change < opening + ball ? Mathf.Sin(Mathf.PI * (change - opening) / ball) * Mathf.Min(1, ball * 1.5f) : 0; float spin = change > 0 ? Mathf.SmoothStep(0, 1, 1 - change / whole) * (Care > 1 ? 720 : 360) : 0, v = new Vector3(vel.x, 0, vel.z).magnitude; var turn = Quaternion.Euler(0, yaw + spin, 0); var at = pos; if (stir > 0) { turn *= Quaternion.Euler(13 * stir * Mathf.Sin(clock * 19), 0, 11 * stir * Mathf.Sin(clock * 26)); at.y += .09f * stir; }      // something in the packet wants to get out
            var p = new PaperPose { Scale = 1, Fold = fold, Amount = 1, Look = look, Alarm = alarm * .8f, Grow = 1 };
            switch (form)
            {
                case TabiForm.Crane: phase += dt * Mathf.Max(6, flap); turn *= Quaternion.Euler(-6, 0, Mathf.Clamp(-Mathf.DeltaAngle(yaw, Hero.YawOf(vel)) * .4f, -30, 30)); break;
                case TabiForm.Fox: phase += v * dt * 2.5f; p.Amount = Mathf.Clamp01(v / 5); at.y += Mathf.Abs(Mathf.Sin(phase * .5f)) * .16f * p.Amount; turn *= Quaternion.Euler(Mathf.Sin(phase) * 7 * p.Amount, 0, 0); break;
                case TabiForm.Tree: p.Grow = Mathf.Clamp01((planted - .6f) / 7); p.Scale = Mathf.Lerp(.82f, 1.08f, Mathf.Clamp01(planted / 7)); break;
                case TabiForm.Koi: phase += dt * 11; turn *= Quaternion.Euler(-Mathf.Clamp(vel.y * 9, -55, 55), 0, 0); at.y -= .25f; break;
                case TabiForm.Butterfly: phase += dt * 11; at.y -= .3f; break;
                case TabiForm.Lantern: p.Glow = .55f + .12f * Mathf.Sin(clock * 2.2f); break;
                case TabiForm.Lotus: p.Amount = Mathf.SmoothStep(0, 1, Mathf.Clamp01((since - 1.1f) / 2.6f)); p.Scale = 1.15f; break;
                case TabiForm.Dragon: p.Scale = Size; p.Glow = .16f; Body(); p.Spine = spine; p.Length = Long; at += Vector3.up * .4f; break;
            }
            p.Scale *= Size1; p.Pos = at; p.Turn = turn; p.Phase = phase; paper.Draw(form, p);
        }

        /// <summary>Lays the dragon along the way his head came.</summary>
        void Body()
        {
            var nose = pos + Vector3.up; while ((nose - path[head]).sqrMagnitude > Step * Step) { var from = path[head]; head = (head + path.Length - 1) % path.Length; path[head] = from + (nose - from).normalized * Step; } float over = (nose - path[head]).magnitude;
            Vector3 On(float d) { d = Mathf.Max(0, d - over) / Step; int k = Mathf.Min((int)d, path.Length - 2); return Vector3.Lerp(path[(head + k) % path.Length], path[(head + k + 1) % path.Length], d - k); }
            for (int j = 0; j < 24; j++)
            {
                float d = (23 - j) / 23f * Long * Size; var o = On(d); var t = On(Mathf.Max(0, d - .45f)) - On(d + .45f); t = t.sqrMagnitude < 1e-4f ? Hero.Dir(yaw) : t.normalized; var r = Vector3.Cross(Vector3.up, t); r = r.sqrMagnitude < 1e-3f ? Vector3.right : r.normalized; var u = Vector3.Cross(t, r); o += r * (Mathf.Sin(clock * 5 - j * .5f) * .10f * Mathf.Clamp01(j < 20 ? 1 : 0));
                int i = j * 3; for (int q = 0; q < 3; q++) spine[i + q] = new Vector4(r[q] * Size, u[q] * Size, t[q] * Size, o[q]);
            }
        }
    }
}
