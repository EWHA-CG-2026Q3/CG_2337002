Shader "CG/Mid_Lantern"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0.06, 0.03, 0.015, 1)
        [HDR] _EmissionColor ("Emission Color", Color) = (2.5, 0.8, 0.25, 1)
        _FlickerAmount ("Flicker Amount", Range(0, 1)) = 0.15
    }
    SubShader
    {
        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _BaseColor;
            float4 _EmissionColor;
            float _FlickerAmount;

            void vert(float3 positionOS : POSITION,
                      float4 color : COLOR,
                      out float4 colorOut : TEXCOORD0,
                      out float4 positionCS : SV_POSITION)
            {
                colorOut = color;
                positionCS = TransformObjectToHClip(positionOS);
            }

            // 정점 색의 r = 빛 세기 (틀과 끈은 0, 종이 아래쪽이 1), 촛불처럼 두 사인파를 섞어 깜빡임
            float4 frag(float4 color : TEXCOORD0) : SV_Target
            {
                float seed = UNITY_MATRIX_M._m03 * 3;
                float flicker = 1 - _FlickerAmount * (0.5 + 0.25 * sin(_Time.y * 7.3 + seed) + 0.25 * sin(_Time.y * 13.1 + seed));
                return float4(_BaseColor.rgb + _EmissionColor.rgb * color.r * flicker, 1);
            }
            ENDHLSL
        }
    }
}
