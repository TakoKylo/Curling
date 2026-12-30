// What the curling hall's shaders share. Written without the render pipeline's own files, only against what it sets.
#ifndef CURLING_HALL
#define CURLING_HALL

float4x4 unity_ObjectToWorld;
float4x4 unity_MatrixVP;
float3 _WorldSpaceCameraPos;
float4 _Time;

SamplerState sampler_LinearClamp;
SamplerState sampler_LinearRepeat;
SamplerState sampler_TrilinearClamp;

// ---- small things ----

float Luma(float3 c) { return dot(c, float3(0.2126, 0.7152, 0.0722)); }

/// The game shows colours as they are, up to 1. What is brighter bends into it.
float3 Shown(float3 c)
{
    c = max(c, 0);
    float3 over = max(c - 0.7, 0);
    return min(c, 0.7) + 0.3 * (1 - exp(-over / 0.3));
}

/// Something that shines: very bright colours get whiter in the middle, as a camera sees them
float3 Burning(float3 color, float strength)
{
    float3 c = color * strength;
    float over = max(0, max(c.r, max(c.g, c.b)) - 0.85);
    return Shown(c + over * 0.55 * strength * 0.5);
}

/// How bright a lamp is at this moment: Shine in the builder
float Moment(float kind, float phase)
{
    if (kind < 0.5) return 1;
    return frac(_Time.y * 0.72 + phase) < 0.5 ? 1 : 0.12;
}

// ---- shadows of players: the game's one live light, straight from above ----

float4x4 _MainLightWorldToShadow[5];
float4 _CascadeShadowSplitSpheres0, _CascadeShadowSplitSpheres1, _CascadeShadowSplitSpheres2, _CascadeShadowSplitSpheres3, _CascadeShadowSplitSphereRadii;
float4 _MainLightShadowParams;      // strength, soft, fade by distance
float4 _MainLightShadowmapSize;     // 1/w, 1/h, w, h
Texture2D _MainLightShadowmapTexture;
SamplerComparisonState sampler_LinearClampCompare;

float Shadow(float3 p)
{
#if defined(_MAIN_LIGHT_SHADOWS) || defined(_MAIN_LIGHT_SHADOWS_CASCADE)
    int cascade = 0;
    #if defined(_MAIN_LIGHT_SHADOWS_CASCADE)
        float3 a = p - _CascadeShadowSplitSpheres0.xyz, b = p - _CascadeShadowSplitSpheres1.xyz, c = p - _CascadeShadowSplitSpheres2.xyz, d = p - _CascadeShadowSplitSpheres3.xyz;
        float4 inside = float4(dot(a, a), dot(b, b), dot(c, c), dot(d, d)) < _CascadeShadowSplitSphereRadii;
        inside.yzw = saturate(inside.yzw - inside.xyz);
        cascade = (int)(4 - dot(inside, float4(4, 3, 2, 1)));
        if (cascade > 3) return 1;
    #endif
    float3 at = mul(_MainLightWorldToShadow[cascade], float4(p, 1)).xyz;
    if (at.z <= 0 || at.z >= 1) return 1;
    float3 away = p - _WorldSpaceCameraPos;
    float fade = saturate(dot(away, away) * _MainLightShadowParams.z + _MainLightShadowParams.w);
    if (fade >= 1) return 1;
    // Four softened samples, turned a little, so that they don't line up with the shadow map
    float2 texel = _MainLightShadowmapSize.xy, a1 = float2(1.35, 0.55) * texel, b1 = float2(-0.55, 1.35) * texel;
    float lit = 0.25 * (_MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy + a1, at.z) + _MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy - a1, at.z)
        + _MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy + b1, at.z) + _MainLightShadowmapTexture.SampleCmpLevelZero(sampler_LinearClampCompare, at.xy - b1, at.z));
    return lerp(1, lerp(lit, 1, fade), _MainLightShadowParams.x);
#else
    return 1;
#endif
}

// ---- light worked out beforehand ----

Texture2D _Light;       // from all lamps
Texture2D _Toward;      // where most of it comes from

float Bend(float3 n, float3 flatNormal, float3 toward) { return max(0, dot(n, toward) + 0.5) / max(0.15, dot(flatNormal, toward) + 0.5); }

/// n: the normal with its relief, flat: without. "corner": the light kept in the corners
float3 Baked(float2 uv, float3 corner, float3 n, float3 flatNormal, out float3 toward)
{
    toward = _Toward.Sample(sampler_LinearClamp, uv).rgb * 2 - 1.004;
    return _Light.Sample(sampler_LinearClamp, uv).rgb * corner * Bend(n, flatNormal, toward);
}

// ---- reflections ----

TextureCube _Mirror;                // the hall, from _RoomFrom (w: its pixels), without the shine of the big lamps
float4 _RoomFrom, _RoomMin, _RoomMax;

