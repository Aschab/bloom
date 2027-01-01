Shader "BloomGame/UiBubbles"
{
    // The way from one thing to the next: bubbles of black and white ink rise, grow until nothing else is left, and shrink away again.
    Properties { [PerRendererData] _MainTex("Shape", 2D) = "white" {} _Full("How much is covered", Range(0,1)) = 0 _Rise("Time since it began", Float) = 0 _Leaves("Going away", Float) = 0 _Seed("Seed", Float) = 1 }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            float _Full, _Rise, _Leaves, _Seed;
            struct V { float4 cs : SV_POSITION; float4 sp : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.cs = UnityObjectToClipPos(p); o.sp = ComputeScreenPos(o.cs); return o; }
            float4 Hash(float2 c, float l) { float3 q = frac(float3(c.xyx + l * 17.3 + _Seed * 3.1) * float3(.1031, .1030, .0973)); q += dot(q, q.yzx + 33.33); float a = frac((q.x + q.y) * q.z), b = frac((q.x + q.z) * q.y); return float4(a, b, frac(a * 57.31 + b * 13.7), frac(b * 71.7 + a * 29.1)); }

            fixed4 Frag(V i) : SV_Target
            {
                float2 uv = i.sp.xy / i.sp.w, p = float2(uv.x * _ScreenParams.x / _ScreenParams.y, uv.y); float px = 1.2 / _ScreenParams.y; float4 col = 0;
                for (int l = 0; l < 5; l++)      // the large ones lie at the back and close the last gaps
                {
                    float n = l == 0 ? 2.6 : l == 1 ? 3.6 : l == 2 ? 5.2 : l == 3 ? 8 : 13, widest = l == 0 ? 1.15 : l == 1 ? .78 : l == 2 ? .58 : l == 3 ? .46 : .36; float2 q = float2(p.x, p.y - _Rise * (.05 + .035 * l)) * n + l * 7.7, cell = floor(q); float rank = -1;
                    for (int y = -1; y < 2; y++) for (int x = -1; x < 2; x++)
                    {
                        float2 c = cell + float2(x, y); float4 h = Hash(c, l); float2 at = c + .5 + (h.xy - .5) * .7, d = q - at; float low = saturate((at.y - l * 7.7) / n), begins = (l == 0 ? .30 : .05 + .06 * (4 - l)) + .22 * h.z + .16 * lerp(low, 1 - low, _Leaves), u = saturate((_Full - begins) / (.94 - begins) * (l == 0 ? 1 : 1.25));
                        float r = widest * (l == 0 ? 1 : .62 + .38 * h.w) * u * (1 + .55 * (1 - u) * u), m = length(d); r *= 1 + .022 * sin(atan2(d.y, d.x) * 3 + h.x * 40 + _Rise * 5); if (m > r || h.w < rank) continue; rank = h.w;
                        bool white = frac(h.x * 7.3 + h.z * 3.1) < .46; float e = m / max(r, 1e-4), edge = smoothstep(r, r - px * n * 1.5, m), grain = .5 + .5 * sin(h.y * 60 + d.x * 9 / max(r, .05)) * sin(d.y * 11 / max(r, .05) + h.x * 20);
                        float3 ink = white ? lerp(float3(.972, .952, .905), float3(.80, .78, .75), smoothstep(.45, 1, e - d.y / max(r, .01) * .25) * .55) : lerp(float3(.045, .040, .055), float3(.165, .155, .185), smoothstep(.55, 1, e - d.y / max(r, .01) * .20) * .7 + .10 * grain);
                        ink = lerp(ink, white ? float3(.10, .09, .11) : float3(.34, .32, .36), smoothstep(.93, .985, e)); float2 s = d / max(r, .01) - float2(-.36, .42); s = float2(s.x * .82 + s.y * .57, s.y * .82 - s.x * .57); ink = lerp(ink, white ? 1 : float3(.93, .91, .87), smoothstep(1, .55, length(s * float2(4.2, 10))) * (white ? .9 : .8));
                        col = float4(lerp(col.a > 0 ? col.rgb : ink, ink, edge), max(col.a, edge));
                    }
                }
                #ifndef UNITY_COLORSPACE_GAMMA
                col.rgb = GammaToLinearSpace(col.rgb);
                #endif
                return col;
            }
            ENDCG
        }
    }
}
