Shader "CG/Final_GLAdditive"
{
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Pass
        {
            Blend One One
            ZWrite Off
            Cull Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            void vert(float3 positionOS : POSITION, float4 color : COLOR,
                      out float4 colorOut : TEXCOORD0, out float4 positionCS : SV_POSITION)
            {
                colorOut = color;
                positionCS = TransformObjectToHClip(positionOS);
            }

            float4 frag(float4 color : TEXCOORD0) : SV_Target
            {
                return float4(color.rgb * color.a, 1);
            }
            ENDHLSL
        }
    }
}