/// What is seen from p in direction r, blurred by the angle "wide" (radians, across)
float3 Mirror(float3 p, float3 r, float wide)
{
    float3 safe = float3(abs(r.x) < 1e-4 ? 1e-4 : r.x, abs(r.y) < 1e-4 ? 1e-4 : r.y, abs(r.z) < 1e-4 ? 1e-4 : r.z);
    float3 inside = clamp(p, _RoomMin.xyz + 0.01, _RoomMax.xyz - 0.01);
    float3 t = (float3(r.x > 0 ? _RoomMax.x : _RoomMin.x, r.y > 0 ? _RoomMax.y : _RoomMin.y, r.z > 0 ? _RoomMax.z : _RoomMin.z) - inside) / safe;
    float far = max(min(t.x, min(t.y, t.z)), 0.05);
    float3 seen = inside + r * far - _RoomFrom.xyz;
    float level = log2(max(1, wide * far / max(0.3, length(seen)) * (_RoomFrom.w / 1.5708)));
    float3 color = _Mirror.SampleLevel(sampler_TrilinearClamp, seen, level).rgb;
    // From behind the boards one looks down on concrete, which from the middle of the hall nobody sees
    float3 lands = p + r * (max(0, p.y - 0.9) / max(1e-3, -r.y));
    float off = saturate(max(abs(lands.x) - 24.32, abs(lands.z) - 48.92) * 2) * saturate((0.06 + wide * 0.35 - r.y) / (0.05 + wide * 0.7));
    return lerp(color, float3(0.170, 0.167, 0.163), off);
}

// The big lamps: four rows of ten discs. Worked out for each spot, so that they lie where they belong, as sharp as the surface lets them.
#define LAMP_STEP 10.425
#define LAMP_RADIUS 1.18
#define LAMP_SHINE float3(30.0, 29.2, 27.6)
static const float2 LampRows[4] = { float2(-22.575, 8.13), float2(-7.575, 10.79), float2(7.575, 10.79), float2(22.575, 8.13) };

/// How much of the big lamps is seen from p in direction r. spread: by how much (radians) the line strays up and down, and to the sides
float3 Lamps(float3 p, float3 r, float2 spread)
{
    if (r.y < 0.02) return 0;
    float2 ahead = normalize(r.xz + float2(1e-5, 0)), aside = float2(-ahead.y, ahead.x);
    float sum = 0;
    [unroll] for (int row = 0; row < 4; row++)
    {
        float t = max(0, LampRows[row].y - p.y) / r.y;
        float2 at = p.xz + r.xz * t, blur = min(spread * t * float2(1 / r.y, 1), 9), size = LAMP_RADIUS + blur;
        float soft = saturate(1.5 * max(blur.x / size.x, blur.y / size.y)), power = LAMP_RADIUS * LAMP_RADIUS / (size.x * size.y);
        float first = clamp(floor(at.y / LAMP_STEP + 4.5), 0, 8);
        [unroll] for (int i = 0; i < 2; i++)
        {
            float2 off = at - float2(LampRows[row].x, (first + i - 4.5) * LAMP_STEP), q = float2(dot(off, ahead), dot(off, aside)) / size;
            float d = dot(q, q);
            sum += t > 0.4 ? power * lerp(saturate((1 - d) * 6), exp(-2.4 * d) * 1.25, soft) : 0;
        }
    }
    // Low down, their shades hide them
    return LAMP_SHINE * (sum * smoothstep(0.05, 0.30, r.y));
}

/// The same lamps in the windows, a soft gleam each. With their faces sharp they look as if they hung in the sky outside
float3 LampGleams(float3 p, float3 r)
{
    if (r.y < 0.02) return 0;
    float sum = 0;
    [unroll] for (int row = 0; row < 4; row++)
    {
        float t = max(0, LampRows[row].y - p.y) / r.y;
        float2 at = p.xz + r.xz * t;
        float first = clamp(floor(at.y / LAMP_STEP + 4.5), 0, 8);
        [unroll] for (int i = 0; i < 2; i++)
        {
            float2 off = (at - float2(LampRows[row].x, (first + i - 4.5) * LAMP_STEP)) / LAMP_RADIUS;
            sum += t > 0.4 ? exp(-0.9 * dot(off, off)) : 0;
        }
    }
    return LAMP_SHINE * (sum * smoothstep(0.05, 0.30, r.y));
}

// ---- vertices ----

struct Corner
{
    float3 position : POSITION;
    float3 normal : NORMAL;
    float4 tangent : TANGENT;
    float4 tint : COLOR;        // square root of the colour; gloss / 2
    float2 uv : TEXCOORD0;
    float2 light : TEXCOORD1;
    float4 corner : TEXCOORD2;  // light kept in the corners
};

struct Between
{
    float4 clip : SV_POSITION;
    // centroid: at the edge of something thin the others would run away from it, and sparkle
    centroid float3 world : TEXCOORD0;
    centroid float3 normal : TEXCOORD1;
    float4 tangent : TEXCOORD2;
    float2 uv : TEXCOORD3;
    centroid float2 light : TEXCOORD4;
    centroid float3 corner : TEXCOORD5;
    float4 tint : TEXCOORD6;
};

Between Vert(Corner v)
{
    Between o;
    o.world = mul(unity_ObjectToWorld, float4(v.position, 1)).xyz;
    o.clip = mul(unity_MatrixVP, float4(o.world, 1));
    o.normal = mul((float3x3)unity_ObjectToWorld, v.normal);
    o.tangent = float4(mul((float3x3)unity_ObjectToWorld, v.tangent.xyz), v.tangent.w);
    o.uv = v.uv;
    o.light = v.light;
    o.corner = v.corner.rgb;
    o.tint = float4(v.tint.rgb * v.tint.rgb, v.tint.a * 2);
    return o;
}

// ---- coming and going ----

/// Thins something out, for what is only partly there yet
void Thin(float2 pixel, float here)
{
    if (here < 1) clip(here - 0.004 - frac(52.9829189 * frac(dot(pixel, float2(0.06711056, 0.00583715)))));
}

// ---- depth only, for effects that ask for it ----

float4 FragDepth(Between i) : SV_Target { return 0; }
float4 FragNormal(Between i) : SV_Target { return float4(normalize(i.normal), 0); }

#endif
