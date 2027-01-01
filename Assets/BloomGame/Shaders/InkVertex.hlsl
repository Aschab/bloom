#ifndef BLOOM_INK_VERTEX
#define BLOOM_INK_VERTEX
#include "Common.hlsl"
#include "Birth.hlsl"

CBUFFER_START(UnityPerMaterial)
float4 _Tint, _Flash, _Wash;
float _Outline, _Divine, _BoneCount, _Sway, _Dissolve, _Keep, _Mirror, _Lamp;
CBUFFER_END

float4 _BloomHero;      // what the camera must see: the girl, or a beaten boss. w is how wide the view opens, 0 for not at all

struct Attributes
{
    float3 positionOS : POSITION; float3 normalOS : NORMAL; float4 color : COLOR; float2 uv : TEXCOORD0; float2 bone : TEXCOORD1;
    #if defined(_OOZE)
    float3 rest : TEXCOORD2;
    #endif
    uint iid : SV_InstanceID;
};
struct Point { float3 ws, n; float3 color; float outline; float4 fx; float3 mood; float4 plate; };          // fx: flash, dissolve, pigment, height. mood: about to strike, dazed, filling with colour

#if defined(_CROWD)
struct Agent { float3 pos; float yaw, scale, frameA, frameB, blend, flash, dissolve, tint, tumble, threat, daze, fill, spare; };
StructuredBuffer<Agent> _Instances;
StructuredBuffer<float4> _BoneRows;
float4 _Plates[24]; float _Plated;      // painted armour: a colour for every bone, a is how much of it is left
float3x4 Bone(float frame, float bone) { uint o = ((uint)frame * (uint)_BoneCount + (uint)bone) * 3; return float3x4(_BoneRows[o], _BoneRows[o + 1], _BoneRows[o + 2]); }
#elif defined(_FLORA)
struct Flora { float3 pos; float yaw, scale, birth, tint, life; };
StructuredBuffer<Flora> _Instances;
#endif

float3 Turn(float3 v, float yaw) { float s, c; sincos(yaw, s, c); return float3(v.x * c + v.z * s, v.y, -v.x * s + v.z * c); }

Point Fetch(Attributes v)
{
    Point o; float3 p = v.positionOS, n = v.normalOS;
    o.color = Linear(v.color.rgb); o.outline = v.color.a; o.fx = 0; o.mood = 0; o.plate = 0; o.fx.w = p.y;
#if defined(_CROWD)
    Agent a = _Instances[v.iid];
    float3x4 m = Bone(a.frameA, v.bone.x) * (1 - a.blend) + Bone(a.frameB, v.bone.x) * a.blend;
    p = mul(m, float4(p, 1)); n = mul((float3x3)m, n);
    if (a.tumble != 0) { float s, c; sincos(a.tumble, s, c); p.y -= .95; p.yz = float2(p.y * c - p.z * s, p.y * s + p.z * c); p.y += .95; n.yz = float2(n.y * c - n.z * s, n.y * s + n.z * c); }
    float near = .72 * (1 - smoothstep(2.8, 5.2, distance(a.pos + float3(0, 1, 0), _WorldSpaceCameraPos)));      // never hide the hero behind a soldier
    o.fx = float4(a.flash, max(a.dissolve, near), a.tint, p.y); o.mood = float3(a.threat, a.daze, a.fill); if (_Plated > 0) o.plate = _Plates[(uint)v.bone.x];
    o.ws = Turn(p * a.scale, a.yaw) + a.pos; o.n = Turn(n, a.yaw);
#elif defined(_FLORA)
    Flora a = _Instances[v.iid];
    float age = _BloomTime - a.birth, g = saturate(age / .45), grow = 1 - pow(1 - g, 3) + sin(g * 3.14159) * .22;
    if (a.life > 0) grow *= 1 - smoothstep(a.life - .5, a.life, age);
    if (_BloomHero.w > 0) grow *= lerp(.22, 1, smoothstep(.8, 2.6, distance(a.pos.xz, _BloomHero.xz))) * smoothstep(1.5, 4.5, distance(a.pos, _WorldSpaceCameraPos));      // plants bow around the girl and never cover the lens
    grow *= 1 - .45 * Blight(a.pos.xz).x;      // plants wither in the blight
    p *= a.scale * grow;
    float w = sin(_BloomTime * 1.7 + a.pos.x * .35 + a.pos.z * .22) + .4 * sin(_BloomTime * 4.1 + a.pos.x);
    p.xz += float2(.07, .03) * w * _Sway * p.y * p.y;
    o.ws = Turn(p, a.yaw) + a.pos; o.n = Turn(n, a.yaw); o.mood.y = a.life >= 0;      // what grows out of her strokes has their colour, what grew there before has lost it
    if (a.tint > .5) { float l = dot(o.color, float3(.3, .5, .2)); o.color = lerp(o.color, _BloomPigments[(uint)a.tint].rgb * (.45 + 1.2 * l), .85); }
#else
    o.ws = TransformObjectToWorld(p); float2 windy = 0; if (_Sway > 0) { float h = max(0, o.ws.y), g = sin(_BloomTime * 1.5 + o.ws.x * .30 + o.ws.z * .19) + .45 * sin(_BloomTime * 3.7 + o.ws.x * 1.1), near = smoothstep(1.5, .3, distance(o.ws.xz, _BloomHero.xz)) * step(.01, _BloomHero.w); windy = float2(.075, .035) * g * _Sway * h * h + (o.ws.xz - _BloomHero.xz) * near * h * .7; } o.ws.xz += windy; o.n = TransformObjectToWorldNormal(n); if (_Mirror > 0) { o.ws.y = -o.ws.y; o.n.y = -o.n.y; }      // the same thing upside down, seen through the water
#endif
    o.fx.x = max(o.fx.x, _Flash.a); o.fx.y = max(o.fx.y, _Dissolve);
    return o;
}

void Dissolve(float amount, float3 ws)
{
    #if !defined(_CROWD) && !defined(_FLORA)
    if (_BloomBirth.w > 0 && _Keep >= 1) clip(Born(ws, _Keep > 1.5));
    #endif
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
#endif
