Shader "BloomGame/Backdrop"
{
    // A painted picture that stands far away: mountains, a temple, a waterfall. Mist covers its foot.
    Properties { [NoScaleOffset] _Paint("Picture", 2D) = "white" {} _Mist("Mist: strength, height of the foot", Vector) = (.45, .22, 0, 0) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-100" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            TEXTURE2D(_Paint); SAMPLER(sampler_Paint); float4 _Mist;
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float2 uv : TEXCOORD1; };
            V Vert(float3 p : POSITION, float2 uv : TEXCOORD0) { V o; o.ws = TransformObjectToWorld(p); o.uv = uv; o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 Frag(V i) : SV_Target
            {
                float4 t = SAMPLE_TEXTURE2D(_Paint, sampler_Paint, i.uv); float drift = Fbm(float2(i.uv.x * 5 + _BloomTime * .012, i.uv.y * 9)), foot = smoothstep(_Mist.y + .22, _Mist.y - .10, i.uv.y + (drift - .5) * .30);
                float3 c = Recolour(t.rgb + float3(.015, .055, .15) * (1 - t.g), i.ws); c = lerp(c, _BloomPaper.rgb, saturate(_Mist.x + foot)); float a = t.a * smoothstep(1, .35, foot * .9);
                if (_BloomVoid.x > 0) a *= max(1 - _BloomVoid.x, smoothstep(0, 60, _BloomVoid.y - 210 - i.ws.y * .5));
                return float4(Drain(c, 0), a);
            }
            ENDHLSL
        }
    }
}
