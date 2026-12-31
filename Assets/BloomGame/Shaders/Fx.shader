Shader "BloomGame/Fx"
{
    // Drops, petals, enemy warnings, rings and lights. _Kind: 0 drop, 1 petal, 2 warning, 3 light, 4 light on a particle
    Properties { _Kind("Kind", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float _Kind;
            struct A { float3 p : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; float4 ex : TEXCOORD1; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 uv : TEXCOORD1; float4 ex : TEXCOORD2; float4 color : COLOR; };      // warnings: uv = -1..1, progress, shape; ex = half size in metres, 1 low or 2 mirrored, angle or ring radius
            V Vert(A v) { V o; o.ws = TransformObjectToWorld(v.p); o.uv = v.uv; o.ex = v.ex; o.color = v.color; o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 Frag(V i) : SV_Target
            {
                if (_Kind < 1.5)
                {
                    float2 d = i.uv.xy * 2 - 1; float a;
                    if (_Kind < .5) a = smoothstep(1, .82, length(d)); else a = smoothstep(1, .85, length(float2(d.x * (1.9 - d.y * .6), d.y)));
                    return float4(Aerial(i.color.rgb * (.85 + .3 * i.uv.y), i.ws, 1), a * i.color.a * smoothstep(1.2, 2.8, distance(i.ws, _WorldSpaceCameraPos)));      // nothing small covers the lens
                }
                if (_Kind > 2.5)      // a small light: a hot core in a wide soft halo
                {
                    float r = length(_Kind > 3.5 ? i.uv.xy * 2 - 1 : i.uv.xy), core = smoothstep(.20, .06, r), halo = exp(-r * r * 5) * saturate(1 - r); return float4(lerp(i.color.rgb, 1, core * .75), saturate(core + halo * .55) * i.color.a);
                }
                float2 d = i.uv.xy, half_ = i.ex.xy; float p = i.uv.z, kind = i.uv.w, disc = length(d);
                if (kind > 4.5)      // smoke or mist: puffs that climb, spread and lean with the wind. Fog does not hide it
                {
                    float up = (d.y + 1) * .5, seed = i.ex.w, t = _BloomTime * .11, sway = (Noise(float2(up * 3.2 - t * 1.6, seed)) - .5) * 1.1 * up, wide = lerp(.20, .92, pow(up, .50)), x = (d.x + sway) / wide, rise = up * i.ex.x / i.ex.y * .5 - t * 3.4;
                    float puff = Noise(float2(x * 1.2 + seed, rise)) * .6 + Noise(float2(x * 2.9 + seed * 3, rise * 2.3)) * .4, a = smoothstep(1, .30, abs(x) + (.5 - puff) * 1.5) * smoothstep(.26, .56, puff + .20 * (1 - up)) * smoothstep(1, .38, up) * smoothstep(0, .02, up);
                    return float4(Drain(lerp(i.color.rgb, lerp(_BloomPaper.rgb, i.color.rgb, .35), smoothstep(.45, .75, puff) * .7), 0), a * i.color.a);
                }
                // Everything below is measured in metres from the border, so a wide lane and a small disc get the same line. m > 0 is inside.
                float m, fill = 0, ang = atan2(d.x, d.y);
                if (kind < .5) { m = (1 - disc) * half_.x; fill = step(disc, p); }
                else if (kind < 1.5) { m = min((1 - abs(d.x)) * half_.x, (1 - abs(d.y)) * half_.y); fill = step((d.y + 1) * .5, p); }
                else if (kind < 2.5) { m = min((1 - disc) * half_.x, i.ex.w >= 3.1 ? 99 : disc * half_.x * sin(clamp(i.ex.w - abs(ang), -1.5, 1.5))); fill = step(disc, p); }
                else if (kind < 3.5) { m = half_.y - abs(disc * half_.x - i.ex.w); fill = p; float gap = frac(i.ex.z) * 3.4907; if (gap > .01) m = min(m, (abs(ang) - gap) * disc * half_.x); }      // the quad looks towards the opening
                else { m = (1 - disc) * half_.x; fill = step(frac(ang / 6.28318 + 1), p) * step(m, 1.1); }
                float px = fwidth(m) * 1.2, line_ = smoothstep(-px, 0, m) * smoothstep(.13 + px, .13, m), thin = smoothstep(.26 - px, .26, m) * smoothstep(.32 + px, .32, m), body = smoothstep(-px, px, m);
                if (kind > 3.5) { float dash = step(.35, frac(ang * 24 / 6.28318 + _BloomTime * .05)); return float4(i.color.rgb, max(line_ * dash * .8, max(fill * body * .85, exp(-m * .9) * body * .22)) * i.color.a); }
                float low = i.ex.z > .5 && i.ex.z < 1.5 ? 1 : 0, mirror = i.ex.z > 1.5 ? 1 : 0, hot = smoothstep(.86, 1, p);
                if (low > 0) { float waves = smoothstep(.55, .75, sin((kind < 2.5 ? disc * half_.x : m) * 5 - _BloomTime * 7)); thin = max(thin, waves * .55 * body); }      // rolling lines: this one can be jumped
                float3 c = lerp(lerp(float3(.86, .07, .05), float3(.93, .52, .06), low), float3(.20, .22, .72), mirror); float a = max(max(line_, thin * .8), fill * body * lerp(.20, .44, p)); a = max(a, body * .10); if (min(i.color.r, min(i.color.g, i.color.b)) < .95) { float wave = kind > 2.5 ? hot : 0, foam = smoothstep(.55, .8, Noise(float2(ang * 9, m * 3 - _BloomTime * 3))); c = lerp(lerp(i.color.rgb, 1, foam * .55 * wave), c, max(line_, thin * .6) * (1 - wave)); a = max(a, body * lerp(.34, .88, wave)); hot *= 1 - wave; }      // coloured ink
                return float4(lerp(c, float3(1, .85, .55), hot * .6), a * i.color.a);
            }
            ENDHLSL
        }
    }
}
