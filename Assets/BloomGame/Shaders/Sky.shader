Shader "BloomGame/Sky"
{
    Properties { _Sun("Sun", Color) = (.80,.13,.09,1) _Eclipse("Eclipse", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float4 _Sun; float _Eclipse;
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
                if (_Eclipse > 0)      // the wolf has the moon: a black disc with a burning edge, and a darker sky
                {
                    c *= lerp(1, float3(.62, .56, .66), _Eclipse * smoothstep(0, .35, d.y + .1)); float ring = exp(-abs(a - .097) * 90), glow = exp(-max(0, a - .097) * 9);
                    c = lerp(c, float3(.03, .02, .035), smoothstep(.0975, .0945, a) * _Eclipse); c += (ring * float3(1, .55, .16) + glow * float3(.30, .10, .04) * step(.095, a)) * _Eclipse;
                }
                c *= .97 + .05 * Noise(i.cs.xy * .6);
                return float4(Drain(c, 0), 1);
            }
            ENDHLSL
        }
    }
}
