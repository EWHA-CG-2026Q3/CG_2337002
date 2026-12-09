Shader "CG/Final_TwoToneToon"
{
    Properties
    {
        _LitColor ("Lit Color", Color) = (0.45, 0.75, 0.35, 1)
        _ShadowColor ("Shadow Color", Color) = (0.05, 0.12, 0.22, 1)
        _MinSteps ("Min Steps", Range(1, 4)) = 2
        _MaxSteps ("Max Steps", Range(2, 8)) = 5
        _LanternBoost ("Lantern Light Boost", Range(0, 4)) = 1.5
        [HDR] _RimColor ("Rim Color", Color) = (0.4, 0.55, 0.9, 1)
        _RimPower ("Rim Power", Range(0.5, 8)) = 3
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }
            Cull Off

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _LitColor;
            float4 _ShadowColor;
            float _MinSteps;
            float _MaxSteps;
            float _LanternBoost;
            float4 _RimColor;
            float _RimPower;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 color      : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 color      : TEXCOORD2;
                float  fog        : TEXCOORD3;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.color      = input.color;
                output.fog        = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input, bool isFrontFace : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(input.normalWS) * (isFrontFace ? 1 : -1);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);

                Light moon = GetMainLight();
                float light = max(0, dot(N, moon.direction)) * Luminance(moon.color);
                float3 tint = moon.color;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    float l = max(0, dot(N, lamp.direction)) * lamp.distanceAttenuation * _LanternBoost * Luminance(lamp.color);
                    light += l;
                    tint += lamp.color * l;
                LIGHT_LOOP_END
                light = saturate(light);

                // 단계 수를 계산으로 정함: 빛을 많이 받는 곳일수록 명암 단계가 촘촘해짐
                float steps = round(lerp(_MinSteps, _MaxSteps, light));
                float band = floor(light * steps + 0.5) / steps;

                // 밝은 면과 어두운 면에 다른 색: 어두운 쪽은 달밤의 남색, 밝은 쪽은 잎 색에 받은 빛 색을 곱함
                float3 lit = _LitColor.rgb * input.color.rgb * normalize(tint + 1e-4) * 1.7;
                float3 color = lerp(_ShadowColor.rgb, lit, band);

                float rim = pow(saturate(1 - dot(N, V)), _RimPower);
                color += _RimColor.rgb * rim * (1 - band);
                return float4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
}
