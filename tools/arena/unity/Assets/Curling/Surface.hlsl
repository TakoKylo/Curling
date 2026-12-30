// Everything solid in the hall: one picture for colour (alpha: how smooth), one for relief (blue: how open), some dirt over both.
#include "Curling.hlsl"

Texture2D _Color; SamplerState sampler_Color;
Texture2D _Relief; SamplerState sampler_Relief;
Texture2D _Marks; SamplerState sampler_Marks;
float _Scale;           // what to multiply the picture by to get the tint as its average
float _Smooth;
float _Depth;           // of the relief
float _Fine;            // how often the relief repeats for each repeat of the colour
float _Metal;
float _Sheen;           // cloth, carpet: bright where you look along it
float _Grime;
#if defined(PAINTED)
Texture2D _Letters; SamplerState sampler_Letters;

// How much of a pixel a letter covers. The picture holds distances to the letter's edge (0.5 is the edge, 20 pixels the whole
// scale). Small on the screen, one look would cut the strokes out of a picture that is blurred already, and they would come and
// go as the eye moves: so it is looked at in sixteen places within the pixel, no two in the same row or column.
float Covered(float2 uv, float cut)
{
    float2 size; _Letters.GetDimensions(size.x, size.y);
    float2 x = ddx(uv), y = ddy(uv);
    float distance = _Letters.Sample(sampler_Letters, uv).r, width = fwidth(distance);
    float2 pixel = float2(length(x * size), length(y * size));
    float covered = saturate((distance - cut) / max(1e-4, width) + 0.5);
    [branch] if (max(pixel.x, pixel.y) >= 1.5)
    {
        float soft = max(1e-3, max(min(pixel.x, pixel.y), max(pixel.x, pixel.y) / 4) / 4 / 20);
        covered = 0;
        [loop] for (uint n = 0; n < 16; n++)
        {
            float2 at = (float2(n, (n * 7 + 3) % 16) + 0.5) / 16 - 0.5;
            covered += saturate((_Letters.SampleGrad(sampler_Letters, uv + at.x * x + at.y * y, x / 4, y / 4).r - cut) / soft + 0.5) / 16;
        }
    }
    return covered;
}
#endif

float4 Frag(Between i) : SV_Target
{
    float3 flat = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
    float3 tint = i.tint.rgb;
    float gloss = i.tint.a, alpha = 1, behind = 0;

    #if defined(PAINTED)
        alpha = Covered(i.uv, i.tint.a);      // The tint's alpha is where to cut: lower is fatter.
        #if defined(SHINING)
            return float4(Burning(tint, i.corner.x), alpha);
        #endif
        float4 color = float4(1, 1, 1, 0.45); float3 relief = float3(0.502, 0.502, 1); gloss = 1;
    #else
        float4 color = _Color.Sample(sampler_Color, i.uv);
        float3 relief = _Relief.Sample(sampler_Relief, i.uv * _Fine).rgb;
    #endif
    #if defined(PICTURE)
        behind = step(i.tint.a, 0.02);      // without gloss: a lamp of its own behind it
        gloss = max(gloss, 0.3); color.a = 0.5;
    #endif

    float2 slope = (relief.xy * 2 - 1.004) * _Depth;
    float3 albedo = color.rgb * _Scale * tint;
    float smooth = saturate(color.a * _Smooth * gloss);

    // Dirt in two sizes that never line up
    float2 place = abs(flat.y) > 0.5 ? i.world.xz : float2(i.world.x + i.world.z, i.world.y);
    float3 fine = _Marks.Sample(sampler_Marks, place / 3.1).rgb, wide = _Marks.Sample(sampler_Marks, place.yx / 11.3 + 0.37).rgb;
    float dirt = saturate(fine.g * 0.55 + wide.b * 0.8 - 0.35) * _Grime;
    albedo *= 1 - dirt * float3(0.30, 0.32, 0.34);
    smooth *= 1 - dirt * 0.35;

    float3 t = normalize(i.tangent.xyz), b = cross(flat, t) * i.tangent.w;
    float3 n = normalize(t * slope.x + b * slope.y + flat * sqrt(max(0.05, 1 - dot(slope, slope))));

    float3 toward;
    float3 light = Baked(i.light, i.corner, n, flat, toward);
    float open = lerp(1, relief.b, 0.85);
    light *= open;
    float down = saturate(flat.y * 4 - 1);
    [branch] if (down > 0) light *= lerp(1, Shadow(i.world), 0.6 * down);
    float nv = saturate(dot(n, view)), rough = 1 - smooth, a = max(0.015, rough * rough), k = 1 - nv, k2 = k * k, k5 = k2 * k2 * k;
    float3 f0 = lerp(float3(0.04, 0.04, 0.04), albedo, _Metal);
    float3 mirror = (f0 + (max(smooth.xxx, f0) - f0) * k5) * open;
    float reached = saturate(Luma(light) * lerp(2.2, 3.2, _Metal) + 0.04);       // what no light gets to mirrors little
    float3 r = reflect(-view, n);
    r = normalize(r + flat * max(0, -dot(r, flat)) * 1.02);
    if (behind > 0.5) return float4(Shown(albedo * 1.12 + Mirror(i.world + flat * 0.02, r, 0.03) * (0.03 + 0.4 * k5)), 1);     // under a pane of glass
    float3 shine = Mirror(i.world + flat * 0.02, r, a * 2.2) * reached;
    [branch] if (smooth > 0.3) shine += Lamps(i.world, r, a + 0.75 * length(fwidth(flat))) * saturate(smooth * 5 - 1.5) * reached;
    // The other lamps' light itself, from where most of it comes
    float3 l = normalize(toward + flat * 0.05);
    float nh = saturate(dot(n, normalize(l + view))), under = nh * nh * (a * a - 1) + 1;
    shine += light * (length(toward) * min(6, a * a / (under * under)) * 0.2);

    float3 seen = albedo * light * (1 - _Metal) * (1 - Luma(mirror)) + shine * mirror;
    // Bare metal in even light is not black: it mirrors the light it stands in
    seen += albedo * light * (_Metal * 0.22);
    seen += light * tint * (_Sheen * k2 * k * 1.4);
    return float4(Shown(seen), alpha);
}
