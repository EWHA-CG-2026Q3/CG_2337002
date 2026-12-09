Shader "CG/Final_Glow"
{
    Properties
    {
        [HDR] _Color ("Color", Color) = (2, 2, 1.8, 1)
        _EdgeSoftness ("Edge Softness", Range(0, 1)) = 0.6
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
            float _EdgeSoftness;

            void vert(float3 positionOS : POSITION, float3 normalOS : NORMAL,
                      out float4 positionCS : SV_POSITION, out float3 normalWS : TEXCOORD0,
                      out float3 viewWS : TEXCOORD1)
            {
                float3 positionWS = TransformObjectToWorld(positionOS);
                positionCS = TransformWorldToHClip(positionWS);
                normalWS = TransformObjectToWorldNormal(normalOS);
                viewWS = GetCameraPositionWS() - positionWS;
            }

            // 안개를 받지 않는 발광 재질: 석등 창호지, 정면은 밝고 비스듬한 곳은 조금 어둡게
            float4 frag(float4 positionCS : SV_POSITION, float3 normalWS : TEXCOORD0,
                        float3 viewWS : TEXCOORD1) : SV_Target
            {
                float facing = saturate(dot(normalize(normalWS), normalize(viewWS)));
                float edge = lerp(1, facing, _EdgeSoftness);
                return float4(_Color.rgb * (0.6 + 0.4 * edge), 1);
            }
            ENDHLSL
        }
    }
}
