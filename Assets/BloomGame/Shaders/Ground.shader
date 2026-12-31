Shader "BloomGame/Ground"
{
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend One SrcAlpha      // alpha is how much of a reflection below comes through
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #include "Common.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"
            TEXTURE2D(_BloomPaint); SAMPLER(sampler_BloomPaint);
            TEXTURE2D(_BloomLand); SAMPLER(sampler_BloomLand); float _BloomLandHalf;           // distance to water, road and the nearest vein, then which vein and how far along it
            TEXTURE2D(_BloomFlow); SAMPLER(sampler_BloomFlow);                                  // how far down its river a place lies, how far from the middle, and how much the water runs there
            float4 _BloomGrove, _BloomLamp, _BloomHero;                                        // Grove: the maples and the silver grass. Lamp: a light behind black water, how strong, and how strong the light at her feet
            float4 _BloomRings[12]; float _BloomStones;                                         // rings on dark water: x, z, birth, strength. 1: the roads are laid with stones
            float4 _BloomWash[4], _BloomVeins[4];                                             // restored wells: x, z, radius, pigment. Their veins: how much has filled, pigment, length

            /// Running water: long dark streaks, torn white crests and petals that drift along, and foam that licks the bank. f: metres down the river, metres from its middle
            float3 River(float2 f, float2 w, float3 c, float d)
            {
                float slow = f.x - _BloomTime * 1.7, fast = f.x - _BloomTime * 2.5, y = f.y + (Noise(float2(slow * .13, f.y * .22)) - .5) * 2.2, open = smoothstep(-.5, -1.9, d), near = saturate(1.6 - distance(w, _WorldSpaceCameraPos.xz) / 55);
                c = lerp(c, c * 1.22 + .035, smoothstep(.50, .78, Noise(float2(fast * .15 + 40, y * 1.0)))); c *= 1 - .44 * smoothstep(.54, .74, Noise(float2(slow * .19, y * 1.6))) * open;
                float crest = abs(Noise(float2(fast * .23 + 17, y * 1.15)) - .5), torn = smoothstep(.44, .60, Noise(float2(fast * .60 + 5, y * .8))), white = smoothstep(.060, .022, crest) * torn * open * .9 * near;
                float lip = d + .50 + .34 * abs(sin(slow * .8 + Noise(float2(slow * .35, 9)) * 5)), foam = smoothstep(.17, .07, abs(lip)) * smoothstep(.22, .45, Noise(float2(slow * .9, 3))), back = smoothstep(.10, .03, abs(lip + .55)) * smoothstep(.45, .62, Noise(float2(slow * .8, 31))) * .7;
                c = lerp(c, _BloomPaper.rgb * 1.04, saturate(max(white, max(foam, back) * (.35 + .65 * near))));
                float2 q = float2(slow / 3.1, f.y / 1.7), id = floor(q); float pick = Hash(id + 5.3), turn = pick * 40 + sin(_BloomTime * .7 + pick * 90) * .7; q = (frac(q) - .5) * float2(3.1, 1.7) + (float2(Hash(id + 2), Hash(id + 14)) - .5) * float2(1.9, .8); q = float2(q.x * cos(turn) - q.y * sin(turn), q.x * sin(turn) + q.y * cos(turn));
                float petal = smoothstep(.20, .15, length(q * float2(1, 1.9))) * step(pick, .20) * open * near; return lerp(c, _BloomStones > 0 ? _BloomPaper.rgb * 1.05 : pick < .07 ? float3(.93, .52, .50) : pick < .13 ? float3(.98, .80, .78) : float3(.97, .93, .84), petal);
            }

            /// f: metres down the river, metres from its middle, and how much it runs: 0 in a pool
            float3 Water(float2 w, float3 paper, float d, float3 f)
            {
                float wet = smoothstep(.35, -.35, d); float3 c = paper * (_BloomStones > 0 ? lerp(float3(.27, .52, .95), float3(.07, .23, .74), saturate(-d * .22)) : lerp(float3(.40, .63, .92), float3(.11, .31, .72), saturate(-d * .22))), still = paper * (_BloomStones > 0 ? lerp(float3(.34, .55, .92), float3(.10, .27, .78), saturate(-d * .16)) : lerp(float3(.60, .73, .84), float3(.36, .52, .71), saturate(-d * .09)));
                if (f.z < .99)
                {
                    float flow = _BloomTime * .22, bend = Noise(w * .16) * 3; float n = Noise(float2(w.x * .32 + flow, w.y * 2.1 + bend)), m = Noise(float2(w.x * .55 - flow * .7, w.y * 3.7 - bend));
                    still *= 1 - .42 * smoothstep(.70, .80, n) * smoothstep(-.2, -1.6, d); still = lerp(still, _BloomPaper.rgb * 1.03, .75 * smoothstep(.76, .84, m) * smoothstep(-.6, -2.5, d));
                    float2 cell = floor(w / 5.5), at = frac(w / 5.5) - .5; float pick = Hash(cell + 3.7), size = .09 + .08 * Hash(cell + 9.1); at += (float2(Hash(cell), Hash(cell + 21)) - .5) * .45; at.x += sin(w.y * 7 + _BloomTime * 1.8) * .012; at.y *= 1.25;      // a thousand moons
                    float moon = smoothstep(size, size - .02, length(at)) * step(pick, .34) * smoothstep(-1.6, -3, d), halo = smoothstep(size * 2.1, size, length(at)) * step(pick, .34) * smoothstep(-1.6, -3, d);
                    still = lerp(still, _BloomPaper.rgb * 1.02, halo * .22); still = lerp(still, float3(1, .965, .88), moon * .9);
                }
                c = f.z > .01 ? lerp(still, River(f.xy, w, c, d), f.z) : still; c *= 1 - .50 * exp(-pow((d + .25) * 1.9, 2)) * (1 - f.z * .4); return lerp(paper, c, wet);
            }

            /// Flat stones of a garden path. x: distance to the nearest gap, y: which stone.
            float2 Stones(float2 w)
            {
                float2 c = floor(w), f = frac(w); float2 a = 9; float id = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 g = float2(x, y), h = g + .5 + .36 * (float2(Hash(c + g), Hash(c + g + 57)) - .5) * 2 - f; float d = dot(h, h); if (d < a.x) { a.y = a.x; a.x = d; id = Hash(c + g + 13); } else a.y = min(a.y, d); }
                return float2(sqrt(a.y) - sqrt(a.x), id);
            }

            /// Dead paper with cracks in it, and on top the ooze: black, wet, and full of the sky.
            float3 Fouled(float3 c, float2 w, inout float through)
            {
                float2 b = Blight(w); if (b.x > 0)
                {
                    through *= 1 - .4 * b.x;
                    float crack = abs(Noise(w * 1.1 + Noise(w * .6) * 2.2) - .5), hair = abs(Noise(w * 3.1 + 20) - .5); float3 dead = Ash(c) * (1 - .62 * smoothstep(.040, .008, crack) - .28 * smoothstep(.05, .01, hair)) * (.86 + .28 * Noise(w * 6));
                    c = lerp(c, dead, b.x); c *= 1 - .55 * exp(-pow((b.x - .5) * 3.6, 2));
                }
                if (b.y > 0)
                {
                    float2 q = w * 1.5 + float2(_BloomTime * .05, -_BloomTime * .035); float h = Noise(q), sx = Noise(q + float2(.16, 0)) - h, sy = Noise(q + float2(0, .16)) - h, deep = smoothstep(0, .10, b.y), lip = smoothstep(.015, .05, b.y) * smoothstep(.17, .08, b.y);
                    float shine = smoothstep(.098, .108, sx * .8 + sy * .6) * smoothstep(.10, .22, b.y) * .6; through *= 1 - .88 * deep; float3 ooze = float3(.010, .008, .014) + float3(.020, .017, .030) * smoothstep(.4, .7, h) + float3(.30, .27, .40) * lip * smoothstep(.38, .62, Noise(w * 1.1 + 31)) + float3(.62, .60, .74) * shine; c = lerp(c, ooze, deep);
                }
                return c + _BloomHealTint.rgb * exp(-pow((distance(w, _BloomHeal.xy) - _BloomHeal.z + (Fbm(w * .4) - .5) * 5) * .45, 2)) * (.15 + c);
            }

            /// White rings that spread and fade on black water.
            float Rings(float2 w)
            {
                float s = 0; for (int k = 0; k < 12; k++) { float4 r = _BloomRings[k]; float age = _BloomTime - r.z; if (r.w <= 0 || age < 0 || age > 3) continue; float d = distance(w, r.xy), at = .25 + age * .95, thin = .016 + age * .020; s += r.w * (exp(-pow((d - at) / thin, 2)) + .40 * exp(-pow((d - at * .62) / thin, 2))) * pow(1 - age / 3, 2) * smoothstep(.18, .62, Noise(w * 2.3 + k * 7)); } return s;
            }

            /// Forgotten ground is still black water with a skin of light around her. Where somebody walked the brush has left paper.
            float4 Forgotten(float2 w, float3 col, float known, float path, float through)
            {
                float ripple = Rings(w) * (1 - known) * (1 - path), streak = smoothstep(.30, .70, Noise(float2(w.x * 1.1, w.y * 7 + _BloomTime * .25)));
                float2 her = w - _BloomHero.xz; float hd = length(her), turn = atan2(her.x, her.y); ripple += _BloomLamp.w * (1 - known) * (1 - path) * smoothstep(1.15, .25, hd + (Noise(float2(turn * 2.2, hd * 3)) - .5) * .8) * smoothstep(.36, .60, Noise(float2(turn * 1.4 + 5, hd * 10 - _BloomTime * .5)) + .22 * smoothstep(.9, .1, hd));
                if (_BloomLamp.z > 0) { float2 to = _WorldSpaceCameraPos.xz - _BloomLamp.xy; to /= max(length(to), .01); float2 r = w - _BloomLamp.xy; float along = dot(r, to), lat = dot(r, float2(-to.y, to.x)), eye = distance(w, _WorldSpaceCameraPos.xz), band = Noise(float2(lat * .5 + 3, along * 1.5 + _BloomTime * .3)), edge = Noise(float2(lat * 1.3, along * 4 + 9)); ripple += _BloomLamp.z * exp(-pow(lat / (.06 + eye * (.014 + .040 * band * band)), 2)) * smoothstep(-.1, .6, along) * smoothstep(3, 9, eye) * exp(-max(0, along) * .11) * smoothstep(.34, .62, band * .7 + edge * .4) * (1 - known) * (1 - path); }
                col = lerp(float3(.0015, .0015, .002), col, max(known * .96, path)); col = lerp(col, col * .35 + _BloomPaper.rgb * .68, path * (1 - known * .45)); col += ripple * float3(.72, .685, .62); through = max(through, (1 - max(known, path)) * (.45 + .45 * streak) * saturate(1 - _BloomVoid.y * .1)); return float4(Drain(col, 0), through);
            }

            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; };
            V Vert(float3 p : POSITION) { V o; o.ws = TransformObjectToWorld(p); o.cs = TransformWorldToHClip(o.ws); return o; }
            float4 Frag(V i) : SV_Target
            {
                float2 w = i.ws.xz; float known = 1, path = 0;
                if (_BloomVoid.x > 0) { known = Known(i.ws); path = SAMPLE_TEXTURE2D_LOD(_BloomTrail, sampler_BloomTrail, (w - _BloomTrailArea.xy) * _BloomTrailArea.z + .5, 0).r * _BloomVoid.x; if (max(known, path) <= 0) return Forgotten(w, 0, 0, 0, 0); }      // most of the dark never needs the paper below
                float fibre = Noise(float2(w.x * 9 + w.y * 2, w.y * 1.6)) * .5 + Noise(float2(w.x * 1.8, w.y * 11 - w.x)) * .5;
                float wash = Fbm(w * .055 + 11), blot = Fbm(w * .32);
                float3 paper = _BloomPaper.rgb * (.90 + .10 * fibre) * lerp(1, .84, smoothstep(.5, .78, wash));
                paper = lerp(paper, paper * float3(.70, .66, .66), smoothstep(.60, .74, blot) * .35);
                for (int k = 0; k < 4; k++)
                {
                    float4 s = _BloomWash[k]; if (s.z <= .1) continue; float r = distance(w, s.xy) + (Fbm(w * .11 + k * 9) - .5) * 20, in_ = smoothstep(s.z, s.z - 5, r), rim_ = exp(-pow((r - s.z + 1.5) * .7, 2)); float3 pig = _BloomPigments[(uint)s.w].rgb;
                    paper = lerp(paper, paper * lerp(1, pig * 1.25 + .12, .62), in_ * (.50 + .35 * smoothstep(.35, .7, wash))); paper *= 1 - rim_ * .16 * (1 - pig);
                }
                if (_BloomStones > 0)      // the meadow of the prologue: washes of earth, moss and gold with blades drawn over them, and leaves under the maples
                {
                    float gold = max(smoothstep(.50, .70, Fbm(w * .07 + 63) + (fibre - .5) * .2), smoothstep(36, 15, distance(w, _BloomGrove.zw) + (wash - .5) * 18)), moss = smoothstep(.42, .64, Fbm(w * .085 + 21) + (fibre - .5) * .22) * (1 - gold * .8), grove = smoothstep(40, 12, distance(w, _BloomGrove.xy) + (wash - .5) * 18);
                    paper *= lerp(1, float3(.88, .79, .65), .35 + .5 * smoothstep(.34, .62, wash)); paper = lerp(paper, paper * float3(.60, .71, .44), moss * .85); paper = lerp(paper, paper * float3(1.02, .80, .38), gold * .85); float blade = smoothstep(.60, .80, Noise(float2(w.x * 7 + Noise(w * 1.3) * 3, w.y * 1.7))); paper *= 1 - .24 * blade * saturate(moss + gold);
                    float2 cell = floor(w * 1.7), q = frac(w * 1.7) - .5 + (float2(Hash(cell), Hash(cell + 31)) - .5) * .5; float pick = Hash(cell + 9), a = atan2(q.x, q.y) + pick * 6.3, leaf = smoothstep(.03, 0, length(q) - .17 * (.55 + .45 * abs(cos(a * 2.5)))) * step(Hash(cell + 77), .05 + .62 * grove); paper = lerp(paper, float3(.72, .10, .075) * (.75 + .5 * pick), leaf * .92);
                }
                float4 land = SAMPLE_TEXTURE2D_LOD(_BloomLand, sampler_BloomLand, w / (_BloomLandHalf * 2) + .5, 0); float3 river = 0; if (land.x < 4) { river = SAMPLE_TEXTURE2D_LOD(_BloomFlow, sampler_BloomFlow, w / (_BloomLandHalf * 2) + .5, 0).rgb; river.xy = (river.xy - .5) * float2(1024, 64); } float shore = land.x + (Fbm(w * .21) - .5) * lerp(4, 1.6, river.z), road = land.y + (Fbm(w * .33 + 5) - .5) * 3.2;
                if (_BloomStones > 0 && road < 1 && shore > -.5)
                {
                    float2 s = Stones(w * .85 + 40); float on = smoothstep(.5, -.4, road + (s.y - .5) * 1.6), gap = smoothstep(.05, .13, s.x); float3 stone = _BloomPaper.rgb * (.50 + .22 * s.y + .16 * wash) * float3(.95, .96, 1) * (.88 + .2 * Noise(w * 6)); stone = lerp(stone, stone * float3(.72, .86, .55), smoothstep(.55, .75, blot) * .8);
                    paper = lerp(paper, lerp(paper * float3(.52, .56, .44), stone, gap) * (1 - .30 * exp(-pow((s.x - .13) * 14, 2))), on);
                }
                else if (road < 1.4 && shore > -.5)      // trodden earth: a dry wash with ruts, and a broken line where the brush stopped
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
                float runs = river.z * smoothstep(.35, -.35, shore); if (shore < 1.2) paper = Water(w, paper, shore, river);
                float2 uv = w / (_BloomPaintArea.x * 2) + .5; float t = _BloomPaintArea.y;
                float2 bleed = (float2(Noise(w * 2.6), Noise(w * 2.6 + 40)) - .5) * t * 5;
                float4 p = SAMPLE_TEXTURE2D_LOD(_BloomPaint, sampler_BloomPaint, uv + bleed, 0);
                float around = (SAMPLE_TEXTURE2D_LOD(_BloomPaint, sampler_BloomPaint, uv + bleed + float2(t * 3, 0), 0).a + SAMPLE_TEXTURE2D_LOD(_BloomPaint, sampler_BloomPaint, uv + bleed - float2(t * 3, 0), 0).a
                    + SAMPLE_TEXTURE2D_LOD(_BloomPaint, sampler_BloomPaint, uv + bleed + float2(0, t * 3), 0).a + SAMPLE_TEXTURE2D_LOD(_BloomPaint, sampler_BloomPaint, uv + bleed - float2(0, t * 3), 0).a) * .25;
                float rim = saturate((p.a - around) * 2.6);                                  // pigment gathers where a wet edge dries
                float grain = lerp(.80, 1.12, Fbm(w * 3.1));
                float inside = all(abs(uv - .5) < .5);
                Light sun = GetMainLight(TransformWorldToShadowCoord(i.ws));
                float sh = smoothstep(.35, .65, sun.shadowAttenuation + (fibre - .5) * .35); float3 light = lerp(float3(.56, .53, .62), 1, sh);
                float3 col = lerp(Recolour(paper * light, i.ws, runs), p.rgb * grain * lerp(1, fibre + .45, .35) * light, saturate(p.a * (.80 + .25 * fibre)) * inside);      // her strokes and running water have their colour before the land has
                col *= 1 - rim * .45;
                float through = 0, calm = smoothstep(.1, -1.2, shore) * (.55 + .45 * smoothstep(.35, .65, Noise(lerp(float2(w.x * .7, w.y * 5 + _BloomTime * .35), float2((river.x - _BloomTime * 1.7) * .4, river.y * 3), step(.5, river.z))))) * (1 - runs * .78); col *= 1 - calm * .18; through = calm * .42; if (_BloomHeal.w > 0) col = Fouled(col, w, through);
                if (_BloomVoid.x > 0) return Forgotten(w, col, known, path, through);
                return float4(Aerial(col, i.ws), through);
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
