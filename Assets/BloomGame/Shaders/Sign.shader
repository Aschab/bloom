Shader "BloomGame/Sign"
{
    // Flat brush marks that speak to the player: who attacks and when, where a counter will go, and the splats of hits. Built by SignView.
    Properties { }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent+20" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" } Blend SrcAlpha OneMinusSrcAlpha ZWrite Off ZTest Always Cull Off
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #include "Common.hlsl"
            float4 _BloomHero;
            struct A { float3 p : POSITION; float4 uv : TEXCOORD0; float4 ex : TEXCOORD1; float4 color : COLOR; };      // uv = -1..1, progress, kind; ex = half size in metres, seed, heat
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float4 uv : TEXCOORD1; float4 ex : TEXCOORD2; float4 color : COLOR; };
            V Vert(A v) { V o; o.ws = v.p; o.uv = v.uv; o.ex = v.ex; o.color = v.color; o.cs = TransformWorldToHClip(v.p); return o; }

            /// Marks on the ground show through the crowd but never cover the girl.
            float Behind(float3 ws)
            {
                float2 to = ws.xz - _WorldSpaceCameraPos.xz, h = _BloomHero.xz - _WorldSpaceCameraPos.xz; float len = max(dot(to, to), .001), t = dot(h, to) / len; if (t >= 1) return 1;
                float side = abs(h.x * to.y - h.y * to.x) / sqrt(len), y = lerp(_WorldSpaceCameraPos.y, ws.y, t) - _BloomHero.y; return 1 - .92 * smoothstep(.50, .28, side) * step(y, .75) * step(-1.25, y);
            }

            /// Splashes open up wherever they would cover her.
            float Open(float3 ws)
            {
                float3 to = _BloomHero.xyz - _WorldSpaceCameraPos, d = normalize(ws - _WorldSpaceCameraPos); return lerp(1, smoothstep(.65, 1.25, length(to - d * dot(to, d))), .92 * step(.5, _BloomHero.w));
            }

            float4 Frag(V i) : SV_Target
            {
                float2 d = i.uv.xy; float p = i.uv.z, kind = i.uv.w, seed = i.ex.z, heat = i.ex.w, a = 0, halo = 0; float3 c = i.color.rgb; float r = length(d), ang = atan2(d.x, d.y);
                float grain = Noise(d * float2(9, 3) + seed * 7);
                if (kind < .5)      // who: a crescent around the girl with its point towards the attacker
                {
                    float m = r * i.ex.x, w = lerp(.62, .40, p), u = abs(ang) / w, thick = lerp(.15, .36, p) * saturate(1 - u * u) + .36 * saturate(1 - abs(ang) / .15), in_ = lerp(1.60, 1.34, p), e = min(m - in_, in_ + thick - m);
                    a = smoothstep(-.02, .03, e - .02 * grain) * step(u, 1); halo = smoothstep(-.10, -.02, e) * step(u, 1.08) * .75; a *= Behind(i.ws); halo *= Behind(i.ws);
                }
                else if (kind < 1.5)      // when: a ring that closes on her
                {
                    float m = r * i.ex.x, at = lerp(i.ex.x * .94, .95, p), e = lerp(.035, .075, p) - abs(m - at); a = smoothstep(-.02, .02, e) * step(.12, Noise(float2(ang * 5, seed))); halo = smoothstep(-.07, 0, e) * .55; a *= Behind(i.ws); halo *= Behind(i.ws);
                }
                else if (kind < 2.5)      // where the counter goes
                {
                    float y = (d.y + 1) * .5 * i.ex.y * 2, L = i.ex.y * 2 * saturate(p), x = d.x * i.ex.x + sin(y * 1.7 + seed) * .05, tip = L - .95, e = y < tip ? .15 + .10 * sin(saturate(y / max(tip, .1)) * 3) - abs(x) : (L - y) * .62 - abs(x);
                    float dry = Noise(float2(x * 20 + 5, y * .8 - _BloomTime * 3)); a = smoothstep(-.01, .03, e) * smoothstep(.55, .75, y) * (y < tip ? smoothstep(.22, .42, dry + saturate(y / tip) * .35) : 1); halo = smoothstep(-.09, -.02, e) * smoothstep(.45, .65, y) * .85; a *= Behind(i.ws); halo *= Behind(i.ws);
                }
                else if (kind < 3.5)      // over an attacker: one dab of the brush and its drop
                {
                    float2 q = d; q.x += .10 * sin(q.y * 3 + seed); float e = q.y > -.30 ? min((.30 + .16 * q.y) * smoothstep(-.36, .05, q.y) - abs(q.x), .92 - q.y) : -1; e = max(e, .19 - length(q - float2(-.03, -.66))); a = smoothstep(-.02, .06, e - .05 * grain); halo = smoothstep(-.20, -.06, e) * .85;
                }
                else if (kind < 4.5) { float s = 1 - sqrt(abs(d.x)) - sqrt(abs(d.y)); a = smoothstep(0, .10, s) * smoothstep(1, .6, p); halo = 0; c = lerp(c, 1, smoothstep(.05, .30, s)); }      // glint on a weapon: dodge now
                else if (kind < 5.5)      // hit: a splat that bursts and dries up
                {
                    float grow = 1 - pow(1 - saturate(p * 2.6), 3), s1 = Noise(float2(cos(ang) * 3.1 + seed * 9, sin(ang) * 3.1 + seed)), s2 = Noise(float2(cos(ang) * 8 + seed * 3, sin(ang) * 8 + seed * 5)), spike = (.16 + .34 * s1 + .75 * s2 * s2 * s2) * grow, hole = spike * smoothstep(.12, 1, p) * (.95 + .25 * s1), w = fwidth(r) + .012;      // a crown of ink: it opens from the middle and only the tips remain
                    a = smoothstep(w, -w, r - spike) * smoothstep(-w, w, r - hole); float2 q = d * 6 + seed * 13, cell = floor(q); float h = Hash(cell + seed); a = max(a, step(.86, h) * smoothstep(.30, .22, length(frac(q) - .5) * (1 + h)) * step(r, .30 + grow * .62) * step(spike, r) * step(p, .3 + h * .6)); c = lerp(c, 1, .30 * smoothstep(.18, 0, p)); a *= Open(i.ws);
                }
                else if (kind < 6.5) { float at = 1 - pow(1 - p, 3), w = (1 - p) * .075 + .008; a = smoothstep(0, .02, w - abs(r - at * .85) - .05 * (Noise(float2(cos(ang) * 4 + seed, sin(ang) * 4 + seed)) - .3)) * (1 - p * p) * Open(i.ws); }      // a body turning into colour
                else if (kind > 7.5) { float m = r * i.ex.x, e = .075 - abs(m - 1.12), left = p - (ang + 3.14159) / 6.28319; a = smoothstep(-.015, .015, e - .02 * grain) * step(0, left); halo = smoothstep(-.06, -.03, e) * step(-.008, left); float k = max(a, halo); if (k < .01) discard; return float4(lerp(_BloomInk.rgb, float3(1, .98, .92), a), k * i.color.a * Behind(i.ws)); }      // the paper ring of a girl who cannot be hurt
                else { float w = pow(1 - d.y * d.y, .7) * (1 - p * .7); a = Open(i.ws) * smoothstep(0, .25, w - abs(d.x)) * smoothstep(p - .25, p + .1, Noise(float2(d.x * 8 + seed, d.y * 2 + seed))); }      // a cut or a speed line

                float hot = smoothstep(.72, .92, heat); c = lerp(c, float3(1, .80, .36), hot * (.65 + .35 * sin(_BloomTime * 40)));
                float3 under = kind < 1.5 || kind > 2.5 ? lerp(_BloomPaper.rgb, float3(.25, .02, .01), hot * .8) : _BloomPaper.rgb; float k = max(a, halo); if (k < .004) discard; if (_BloomFocus.y > 0) { c = kind > 3.5 ? float3(.80, .02, .015) : c; }
                return float4(lerp(under, c, a / max(k, .001)), k * i.color.a);
            }
            ENDHLSL
        }
    }
}
