#ifndef BLOOM_BIRTH
#define BLOOM_BIRTH
// The opening: strokes of ink fall out of the dark, and where they have passed she stands. They are painted once, on a canvas that hangs where she stands and faces the camera;
// it holds for every point the second in which the brush comes by. Her body, her reflection and the ink beside her all read it, so they belong together.
float4 _BloomBirth;      // where she stands: x, z. Then the seconds since it began, and when the last gaps close. 0 there when nothing is being painted
TEXTURE2D(_BloomBirthCanvas); SAMPLER(sampler_BloomBirthCanvas);      // rgb: body, one stroke after the other in another channel so that they may cross. a: the ribbon
static const float BirthSize = 2.4, BirthLow = .2;

float4 Canvas(float2 at) { return SAMPLE_TEXTURE2D_LOD(_BloomBirthCanvas, sampler_BloomBirthCanvas, float2(at.x / BirthSize + .5, (at.y + BirthLow) / BirthSize), 0); }
/// Seconds since the brush came by, below 0 before.
float Born(float3 ws, bool red)
{
    float3 eye = _WorldSpaceCameraPos; if (ws.y < 0) { ws.y = -ws.y; eye.y = -eye.y; }      // what lies under the water is seen from the other side
    float2 at = (eye + (ws - eye) * (_BloomBirth.y - eye.z) / (ws.z - eye.z)).xy; at.x -= _BloomBirth.x; float4 t = Canvas(at); float rest = _BloomBirth.w + (Fbm(ws.xy * 5) - .5) * .5;
    return _BloomBirth.z - min(red ? t.a : min(t.r, min(t.g, t.b)), rest);
}
#endif
