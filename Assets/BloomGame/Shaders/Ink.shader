Shader "BloomGame/Ink"
{
    Properties
    {
        [NoScaleOffset] _Paint("Paint over the vertex colours", 2D) = "white" {}
        _Tint("Tint", Color) = (1,1,1,1)
        _Flash("Flash", Color) = (1,1,1,0)
        _Outline("Outline width", Float) = 0.016
        _Wash("Brushed colour", Color) = (1,1,1,0)
        _Dissolve("Dissolve", Range(0,1)) = 0
        _Divine("Goddess", Range(0,1)) = 0
        _BoneCount("Bones", Float) = 1
        _Sway("Sway", Float) = 0
        _Keep("Keeps its colour (2: whatever she has lost)", Range(0,2)) = 0
        _Mirror("Reflection", Float) = 0
        _Lamp("Light in the windows (-1: when the colour comes back)", Float) = -1
        [Enum(UnityEngine.Rendering.CullMode)] _Cull("Cull", Float) = 2
        [KeywordEnum(None, Crowd, Flora)] _Mode("Mode", Float) = 0
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        HLSLINCLUDE
        #pragma target 4.5
        #pragma shader_feature_local _ _CROWD _FLORA
        #include "InkVertex.hlsl"
        void Dissolve(float amount, float3 ws)
        {
            #if !defined(_CROWD) && !defined(_FLORA)
            if (_BloomHero.w > 0 && _Mirror <= 0)      // roofs, trees and giants open up when they stand between the camera and the girl
            {
                float3 to = _BloomHero.xyz - _WorldSpaceCameraPos, at = ws - _WorldSpaceCameraPos; float len = length(to); to /= len; float along = dot(at, to);
                bool before = along < len - 1.3 - 4 * (_BloomHero.w - 1);
                if (before) amount = max(amount, .95 * smoothstep(2.5, 1.5, length(at - to * along) / _BloomHero.w * lerp(1.6, 1, saturate(along / len))));
                if (before) amount = max(amount, .95 * (1 - smoothstep(3.5, 6.5, length(at))));
            }
            #endif
            if (_BloomVoid.x > 0 && _Keep < .5 && _Mirror <= 0) clip(Known(ws) - .02);      // what is forgotten is not even a shadow
            if (amount > 0) clip(Fbm(ws.xz * 5 + ws.y * 6) - amount * .9);
        }
        ENDHLSL

        Pass
        {
            Name "Ink" Tags { "LightMode"="UniversalForward" } Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_Paint); SAMPLER(sampler_Paint);
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float3 color : TEXCOORD2; float4 fx : TEXCOORD3; float3 mood : TEXCOORD4; float3 uv : TEXCOORD5; float4 plate : TEXCOORD6; };
            V Vert(Attributes v) { Point p = Fetch(v); V o; o.uv = float3(v.uv, distance(v.color.rgb, float3(1, .824, .478)) < .03); o.ws = p.ws; o.n = p.n; o.color = p.color; o.fx = p.fx; o.mood = p.mood; o.plate = p.plate; o.cs = TransformWorldToHClip(p.ws); return o; }
            float4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                Dissolve(i.fx.y, i.ws);
                float3 n = normalize(i.n) * (front ? 1 : -1), view = normalize(_WorldSpaceCameraPos - i.ws), base = i.color;
                #if !defined(_CROWD) && !defined(_FLORA)
                base *= SAMPLE_TEXTURE2D(_Paint, sampler_Paint, i.uv.xy).rgb;
                #endif
                if (_Wash.a > 0) base = lerp(base, _Wash.rgb * (.30 + 1.5 * dot(base, float3(.3, .5, .2))), _Wash.a);
                base *= _Tint.rgb;
                #if !defined(_CROWD) && !defined(_FLORA)
                float l = dot(base, float3(.3, .55, .15));
                base = lerp(base, lerp(float3(.05, .06, .16), float3(1, .95, .82), smoothstep(.06, .42, l)), _Divine);
                #endif
                #if defined(_CROWD)
                float own = dot(base, float3(.3, .55, .15)), stain = Fbm(i.ws.xz * 3 + i.ws.y * 2.4);
                if (_Plated > 0) base = lerp(base, i.plate.rgb * (.55 + 1.5 * own), smoothstep(-.05, .10, i.plate.a * 1.2 - stain * step(i.plate.a, .99)) * .86);
                base = lerp(base, _BloomPaper.rgb * (.62 + 1.6 * own), smoothstep(0, .35, i.mood.y * 1.35 - stain) * .92);      // a counter knocks the ink out of them
                base = lerp(base, _BloomPigments[(uint)i.fx.z].rgb * (.75 + 1.8 * own) + i.mood.z * i.mood.z * .10, smoothstep(.10, -.06, i.fx.w * .5 + (stain - .5) * .5 - i.mood.z * 1.5) * step(.001, i.mood.z));      // the brush's colour rises through a beaten soldier
                #endif
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float wob = Fbm(i.ws.xz * 2.3 + i.ws.y * 2.1) - .5;
                float lit = dot(n, sun.direction) * .5 + .5; lit = min(lit, .28 + .72 * sun.shadowAttenuation) + wob * .16;
                float3 col = base * lerp(float3(.44, .41, .52), 1, smoothstep(.45, .53, lit));
                col = lerp(col, col * 1.12 + .035, smoothstep(.80, .86, lit));
                col *= .93 + .14 * Noise(i.cs.xy * .55);
                #if !defined(_CROWD)
                if (_Keep < .5) { if (i.mood.y < .5) col = Recolour(col, i.ws); } else if (_Keep < 1.5) col = Reclothe(col);
                #endif
                #if !defined(_CROWD) && !defined(_FLORA)
                if (i.uv.z > .5) col = lerp(float3(.055, .050, .058), base * 1.12 + float3(.10, .05, .01), _Lamp >= 0 ? saturate(_Lamp) : Lamp(i.ws));      // the paper in a lantern
                #endif
                float rim = pow(1 - saturate(dot(n, view)), 3);
                col += _Divine * rim * float3(1, .66, .20) * 1.3;
                col = lerp(col, float3(.95, .09, .04), i.mood.x * (.16 + .75 * rim + .10 * sin(_BloomTime * 22) * step(.7, i.mood.x)));
                float3 flash = i.fx.z > .5 ? _BloomPigments[(uint)i.fx.z].rgb : _Flash.rgb;
                col = lerp(col, lerp(flash, 1, .35), saturate(i.fx.x));
                if (i.fx.y > 0) col = lerp(col, flash, saturate(i.fx.y * 2.5));
                if (_Mirror > 0) return float4(col * .75 * smoothstep(2.4, .1, -i.ws.y), 1);
                return float4(Aerial(col, i.ws, max(saturate(_Keep), max(i.mood.x > 0, i.mood.z > 0))), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline" Tags { "LightMode"="SRPDefaultUnlit" } Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 fx : TEXCOORD1; };
            V Vert(Attributes v)
            {
                Point p = Fetch(v); V o; float d = distance(p.ws, _WorldSpaceCameraPos);
                float w = _Outline * p.outline * clamp(d * .13, .6, 3.2) * (1 + _Divine * 1.4) * (1 + 2.6 * p.mood.x) * (.65 + .7 * Noise(p.ws.xy * 3 + p.ws.z));
                o.ws = p.ws + normalize(p.n) * w; o.fx = float3(p.fx.y, _Divine, p.mood.x); o.cs = TransformWorldToHClip(o.ws); return o;
            }
            float4 Frag(V i) : SV_Target { Dissolve(i.fx.x, i.ws); return float4(Aerial(lerp(lerp(_BloomInk.rgb, float3(.72, .42, .06), i.fx.y), lerp(float3(.90, .05, .03), float3(1, .72, .30), smoothstep(.80, 1, i.fx.z)), saturate(i.fx.z * 3)), i.ws, max(saturate(_Keep), i.fx.z > 0)), 1); }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster" Tags { "LightMode"="ShadowCaster" } ColorMask 0 Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"
            float3 _LightDirection;
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float fx : TEXCOORD1; };
            V Vert(Attributes v)
            {
                Point p = Fetch(v); V o; o.ws = p.ws; o.fx = p.fx.y; o.cs = TransformWorldToHClip(ApplyShadowBias(p.ws, normalize(p.n), _LightDirection));
                #if UNITY_REVERSED_Z
                o.cs.z = min(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #else
                o.cs.z = max(o.cs.z, o.cs.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return o;
            }
            float4 Frag(V i) : SV_Target { Dissolve(i.fx, i.ws); return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly" Tags { "LightMode"="DepthOnly" } ColorMask R Cull [_Cull]
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float fx : TEXCOORD1; };
            V Vert(Attributes v) { Point p = Fetch(v); V o; o.ws = p.ws; o.fx = p.fx.y; o.cs = TransformWorldToHClip(p.ws); return o; }
            float4 Frag(V i) : SV_Target { Dissolve(i.fx, i.ws); return i.cs.z; }
            ENDHLSL
        }
    }
}
