Shader "CG/Mid_StarLine"
{
    Properties
    {
        [HDR] _Tint ("Tint", Color) = (1, 1, 1, 1)
    }
    SubShader
    {
        Pass
        {
            Cull Off
            ZWrite On
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            float4 _Tint;

            // GL.Color로 넘긴 정점 색을 그대로 frag로 넘김
            void vert(float3 positionOS : POSITION,
                      float4 color : COLOR,
                      out float4 colorOut : TEXCOORD0,
                      out float4 positionCS : SV_POSITION)
            {
                colorOut = color;
                positionCS = TransformObjectToHClip(positionOS);
            }

            float4 frag(float4 color : TEXCOORD0) : SV_Target
            {
                return float4(color.rgb * _Tint.rgb, 1);
            }
            ENDHLSL
        }
    }
}
