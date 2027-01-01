Shader "BloomGame/Birth"
{
    // The strokes that paint Sumi. Pass 0 writes the canvas, pass 1 shows the ink that lands beside her, and how it dries away.
    Properties { _Mirror("Reflection", Float) = 0 _Test("Depth test: 8 always, 4 behind what is nearer", Float) = 8 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Common.hlsl"
        #include "Birth.hlsl"
        ENDHLSL
        Pass
        {
            Name "Canvas" Tags { "LightMode"="Canvas" } BlendOp Min Blend One One ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct A { float3 p : POSITION; float4 uv : TEXCOORD0; float3 ex : TEXCOORD1; };      // uv: along, across, length, seed. ex: when it begins, how long it takes, channel
            struct V { float4 cs : SV_POSITION; float4 uv : TEXCOORD0; float3 ex : TEXCOORD1; };
            V Vert(A v)
            {
                V o; o.uv = v.uv; o.ex = v.ex; float2 c = float2(v.p.x, v.p.y + BirthLow - BirthSize * .5) / (BirthSize * .5);
                #if UNITY_UV_STARTS_AT_TOP
                c.y = -c.y;
                #endif
                o.cs = float4(c, .5, 1); return o;
            }
            float4 Frag(V i) : SV_Target
            {
                float streak, a = Bristles(i.uv.xy, i.uv.z * 3, i.uv.w, 1, -.16, 0, streak), when = a < .06 ? 99 : i.ex.x + i.ex.y * pow(i.uv.x, .8) + (1 - a) * .14; uint c = (uint)(i.ex.z + .5);
                return float4(c == 0 ? when : 99, c == 1 ? when : 99, c == 2 ? when : 99, c == 3 ? when : 99);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Ink" Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite On ZTest [_Test] Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            float _Mirror;
            struct V { float4 cs : SV_POSITION; float2 at : TEXCOORD0; };
            V Vert(float3 p : POSITION)
            {
                V o; o.at = p.xy; float3 ws = float3(p.x + _BloomBirth.x, _Mirror > 0 ? -p.y : p.y, _BloomBirth.y), to = ws - _WorldSpaceCameraPos; o.cs = TransformWorldToHClip(_WorldSpaceCameraPos + to * (1 + 1.2 / length(to))); return o;      // behind her, but at the same place in the picture
            }
            float4 Frag(V i) : SV_Target
            {
                clip(i.at.y); float4 age = _BloomBirth.z - Canvas(i.at); float n = Noise(i.at * float2(26, 9)) * .6 + Noise(i.at * 61) * .4;
                float4 dry = saturate((age - .22) / 1.25), ink = smoothstep(0, .03, age) * smoothstep(dry * 1.15 - .15, dry * 1.15, n + .02) * (1 - dry * dry); float white = max(ink.r, max(ink.g, ink.b));
                float3 c = lerp(float3(.93, .91, .86) * (.80 + .28 * n), float3(.62, .045, .03) * (.85 + .4 * n), ink.a * (1 - white * .35)); float a = max(white * .92, ink.a); clip(a - .01);      // writes depth, or the sky would cover it
                return float4(c, a * (_Mirror > 0 ? .55 * smoothstep(2.2, .1, i.at.y) : 1));
            }
            ENDHLSL
        }
    }
}
