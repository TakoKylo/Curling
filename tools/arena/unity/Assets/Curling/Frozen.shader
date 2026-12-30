// Prints frozen into the ice, on cards just above it: they get the ice's own light and reflections again
Shader "Curling/Frozen"
{
    Properties
    {
        _Color ("Prints", 2D) = "black" {}
        _Pebble ("Pebble", 2D) = "bump" {}
        _Marks ("Marks", 2D) = "gray" {}
        _Mirror ("Mirror", Cube) = "" {}
        _Light ("Light", 2D) = "white" {}
        _Toward ("Toward", 2D) = "gray" {}
        _RoomFrom ("Room from", Vector) = (0, 0, 0, 512)
        _RoomMin ("Room min", Vector) = (-20, 0, -20, 0)
        _RoomMax ("Room max", Vector) = (20, 10, 20, 0)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "TransparentCutout" "Queue" = "AlphaTest" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend One OneMinusSrcAlpha, Zero One
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Ice.hlsl"
            Texture2D _Color; SamplerState sampler_Color;
            float4 Frag(Between i) : SV_Target
            {
                float4 print = _Color.Sample(sampler_Color, i.uv);
                clip(print.a - 0.004);
                float3 view = normalize(_WorldSpaceCameraPos - i.world), toward;
                Skin s = Surface(i.world, view);
                float3 light = Baked(i.light, i.corner, float3(0, 1, 0), float3(0, 1, 0), toward) * lerp(1, Shadow(i.world), 0.55);
                // Paint in the ice is a little paler than on paper
                float3 paint = lerp(print.rgb, print.a * float3(0.62, 0.67, 0.72), 0.06) + s.depth * 0.035 * print.a;
                float3 whole = Shown(paint / max(print.a, 0.01) * light * (1 - s.mirror) + Mirrored(i.world, view, s) * s.mirror);
                return float4(whole * print.a, print.a);
            }
            ENDHLSL
        }
    }
}
