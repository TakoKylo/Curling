// Lines the game puts on the ice for a while: where a stone is going, where to sweep. Only their own colour, on top of the ice and under everything on it.
// In u how far a spot is from the middle of its line, -1 to 1, for soft edges.
Shader "Curling/Mark"
{
    Properties { _Tint ("Tint", Color) = (1, 1, 1, 1) _Soft ("Soft", Float) = 0.35 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "AlphaTest+12" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Off
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertMark
            #pragma fragment Frag
            #include "Curling.hlsl"
            float4 _Tint; float _Soft;
            struct In { float3 position : POSITION; float4 tint : COLOR; float2 uv : TEXCOORD0; };
            struct Out { float4 clip : SV_POSITION; float4 tint : TEXCOORD0; float2 uv : TEXCOORD1; };
            Out VertMark(In v) { Out o; o.clip = mul(unity_MatrixVP, float4(mul(unity_ObjectToWorld, float4(v.position, 1)).xyz, 1)); o.tint = v.tint * _Tint; o.uv = v.uv; return o; }
            float4 Frag(Out i) : SV_Target
            {
                // At least a pixel wide, or a thin line far away breaks up
                float2 off = abs(i.uv), wide = fwidth(i.uv);
                float2 edge = saturate((1 - off) / max(_Soft.xx, wide));
                return float4(Shown(i.tint.rgb), saturate(i.tint.a) * edge.x * edge.y);
            }
            ENDHLSL
        }
    }
}
