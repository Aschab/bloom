Shader "BloomGame/Sky"
{
    Properties { _Sun("Sun", Color) = (.80,.13,.09,1) _Eclipse("Eclipse", Range(0,1)) = 0 _Night("Night", Range(0,1)) = 0 }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" } Cull Off ZWrite Off
        Pass
        {
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float4 _Sun; float _Eclipse, _Night;
            float4 _BloomLast, _BloomLastSun; float _BloomLastNight;      // the sky of a last stroke. Its colour and how far it has come; where its sun stands, and how large
            struct V { float4 cs : SV_POSITION; float3 d : TEXCOORD0; };
            V Vert(float3 p : POSITION) { V o; o.cs = TransformObjectToHClip(p); o.d = p; return o; }
            float4 Frag(V i) : SV_Target
            {
                if (_BloomVoid.x >= 1 && _BloomVoid.y <= -20) return float4(Drain(float3(.0015, .0015, .002), 0), 1);      // no light on its way yet
                float3 d = normalize(i.d); float h = saturate(d.y); float2 q = float2(atan2(d.x, d.z) * 2.2, d.y * 5);
                float cloud = Fbm(q * float2(.9, 2.2) + 5 + Fbm(q * 1.7) * .8);
                float3 c = _BloomPaper.rgb * lerp(1, .88, h);
                c = lerp(c, c * float3(.72, .69, .72), smoothstep(.50, .78, cloud) * smoothstep(.02, .25, h) * .55);
                c *= lerp(1, lerp(float3(.98, .98, 1), float3(.46, .50, .68), smoothstep(-.02, .45, d.y)), _Night); float star = step(.9965, Hash(floor(q * 46))) * smoothstep(.12, .3, h) * _Night; c = lerp(c, float3(1, .97, .86), star * (.5 + .5 * sin(_BloomTime * 2 + Hash(floor(q * 46) + 3) * 40)));
                float3 s = normalize(float3(-.32, .30, 1)); float a = acos(saturate(dot(d, s)));
                float disc = smoothstep(.098, .094, a + (Noise(q * 7) - .5) * .004) * (1 - .45 * smoothstep(.45, .75, cloud)) * saturate(1 - _BloomLast.w * 5);
                c = lerp(c, _Sun.rgb * (.82 + .3 * Noise(q * 9)), disc * .92); c += exp(-max(0, a - .094) * 7) * float3(.34, .33, .26) * _Night * (1 - _Eclipse);
                if (_Eclipse > 0)      // the wolf has the moon: a black disc with a burning edge, and a darker sky
                {
                    c *= lerp(1, float3(.62, .56, .66), _Eclipse * smoothstep(0, .35, d.y + .1)); float ring = exp(-abs(a - .097) * 90), glow = exp(-max(0, a - .097) * 9);
                    c = lerp(c, float3(.03, .02, .035), smoothstep(.0975, .0945, a) * _Eclipse); c += (ring * float3(1, .55, .16) + glow * float3(.30, .10, .04) * step(.095, a)) * _Eclipse;
                }
                if (_BloomLast.w > 0)      // painted over from the sun outwards
                {
                    float off = acos(clamp(dot(d, _BloomLastSun.xyz), -1, 1)), wet = smoothstep(_BloomLast.w * 3.6, _BloomLast.w * 3.6 - .7, off + (Fbm(q * 1.4) - .5) * .9); float brushed = Noise(float2(d.y * 34 + Fbm(q) * 2, q.x * .7)); float3 tone = lerp(_BloomPaper.rgb, _BloomLast.rgb * lerp(1, .42, _BloomLastNight), lerp(.34, .60, brushed) * lerp(1, .55, h) + exp(-off * 1.6) * .22);
                    c = lerp(c, tone, wet); float rim = _BloomLastSun.w + (Noise(q * 5) - .5) * .012; c = lerp(c, lerp(_BloomLast.rgb, float3(.98, .93, .80), _BloomLastNight) * (.84 + .3 * Noise(q * 9)), smoothstep(rim + .004, rim - .004, off) * saturate(_BloomLast.w * 3) * .96);
                }
                c = Recolour(c, float3(d.x, 0, d.z) * 130 + float3(0, h * 60, 40)); if (_BloomVoid.x > 0) c = lerp(float3(.0015, .0015, .002), c, max(1 - _BloomVoid.x, smoothstep(0, .25, _BloomVoid.y / 95 - h * .9 + (Fbm(q * 1.3) - .5) * .7 - .35)));
                c *= .97 + .05 * Noise(i.cs.xy * .6);
                return float4(Drain(c, 0), 1);
            }
            ENDHLSL
        }
    }
}
