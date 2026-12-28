Shader "BloomGame/Sky"
{
    Properties { _Sun("Sun", Color) = (.80,.13,.09,1) }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float4 _Sun;
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(float3 p : POSITION) { V o; o.cs = TransformObjectToHClip(p); o.d = p; return o; }
            float4 Frag(V i) : SV_Target
            {
                float3 d = normalize(i.d); float h = saturate(d.y); float2 q = float2(atan2(d.x, d.z) * 2.2, d.y * 5);
                float cloud = Fbm(q * float2(.9, 2.2) + 5 + Fbm(q * 1.7) * .8);
                float3 c = _BloomPaper.rgb * lerp(1, .88, h);
                c = lerp(c, c * float3(.72, .69, .72), smoothstep(.50, .78, cloud) * smoothstep(.02, .25, h) * .55);
                float3 s = normalize(float3(-.32, .30, 1)); float a = acos(saturate(dot(d, s)));
                float disc = smoothstep(.098, .094, a + (Noise(q * 7) - .5) * .004) * (1 - .45 * smoothstep(.45, .75, cloud));
                c = lerp(c, _Sun.rgb * (.82 + .3 * Noise(q * 9)), disc * .92);
                c *= .97 + .05 * Noise(i.cs.xy * .6);
                return float4(c, 1);
            }
            ENDHLSL
        }
    }
}
