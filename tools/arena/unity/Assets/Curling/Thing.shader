// What moves over the ice: stones and brooms. Lit from all around by the hall, since they have no light of their own kept anywhere.
// The gloss of a corner says what it is: 1.6 the team's colour, 1.9 steel.
Shader "Curling/Thing"
{
    Properties
    {
        _Color ("Colour", 2D) = "gray" {}
        _Relief ("Relief", 2D) = "bump" {}
        _Mirror ("Mirror", Cube) = "" {}
        _Scale ("Scale", Float) = 1
        _Smooth ("Smooth", Float) = 1
        _Team ("Team", Color) = (0.2, 0.2, 0.2, 1)
        _Glow ("Glow", Color) = (0, 0, 0, 0)
        _Bright ("Light", Float) = 0.95
        _Here ("Here", Float) = 1
        _RoomFrom ("Room from", Vector) = (0, 0, 0, 512)
        _RoomMin ("Room min", Vector) = (-20, 0, -20, 0)
        _RoomMax ("Room max", Vector) = (20, 10, 20, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertThing
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma shader_feature_local _ STONE
            #include "Curling.hlsl"
            Texture2D _Color; SamplerState sampler_Color;
            Texture2D _Relief; SamplerState sampler_Relief;
            float _Scale, _Smooth, _Bright, _Here; float4 _Team, _Glow;

            struct Whole { Between b; float3 inside : TEXCOORD7; float3 facing : TEXCOORD8; };
            Whole VertThing(Corner v) { Whole o; o.b = Vert(v); o.inside = v.position; o.facing = v.normal; return o; }

            float4 Frag(Whole whole) : SV_Target
            {
                Between i = whole.b;
                Thin(i.clip.xy, _Here);
                float3 flat = normalize(i.normal), view = normalize(_WorldSpaceCameraPos - i.world);
                float kind = i.tint.a;
                #if defined(STONE)
                    // Granite goes all the way through, so it is not wrapped around but cut out of a block
                    float3 at = whole.inside / 0.32, share = pow(abs(whole.facing), 4); share /= share.x + share.y + share.z;
                    float4 color = _Color.Sample(sampler_Color, at.zy) * share.x + _Color.Sample(sampler_Color, at.xz + 0.31) * share.y + _Color.Sample(sampler_Color, at.xy + 0.67) * share.z;
                #else
                    float4 color = _Color.Sample(sampler_Color, i.uv);
                #endif
                float3 albedo = color.rgb * _Scale * i.tint.rgb; float smooth = saturate(color.a * _Smooth * kind), metal = 0;
                if (kind > 1.75) { albedo = float3(0.62, 0.64, 0.67); smooth = 0.78; metal = 1; }
                else if (kind > 1.45) { albedo = _Team.rgb; smooth = 0.74 + 0.1 * (color.a - 0.5); }

                float2 slope = (_Relief.Sample(sampler_Relief, i.uv * 2).xy * 2 - 1.004) * 0.35;
                float3 t = normalize(i.tangent.xyz), b = cross(flat, t) * i.tangent.w, n = normalize(t * slope.x + b * slope.y + flat);

                // Lamps from above, the white ice from below. Low down, the thing itself keeps the light off the ice.
                float low = saturate(0.16 + i.world.y * 5.5), shade = lerp(0.45, 1, Shadow(i.world + float3(0, 0.03, 0)));
                float3 above = float3(1.02, 1.00, 0.97) * shade, beside = float3(0.56, 0.57, 0.60) * lerp(0.75, 1, low), below = float3(0.60, 0.64, 0.68) * low;
                float3 light = (n.y > 0 ? lerp(beside, above, n.y * n.y * 0.35 + n.y * 0.65) : lerp(beside, below, -n.y)) * i.corner * _Bright;

                float nv = saturate(dot(n, view)), rough = 1 - smooth, a = max(0.012, rough * rough), k = 1 - nv, k2 = k * k, k5 = k2 * k2 * k;
                float3 f0 = lerp(float3(0.045, 0.045, 0.045), albedo, metal), mirror = f0 + (max(smooth.xxx, f0) - f0) * k5;
                float3 r = reflect(-view, n);
                // A thing this small bends the hall into itself: what one pixel mirrors gets wider with distance
                float wide = a * 1.6 + 1.2 * length(fwidth(flat));
                float3 shine = Mirror(i.world, r, wide) * (r.y < 0 ? lerp(1, low, -r.y) : 1) * lerp(1, i.corner.x, 0.7) + Lamps(i.world, r, wide * 0.8) * shade;
                float3 seen = albedo * light * (1 - metal) * (1 - Luma(mirror)) + shine * mirror + albedo * light * metal * 0.2;
                return float4(Shown(seen + _Glow.rgb * (0.25 + 0.75 * k2)), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            ColorMask 0
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertShadow
            #pragma fragment FragHere
            #include "Curling.hlsl"
            float _Here;
            float4 FragHere(Between i) : SV_Target { Thin(i.clip.xy, _Here); return 0; }
            Between VertShadow(Corner v)
            {
                Between o = Vert(v);
                #if defined(UNITY_REVERSED_Z)
                    o.clip.z = min(o.clip.z - 0.0004 * o.clip.w, o.clip.w);
                #else
                    o.clip.z = max(o.clip.z + 0.0004 * o.clip.w, -o.clip.w);
                #endif
                return o;
            }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthOnly" }
            ColorMask R
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment FragHere
            #include "Curling.hlsl"
            float _Here;
            float4 FragHere(Between i) : SV_Target { Thin(i.clip.xy, _Here); return 0; }
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment FragHere
            #include "Curling.hlsl"
            float _Here;
            float4 FragHere(Between i) : SV_Target { Thin(i.clip.xy, _Here); return FragNormal(i); }
            ENDHLSL
        }
    }
}
