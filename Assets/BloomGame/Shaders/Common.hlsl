#ifndef BLOOM_COMMON
#define BLOOM_COMMON
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

// Set once by Look.cs
float4 _BloomPaper, _BloomInk, _BloomFog;       // the paper of this chapter. Fog: start, length, strength
float4 _BloomSheet;                             // the paper of paintings and of Tabi, always the same
float4 _BloomPigments[15];
float _BloomTime;
float4 _BloomFocus;                             // x: how far the world has drained to ink wash around a dodge, y: 1 during the black and white frame of a counter

float Hash(float2 p) { p = frac(p * float2(123.34, 345.45)); p += dot(p, p + 34.345); return frac(p.x * p.y); }
float Noise(float2 p)
{
    float2 i = floor(p), f = frac(p); f = f * f * (3 - 2 * f);
    return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x), lerp(Hash(i + float2(0, 1)), Hash(i + 1), f.x), f.y);
}
float Fbm(float2 p) { return Noise(p) * .5 + Noise(p * 2.03 + 7) * .27 + Noise(p * 4.1 + 3) * .15 + Noise(p * 8.3) * .08; }
float3 Linear(float3 c) { return c * (c * (c * .305306011 + .682171111) + .012522878); }

// The prologue. While the land is forgotten it is black, except where somebody has walked; then it is grey, until each pigment comes back in a wave.
float4 _BloomVoid;              // how dark, radius of the white wash, its centre
float4 _BloomHues;              // red, yellow, blue: how much the girl herself has back. w: 1 while the land has to be coloured at all
float4 _BloomWaves[3];          // red, yellow, blue: centre, radius, brightness of the front
float4 _BloomMaple;              // centre and radius: the great maple never lost its red. w: 1 while a colour is on its way
float4 _BloomTrailArea;         // centre, 1 / size
TEXTURE2D(_BloomTrail); SAMPLER(sampler_BloomTrail);      // r: the brushed path, g: how close somebody has been

/// 0 where the land is still forgotten. High things take longer to come out of the dark than stones.
float Known(float3 ws, out float wash)
{
    wash = 1; if (_BloomVoid.x <= 0) return 1; float away = distance(ws, _WorldSpaceCameraPos);
    float2 t = SAMPLE_TEXTURE2D_LOD(_BloomTrail, sampler_BloomTrail, (ws.xz - _BloomTrailArea.xy) * _BloomTrailArea.z + .5, 0).rg; if (_BloomVoid.x >= 1 && _BloomVoid.y <= -20 && (t.g <= 0 || away > 58)) { wash = 0; return 0; } float n = Fbm(ws.xz * .8 + ws.y * .37);
    float seen = smoothstep(.34, .72, t.g + (n - .5) * .70 + min(max(0, ws.y), 2.5) * .13 * saturate(t.g * 9 - .1) - max(0, ws.y - 7) * .025); wash = smoothstep(_BloomVoid.y, _BloomVoid.y - 5 - _BloomVoid.y * .12, distance(ws.xz, _BloomVoid.zw) + (Fbm(ws.xz * .13 + 4) - .5) * 16 + ws.y * .35);
    seen *= smoothstep(58, 42, away);      // the dark closes behind her. Valley.Dim draws nothing beyond
    wash = max(wash, 1 - _BloomVoid.x); return max(seen, wash);
}
float Known(float3 ws) { float wash; return Known(ws, wash); }

/// A colour as far as its pigments are there, read from its hue: an orange needs red and yellow, a green yellow and blue. With one of the two it shows that one, with neither it is grey.
float3 Held(float3 c, float3 have, float3 paper)
{
    float l = dot(c, float3(.30, .56, .14)), hi = max(c.r, max(c.g, c.b)), d = hi - min(c.r, min(c.g, c.b)); float3 grey = l * paper; if (d < 1e-4) return grey; float h = hi == c.r ? frac((c.g - c.b) / d / 6 + 1) * 6 : hi == c.g ? (c.b - c.r) / d + 2 : (c.r - c.g) / d + 4;
    float3 need = float3(1 - smoothstep(.55, .75, h) + smoothstep(4.2, 4.6, h), smoothstep(.12, .35, h) * (1 - smoothstep(2.8, 3.2, h)), smoothstep(1.15, 1.6, h) * (1 - smoothstep(5.55, 5.85, h))), there = need * have, full = 1 - need + there;
    float3 part = (there.x * float3(1.75, .72, .52) + there.y * float3(1.45, .95, .25) + there.z * float3(.45, .95, 2.4)) / max(.001, there.x + there.y + there.z);
    return lerp(lerp(grey, l * part, saturate(d / hi * 1.5) * .72 * max(there.x, max(there.y, there.z))), c, full.x * full.y * full.z);
}

