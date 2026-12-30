Shader "BloomGame/Flock"
{
    // What beaten soldiers become. The whole flight is worked out here from the moment and place of birth. Built by FlockView.
    Properties { }
    SubShader
    {
        Tags { "RenderType"="TransparentCutout" "RenderPipeline"="UniversalPipeline" "Queue"="AlphaTest" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float4 _BloomHero;
            struct One { float3 pos; float yaw; float3 vel; float birth; float life, size, tint, kind; };
            StructuredBuffer<One> _Instances;
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; nointerpolation float4 id : TEXCOORD2; float up : TEXCOORD3; };      // id: kind, pigment, seed, age 0..1

            float3 Path(One o, float t, float seed)
            {
                float k = o.kind, drag = k < .5 ? 2.2 : k < 2.5 ? 2.8 : 1.4; float3 p = o.pos + o.vel * (1 - exp(-t * drag)) / drag;
                if (k < .5) p += float3(sin(t * 2.6 + seed * 40) * .55, t * .85 + sin(t * 7 + seed * 9) * .16, cos(t * 2.1 + seed * 23) * .55) * saturate(t * 1.6);      // butterfly: wanders upwards
                else if (k < 2.5) { p.y -= .62 * t * t / (1 + t * .5); p.xz += float2(sin(t * 3.1 + seed * 30), cos(t * 2.7 + seed * 17)) * .34 * saturate(t); p.y = max(p.y, .05 + seed * .06); }      // petal, leaf: sway down to the paper
                else if (k < 3.5) { p.xz = o.pos.xz + o.vel.xz * t * .9; p.y = o.pos.y * saturate(1 - t * 1.2) + 1.9 * sin(saturate(t / o.life) * 3.14159) - .1; }      // fish: one leap
                else if (k < 4.5) { p += float3(o.vel.x, 2.3 + seed, o.vel.z) * t * t * .55; }      // bird: up and away
                else if (k < 5.5) { float s = floor(t * 2.4 + seed * 3), f = smoothstep(.0, .35, frac(t * 2.4 + seed * 3)); float3 from = float3(Hash(float2(s, seed)), Hash(float2(s, seed + 3)) * .8, Hash(float2(s, seed + 7))) - .4, to = float3(Hash(float2(s + 1, seed)), Hash(float2(s + 1, seed + 3)) * .8, Hash(float2(s + 1, seed + 7))) - .4; p += lerp(from, to, f) * 1.5 + float3(0, t * .55, 0); }      // dragonfly: darts and hovers
                else if (k > 6.5) { float u = saturate(t / o.life); p += float3(0, .9 * sin(u * 3.14159), 0); p = lerp(p, _BloomHero.xyz, u * u * (3 - 2 * u) * u); }      // gift: swings out, then home to Sumi
                else p += float3(sin(t * 1.9 + seed * 50) * .5, t * .5 + sin(t * 3.3 + seed * 20) * .2, cos(t * 1.7 + seed * 31) * .5);      // firefly
                return p;
            }

            V Vert(float3 v : POSITION, uint iid : SV_InstanceID)
            {
                One o = _Instances[iid]; V r; float t = _BloomTime - o.birth, u = t / o.life, seed = frac(o.yaw * 7.13 + o.birth), k = o.kind; r.uv = v.xz; r.id = float4(k, o.tint, seed, saturate(u)); r.up = 0;
                if (t < 0 || u >= 1) { r.cs = float4(0, 0, -5, 1); r.ws = 0; return r; }
                float3 at = Path(o, t, seed), go = Path(o, t + .05, seed) - at; float yaw = dot(go.xz, go.xz) > 1e-6 ? atan2(go.x, go.z) : o.yaw, s = o.size * (.35 + .65 * smoothstep(0, .12, t)) * smoothstep(1, k > 6.5 ? .97 : .78, u); float3 p = v; float side = abs(v.x);
                if (k < .5) { float f = sin(t * (17 + 6 * seed) + seed * 20) * .95 + .25; p.y = side * sin(f); p.x *= cos(f); }
                else if (k < 2.5) { float a = t * (2.4 + 3 * seed) + seed * 6, q = sin(t * 2.3 + seed * 12); if (at.y < .14) { a = seed * 6; q = .1; } float2 y = float2(p.y * cos(q) - p.z * sin(q), p.y * sin(q) + p.z * cos(q)); p.y = y.x + side * side * .25; p.z = y.y; yaw = a; }
                else if (k < 3.5) { p.x += sin(v.z * 2.6 - t * 15) * .22 * (1 - v.z) * .5; float a = atan2(go.y, length(go.xz)); p.yz = float2(p.y * cos(a) + p.z * sin(a), p.z * cos(a) - p.y * sin(a)); p.y += v.x * .75; p.x *= .7; }
                else if (k < 4.5) { float f = sin(t * (9 + 3 * seed) + seed * 9) * .75 + .15; p.y = side * sin(f) * (.6 + .4 * side); p.x *= cos(f); }
                else if (k < 5.5) p.y = side * .18 * sin(t * 90 + seed * 9);
                else { float3 cr = UNITY_MATRIX_V[0].xyz, cu = UNITY_MATRIX_V[1].xyz; r.ws = at + (cr * v.x + cu * v.z) * s; r.cs = TransformWorldToHClip(r.ws); return r; }
                float sn, cs; sincos(yaw, sn, cs); r.up = p.y; r.ws = at + float3(p.x * cs + p.z * sn, p.y, -p.x * sn + p.z * cs) * s; r.cs = TransformWorldToHClip(r.ws); return r;
            }

            float Egg(float2 p, float2 c, float2 r, float turn) { p -= c; float s, k; sincos(turn, s, k); p = float2(p.x * k + p.y * s, -p.x * s + p.y * k) / r; return 1 - length(p); }

            float4 Frag(V i) : SV_Target
            {
                float k = i.id.x, seed = i.id.z, e, mark = 0; float2 q = float2(abs(i.uv.x), i.uv.y); float3 pig = _BloomPigments[(uint)i.id.y].rgb;
                if (k < .5)
                {
                    float upper = Egg(q, float2(.50, .34), float2(.52, .34), .55), lower = Egg(q, float2(.36, -.38), float2(.36, .30), -.75), body = min(.07 - q.x, .62 - abs(q.y - .02)) * 4; e = max(max(upper, lower), body);
                    mark = max(step(e, .16), step(q.x, .075)); mark = max(mark, .55 * smoothstep(.05, 0, abs(frac(atan2(q.y + .1, q.x) * 2.6) - .5) - .02) * step(.12, q.x)); float spot = step(length(q - float2(.66, .52)), .085) + step(length(q - float2(.44, -.52)), .07); pig = lerp(pig, float3(1, .95, .85), saturate(spot) * .9); mark *= 1 - saturate(spot);
                }
                else if (k < 1.5) { float w = .62 * sqrt(saturate(1 - i.uv.y * i.uv.y)) * (.62 + .38 * i.uv.y); e = min(w - q.x, .90 - i.uv.y - .22 * saturate(1 - q.x * 5)) * 2; pig = lerp(pig, float3(1, .92, .86), .55 * smoothstep(-.9, .9, i.uv.y) * (.6 + .4 * seed)); mark = .5 * step(e, .07); }
                else if (k < 2.5) { float w = .40 * (1 - i.uv.y * i.uv.y) * (1 - .25 * i.uv.y); e = (w - q.x) * 3; mark = max(step(q.x, .03), .8 * step(e, .12)); mark = max(mark, .4 * step(abs(frac((i.uv.y - q.x) * 4) - .5), .05)); }
                else if (k < 3.5) { float body = Egg(q, float2(0, .25), float2(.26, .68), 0), tail = min((-.28 - i.uv.y) * .55 + .06 - abs(q.x - (-.28 - i.uv.y) * .42), i.uv.y + .98) * 3, fin = Egg(q, float2(.30, .30), float2(.24, .11), -.7); e = max(max(body, tail), fin); float patch_ = step(.52, Noise(i.uv * 2.6 + seed * 30)); pig = lerp(pig, float3(.96, .97, 1), patch_ * step(0, body)); mark = max(.9 * step(e, .10), step(length(q - float2(.10, .72)), .045)); }
                else if (k < 4.5) { float wing = min(.17 * (1 - q.x) + .05 - abs(i.uv.y - .18 + q.x * q.x * .55), 1 - q.x) * 5, body = Egg(q, float2(0, .1), float2(.10, .62), 0), neck = min(.045 - q.x, min(i.uv.y - .4, .98 - i.uv.y)) * 9, tail = min((-.3 - i.uv.y) * .45 + .04 - q.x, i.uv.y + .82) * 4; e = max(max(wing, body), max(neck, tail)); bool crane = i.id.y > 6.5 && i.id.y < 7.5; mark = max(step(e, .10) * .8, crane ? step(.62, q.x) : 0); if (crane && i.uv.y > .82) pig = float3(.75, .05, .04); if (i.id.y > 7.5) pig = float3(.10, .09, .13); }
                else if (k < 5.5) { float a = Egg(q, float2(.52, .34), float2(.50, .10), .12), b = Egg(q, float2(.48, .08), float2(.46, .10), -.16), body = min(.045 - q.x, .85 - abs(i.uv.y + .08)) * 9, head = Egg(q, float2(0, .72), float2(.11, .11), 0); e = max(max(a, b), max(body, head)); pig = lerp(pig, 1, .55 * step(.05, q.x)); mark = max(step(q.x, .02) * .6, .7 * step(e, .12) * step(.06, q.x)); }
                else if (k > 6.5) { float r = length(i.uv); e = .80 - r; bool white = i.id.y > 6.5 && i.id.y < 7.5; pig = white ? lerp(float3(1, .74, .26), float3(1, .99, .94), smoothstep(.62, .40, r)) : lerp(pig, 1, .7 * step(length(i.uv - float2(-.25, .28)), .17)); mark = step(.70, r) * (white ? .75 : .45); }
                else { float r = length(i.uv), pulse = .5 + .5 * sin(_BloomTime * 9 + seed * 40); e = .42 + .18 * pulse - r; pig = lerp(pig * 1.25, 1, smoothstep(.35, .1, r)); }
                clip(e); float3 c = lerp(pig, _BloomInk.rgb, saturate(mark)); c *= .90 + .22 * saturate(i.up + .5);
                return float4(Aerial(c, i.ws, 1), 1);
            }
            ENDHLSL
        }
    }
}
