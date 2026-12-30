Shader "BloomGame/Paper"
{
    // Tabi. Every facet is a rigid sheet with a matrix of its own; what is folded is decided in PaperView.cs, how the finished form moves is decided here.
    Properties { [NoScaleOffset] _Paint("Paint", 2D) = "white" {} _Outline("Outline width", Float) = .012 _Mirror("Reflection", Float) = 0 }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Common.hlsl"
        TEXTURE2D(_Paint); SAMPLER(sampler_Paint); float _Outline, _Mirror;
        float4 _Facets[144], _Spine[72];
        float4 _Packet;      // where the packet is pressed together, its radius
        float4 _Move;        // form, phase, amount, still allowed to move (1) or folded (0)
        float4 _Mood;        // pressed flat, turn of the head, glow, alarm
        float4 _Body;        // length of the dragon, 1 when the spine carries him
        struct Attributes { float3 pos : POSITION; float3 n : NORMAL; float2 uv : TEXCOORD0; float2 facet : TEXCOORD1; float3 hull : TEXCOORD2; };
        struct Sheet { float3 ws, n, hull; };

        float3 Spin(float3 v, float3 axis, float a) { float s, c; sincos(a, s, c); return v * c + cross(axis, v) * s + axis * dot(axis, v) * (1 - c); }
        void Turn(inout float3 p, inout float3 n, inout float3 h, float3 pivot, float3 axis, float a) { p = Spin(p - pivot, axis, a) + pivot; n = Spin(n, axis, a); h = Spin(h, axis, a); }

        void Move(float3 r, inout float3 p, inout float3 n, inout float3 h)
        {
            float t = _Move.y, amount = _Move.z * _Move.w; int form = (int)_Move.x; float side = r.x < 0 ? -1 : 1;
            if (form == 0) { float w = smoothstep(.05, .20, abs(r.x)); Turn(p, n, h, float3(side * .05, .20, 0), float3(0, 0, 1), side * w * amount * (sin(t) * .62 + .10 + .30 * smoothstep(.3, .7, abs(r.x)) * sin(t - .9))); }
            else if (form == 1)
            {
                float leg = saturate((.42 - r.y) / .10) * step(-.42, r.z); Turn(p, n, h, float3(0, .42, r.z > .02 ? .20 : -.20), float3(1, 0, 0), leg * amount * .85 * sin(t + (r.z > .02 ? 0 : 2.6) + (r.x > 0 ? 0 : .7)));
                float head = smoothstep(.56, .70, r.y) * smoothstep(-.02, .10, r.z); Turn(p, n, h, float3(0, .6, .16), float3(0, 1, 0), head * _Mood.y * _Move.w);
                float tail = smoothstep(-.18, -.34, r.z) * smoothstep(.40, .52, r.y); Turn(p, n, h, float3(0, .46, -.22), float3(0, 1, 0), tail * _Move.w * (.22 * sin(t * .5) + .16 * sin(_BloomTime * 2.3)));
            }
            else if (form == 2) { float w = r.y * r.y * .035 * _Move.w; p.x += w * sin(_BloomTime * 1.3 + r.y * 2); p.z += w * .6 * sin(_BloomTime * 1.7 + 1); }
            else if (form == 3) { float w = saturate((.40 - r.z) * 1.1); w *= w; Turn(p, n, h, float3(0, 0, .30), float3(0, 1, 0), w * amount * .60 * sin(t + r.z * 2.6)); }
            else if (form == 4) Turn(p, n, h, float3(0, .80, 0), float3(0, 0, 1), _Move.w * (.10 * sin(_BloomTime * 1.9) + .16 * saturate(.24 - r.y) * 4 * sin(_BloomTime * 3.1 - r.y * 6)));
            else if (form == 5) { float w = smoothstep(.02, .07, abs(r.x)); Turn(p, n, h, float3(side * .02, 0, 0), float3(0, 1, 0), side * w * amount * (.55 + .60 * sin(t + r.y * .8))); }
            else if (form == 6) { float d = length(r.xz); float3 o = float3(r.x, 0, r.z) / max(d, .001); Turn(p, n, h, float3(o.x * .09, .07, o.z * .09), cross(float3(0, 1, 0), o), -amount * smoothstep(.08, .20, d) * smoothstep(.045, .09, r.y) * (.55 + 1.1 * d)); }
        }

        Sheet Fetch(Attributes v)
        {
            Sheet o; uint k = (uint)v.facet.x * 3; float4 a = _Facets[k], b = _Facets[k + 1], c = _Facets[k + 2];
            float3 p = float3(dot(a, float4(v.pos, 1)), dot(b, float4(v.pos, 1)), dot(c, float4(v.pos, 1))), n = float3(dot(a.xyz, v.n), dot(b.xyz, v.n), dot(c.xyz, v.n)), h = float3(dot(a.xyz, v.hull), dot(b.xyz, v.hull), dot(c.xyz, v.hull));
            Move(v.pos, p, n, h);
            float3 f = p - _Packet.xyz; float over = _Packet.w / max(abs(f.x) + abs(f.y), 1e-4); f.xy *= lerp(1, min(1, over), _Mood.x); f.z *= 1 - .97 * _Mood.x; p = lerp(p, f + _Packet.xyz, step(.001, _Mood.x)); n = normalize(lerp(n, float3(n.x * .3, n.y * .3, n.z < 0 ? -1 : 1), _Mood.x));
            o.ws = TransformObjectToWorld(p); o.n = TransformObjectToWorldNormal(n); o.hull = TransformObjectToWorldNormal(h);
            if (_Body.y > 0)
            {
                float s = saturate(v.pos.z / _Body.x) * 23; int j = min((int)s, 22); float u = s - j; float3 w = 0, wn = 0, wh = 0;
                for (int q = 0; q < 2; q++) { int i = (j + q) * 3; float4 l = float4(v.pos.xy, v.pos.z - _Body.x * (j + q) / 23, 1); float m = q ? u : 1 - u; w += m * float3(dot(_Spine[i], l), dot(_Spine[i + 1], l), dot(_Spine[i + 2], l)); wn += m * float3(dot(_Spine[i].xyz, v.n), dot(_Spine[i + 1].xyz, v.n), dot(_Spine[i + 2].xyz, v.n)); wh += m * float3(dot(_Spine[i].xyz, v.hull), dot(_Spine[i + 1].xyz, v.hull), dot(_Spine[i + 2].xyz, v.hull)); }
                o.ws = lerp(o.ws, w, _Body.y); o.n = normalize(lerp(o.n, wn, _Body.y)); o.hull = normalize(lerp(o.hull, wh, _Body.y));
            }
            if (_Mirror > 0) { o.ws.y = -o.ws.y; o.n.y = -o.n.y; }
            return o;
        }
        float4 _BloomHero;
        /// The dragon opens up where he would hide Sumi.
        void Open(float3 ws)
        {
            if (_Body.y <= 0 || _BloomHero.w <= 0) return; float3 to = _BloomHero.xyz - _WorldSpaceCameraPos, at = ws - _WorldSpaceCameraPos; float len = length(to); to /= len; float along = dot(at, to);
            float amount = along < len - .6 ? .95 * smoothstep(2.2, 1.2, length(at - to * along)) : 0; amount = max(amount, .95 * (1 - smoothstep(2.5, 5, length(at)))); if (amount > 0) clip(Fbm(ws.xz * 5 + ws.y * 6) - amount * .9);
        }
        ENDHLSL

        Pass
        {
            Name "Paper" Tags { "LightMode"="UniversalForward" } Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 n : TEXCOORD1; float2 uv : TEXCOORD2; };
            V Vert(Attributes v) { Sheet s = Fetch(v); V o; o.ws = s.ws; o.n = s.n; o.uv = v.uv; o.cs = TransformWorldToHClip(s.ws); return o; }
            float4 Frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                if (_Mirror > 0) front = !front; else Open(i.ws); float3 n = normalize(i.n) * (front ? 1 : -1), view = normalize(_WorldSpaceCameraPos - i.ws), paint = SAMPLE_TEXTURE2D(_Paint, sampler_Paint, i.uv).rgb;
                float3 base = front ? paint * 1.12 : _BloomSheet.rgb * (.86 + .10 * Noise(i.uv * 60));      // the back of the sheet is bare paper
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws)); float lit = dot(n, sun.direction) * .5 + .5; lit = min(lit, .34 + .66 * sun.shadowAttenuation) + (Fbm(i.ws.xz * 3 + i.ws.y * 3) - .5) * .06;
                float3 col = base * lerp(float3(.62, .58, .68), 1, smoothstep(.36, .56, lit)); col = lerp(col, col * 1.10 + .03, smoothstep(.76, .84, lit)); col = Reclothe(col * (.95 + .08 * Noise(i.cs.xy * .55)));
                float rim = pow(1 - saturate(dot(n, view)), 3); col += _Mood.z * float3(1, .62, .22) * (.20 + .9 * dot(base, float3(.3, .5, .2))) + rim * _Mood.z * float3(1, .7, .3);
                if (_Mirror > 0) return float4(col * .75 * smoothstep(2.4, .1, -i.ws.y), 1);
                col = lerp(col, float3(.95, .12, .06), _Mood.w * (.25 + .6 * rim)); return float4(Aerial(col, i.ws, .75), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "Outline" Tags { "LightMode"="SRPDefaultUnlit" } Cull Front
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(Attributes v) { Sheet s = Fetch(v); V o; float d = distance(s.ws, _WorldSpaceCameraPos); o.ws = s.ws + normalize(s.hull + 1e-5) * (_Outline * clamp(d * .13, .6, 3.2) * (1 - _Mood.x) * (.7 + .6 * Noise(s.ws.xy * 3 + s.ws.z))); o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 Frag(V i) : SV_Target { Open(i.ws); return float4(Aerial(lerp(_BloomInk.rgb, float3(.90, .05, .03), _Mood.w), i.ws, .75), 1); }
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
            float4 Vert(Attributes v) : SV_POSITION
            {
                Sheet s = Fetch(v); float4 cs = TransformWorldToHClip(ApplyShadowBias(s.ws, normalize(s.n), _LightDirection));
                #if UNITY_REVERSED_Z
                cs.z = min(cs.z, cs.w * UNITY_NEAR_CLIP_VALUE);
                #else
                cs.z = max(cs.z, cs.w * UNITY_NEAR_CLIP_VALUE);
                #endif
                return cs;
            }
            float4 Frag() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
