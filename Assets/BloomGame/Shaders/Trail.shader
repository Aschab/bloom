Shader "BloomGame/Trail"
{
    // What a walk uncovers of the forgotten land, seen from above. Red is the brushed path itself, green how close somebody has been.
    SubShader
    {
        Tags { "RenderPipeline"="UniversalPipeline" }
        Pass
        {
            BlendOp Max Blend One One ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            struct A { float3 p : POSITION; float4 seg : TEXCOORD0; float4 ex : TEXCOORD1; };      // seg: from, to. ex: half width of the stroke, reach of the glow, distance walked, seed
            struct V { float4 cs : SV_POSITION; float2 w : TEXCOORD0; float4 seg : TEXCOORD1; float4 ex : TEXCOORD2; };
            V Vert(A v)
            {
                V o; o.w = v.p.xz; o.seg = v.seg; o.ex = v.ex; float2 c = (v.p.xz - _BloomTrailArea.xy) * _BloomTrailArea.z * 2;
                #if UNITY_UV_STARTS_AT_TOP
                c.y = -c.y;
                #endif
                o.cs = float4(c, .5, 1); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float2 a = i.seg.xy, d = i.seg.zw - a; float len = max(length(d), 1e-3); d /= len; float t = clamp(dot(i.w - a, d), 0, len), m = length(i.w - a - d * t), side = dot(i.w - a, float2(-d.y, d.x)) / i.ex.x, along = i.ex.z + t, seed = i.ex.w;
                float streak = Noise(float2(along * .30 + seed, side * 11 + seed * 5)), coarse = Noise(float2(along * .55 + seed * 3, side * 2.6 + seed)), edge = m / i.ex.x;
                float r = smoothstep(1.02, .80, edge + (coarse - .5) * .55) * smoothstep(.16, .40, streak + (1 - edge) * .60), g = saturate(1 - m / i.ex.y);
                return float4(r, g * g * (3 - 2 * g), 0, 1);
            }
            ENDHLSL
        }
    }
}
