#ifndef BLOOM_GOO_BODY
#define BLOOM_GOO_BODY
struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 q : TEXCOORD2; float4 fx : TEXCOORD3; float heat : TEXCOORD4; float2 look : TEXCOORD5; };      // q: the place on the resting body. fx: flash, dissolve, pigment, how much is covered (an eye: how far it is open)
float3 right_(float3 ws) { float3 d = _WorldSpaceCameraPos - ws; return normalize(float3(-d.z, 0, d.x)); }

/// The line a strand follows: out of the body, curling more towards its end, pulled down by its weight. t: 0 at the root
float3 Line(Strand s, float t)
{
    float3 a = normalize(cross(s.dir, abs(s.dir.y) > .9 ? float3(1, 0, 0) : float3(0, 1, 0))), b = cross(s.dir, a); float curl = .34 * pow(t, 1.35) * s.len * (1 + s.lash * .5), beat = _BloomTime * (2.1 + 2.6 * s.lash) + s.phase;
    return s.root + s.dir * (s.len * t * (1 - .12 * t)) + a * (curl * (sin(beat - t * 4.6) + .45 * sin(beat * 1.9 + t * 7))) + b * (curl * cos(beat * .83 + s.seed - t * 3.9)) - float3(0, 1, 0) * (s.sag * s.len * t * t);
}

V Vert(Attributes v)
{
    V o; o.heat = 0; o.look = 0;
    #if defined(_STRAND)
    Strand s = _Strands[v.iid]; float t = v.positionOS.z; float3 at = Line(s, t), on = normalize(Line(s, t + .03) - at + s.dir * 1e-4), a = normalize(cross(on, abs(on.y) > .95 ? float3(1, 0, 0) : float3(0, 1, 0))), b = cross(on, a);
    float bead = 1 + .45 * sin(t * 17 - _BloomTime * 3.2 + s.seed * 5) * smoothstep(.1, .5, t), r = s.wide * (pow(saturate(1 - t), .75) * bead + 1.5 * exp(-t * 11)); o.n = a * v.positionOS.x + b * v.positionOS.y; o.ws = at + o.n * r; o.ws.y = max(o.ws.y, .03 + .02 * s.seed); o.q = v.positionOS; o.fx = float4(_Flash.a, _Dissolve, 0, 1); o.heat = 0;
    #elif defined(_EYE)
    Strand s = _Strands[v.iid]; float3 view = normalize(_WorldSpaceCameraPos - s.root); o.n = normalize(s.dir * .75 + view); float3 x = normalize(cross(float3(0, 1, 0), o.n)), y = cross(o.n, x); o.ws = s.root + o.n * s.wide + (x * v.positionOS.x + y * v.positionOS.y * .9) * s.len; o.q = float3(v.positionOS.xy, s.seed);
    float blink = smoothstep(0, .05, abs(frac(_BloomTime * (.13 + .07 * frac(s.seed * 7)) + s.seed) - .5) - .012); float3 to = normalize(_BloomHero.xyz - s.root); o.look = float2(dot(to, x), dot(to, y)) * .26; o.fx = float4(0, _Dissolve, 0, s.lash * blink);
    #else
    Point p = Fetch(v); float amount = _Amount, big = 1; o.q = _Rested > 0 ? v.rest : v.positionOS; o.fx = p.fx;
    #if defined(_CROWD)
    Agent g = _Instances[v.iid]; amount = _Covered > 0 ? _Covers[(uint)v.bone.x] : g.spare; amount *= 1 - g.dissolve; big = g.scale; o.heat = g.threat;
    #endif
    float t = smoothstep(0, .42, Cover(o.q, amount)), blob = Noise3(o.q * _Grain * 1.9 + float3(3, _BloomTime * .4, 7) + _Seed), hang = smoothstep(.56, .84, Noise3(float3(o.q.x, .3, o.q.z) * _Grain * 2.4 + 17 + _Seed)) * saturate(.7 - normalize(p.n).y);
    o.n = normalize(p.n); o.ws = p.ws + o.n * (t * _Thick * big * (.30 + 2.1 * blob * blob) * (.92 + .08 * sin(_BloomTime * 2.6 + _Seed)) + .008 * big); o.ws.y = max(o.ws.y - t * hang * _Thick * big * 3.4 * (.65 + .35 * sin(_BloomTime * 1.2 + blob * 9)), min(p.ws.y, .03)); o.fx.w = amount;
    #endif
    o.cs = TransformWorldToHClip(o.ws); return o;
}
#endif
