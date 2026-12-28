Shader "BloomGame/Fx"
{
    // Drops, petals, enemy warnings and rings. _Kind: 0 drop, 1 petal, 2 warning
    Properties { _Kind("Kind", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float _Kind;
            struct A { float3 p : POSITION; float4 uv : TEXCOORD0; float4 color : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 uv : TEXCOORD1; float4 color : COLOR; };
            V Vert(A v) { V o; o.ws = TransformObjectToWorld(v.p); o.uv = v.uv; o.color = v.color; o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 Frag(V i) : SV_Target
            {
                if (_Kind < 1.5)
                {
                    float2 d = i.uv.xy * 2 - 1; float a;
                    if (_Kind < .5) a = smoothstep(1, .82, length(d)); else a = smoothstep(1, .85, length(float2(d.x * (1.9 - d.y * .6), d.y)));
                    return float4(Aerial(i.color.rgb * (.85 + .3 * i.uv.y), i.ws), a * i.color.a);
                }
                // warning: uv.xy -1..1, uv.z progress, uv.w shape (0 disc, 1 lane); color.a visibility
                float2 d = i.uv.xy; float disc = length(d), lane = max(abs(d.x), abs(d.y)); float r = lerp(disc, lane, i.uv.w), p = i.uv.z;
                float px = fwidth(r) * 1.4; float grow = i.uv.w > .5 ? step((d.y + 1) * .5, p) : step(disc, p);
                float ring = smoothstep(px, 0, abs(r - .95) - .025), inner = smoothstep(px, 0, abs(r - .84) - .010);
                float ang = atan2(d.y, d.x); float ticks = step(.5, frac(ang * 12 / 6.28318)) * step(.84, disc) * step(disc, .95) * (1 - i.uv.w);
                float a = max(max(ring, inner * .8), ticks * .45); a = max(a, grow * step(r, .95) * lerp(.20, .42, p));
                float hot = smoothstep(.86, 1, p);
                return float4(lerp(float3(.86, .07, .05), float3(1, .85, .55), hot * .6), a * i.color.a);
            }
            ENDHLSL
        }
    }
}
