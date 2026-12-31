Shader "BloomGame/Goo"
{
    // The black ooze on whatever is corrupted. Skin: a swollen copy of a body, there where the ooze still covers it. Strand: what writhes out of it. Eye: what looks out of it.
    Properties
    {
        [KeywordEnum(None, Crowd, Strand, Eye)] _Mode("Mode", Float) = 0
        _Keep("Never fades with the land", Float) = 1
        _Amount("How much of the body is covered", Range(0,1)) = 1
        _Grain("Streaks per metre", Float) = 1
        _Thick("Thickness", Float) = .1
        _Seed("Seed", Float) = 0
        _Flash("Flash", Color) = (1,1,1,0)
        _Dissolve("Dissolve", Range(0,1)) = 0
        _Crack("Golden cracks: how soon it breaks", Range(0,1)) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry+5" }

        HLSLINCLUDE
        #pragma target 4.5
        #pragma shader_feature_local _ _CROWD _STRAND _EYE
        #define _OOZE
        #include "InkVertex.hlsl"
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
        float _Amount, _Grain, _Thick, _Seed, _Covered, _Rested, _Crack; float _Covers[24];      // Covers: how much ooze is on every bone. Rested: the mesh comes with its resting shape, because it was bent before it got here
        struct Strand { float3 root; float len; float3 dir; float wide, phase, lash, sag, seed; };
        StructuredBuffer<Strand> _Strands;

        float Hash3(float3 p) { p = frac(p * float3(.1031, .1030, .0973)); p += dot(p, p.yzx + 33.33); return frac((p.x + p.y) * p.z); }
        float Noise3(float3 p)
        {
            float3 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f); float2 o = float2(0, 1);
            return lerp(lerp(lerp(Hash3(i), Hash3(i + o.yxx), f.x), lerp(Hash3(i + o.xyx), Hash3(i + o.yyx), f.x), f.y), lerp(lerp(Hash3(i + o.xxy), Hash3(i + o.yxy), f.x), lerp(Hash3(i + o.xyy), Hash3(i + 1), f.x), f.y), f.z);
        }

        /// Above 0 where ooze is. It creeps down the resting body in streaks and lets go of the thin places first.
        float Cover(float3 q, float amount)
        {
            if (amount <= .001) return -1; q *= _Grain; float run = Noise3(float3(q.x * 1.7, q.y * .45 + _BloomTime * .12, q.z * 1.7) + _Seed), lump = Noise3(q * .75 + _Seed * 1.7 + 40); return amount * 1.12 - (saturate((run * .55 + lump * .45 - .18) / .62) * .98 + .02);
        }

        /// Wet and black, but never flat: the sky lies on it and a cold light runs along its edge, so it can be read at night too.
        /// n: how the lumps lie. smooth: the round body below them, on which one long highlight runs.
        float3 Wet(float3 ws, float3 n, float3 smooth, float3 view)
        {
            Light sun = GetMainLight(); float ripple = Noise(ws.xz * 3 + ws.y * 4 - _BloomTime * .3) - .5; float3 g = normalize(smooth * .75 + n * .25 + ripple * .34); float rim = pow(1 - saturate(dot(n, view)), 3), at = dot(g, normalize(view + sun.direction * .9)), spec = smoothstep(.978, .988, at) * .8 + smoothstep(.90, .97, at) * .07, sky = smoothstep(.42, .62, n.y + ripple * .5);
            return float3(.009, .007, .013) + sky * float3(.020, .017, .032) + rim * float3(.17, .13, .27) + spec * float3(.62, .58, .78);
        }
        ENDHLSL

        Pass
        {
            Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "GooBody.hlsl"
            float4 Frag(V i) : SV_Target
            {
                Dissolve(i.fx.y, i.ws); float3 view = normalize(_WorldSpaceCameraPos - i.ws), n = normalize(i.n);
                #if defined(_EYE)
                float2 p = i.q.xy; float r = length(p) + (Noise(p * 2.4 + i.q.z * 9 + _BloomTime * .3) - .5) * .5; clip(.86 - r); float lid = i.fx.w * .52 * (1 - p.x * p.x * 2.1) - abs(p.y + .06 * p.x); float3 round = normalize(n + (right_(i.ws) * p.x + float3(0, p.y, 0)) * .9), dark = Wet(i.ws, round, round, view);
                float2 o = p - i.look; float slit = length(o / float2(.085 + .05 * (1 - i.fx.w), .36)), iris = length(o / float2(.30, .36)); float3 white = lerp(float3(.93, .88, .72), float3(.62, .52, .40), smoothstep(.35, .95, length(p / float2(.70, .55)))); white = lerp(white, float3(.62, .33, .06), smoothstep(1.05, .95, iris) * .85); white = lerp(white, float3(.012, .008, .014), max(smoothstep(1.12, .92, slit), smoothstep(.10, .03, abs(iris - 1)) * .8));
                white = lerp(white, float3(1, 1, .96), smoothstep(.06, .04, length(o - float2(-.09, .13)))); return float4(Aerial(lerp(dark, white, smoothstep(.015, .05, lid)), i.ws, 1), 1);
                #else
                #if !defined(_STRAND)
                clip(Cover(i.q, i.fx.w));
                #endif
                float3 face = normalize(cross(ddy(i.ws), ddx(i.ws))); face *= dot(face, view) < 0 ? -1 : 1; n *= dot(n, view) < 0 ? -1 : 1; float3 round = n;
                #if !defined(_STRAND)
                n = normalize(lerp(n, face, .55));
                #endif
                float3 c = Wet(i.ws, n, round, view); float rim = pow(1 - saturate(dot(n, view)), 2);
                c = lerp(c, float3(.95, .09, .04), i.heat * (.10 + .75 * rim)); float3 flash = i.fx.z > .5 ? _BloomPigments[(uint)i.fx.z].rgb : _Flash.rgb; c = lerp(c, flash, saturate(i.fx.x) * (.35 + .5 * rim));
                #if !defined(_STRAND)
                if (_Crack > .001) { float3 q = i.q * _Grain * .8 + _Seed; float vein = abs(Noise3(q + Noise3(q * 2.1 + 5) * .9) - .5), fork = abs(Noise3(q * 2.3 + 11) - .5), open = saturate(_Crack * 1.5 - Noise3(q * .55 + 23) * .8), gold = max(smoothstep(.020 + .045 * _Crack, .004, vein), smoothstep(.030, .006, fork) * .6 * _Crack) * smoothstep(0, .25, open); c = lerp(c, float3(1.75, 1.02, .22) * (1 + .35 * sin(_BloomTime * (5 + 9 * _Crack) + q.y * 3)), saturate(gold)); }
                #endif
                return float4(Aerial(c, i.ws, 1), 1);
                #endif
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex Shade
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            #include "GooBody.hlsl"
            float3 _LightDirection;
            V Shade(Attributes v)
            {
                V o = Vert(v); o.cs = TransformWorldToHClip(ApplyShadowBias(o.ws, normalize(o.n), _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            float4 Frag(V i) : SV_Target
            {
                Dissolve(i.fx.y, i.ws);
                #if defined(_EYE)
                clip(-1);
                #elif !defined(_STRAND)
                clip(Cover(i.q, i.fx.w));
                #endif
                return 0;
            }
            ENDHLSL
        }
    }
}
