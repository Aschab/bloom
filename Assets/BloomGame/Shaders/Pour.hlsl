// Black and white ink is poured over the screen and cleared away again. Nothing is remembered between two frames: every spot is asked where its ink was, back to the spout it came out of.
// It is the arithmetic of marbled paper: whatever is poured in one place pushes all that was there before outwards, and no ink is lost. Clear water does the same when it clears the ink away.
// _From: the side it comes from (an angle), 0 a tide out of many spouts, 1 long fingers, 2 a bloom out of a corner, which ink comes first (0 black, 1 white), a seed. _Pour: 0 nothing, 1 everything is covered, 2 clear again.
float4 _From; float _Pour;
#define FINGERS (_From.y > .5 && _From.y < 1.5)
#define BLOOM (_From.y > 1.5)
#define SPOUT .22
#define POURS 6
#define CLEARS 7

float Rnd(float2 p) { float3 q = frac(float3(p.x, p.y, p.x) * .1031); q += dot(q, q.yzx + 33.33); return frac((q.x + q.y) * q.z); }
float2 Rnd2(float2 p) { float3 q = frac(float3(p.x, p.y, p.x) * float3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); return frac((q.xx + q.yz) * q.zy); }
float Noise(float2 p) { float2 i = floor(p), f = p - i, u = f * f * f * (f * (f * 6. - 15.) + 10.); return lerp(lerp(Rnd(i), Rnd(i + float2(1, 0)), u.x), lerp(Rnd(i + float2(0, 1)), Rnd(i + float2(1, 1)), u.x), u.y); }

// The currents: eddies of many sizes that never press ink together or pull it apart. Called for the corners of a fine net only
float2 Current(float2 p, float seed)
{
    float2 v = float2(0, 0); float k = 1.9, a = 1.;
    for (int i = 0; i < 9; i++) { float n = float(i), t = n * 2.399 + seed * 1.7 + .6 * sin(n * 3.1 + seed); float2 d = float2(cos(t), sin(t)), e = float2(-d.y, d.x); v += e * cos(dot(p, d) * k + n * 1.9 + seed * 5.3 + 1.3 * sin(dot(p, e) * k * .53 + n * 2.7)) * a; k *= 1.36; a *= .88; }
    return v;
}
// p: the screen, 1 high, its middle at 0. Where the ink here was before the eddies got hold of it
float2 Before(float2 p)
{
    float2 q = p; float dt = (.05 + .15 * _Pour) * (FINGERS ? .8 : 1.) / 12.;
    for (int i = 0; i < 12; i++) { float2 m = q - Current(q, _From.w) * dt * .5; q -= Current(m, _From.w) * dt; }
    return q;
}

// foot: how much ink lies in one pixel. What is finer than that is left out
float Cloud(float2 p, float f, int n, float gain, float foot)
{
    p *= f; float a = .5, s = 0., w = 0.;
    for (int k = 0; k < n; k++) { s += a * lerp(.5, Noise(p), smoothstep(.9, .25, foot * f)); w += a; p = float2(1.6 * p.x - 1.2 * p.y, 1.2 * p.x + 1.6 * p.y) + 7.1; f *= 2.; a *= gain; }
    return s / w - .5;
}
// x: how much of a drop is here, y: the light on it
float2 Drops(float2 p, float f, float some, float flocks, float px)
{
    p *= f; float2 i = floor(p - .5), best = float2(0, 0);
    for (int y = 0; y < 2; y++) for (int x = 0; x < 2; x++)
    {
        float2 c = i + float2(x, y); if (Rnd(c * 1.7 + 9.) > some * lerp(1., Rnd(floor(c * .25) + 4.), flocks)) continue;
        float r = .06 + .30 * pow(Rnd(c + 5.1), 4.); float2 d = p - c - .5 - (Rnd2(c + 3.7) - .5) * .5; float m = length(d), k = smoothstep(r, r - px * f * 1.6, m);
        if (k > best.x) best = float2(k, saturate(.55 - dot(d / r, float2(.5, -.6)) * .5) * smoothstep(1.02, .7, m / r) + .9 * smoothstep(.35, .1, length(d / r - float2(-.35, .4))));
    }
    return best;
}
// Cells that swim together and press each other flat. x: how deep inside one, y: how many there are around here
float2 Cells(float2 p, float seed)
{
    float2 i = floor(p), f = p - i, at = float2(0, 0); float a = 9., b = 9.;
    for (int y = -1; y < 2; y++) for (int x = -1; x < 2; x++) { float2 g = float2(x, y); float d = length(g + .5 + (Rnd2(i + g) - .5) * .7 - f) - .30 * Rnd(i + g + 4.); if (d < a) { b = a; a = d; at = i + g; } else b = min(b, d); }
    float ball = .34 * Rnd(at + 11.) - .10 - a, wall = (b - a) * .5 - .035, k = saturate(.5 + .5 * (ball - wall) / .16); return float2(lerp(ball, wall, k) - .16 * k * (1. - k), Noise(at * .28 + seed * 5.) + .35 * Rnd(at + 8.));
}

