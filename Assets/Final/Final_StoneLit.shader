Shader "CG/Final_StoneLit"
{
    Properties
    {
        _BaseMap ("Base Map", 2D) = "white" {}
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        [Normal] _BumpMap ("Normal Map", 2D) = "bump" {}
        _BumpScale ("Normal Scale", Range(0, 2)) = 1
        _OcclusionMap ("Occlusion Map", 2D) = "white" {}
        _OcclusionStrength ("Occlusion Strength", Range(0, 1)) = 1
        _Ambient ("Ambient", Range(0, 2)) = 1
        _WrapPower ("Half Lambert Power", Range(1, 4)) = 2
        _SpecularColor ("Specular Color", Color) = (0.25, 0.25, 0.25, 1)
        _Shininess ("Shininess", Range(1, 256)) = 24
        _LanternBoost ("Lantern Light Boost", Range(0, 4)) = 1.5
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);      SAMPLER(sampler_BaseMap);
            TEXTURE2D(_BumpMap);      SAMPLER(sampler_BumpMap);
            TEXTURE2D(_OcclusionMap); SAMPLER(sampler_OcclusionMap);

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            float4 _BaseColor;
            float _BumpScale;
            float _OcclusionStrength;
            float _Ambient;
            float _WrapPower;
            float4 _SpecularColor;
            float _Shininess;
            float _LanternBoost;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float4 tangentWS  : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                float  fog        : TEXCOORD4;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.normalWS   = TransformObjectToWorldNormal(input.normalOS);
                output.tangentWS  = float4(TransformObjectToWorldDir(input.tangentOS.xyz), input.tangentOS.w);
                output.uv         = input.uv * _BaseMap_ST.xy + _BaseMap_ST.zw;
                output.fog        = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float3 SurfaceNormal(Varyings input)
            {
                float3 N = normalize(input.normalWS);
                if (dot(input.tangentWS.xyz, input.tangentWS.xyz) < 1e-4) return N;
                float3 T = normalize(input.tangentWS.xyz);
                float3 B = cross(N, T) * input.tangentWS.w * GetOddNegativeScale();
                float3 n = UnpackNormalScale(SAMPLE_TEXTURE2D(_BumpMap, sampler_BumpMap, input.uv), _BumpScale);
                return normalize(n.x * T + n.y * B + n.z * N);
            }

            float4 frag(Varyings input) : SV_Target
            {
                float3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                float ao = lerp(1, SAMPLE_TEXTURE2D(_OcclusionMap, sampler_OcclusionMap, input.uv).g, _OcclusionStrength);
                float3 N = SurfaceNormal(input);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);

                // 달빛: Half Lambert로 등진 쪽도 0이 되지 않고 부드럽게 어두워짐
                Light moon = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float NdotM = dot(N, moon.direction);
                float wrap = pow(saturate(NdotM * 0.5 + 0.5), _WrapPower);
                float3 H = SafeNormalize(moon.direction + V);
                float spec = pow(saturate(dot(N, H)), _Shininess) * saturate(NdotM * 8);
                float3 moonLight = moon.color * moon.shadowAttenuation;
                float3 color = albedo * wrap * moonLight + _SpecularColor.rgb * spec * moonLight;

                // 등롱·석등 불빛: 점광원마다 거리 감쇠를 곱한 Blinn-Phong을 더함
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    float3 lampLight = lamp.color * lamp.distanceAttenuation * _LanternBoost;
                    float NdotL = dot(N, lamp.direction);
                    float3 Hl = SafeNormalize(lamp.direction + V);
                    color += albedo * saturate(NdotL) * lampLight
                           + _SpecularColor.rgb * pow(saturate(dot(N, Hl)), _Shininess) * saturate(NdotL * 8) * lampLight;
                LIGHT_LOOP_END

                color += albedo * SampleSH(N) * _Ambient;
                color *= ao;
                return float4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/SHADOWCASTER"
        UsePass "Universal Render Pipeline/Lit/DEPTHONLY"
        UsePass "Universal Render Pipeline/Lit/DEPTHNORMALS"
    }
}
