Shader "BloomGame/UiInk"
{
    // Interface shapes and words that are painted on from left to right and end in bristles. Wet.cs says how far.
    Properties { [PerRendererData] _MainTex("Shape", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" "CanUseSpriteAtlas"="True" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "UnityUI.cginc"
            #pragma multi_compile_local _ UNITY_UI_CLIP_RECT
            sampler2D _MainTex; fixed4 _TextureSampleAdd; float4 _ClipRect;
            struct A { float4 p : POSITION; float4 color : COLOR; float2 uv : TEXCOORD0; float4 wet : TEXCOORD1; };      // wet: along and across the shape, how far it is painted, length of the bristles as a share of it
            struct V { float4 cs : SV_POSITION; fixed4 color : COLOR; float2 uv : TEXCOORD0; float4 wet : TEXCOORD1; float2 at : TEXCOORD2; };
            V Vert(A v) { V o; o.cs = UnityObjectToClipPos(v.p); o.color = v.color; o.uv = v.uv; o.wet = v.wet; o.at = v.p.xy; return o; }

            float Hash(float n) { return frac(sin(n * 91.17) * 43758.55); }
            float Hair(float y) { float i = floor(y), f = frac(y); f = f * f * (3 - 2 * f); return lerp(Hash(i), Hash(i + 1), f); }

            fixed4 Frag(V i) : SV_Target
            {
                fixed4 c = (tex2D(_MainTex, i.uv) + _TextureSampleAdd) * i.color;
                float h = Hair(i.wet.y * 13) * .6 + Hair(i.wet.y * 37 + 5) * .4, front = i.wet.z * (1 + i.wet.w) - i.wet.w * h, soft = max(fwidth(i.wet.x) * 1.5, .0005);
                c.a *= smoothstep(front + soft, front - soft, i.wet.x); c.rgb *= 1 - .22 * smoothstep(front - i.wet.w * .8, front, i.wet.x) * step(i.wet.z, .995);      // ink gathers where the brush stands
                #ifdef UNITY_UI_CLIP_RECT
                c.a *= UnityGet2DClipping(i.at, _ClipRect);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