// No pool is round: k gives each its own shape
float Shape(float turn, float k, float much) { return 1. + much * (.5 * sin(3. * turn + k * 2.1) + .34 * sin(5. * turn + k * 4.7) + .28 * sin(8. * turn + k * 1.3) + .16 * sin(13. * turn + k * 3.9)); }

// The ink on this pixel, in the colours of the screen, and how much of what lies behind it is hidden
float4 Ink(float2 q, float asp, float px)
{
    float2 D = float2(cos(_From.x), sin(_From.x)), N = float2(-D.y, D.x), sun = float2(-.55, .83); float T = _Pour, seed = _From.w, first = _From.z > .5 ? 1. : -1., reach = abs(D.x) * asp * .5 + abs(D.y) * .5, half_ = abs(D.y) * asp * .5 + abs(D.x) * .5, foot = max(length(ddx(q)), length(ddy(q)));
    float long_ = FINGERS ? 1.7 : BLOOM ? 1.1 : 1.3, wild = FINGERS ? .30 : BLOOM ? .24 : .28, diag = length(float2(asp, 1)), gone = saturate(T - 1.);

    // clear water opens the ink in many places, and pushes it aside into veins
    float2 here = q; float open = 9., tight = 1., calm = 1., beside = 0.;
    if (T > 1.) for (int j = CLEARS - 1; j >= 0; j--)
    {
        float n = float(j), from = n * .055, s = saturate((T - 1. - from) / (1. - from)); if (s <= 0.) continue;
        float2 h = Rnd2(float2(n * 3.7 + seed, n + seed * 1.3)), e = (j == 0 ? (h - .5) * float2(.5, .3) : float2(cos(n * 2.4 + seed), sin(n * 2.4 + seed)) * float2(asp * .40, .38) * (.7 + .5 * h.x)), d = q - e;
        float r = length(d), R = diag * (j == 0 ? .36 : .17 + .10 * h.y) * pow(s, .80) * Shape(atan2(d.y, d.x), seed + n * 2.3, .34 * (1. - .5 * s));
        open = min(open, r - R); if (r < R) break; float was = sqrt(max(r * r - R * R, 1e-6)); tight *= r / was; q = e + d / r * was;
    }

    // back through the pours, the last one first
    float now = min(T, 1.06), inside = -9., rim = 9., side = 1., turn = 0.; float2 m = q, grown = q, out_ = D; int got = -1;
    for (int i = POURS - 1; i >= 0; i--)
    {
        float n = float(i), start = n * .12, s = (now - start) / (1. - start); if (s <= 0.) continue;
        float2 h = Rnd2(float2(n * 5.3 + seed, n * 1.9 + seed * 2.1)); float b = half_ * (BLOOM ? (h.x - .5) * .3 : (frac(n * .618 + seed * .37) * 2. - 1.) * .85); float2 c = -D * (reach + SPOUT) + N * b, v = q - c, d = float2(dot(v, D) / long_, dot(v, N));
        float r = length(d), th = atan2(d.y, d.x), whole = length(float2((2. * reach + SPOUT) / long_, half_ + abs(b))) * (i == 0 ? .70 : .46), R0 = lerp(SPOUT / long_ * .7, whole, pow(s, .70)), sh = Shape(th, seed * 1.7 + n * 3.1, wild * (.35 + .65 * s)), R = R0 * sh, gap = r - R;
        float2 o = (D * d.x / long_ + N * d.y) / max(r, 1e-4); if (abs(gap) < rim) { rim = abs(gap); out_ = o; } if (-gap > inside) { inside = -gap; grown = d * whole / R0 + n * 3.3; }
        if (gap < 0.) { got = i; side = (frac(n * .5) < .25 ? first : -first); float end = whole * sh * 1.02, then = sqrt(r * r + max(end * end - R * R, 0.)); m = d / max(r, 1e-4) * then + n * 3.3; grown = d * whole / R0 + n * 3.3; turn = th; break; }
        float k = smoothstep(0., 3.5, gap / (foot * tight)); if (k < calm) { calm = k; beside = (frac(n * .5) < .25 ? first : -first); }
        float was = sqrt(max(r * r - R * R, 1e-6)); tight *= r / was; d *= was / r; q = c + D * d.x * long_ + N * d.y;
    }
    foot *= min(tight, 200.); float aa = max(foot * 1.5, px); float4 none = float4(0, 0, 0, 0);

    if (got < 0) inside += 1.5 * smoothstep(.86, 1., T);

    // drops spatter ahead of it
    if (got < 0 && inside < -.30) return none;
    if (got < 0) { float2 run = Drops(grown + seed * 2., 7., .5, 0., px * 2.); none = float4(first > 0. ? float3(.80, .79, .77) * (.55 + .5 * run.y) : float3(.02, .02, .02) + .30 * run.y * run.y, run.x * smoothstep(-.24, -.03, inside) * smoothstep(1.02, 1., T)); }
    if (got < 0 && inside < -.06) return none;
    float cover = got < 0 ? smoothstep(-aa, 0., inside) : 1.;

    float shade = Cloud(m, 2.3, 4, .55, foot), silk = Cloud(float2(turn * 2.2, length(m - grown) * .5 + length(grown) * .2) + shade * .35, 11., 4, .6, foot * .5), web = Cloud(m + silk * .12 + shade * .2, 11., 5, .7, foot), wet = Cloud(m - seed, 1.3, 2, .5, foot) + .5;
    shade *= calm; silk *= calm; web = lerp(.2, web, calm);      // right beside a newer pool the older ink is pressed into less than a pixel
    float veil = FINGERS ? lerp(.05, .30, wet * wet) : lerp(.10, 1., smoothstep(.34, .72, wet)), soft = max(lerp(.010, .12, veil), foot * 3.);
    float w = side * (1. - 1.9 * smoothstep(.10, .34, Cloud(float2(turn * 1.3, length(grown) * .6) + seed, 2.6, 3, .5, foot) + shade * .25)) * lerp(.15, 1., smoothstep(0., 1., rim / soft));
    w = lerp(.15 * beside, w, calm); float t = w + silk * veil * 1.3 + web * veil * .8, ta = max(foot * 6., .03), tone = smoothstep(-veil - ta, veil + ta, t);
    float3 black = float3(.030, .029, .034) + float3(.16, .16, .17) * smoothstep(.02, .34, silk * .6 + shade * .7), white = float3(.955, .948, .930) - float3(.40, .40, .385) * smoothstep(-.16, .58, -(silk * .45 + shade + (wet - .5) * .7)), col = lerp(black, white, tone);
    col = lerp(col, float3(.07, .07, .075), (1. - smoothstep(0., max(.055, ta * 1.5), abs(t - .02))) * (FINGERS ? .9 : .45));
    col = lerp(col, tone > .5 ? float3(.08, .08, .085) : float3(.9, .895, .88), smoothstep(.055, 0., abs(web + .03)) * veil * (1. - abs(tone * 2. - 1.)) * .55);

    // cells in the black and drops on both grow with the pool they swim in
    if (tone < 1.) { float2 ce = Cells(grown * 7.5 + seed, seed); float deep = ce.x - .5 * smoothstep(FINGERS ? .72 : .92, FINGERS ? .60 : .80, ce.y) - .2 * smoothstep(.08, 0., rim); col = lerp(col, lerp(float3(.36, .36, .365), float3(.84, .83, .81) + shade * .5, smoothstep(0., .15, deep)), smoothstep(0., max(px * 14., foot * 8.), deep) * (1. - tone) * calm); }
    float2 dr = Drops(grown + seed, 11., .40, 1., px * 1.5); col = lerp(col, lerp(float3(.62, .61, .60) * dr.y + .12, float3(.02, .02, .02) + .35 * dr.y * dr.y, tone), dr.x * .9 * calm);

    // a wet lip where one pool lies on another or on the screen
    float lip = smoothstep(.030, .004, rim), light = dot(out_, sun); col += lip * (light > 0. ? .20 * light * light : .10 * light * tone);
    if (got < 3 && inside < .07) col = lerp(col, tone > .5 ? float3(.45, .45, .45) : float3(.02, .02, .02), smoothstep(.05, 0., inside) * (rim == abs(inside) ? .35 : 0.));

    // water thins the ink before it takes it away
    float thin = 1.;
    if (T > 1.) { float ragged = open + Cloud(here + seed, 9., 4, .6, px) * .10 * smoothstep(0., .2, gone) - .40 * pow(gone, 5.), wash = lerp(.006, .20, gone * gone); thin = smoothstep(0., wash + aa, ragged); float edge = smoothstep(.022, .004, abs(ragged - wash * .25)) * .5; col = lerp(col, float3(.30, .30, .31), (1. - thin) * .6); thin = max(thin, edge * step(0., ragged) * (1. - gone)) * smoothstep(1., .9, gone); }
    float shadow = smoothstep(-.05, 0., inside - aa) * .35 * (1. - cover); col = lerp(none.rgb, col, max(cover, step(none.a, .001))); float a = max(cover, none.a);
    return float4(a + shadow > 0. ? col * a / max(a + shadow * (1. - a), 1e-4) : col, (a + shadow * (1. - a)) * thin);
}
