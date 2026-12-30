Shader "BloomGame/Ground"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BloomPaint); SAMPLER(sampler_BloomPaint); float4 _BloomPaintArea;       // half size, texel
            TEXTURE2D(_BloomLand); SAMPLER(sampler_BloomLand); float _BloomLandHalf;           // distance to water, road and the nearest vein, then which vein and how far along it
            float4 _BloomWash[4], _BloomVeins[4];                                             // restored wells: x, z, radius, pigment. Their veins: how much has filled, pigment, length

            float3 Water(float2 w, float3 paper, float d)
            {
                float wet = smoothstep(.35, -.35, d), flow = _BloomTime * .22, bend = Noise(w * .16) * 3; float n = Noise(float2(w.x * .32 + flow, w.y * 2.1 + bend)), m = Noise(float2(w.x * .55 - flow * .7, w.y * 3.7 - bend));
                float3 c = paper * lerp(float3(.62, .73, .82), float3(.40, .53, .69), saturate(-d * .09)); c *= 1 - .42 * smoothstep(.70, .80, n) * smoothstep(-.2, -1.6, d); c = lerp(c, _BloomPaper.rgb * 1.03, .75 * smoothstep(.76, .84, m) * smoothstep(-.6, -2.5, d));
                float2 cell = floor(w / 5.5), at = frac(w / 5.5) - .5; float pick = Hash(cell + 3.7), size = .09 + .08 * Hash(cell + 9.1); at += (float2(Hash(cell), Hash(cell + 21)) - .5) * .45; at.x += sin(w.y * 7 + _BloomTime * 1.8) * .012; at.y *= 1.25;      // a thousand moons
                float moon = smoothstep(size, size - .02, length(at)) * step(pick, .34) * smoothstep(-1.6, -3, d), halo = smoothstep(size * 2.1, size, length(at)) * step(pick, .34) * smoothstep(-1.6, -3, d);
                c = lerp(c, _BloomPaper.rgb * 1.02, halo * .22); c = lerp(c, float3(1, .965, .88), moon * .9);
                c *= 1 - .50 * exp(-pow((d + .25) * 1.9, 2)); return lerp(paper, c, wet);
            }

            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 Frag(V i) : SV_Target
            {
                float2 w = i.ws.xz;
                float fibre = Noise(float2(w.x * 9 + w.y * 2, w.y * 1.6)) * .5 + Noise(float2(w.x * 1.8, w.y * 11 - w.x)) * .5;
                float wash = Fbm(w * .055 + 11), blot = Fbm(w * .32);
                float3 paper = _BloomPaper.rgb * (.90 + .10 * fibre) * lerp(1, .84, smoothstep(.5, .78, wash));
                paper = lerp(paper, paper * float3(.70, .66, .66), smoothstep(.60, .74, blot) * .35);
                for (int k = 0; k < 4; k++)
                {
                    float4 s = _BloomWash[k]; if (s.z <= .1) continue; float r = distance(w, s.xy) + (Fbm(w * .11 + k * 9) - .5) * 20, in_ = smoothstep(s.z, s.z - 5, r), rim_ = exp(-pow((r - s.z + 1.5) * .7, 2)); float3 pig = _BloomPigments[(uint)s.w].rgb;
                    paper = lerp(paper, paper * lerp(1, pig * 1.25 + .12, .62), in_ * (.50 + .35 * smoothstep(.35, .7, wash))); paper *= 1 - rim_ * .16 * (1 - pig);
                }
                float4 land = SAMPLE_TEXTURE2D_LOD(_BloomLand, sampler_BloomLand, w / (_BloomLandHalf * 2) + .5, 0); float shore = land.x + (Fbm(w * .21) - .5) * 4, road = land.y + (Fbm(w * .33 + 5) - .5) * 3.2;
                if (road < 1.4 && shore > -.5)      // trodden earth: a dry wash with ruts, and a broken line where the brush stopped
                {
                    float on = smoothstep(.9, -.7, road), rut = smoothstep(.52, .70, Noise(w * float2(1.7, 1.7) + Noise(w * .4) * 3)), pebble = smoothstep(.80, .86, Noise(w * 3.3)); paper = lerp(paper, paper * float3(.83, .765, .68), on * (.72 + .28 * wash)); paper *= 1 - on * (.13 * rut + .16 * pebble); paper *= 1 - .30 * exp(-pow((road - .1) * 2.4, 2)) * smoothstep(.42, .60, Noise(w * .7 + 9));
                }
                if (land.z < 2.6 && shore > -1)      // the bed that once carried a well's ink to the river. Drops still creep towards the well, until it is full again
                {
                    uint n = (uint)land.w; float u = frac(land.w), bank = land.z + (Fbm(w * .8 + 31) - .5) * 1.5; float4 vein = _BloomVeins[min(n, 3)]; float3 pig = _BloomPigments[(uint)vein.y].rgb; float in_ = smoothstep(1.35, .75, bank), crack = smoothstep(.50, .44, abs(Noise(w * 1.9) - .5) * 9 + .1);
                    paper = lerp(paper, paper * float3(.60, .57, .60) * (1 - .35 * crack), in_ * .80); paper *= 1 - .42 * exp(-pow((bank - 1.1) * 3.2, 2));
                    float run = frac(u * vein.z / 8.5 - _BloomTime * .16 + Noise(w * .3) * .12), drop_ = smoothstep(.30, .05, abs(run - .5) * 2) * smoothstep(.62, .30, land.z + (Noise(w * 2.2) - .5) * .5), full = smoothstep(1 - vein.x - .03, 1 - vein.x + .03, u) * step(.001, vein.x);
                    paper = lerp(paper, pig * 1.05 + .03, drop_ * .85 * (1 - full)); float flow = Noise(float2(u * vein.z * .8 + _BloomTime * 1.1, land.z * 3)); paper = lerp(paper, lerp(pig, 1, .18 + .40 * smoothstep(.62, .75, flow)), full * in_ * .92);
                }
                if (shore < 1.2) paper = Water(w, paper, shore);
                float2 uv = w / (_BloomPaintArea.x * 2) + .5; float t = _BloomPaintArea.y;
                float2 bleed = (float2(Noise(w * 2.6), Noise(w * 2.6 + 40)) - .5) * t * 5;
                float4 p = SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed);
                float around = (SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed + float2(t * 3, 0)).a + SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed - float2(t * 3, 0)).a
                    + SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed + float2(0, t * 3)).a + SAMPLE_TEXTURE2D(_BloomPaint, sampler_BloomPaint, uv + bleed - float2(0, t * 3)).a) * .25;
                float rim = saturate((p.a - around) * 2.6);                                  // pigment gathers where a wet edge dries
                float grain = lerp(.80, 1.12, Fbm(w * 3.1));
                float inside = all(abs(uv - .5) < .5);
                float3 col = lerp(paper, p.rgb * grain * lerp(1, fibre + .45, .35), saturate(p.a * (.80 + .25 * fibre)) * inside);
                col *= 1 - rim * .45;
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float sh = smoothstep(.35, .65, sun.shadowAttenuation + (fibre - .5) * .35);
                col *= lerp(float3(.56, .53, .62), 1, sh);
                return float4(Aerial(col, i.ws), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode"="DepthOnly" } ColorMask R
            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float4 Vert(float3 p : POSITION) : SV_POSITION { return TransformObjectToHClip(p); }
            float4 Frag(float4 cs : SV_POSITION) : SV_Target { return cs.z; }
            ENDHLSL
        }
    }
}
