// Black and white ink poured over each other. Nothing is remembered between two frames: every spot asks where its ink was before it was carried and stirred, and is painted as that.
// _From: the side it comes from (an angle), 0 a tide with frayed edges, 1 round fingers, 2 a bloom out of a corner, which ink comes first (0 black, 1 white), a seed. _Pour: 0 nothing, 1 everything is covered, 2 gone again.
float4 _From; float _Pour;
#define FINGERS (_From.y > .5 && _From.y < 1.5)
#define BLOOM (_From.y > 1.5)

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
// p: the screen, 1 high, its middle at 0. xy: where the ink here came from, zw: the same when it was stirred only a little
float4 Before(float2 p)
{
    float2 D = float2(cos(_From.x), sin(_From.x)), q = p - D * 1.15 * _Pour, early = q; float dt = (.14 + .17 * _Pour) * (FINGERS ? .8 : 1.) / 12.;
    for (int i = 0; i < 12; i++) { float2 m = q - Current(q, _From.w) * dt * .5; q -= Current(m, _From.w) * dt; if (i == 2) early = q; }
    return float4(q, early);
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

// The ink on this pixel, in the colours of the screen, and how much of what lies behind it is hidden
float4 Ink(float2 p, float2 q, float2 early, float asp, float px)
{
    float2 D = float2(cos(_From.x), sin(_From.x)), N = float2(-D.y, D.x); float T = _Pour, seed = _From.w, way = _From.z > .5 ? 1. : -1., reach = abs(D.x) * asp * .5 + abs(D.y) * .5, foot = max(length(ddx(q)), length(ddy(q)));
    float2 r = q + D * 1.15 * T, c = r + D * (reach + .1); float along = BLOOM ? length(c) - .1 : dot(r, D) + reach, across = BLOOM ? atan2(dot(c, N), dot(c, D)) * 1.5 : dot(q, N), whole = BLOOM ? length(float2(asp, 1)) * .5 + reach : 2. * reach;

    // where it begins and where it ends. The last terms see to it that nothing is left open at 1 and nothing is left behind at 2
    float go = saturate(T), gone = saturate(T - 1.), front = lerp(-.10, whole + .50, lerp(go, smoothstep(0., 1., go), .5)), tail = lerp(-.50, whole + .42, lerp(gone, smoothstep(0., 1., gone), .5)), loose = lerp(.5, 1., smoothstep(0., .25, T) * smoothstep(2., 1.75, T));
    float tongue = Cloud(float2(across, T * .11) + seed * 3.7, BLOOM || FINGERS ? 2.6 : 1.3, 2, .35, foot) * (FINGERS ? 1.6 : BLOOM ? 1.5 : .6) + Cloud(q + seed, 3.1, 3, .5, foot) * (FINGERS ? .12 : .45);
    float inside = min(front - along, along - tail) + tongue * loose - .8 * smoothstep(.12, 0., T) + 2. * smoothstep(.76, 1., T) * smoothstep(1.24, 1., T) - 1.6 * smoothstep(1.76, 2., T);

    // drops run ahead of it
    if (inside < -.35) return float4(0, 0, 0, 0); float4 none = float4(0, 0, 0, 0);
    if (inside < .30) { float2 run = Drops(p - D * 1.44 * T + seed * 2., 9., .55, 0., px); none = float4(way > 0. ? float3(.80, .79, .77) * (.55 + .5 * run.y) : float3(.02, .02, .02) + .30 * run.y * run.y, run.x * smoothstep(-.30, -.03, inside)); if (inside < -.24) return none; }

    float shade = Cloud(q, 2.3, 4, .55, foot), silk = Cloud(float2(dot(q, D) * .35, dot(q, N)) + shade * .5, 26., 4, .6, foot * .7), web = Cloud(q + silk * .12 + shade * .2, 11., 5, .7, foot), wet = Cloud(q - seed, 1.3, 2, .5, foot) + .5;
    if (!FINGERS) inside += Cloud(q + web * .10, 9., 6, .66, foot) * (BLOOM ? .34 : .26) * loose;
    float aa = max(foot * (FINGERS ? 1.6 : 2.4), .0008), cover = smoothstep(-aa, aa, inside);

    // one ink behind the other and over it. In some places the border is sharp, in others they have run into each other
    float body = (front - along) * (FINGERS ? 1. : 1.35) - .12 + Cloud(q + seed * 2., 1.5, 3, .5, foot) * 3.1 + (silk + shade) * .3, w = cos(max(body, -.2) * 2.98) * way, veil = FINGERS ? lerp(.05, .30, wet * wet) : lerp(.10, 1., smoothstep(.30, .70, wet));
    float t = w + silk * veil * 1.5 + web * veil * .8, ta = max(foot * 9., .02), tone = smoothstep(-veil - ta, veil + ta, t);
    float3 black = float3(.030, .029, .034) + float3(.16, .16, .17) * smoothstep(.02, .34, silk * .6 + shade * .7), white = float3(.955, .948, .930) - float3(.40, .40, .385) * smoothstep(-.16, .58, -(silk * .45 + shade + (wet - .5) * .7)), col = lerp(black, white, tone);
    col = lerp(col, float3(.07, .07, .075), (1. - smoothstep(0., max(.055, ta * 1.5), abs(t - .02))) * (FINGERS ? .9 : .45));
    col = lerp(col, tone > .5 ? float3(.08, .08, .085) : float3(.9, .895, .88), smoothstep(.055, 0., abs(web + .03)) * veil * (1. - abs(tone * 2. - 1.)) * .55);

    float by = smoothstep(.95, .35, abs(w + .45));
    if (by * (1. - tone) > 0.) { float2 ce = Cells(early * 9.5 + seed, seed); float deep = ce.x - .5 * smoothstep(FINGERS ? .72 : .92, FINGERS ? .60 : .80, ce.y) - .35 * (1. - by); col = lerp(col, lerp(float3(.36, .36, .365), float3(.84, .83, .81) + shade * .5, smoothstep(0., .15, deep)), smoothstep(0., px * 14., deep) * (1. - tone)); }
    float2 dr = Drops(early + seed, 13., .40, 1., px * 1.2); col = lerp(col, lerp(float3(.62, .61, .60) * dr.y + .12, float3(.02, .02, .02) + .35 * dr.y * dr.y, tone), dr.x * .9);
    col = lerp(col, tone > .5 ? float3(.45, .45, .45) : float3(.02, .02, .02), smoothstep(.07, 0., inside) * (FINGERS ? .55 : .30));

    float shadow = smoothstep(-.05, 0., inside - aa) * .35 * (1. - cover); col = lerp(none.rgb, col, max(cover, step(none.a, .001))); float a = max(cover, none.a);
    return float4(a + shadow > 0. ? col * a / max(a + shadow * (1. - a), 1e-4) : col, a + shadow * (1. - a));
}
