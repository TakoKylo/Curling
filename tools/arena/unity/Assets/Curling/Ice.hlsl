// The ice of the four sheets. Rings and lines are worked out for each spot instead of being a picture: sharp from near by, smooth from far off.
// The measures are the ones in Plan.cs (Arena.cs checks that).
#include "Curling.hlsl"

#define TEE 30.4
#define HOG 19.2
#define BACK 33.6
#define HACK 36.8
#define PITCH 10.5
#define HALF_SHEET 4.15
#define RING_12 3.2
#define RING_8 2.13
#define RING_4 1.07
#define BUTTON 0.27

Texture2D _Pebble; SamplerState sampler_Pebble;     // slopes, the tops that stones have worn flat, frost
Texture2D _Marks; SamplerState sampler_Marks;

/// How much of a pixel "wide" across, "off" away from the middle of a line, the line covers
float Line(float off, float halfWidth, float wide)
{
    wide = max(wide, 1e-4);
    return (clamp(off + wide * 0.5, -halfWidth, halfWidth) - clamp(off - wide * 0.5, -halfWidth, halfWidth)) / wide;
}

/// What is under the surface at a place of the hall
float3 Painted(float2 p)
{
    const float3 snow = float3(0.900, 0.925, 0.955), green = float3(0.002, 0.125, 0.036), lime = float3(0.265, 0.560, 0.050), ink = float3(0.018, 0.026, 0.055), red = float3(0.520, 0.014, 0.026);
    float sheet = clamp(floor(p.x / PITCH + 2), 0, 3), x = p.x - (sheet - 1.5) * PITCH, z = abs(p.y);
    float2 wide = fwidth(p);
    float r = length(float2(x, z - TEE)), wr = max(fwidth(r), 1e-4);
    float3 c = snow;
    c = lerp(c, green, saturate((RING_12 - r) / wr + 0.5));
    c = lerp(c, snow, saturate((RING_8 - r) / wr + 0.5));
    c = lerp(c, lime, saturate((RING_4 - r) / wr + 0.5));
    c = lerp(c, snow, saturate((BUTTON - r) / wr + 0.5));
    // Lines: centre, tee, back, hog, hack, and the short ones where others wait
    float across = Line(x, 0.011, wide.x), along = Line(z - TEE, 0.011, wide.y) + Line(z - BACK, 0.011, wide.y);
    along += Line(z - HACK, 0.011, wide.y) * saturate((0.42 - abs(x)) / max(wide.x, 1e-4) + 0.5);
    along += Line(z - HOG + 2.1, 0.011, wide.y) * saturate((abs(x) - HALF_SHEET + 0.32) / max(wide.x, 1e-4) + 0.5);
    across *= saturate((HACK + 0.011 - z) / max(wide.y, 1e-4) + 0.5);
    c = lerp(c, red, Line(z - HOG, 0.085, wide.y));
    c = lerp(c, ink, saturate(across + along) * 0.92);
    return c;
}

struct Skin { float3 n; float2 spread; float mirror; float depth; float dirt; };

/// The surface itself: pebbles near by, which further away turn into a rougher whole
Skin Surface(float3 world, float3 view)
{
    Skin s;
    float2 p = world.xz, dx = ddx(p), dy = ddy(p);
    float size = sqrt(max(dot(dx, dx), dot(dy, dy)));               // of a pixel, the long way
    float4 pebble = _Pebble.Sample(sampler_Pebble, p / 0.5);
    float3 marks = _Marks.Sample(sampler_Marks, p / 3.7).rgb, wide = _Marks.Sample(sampler_Marks, p.yx / 9.3 + 0.21).rgb;
    float near = saturate(1.25 - size / 0.010);                      // are pebbles bigger than a pixel?
    float2 slope = (pebble.xy * 2 - 1.004) * 0.16 * near;
    // Long, soft waves: ice is never quite flat
    float2 wave = float2(sin(p.x * 1.9 + 1.3 * sin(p.y * 0.7)) + sin(p.y * 2.3 + p.x * 0.6), sin(p.y * 1.7 + 1.1 * sin(p.x * 0.9)) + sin(p.x * 2.6 - p.y * 0.8)) * 0.0011;
    s.n = normalize(float3(slope.x + wave.x, 1, slope.y + wave.y));
    float rough = lerp(0.034, 0.011, near) * (0.75 + 0.55 * wide.b + 0.35 * marks.g);
    float nv = saturate(view.y), k = 1 - nv, k2 = k * k;
    s.spread = float2(2, 2 * max(nv, 0.12)) * rough;
    s.mirror = 0.02 + (0.30 - 0.02) * k2 * k2 * k;
    s.depth = pebble.b * near;
    s.dirt = saturate(wide.g * 0.7 + marks.r * 0.5 - 0.35);
    return s;
}

float3 Mirrored(float3 world, float3 view, Skin s)
{
    float3 r = reflect(-view, s.n); r.y = max(abs(r.y), 0.004); r = normalize(r);
    // What stands around, drawn out up and down, as a rough floor does it
    float up = s.spread.x * 0.9;
    float3 a = normalize(r + float3(0, up, 0)), b = normalize(float3(r.x, max(r.y - up * 0.7, 0.004), r.z));
    float3 room = (Mirror(world, r, s.spread.x * 0.7) * 2 + Mirror(world, a, s.spread.x) + Mirror(world, b, s.spread.x * 0.7)) / 4;
    return room + Lamps(world, r, s.spread + 0.003);
}

/// Where the paint under the surface is seen, looking through 12 mm of ice
float2 Through(float3 world, float3 view)
{
    float2 side = view.xz / 1.31;
    return world.xz - side / sqrt(max(0.05, 1 - dot(side, side))) * 0.012;
}
