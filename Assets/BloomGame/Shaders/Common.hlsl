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
    return Drain(lerp(col, _BloomPaper.rgb, f * _BloomFog.z), keep);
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
