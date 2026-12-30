Shader "Curling/Ice"
{
    Properties
    {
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
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" "Queue" = "Geometry+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment Frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #include "Ice.hlsl"
            float4 Frag(Between i) : SV_Target
            {
                float3 view = normalize(_WorldSpaceCameraPos - i.world), toward;
                Skin s = Surface(i.world, view);
                float3 light = Baked(i.light, i.corner, float3(0, 1, 0), float3(0, 1, 0), toward) * lerp(1, Shadow(i.world), 0.55);
                float3 paint = Painted(Through(i.world, view)) * (1 - s.dirt * float3(0.050, 0.040, 0.030)) + s.depth * 0.035;
                return float4(Shown(paint * light * (1 - s.mirror) + Mirrored(i.world, view, s) * s.mirror), 1);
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
            #pragma fragment FragDepth
            #include "Curling.hlsl"
            ENDHLSL
        }
        Pass
        {
            Tags { "LightMode" = "DepthNormals" }
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex Vert
            #pragma fragment FragNormal
            #include "Curling.hlsl"
            ENDHLSL
        }
    }
}
