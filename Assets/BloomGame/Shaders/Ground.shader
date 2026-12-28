Shader "BloomGame/Ground"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BloomPaint); SAMPLER(sampler_BloomPaint); float4 _BloomPaintArea;       // half size, texel
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 Frag(V i) : SV_Target
            {
                float2 w = i.ws.xz;
                float fibre = Noise(float2(w.x * 9 + w.y * 2, w.y * 1.6)) * .5 + Noise(float2(w.x * 1.8, w.y * 11 - w.x)) * .5;
                float wash = Fbm(w * .055 + 11), blot = Fbm(w * .32);
                float3 paper = _BloomPaper.rgb * (.90 + .10 * fibre) * lerp(1, .84, smoothstep(.5, .78, wash));
                paper = lerp(paper, paper * float3(.70, .66, .66), smoothstep(.60, .74, blot) * .35);
                float2 uv = w / (_BloomPaintArea.x * 2) + .5; float t = _BloomPaintArea.y;
                float2 bleed = (float2(Noise(w * 2.6), Noise(w * 2.6 + 40)) - .5) * t * 5;
                float4 p = SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed);
                float around = (SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed + float2(t * 3, 0)).a + SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed - float2(t * 3, 0)).a
                    + SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed + float2(0, t * 3)).a + SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed - float2(0, t * 3)).a) * .25;
                float rim = saturate((p.a - around) * 2.6);                                  // pigment gathers where a wet edge dries
                float grain = lerp(.80, 1.12, Fbm(w * 3.1));
                float inside = all(abs(uv - .5) < .5);
                float3 col = lerp(paper, p.rgb * grain * lerp(1, fibre + .45, .35), saturate(p.a * (.80 + .25 * fibre)) * inside);
                col *= 1 - rim * .45;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float sh = smoothstep(.35, .65, sun.shadowAttenuation + (fibre - .5) * .35);
                col *= lerp(float3(.56, .53, .62), 1, sh);
                return float4(Aerial(col, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float4 Vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            float4 Frag(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }
    }
}
