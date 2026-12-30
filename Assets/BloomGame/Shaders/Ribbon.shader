Shader "BloomGame/Ribbon"
{
    // Ink on its way to the brush. All strokes are one mesh, so every vertex knows its own pigment.
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+5" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            struct A { float3 p : POSITION; float4 uv : TEXCOORD0; float2 ex : TEXCOORD1; };      // uv: along (1 is the head), across, length, seed. ex: pigment, alpha
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 uv : TEXCOORD1; float2 ex : TEXCOORD2; };
            V Vert(A v) { V o; o.ws = v.p; o.uv = v.uv; o.ex = v.ex; o.cs = TransformWorldToHClip(v.p); return o; }
            float4 Frag(V i) : SV_Target
            {
                float along = (1 - i.uv.x) * i.uv.z, y = i.uv.y, seed = i.uv.w, edge = min(y, 1 - y) * 2, s = Noise(float2(along * .8 + seed, y * 7 + seed * 5)) * .65 + Noise(float2(along * 1.9 + seed * 3, y * 15)) * .35, dry = smoothstep(.10, .95, 1 - i.uv.x);
                float a = smoothstep(.02, .30, edge - .24 * Noise(float2(along * 1.6, seed + y * 2))) * smoothstep(dry * .72 - .10, dry * .72 + .14, s + edge * .16); uint p = (uint)(i.ex.x + .5); float3 pig = _BloomPigments[p].rgb;
                float3 c = lerp(pig * .62, pig * 1.12, smoothstep(.28, .66, s)); if (p == 7) c = lerp(float3(1, .97, .88), float3(.92, .66, .24), smoothstep(.55, .85, s * .6 + (1 - edge) * .5)); if (p == 8) c += smoothstep(.70, .92, s) * .12;
                c = lerp(c, 1, smoothstep(.80, 1, i.uv.x) * smoothstep(.45, .8, s) * .35);
                return float4(Aerial(c, i.ws, 1), saturate(a * 1.15) * i.ex.y * smoothstep(.7, 2, distance(i.ws, _WorldSpaceCameraPos)));
            }
            ENDHLSL
        }
    }
}
