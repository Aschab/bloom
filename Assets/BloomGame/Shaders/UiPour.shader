Shader "BloomGame/UiPour"
{
    // The way from one thing to the next: black and white ink is poured over the screen, and clear water opens it again.
    Properties { [PerRendererData] _MainTex("Shape", 2D) = "white" {} }
    SubShader
    {
        Tags { "Queue"="Transparent" "IgnoreProjector"="True" "RenderType"="Transparent" "PreviewType"="Plane" }
        Cull Off Lighting Off ZWrite Off ZTest [unity_GUIZTestMode] Blend SrcAlpha OneMinusSrcAlpha
        Pass
        {
            CGPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma target 3.0
            #include "UnityCG.cginc"
            #include "Pour.hlsl"
            struct V { float4 cs : SV_POSITION; float2 ink : TEXCOORD0; };
            V Vert(float4 p : POSITION) { V o; o.cs = UnityObjectToClipPos(p); float4 s = ComputeScreenPos(o.cs); o.ink = Before((s.xy / s.w - .5) * float2(_ScreenParams.x / _ScreenParams.y, 1)); return o; }
            float4 Frag(V i) : SV_Target
            {
                float4 c = Ink(i.ink, _ScreenParams.x / _ScreenParams.y, 1 / _ScreenParams.y);
                #ifndef UNITY_COLORSPACE_GAMMA
                c.rgb = GammaToLinearSpace(c.rgb);
                #endif
                return c;
            }
            ENDCG
        }
    }
}