/// Greys what still lacks a pigment. The front of a wave glows in its colour. own: 1 for what still has all of its colour.
float3 Recolour(float3 c, float3 ws, float own = 0)
{
    if (_BloomHues.w <= 0) return c; float3 have, tint = 0; float n = _BloomMaple.w > 0 ? (Fbm(ws.xz * .09 + 2) - .5) * 26 + (Noise(ws.xz * .9) - .5) * 3 + ws.y * .4 : 0; for (int k = 0; k < 3; k++) { float r = distance(ws.xz, _BloomWaves[k].xy) + n; have[k] = smoothstep(_BloomWaves[k].z, _BloomWaves[k].z - 7, r); tint += _BloomPigments[k == 0 ? 1 : k == 1 ? 5 : 3].rgb * exp(-pow((r - _BloomWaves[k].z + 2) * .30, 2)) * _BloomWaves[k].w; }
    have.x = max(have.x, smoothstep(_BloomMaple.z, _BloomMaple.z - 4, distance(ws.xz, _BloomMaple.xy))); have = max(have, own); return lerp(c, Held(c, have, float3(1.02, 1, .955)), _BloomHues.w) + tint * (.10 + dot(c, float3(.30, .56, .14)) * 1.1);
}
/// Whether a lamp burns here: yellow light has to reach it first.
float Lamp(float3 ws) { return _BloomHues.w <= 0 ? 1 : max(1 - _BloomHues.w, smoothstep(_BloomWaves[1].z, _BloomWaves[1].z - 1.5, distance(ws.xz, _BloomWaves[1].xy))); }
/// The same for what she wears, without the wave.
float3 Reclothe(float3 c) { return _BloomHues.w <= 0 ? c : lerp(c, Held(c, _BloomHues.xyz, float3(1.03, 1, .945)), _BloomHues.w); }

// The blight. Where corrupted creatures walk and strike, the land loses its colour and black ooze dries on it. Her strokes wipe it away.
float4 _BloomPaintArea;         // half size of the painted land, texel
TEXTURE2D(_BloomBlight); SAMPLER(sampler_BloomBlight);
float4 _BloomHeal, _BloomHealTint;      // the wave that gives the land back when a guardian falls: centre, radius. w: 1 while there is any blight

/// x: how much of its colour this place has lost. y: above 0 where ooze still stands, and how deep.
float2 Blight(float2 w)
{
    if (_BloomHeal.w <= 0) return 0; float2 b = SAMPLE_TEXTURE2D_LOD(_BloomBlight, sampler_BloomBlight, w / (_BloomPaintArea.x * 2) + .5, 0).rg; if (max(b.x, b.y) <= .004) return 0;
    float n = Fbm(w * .85) - .5, there = smoothstep(_BloomHeal.z - 1, _BloomHeal.z + 1, distance(w, _BloomHeal.xy) + n * 7); return float2(smoothstep(.20, .46, b.x + n * .55 * step(.004, b.x)), (b.y > .004 ? b.y + (Fbm(w * 1.5 + 9) - .5) * .8 - .34 : 0)) * there;
}
float3 Ash(float3 c) { return dot(c, float3(.30, .56, .14)) * float3(.60, .59, .66); }
/// What stands in the blight turns to ash from its foot upwards.
float3 Blighted(float3 c, float3 ws)
{
    if (_BloomHeal.w <= 0) return c; float front = exp(-pow((distance(ws.xz, _BloomHeal.xy) - _BloomHeal.z) * .35, 2)); return lerp(c, Ash(c), Blight(ws.xz).x * smoothstep(5, 2, ws.y)) + _BloomHealTint.rgb * front * (.12 + c);
}

/// Takes the colour out of the world. Things that matter right now keep theirs.
float3 Drain(float3 c, float keep)
{
    float l = dot(c, float3(.25, .6, .15)); c = lerp(c, lerp(_BloomInk.rgb, _BloomPaper.rgb * .96, smoothstep(0, .85, pow(l, .8))), _BloomFocus.x * (1 - keep));
    return _BloomFocus.y > 0 ? lerp(float3(.012, .010, .016), float3(1, .96, .88), smoothstep(.16, .20, l)) : c;
}

float3 Aerial(float3 col, float3 ws, float keep = 0)
{
    float d = distance(ws.xz, _WorldSpaceCameraPos.xz);
    float f = saturate((d - _BloomFog.x) / _BloomFog.y); f = 1 - (1 - f) * (1 - f);
    f *= lerp(1, .55, saturate((ws.y - 2) / 30));
    float wash = 1, known = _BloomVoid.x > 0 && keep < .5 ? Known(ws, wash) : 1; col = lerp(float3(.0015, .0015, .002), lerp(col, _BloomPaper.rgb, f * _BloomFog.z * wash), known);      // mist comes back with the light
    return Drain(col, keep);
}

// Dry-brush coverage of a stroke. u runs along it (0..1), v across it (0..1).
float Bristles(float2 uv, float len, float seed, float reveal, float erode, float soft, out float streak)
{
    float along = uv.x * len;
    streak = Noise(float2(along * .22 + seed, uv.y * 34 + seed * 7));
    float coarse = Noise(float2(along * .5 + seed * 3, uv.y * 9));
    float edge = min(uv.y, 1 - uv.y) * 2;
    float body = smoothstep(0, .22, edge - .16 * Noise(float2(along * 1.4, seed + uv.y * 3)));
    float start = smoothstep(0, .05, uv.x - .03 * streak);
    float wet = 1 - uv.x / max(reveal, .001);                                   // 0 at the head, 1 at the tail
    float dry = .15 + .42 * saturate(wet * .5 + erode * 1.4) + erode * .7;
    float a = smoothstep(dry - .12, dry + .16, streak * .62 + coarse * .38 + edge * .22);
    float tip = (.15 + .95 * Noise(float2(seed * 5, uv.y * 26)) + .7 * (1 - edge) * (1 - edge)) / len;      // bristles end at different lengths
    float end = soft > 0 ? smoothstep(0, .10 / len, reveal - tip - uv.x) : step(uv.x, reveal) * smoothstep(0, .10 / len, 1 - tip - uv.x);
    return a * body * start * end;
}
#endif
