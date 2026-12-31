Shader "BloomGame/Stroke"
{
    // Pass 0 draws the stroke in the air, pass 1 stamps the same mesh into the ground painting, pass 2 stamps blots.
    // The blight has its own picture (r: colour lost, g: ooze): pass 3 and 4 add a foe's stroke and blots to it, 5 and 6 wipe it with hers, 7 lets it dry.
    Properties { _Reveal("Reveal", Float) = 1 _From("From", Float) = 0 _Erode("Erode", Float) = 0 _Pig("Pigment", Float) = 1 _Alpha("Alpha", Float) = 1 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent" }
        HLSLINCLUDE
        #pragma target 4.5
        #include "Common.hlsl"
        float _Reveal, _From, _Erode, _Pig, _Alpha;
        struct A { float3 p : POSITION; float2 uv : TEXCOORD0; float2 data : TEXCOORD1; float4 color : COLOR; };   // data: length, seed
        struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 uv : TEXCOORD1; float4 color : COLOR; };
        float2 _Dry;
        float4 OnPaper(float3 ws)
        {
            float2 c = ws.xz / _BloomPaintArea.x;
            #if UNITY_UV_STARTS_AT_TOP
            c.y = -c.y;
            #endif
            return float4(c, .5, 1);
        }
        float3 Body(float streak, float v, out float foam)
        {
            float3 pig = _BloomPigments[(uint)_Pig].rgb; float edge = min(v, 1 - v) * 2;
            float3 c = lerp(pig * .52, pig * 1.08, smoothstep(.25, .75, streak));
            foam = (_Pig == 3 || _Pig == 6) ? smoothstep(.62, .80, streak + (1 - edge) * .42) : 0;
            c = lerp(c, float3(.93, .98, 1), foam);
            if (_Pig == 8) c = lerp(float3(.012, .010, .018), float3(.16, .14, .19), smoothstep(.72, .92, streak));
            if (_Pig == 7) c = lerp(float3(1, .97, .88), float3(.90, .62, .20), smoothstep(.60, .85, streak * .6 + (1 - edge) * .5));
            return c;
        }
        ENDHLSL
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            V Vert(A v) { V o; o.ws = v.p; o.uv = float4(v.uv, v.data); o.color = v.color; o.cs = TransformWorldToHClip(v.p); return o; }
            float4 Frag(V i) : SV_Target
            {
                float s, foam; float a = Bristles(i.uv.xy, i.uv.z, i.uv.w, _Reveal, _Erode, 1, s);
                float3 c = Body(s, i.uv.y, foam);
                float head = exp(-(_Reveal - i.uv.x) * i.uv.z * .9) * (1 - _Erode);
                if (_Pig != 8) c = lerp(c, 1, head * .28); else c += head * .3;
                if (_BloomFocus.y > 0) return float4(.80, .02, .015, a * _Alpha * i.color.a);      // the only colour in a counter's black and white frame
                return float4(Aerial(c, i.ws, 1), a * _Alpha * i.color.a);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="BloomPaint" } Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            V Vert(A v) { V o; o.ws = v.p; o.uv = float4(v.uv, v.data); o.color = v.color; o.cs = OnPaper(v.p); return o; }
            float4 Frag(V i) : SV_Target
            {
                clip(i.uv.x - _From);
                float s, foam; float a = Bristles(i.uv.xy, i.uv.z, i.uv.w + 3, _Reveal, .12, 0, s);
                return float4(Body(s, i.uv.y, foam), a * .82 * _Alpha * i.color.a);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="BloomBlot" } Blend SrcAlpha OneMinusSrcAlpha, One OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            V Vert(A v) { V o; o.ws = v.p; o.uv = float4(v.uv, v.data); o.color = v.color; o.cs = OnPaper(v.p); return o; }
            float4 Frag(V i) : SV_Target
            {
                float2 d = i.uv.xy; float r = length(d), an = atan2(d.y, d.x), seed = i.uv.w;
                float lobes = Noise(float2(an * 1.6 + seed * 9, seed)) * .30 + Noise(float2(an * 5 + seed, seed * 3)) * .22;
                float a = smoothstep(.02, -.05, r - (.38 + lobes));
                float2 q = d * 5 + seed * 13; float2 c = floor(q); float h = Hash(c + seed);
                a = max(a, step(.80, h) * smoothstep(.30, .20, length(frac(q) - .5) * (1 + h)) * step(r, .95));
                float3 pig = i.color.rgb * lerp(.65, 1.05, Noise(d * 4 + seed));
                return float4(pig, a * i.color.a);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="BloomFoulStroke" } Blend One One BlendOp Max ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            V Vert(A v) { V o; o.ws = v.p; o.uv = float4(v.uv, v.data); o.color = v.color; o.cs = OnPaper(v.p); return o; }
            float4 Frag(V i) : SV_Target { clip(i.uv.x - _From); clip(_Reveal - i.uv.x); float edge = min(i.uv.y, 1 - i.uv.y) * 2; return float4(smoothstep(0, .30, edge), smoothstep(.25, .75, edge) * .85, 0, 0) * _Alpha; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="BloomFoulBlot" } Blend One One BlendOp Max ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            V Vert(A v) { V o; o.ws = v.p; o.uv = float4(v.uv, v.data); o.color = v.color; o.cs = OnPaper(v.p); return o; }
            float4 Frag(V i) : SV_Target { float r = length(i.uv.xy) + (Noise(i.uv.xy * 2.2 + i.uv.zw) - .5) * .35; return float4(i.color.r * smoothstep(1, .55, r), i.color.g * smoothstep(.72, .20, r), 0, 0); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="BloomCleanStroke" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            V Vert(A v) { V o; o.ws = v.p; o.uv = float4(v.uv, v.data); o.color = v.color; o.cs = OnPaper(v.p); return o; }
            float4 Frag(V i) : SV_Target { clip(i.uv.x - _From); clip(_Reveal - i.uv.x); return float4(0, 0, 0, smoothstep(0, .18, min(i.uv.y, 1 - i.uv.y)) * min(1, _Alpha * 1.2)); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="BloomCleanBlot" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            V Vert(A v) { V o; o.ws = v.p; o.uv = float4(v.uv, v.data); o.color = v.color; o.cs = OnPaper(v.p); return o; }
            float4 Frag(V i) : SV_Target { return float4(0, 0, 0, smoothstep(.85, .45, length(i.uv.xy)) * i.color.a); }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="BloomDry" } Blend One One BlendOp RevSub ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma vertex Whole
            #pragma fragment Frag
            float4 Whole(uint id : SV_VertexID) : SV_POSITION { return float4(id == 1 ? 3 : -1, id == 2 ? 3 : -1, .5, 1); }
            float4 Frag(float4 cs : SV_POSITION) : SV_Target { return float4(_Dry, 0, 0); }
            ENDHLSL
        }
    }
}
