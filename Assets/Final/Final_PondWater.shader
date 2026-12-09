Shader "CG/Final_PondWater"
{
    Properties
    {
        _DeepColor ("Deep Color", Color) = (0.01, 0.03, 0.05, 1)
        _ShallowColor ("Shallow Color", Color) = (0.03, 0.09, 0.11, 1)
        _WaveScale ("Wave Scale", Float) = 2.2
        _WaveSpeed ("Wave Speed", Float) = 0.6
        _WaveStrength ("Wave Strength", Range(0, 0.5)) = 0.12
        _F0 ("Fresnel F0", Range(0, 0.2)) = 0.03
        _ReflectionStrength ("Reflection Strength", Range(0, 3)) = 1.4
        _Roughness ("Reflection Roughness", Range(0, 1)) = 0.06
        _SpecularColor ("Specular Color", Color) = (1, 1, 1, 1)
        _Shininess ("Shininess", Range(16, 2048)) = 600
        _GlintBoost ("Lantern Glint Boost", Range(0, 20)) = 6
    }
    SubShader
    {
        Tags { "RenderPipeline" = "UniversalPipeline" "RenderType" = "Opaque" }
        Pass
        {
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BLENDING
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_BOX_PROJECTION
            #pragma multi_compile_fragment _ _REFLECTION_PROBE_ATLAS
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _DeepColor;
            float4 _ShallowColor;
            float _WaveScale;
            float _WaveSpeed;
            float _WaveStrength;
            float _F0;
            float _ReflectionStrength;
            float _Roughness;
            float4 _SpecularColor;
            float _Shininess;
            float _GlintBoost;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float  fog        : TEXCOORD2;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.fog        = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            // 물결 높이 h = 방향이 다른 사인파 세 개의 합, 기울기(dh/dx, dh/dz)로 법선을 기울임
            float3 WaveNormal(float2 p, float3 baseN)
            {
                float t = _Time.y * _WaveSpeed;
                float2 d1 = float2(1.0, 0.3), d2 = float2(-0.4, 1.0), d3 = float2(0.7, -0.8);
                float2 grad = d1 * cos(dot(p, d1) * _WaveScale + t)
                            + d2 * cos(dot(p, d2) * _WaveScale * 1.7 + t * 1.3) * 0.6
                            + d3 * cos(dot(p, d3) * _WaveScale * 3.1 + t * 2.1) * 0.3;
                return normalize(baseN + float3(-grad.x, 0, -grad.y) * _WaveStrength);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 N = WaveNormal(input.positionWS.xz, normalize(input.normalWS));
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);
                float NdotV = saturate(dot(N, V));
                float2 screenUV = GetNormalizedScreenSpaceUV(input.positionCS);

                // Fresnel(Schlick): 비스듬히 볼수록 반사가 강해짐
                float fresnel = _F0 + (1 - _F0) * pow(1 - NdotV, 5);
                float3 R = reflect(-V, N);
                float3 reflection = GlossyEnvironmentReflection(R, input.positionWS, _Roughness, 1, screenUV);

                float3 water = lerp(_DeepColor.rgb, _ShallowColor.rgb, NdotV);
                float3 color = lerp(water, reflection * _ReflectionStrength, fresnel);

                // 달빛 Blinn-Phong: 물결 법선 때문에 하이라이트가 수면 위에서 일렁임
                Light moon = GetMainLight();
                float3 H = normalize(moon.direction + V);
                color += _SpecularColor.rgb * pow(max(0, dot(N, H)), _Shininess) * moon.color * 4;

                // 등롱 불빛의 반짝임: 점광원마다 같은 계산을 더함
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = screenUV;
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    float3 Hl = normalize(lamp.direction + V);
                    color += lamp.color * lamp.distanceAttenuation * _GlintBoost
                           * pow(max(0, dot(N, Hl)), _Shininess * 0.25);
                LIGHT_LOOP_END

                return float4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
}
