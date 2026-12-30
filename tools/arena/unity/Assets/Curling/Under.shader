// The shadow under a stone, on a card. The lamps are all over the roof, so it is soft all around.
Shader "Curling/Under"
{
    Properties { _Strength ("Strength", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "AlphaTest+10" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend DstColor Zero, Zero One
            ZWrite Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertUnder
            #pragma fragment Frag
            #include "Curling.hlsl"
            float _Strength;
            struct Out { float4 clip : SV_POSITION; float2 at : TEXCOORD0; };
            Out VertUnder(float3 position : POSITION, float2 uv : TEXCOORD0) { Out o; o.clip = mul(unity_MatrixVP, float4(mul(unity_ObjectToWorld, float4(position, 1)).xyz, 1)); o.at = uv * 2 - 1; return o; }
            float4 Frag(Out i) : SV_Target
            {
                // In stone radii: dark where it nearly touches, thinning out to two and a half
                float r = length(i.at) * 2.6, edge = saturate((2.6 - r) / 1.7);
                float dark = r < 0.95 ? 0.80 : 0.80 * exp(-(r - 0.95) * 2.9);
                return float4((1 - dark * edge * _Strength * float3(1.0, 0.97, 0.92)), 1);
            }
            ENDHLSL
        }
    }
}
