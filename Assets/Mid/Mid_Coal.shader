Shader "CG/Mid_Coal"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (0, 0, 0, 1)
        [HDR] _EmissionColor ("Emission Color", Color) = (1, 1, 1, 1)
        _EmissionMap ("Emission Map", 2D) = "white" {}
        _PulseAmount ("Pulse Amount", Range(0, 1)) = 0.3
        _PulseSpeed ("Pulse Speed", Float) = 1.5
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
            sampler2D _EmissionMap;
            float _PulseAmount;
            float _PulseSpeed;

            void vert(float3 positionOS : POSITION,
                      float2 uv : TEXCOORD0,
                      out float2 uvOut : TEXCOORD0,
                      out float4 positionCS : SV_POSITION)
            {
                uvOut = uv;
                positionCS = TransformObjectToHClip(positionOS);
            }

            // 균열 텍스처 값을 Emission에 곱해 균열만 빛나게 하고, 시간에 따라 숨 쉬듯 밝기가 바뀜
            float4 frag(float2 uv : TEXCOORD0) : SV_Target
            {
                float3 crack = tex2D(_EmissionMap, uv).rgb;
                float pulse = 1 - _PulseAmount * (0.5 + 0.5 * sin(_Time.y * _PulseSpeed + uv.x * 6.28));
                return float4(_BaseColor.rgb + _EmissionColor.rgb * crack * pulse, 1);
            }
            ENDHLSL
        }
    }
}
