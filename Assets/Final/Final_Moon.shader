Shader "CG/Final_Moon"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (2.2, 2.1, 1.8, 1)
        [HDR] _HaloColor ("Halo Color", Color) = (0.25, 0.3, 0.45, 1)
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Color;
            float4 _HaloColor;

            void vert(float3 positionOS : POSITION, float3 normalOS : NORMAL,
                      out float3 normalWS : TEXCOORD0, out float3 positionWS : TEXCOORD1,
                      out float4 positionCS : SV_POSITION)
            {
                positionWS = TransformObjectToWorld(positionOS);
                normalWS = TransformObjectToWorldNormal(normalOS);
                positionCS = TransformWorldToHClip(positionWS);
            }

            // 안개를 적용하지 않아 멀리 있어도 또렷하고, 가장자리는 푸른빛이 섞여 달무리처럼 보임
            float4 frag(float3 normalWS : TEXCOORD0, float3 positionWS : TEXCOORD1) : SV_Target
            {
                float3 V = normalize(GetCameraPositionWS() - positionWS);
                float edge = 1 - saturate(dot(normalize(normalWS), V));
                return float4(_Color.rgb + _HaloColor.rgb * edge * edge, 1);
            }
            ENDHLSL
        }
    }
}
