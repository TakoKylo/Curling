// A stone upside down in the ice. Each corner is moved along your line of sight up onto the ice, so that it is drawn where the mirrored stone would
// be seen, but lies flat on the ice: legs and other stones in front of it still hide it.
Shader "Curling/Mirrored"
{
    Properties { _Color ("Colour", 2D) = "gray" {} _Team ("Team", Color) = (0.2, 0.2, 0.2, 1) _Bright ("Light", Float) = 0.95 _Here ("Here", Float) = 1 }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Transparent" "Queue" = "AlphaTest+20" }
        Pass
        {
            Tags { "LightMode" = "UniversalForwardOnly" }
            Blend SrcAlpha OneMinusSrcAlpha, Zero One
            ZWrite Off
            Cull Front
            Offset -1, -1
            HLSLPROGRAM
            #pragma target 4.5
            #pragma vertex VertMirrored
            #pragma fragment Frag
            #include "Curling.hlsl"
            Texture2D _Color; SamplerState sampler_Color;
            float _Bright, _Here; float4 _Team;
            struct Out { float4 clip : SV_POSITION; float3 world : TEXCOORD0; float3 normal : TEXCOORD1; float2 uv : TEXCOORD2; float4 tint : TEXCOORD3; float corner : TEXCOORD4; };
            Out VertMirrored(Corner v)
            {
                Out o; float3 p = mul(unity_ObjectToWorld, float4(v.position, 1)).xyz, eye = _WorldSpaceCameraPos;
                o.world = p; o.normal = mul((float3x3)unity_ObjectToWorld, v.normal); o.uv = v.uv; o.tint = float4(v.tint.rgb * v.tint.rgb, v.tint.a * 2); o.corner = v.corner.x;
                float high = max(eye.y, 0.05), deep = max(p.y, 0); float3 under = float3(p.x, -deep, p.z), on = eye + (under - eye) * (high / (high + deep));
                o.clip = mul(unity_MatrixVP, float4(on.x, 0.002, on.z, 1));
                return o;
            }
            float4 Frag(Out i) : SV_Target
            {
                float3 n = normalize(i.normal); float3 albedo = i.tint.a > 1.45 ? _Team.rgb : _Color.Sample(sampler_Color, i.uv).rgb * i.tint.rgb;
                float3 to = normalize(_WorldSpaceCameraPos - float3(i.world.x, -i.world.y, i.world.z)); float k = 1 - saturate(to.y), k2 = k * k;
                // Sharp where it stands, lost with height: the ice is not a mirror
                float strength = (0.05 + 0.62 * k2 * k2 * k) * exp(-i.world.y * 7);
                return float4(Shown(albedo * (0.42 + 0.3 * n.y) * i.corner * _Bright), saturate(strength) * _Here);
            }
            ENDHLSL
        }
    }
}
