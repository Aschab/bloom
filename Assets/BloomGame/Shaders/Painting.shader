Shader "BloomGame/Painting"
{
    // Draws a composed painting straight into a texture. Everything knows when it is painted, so a timelapse is one number.
    Properties { _Art("Image", 2D) = "white" {} _Sheet("Paper", 2D) = "white" {} }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            Tags { "LightMode"="BloomPainting" } Blend One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            TEXTURE2D(_Art); SAMPLER(sampler_Art); TEXTURE2D(_Sheet); SAMPLER(sampler_Sheet);
            float4 _PaintCanvas;      // aspect, now, paper offset x, y
            struct A { float3 p : POSITION; float4 uv : TEXCOORD0; float4 time : TEXCOORD1; float4 color : COLOR; };      // p.z: kind. uv: along, across, length in widths, seed. time: start, end, tint, width
            struct V { float4 cs : SV_POSITION; float3 p : TEXCOORD0; float4 uv : TEXCOORD1; float4 time : TEXCOORD2; float4 color : COLOR; };
            V Vert(A v)
            {
                V o; o.p = v.p; o.uv = v.uv; o.time = v.time; o.color = v.color; float2 c = float2(v.p.x / _PaintCanvas.x, v.p.y) * 2 - 1;
                #if UNITY_UV_STARTS_AT_TOP
                c.y = -c.y;
                #endif
                o.cs = float4(c, .5, 1); return o;
            }
            float3 Paper(float2 p) { return SAMPLE_TEXTURE2D(_Sheet, sampler_Sheet, p / _PaintCanvas.x + _PaintCanvas.zw).rgb; }

            float4 Frag(V i) : SV_Target
            {
                int kind = (int)round(i.p.z); float3 paper = Paper(i.p.xy); if (kind == 6) return float4(paper, 1);
                float t = saturate((_PaintCanvas.y - i.time.x) / max(i.time.y - i.time.x, 1e-4)); clip(t - 1e-4);
                float2 p = i.p.xy; float u = i.uv.x, v = i.uv.y, len = i.uv.z, seed = i.uv.w, edge = min(v, 1 - v) * 2, a = 0; float3 c = i.color.rgb; float2 q = p + seed * 3.17;
                float ends = min(u, t - u) * len;
                if (kind == 0)      // dry brush: bristles run out of ink along the stroke
                {
                    float n = clamp(i.time.w * 900, 3, 38), s = Noise(float2(u * len * .30 + seed, v * n + seed * 7)), rough = Noise(float2(u * len * .8 + seed * 3, v * n * .3));
                    float wide = saturate((i.time.w - .012) / .02);      // broad strokes run drier and end more raggedly than petals and leaves
                    float dry = .10 + .17 * wide + (.34 + .12 * wide) * u * saturate(len / 9), tip = (.05 + (.55 + 1.3 * wide) * Noise(float2(seed * 5, v * n * .7))) * saturate(len / 6);
                    a = smoothstep(dry - .12, dry + .14, s * .6 + rough * .4 + edge * .3) * smoothstep(0, .28, edge) * smoothstep(0, .12, ends - tip * step(.02, u) * step(u, t) * (1 - smoothstep(0, 1.4 + 1.4 * wide, (t - u) * len)));
                    c = lerp(c * .62, c * 1.12, smoothstep(.2, .8, s));
                }
                else if (kind == 1)      // wet wash: blooming edge where pigment pools
                {
                    float e = min(edge, ends * .8) + (Fbm(q * 11) - .5) * 1.05, pool = smoothstep(.08, .22, e) * (1 - smoothstep(.22, .55, e));
                    a = smoothstep(.06, .24, e) * (.62 + .55 * Fbm(q * 5 + 9)) + pool * .28; c *= 1 - pool * .25;
                }
                else if (kind == 2) { float w = max(fwidth(v) * 2, .22); a = smoothstep(0, w, edge) * smoothstep(0, .25, ends + .12) * (.84 + .16 * Noise(q * 60)); }
                else if (kind == 3) { a = smoothstep(0, 1, edge + (Fbm(q * 3) - .5) * .8) * (.7 + .5 * Fbm(q * 6 + 4)) * smoothstep(0, 1.2, ends); c *= paper / _BloomPaper.rgb; }
                else if (kind == 4)
                {
                    float2 d = i.uv.xy * 2 - 1; float r = length(d) + (Fbm(q * 13) - .5) * .16 * saturate(i.time.w * 14), aa = max(fwidth(r), .03);
                    a = 1 - smoothstep(1 - aa * 2, 1, r); a *= .80 + .3 * Fbm(q * 9) * step(.02, i.time.w); a += smoothstep(.80, .95, r) * a * .25; a *= step(r, t * 1.3);
                }
                else      // an image, wiped in along the brush
                {
                    float4 s = SAMPLE_TEXTURE2D(_Art, sampler_Art, i.uv.xy); float hi = max(s.r, max(s.g, s.b)), lo = min(s.r, min(s.g, s.b)), sat = hi > 0 ? (hi - lo) / hi : 0;
                    c = lerp(s.rgb, i.color.rgb * hi * 1.2, smoothstep(.25, .6, sat) * i.time.z) * lerp(1, paper, .85);
                    float front = i.uv.y * .55 + (seed > 500 ? i.uv.x : 1 - i.uv.x) * .45 + (Fbm(p * 9 + seed) - .5) * .45; a = s.a * smoothstep(0, .16, t * 1.45 - .02 - front);
                }
                a = saturate(a) * i.color.a; c *= lerp(1, paper / max(_BloomPaper.rgb, .1), .5);
                return float4(c * a, a);
            }
            ENDHLSL
        }
    }
}
