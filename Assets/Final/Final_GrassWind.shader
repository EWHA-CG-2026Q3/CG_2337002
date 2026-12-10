Shader "CG/Final_GrassWind"
{
    Properties
    {
        _BaseColor ("Root Color", Color) = (0.06, 0.12, 0.05, 1)
        _TipColor ("Tip Color", Color) = (0.3, 0.46, 0.18, 1)
        _DryColor ("Dry Tip Color", Color) = (0.46, 0.42, 0.22, 1)
        _WindDirection ("Wind Direction", Vector) = (1, 0, 0.35, 0)
        _WindStrength ("Wind Strength", Range(0, 0.3)) = 0.035
        _WindSpeed ("Wind Speed", Range(0, 5)) = 0.55
        _WindScale ("Wind Wave Scale", Range(0.05, 2)) = 0.25
        _Translucency ("Translucency", Range(0, 1)) = 0.4
        _Ambient ("Ambient", Range(0, 2)) = 1
        _LanternBoost ("Lantern Light Boost", Range(0, 4)) = 1.5
        _EdgeDim ("Edge Dim", Range(0, 1)) = 0.45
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile _ _CLUSTER_LIGHT_LOOP
            #pragma multi_compile_fog
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
            float4 _BaseColor;
            float4 _TipColor;
            float4 _DryColor;
            float4 _WindDirection;
            float _WindStrength;
            float _WindSpeed;
            float _WindScale;
            float _Translucency;
            float _Ambient;
            float _LanternBoost;
            float _EdgeDim;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                float2 blade      : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 albedo     : TEXCOORD2;
                float  height     : TEXCOORD3;
                float  fog        : TEXCOORD4;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 positionWS = TransformObjectToWorld(input.positionOS);

                // 바람: 바람 방향으로 흘러가는 두 사인파를 겹치고, 높이의 제곱만큼 휘게 해서 뿌리는 고정되고 끝만 흔들림
                float h = input.uv.y;
                float2 wind = normalize(_WindDirection.xz + 1e-5);
                float phase = dot(positionWS.xz, wind) * _WindScale - _Time.y * _WindSpeed + input.blade.y * 6.2832;
                float sway = (sin(phase) + 0.45 * sin(phase * 2.3 + 1.7)) * _WindStrength * h * h;
                positionWS.xz += wind * sway;
                positionWS.y -= abs(sway) * 0.3 * h;

                output.positionWS = positionWS;
                output.positionCS = TransformWorldToHClip(positionWS);
                output.normalWS = TransformObjectToWorldNormal(input.normalOS);
                float3 tip = lerp(_TipColor.rgb, _DryColor.rgb, input.blade.x);
                output.albedo = lerp(_BaseColor.rgb, tip, smoothstep(0, 1, h)) * lerp(_EdgeDim, 1, input.uv.x);
                output.height = h;
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input, bool isFront : SV_IsFrontFace) : SV_Target
            {
                float3 N = normalize(input.normalWS) * (isFront ? 1 : -1);
                N = normalize(lerp(N, float3(0, 1, 0), 0.45));
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);
                float3 albedo = input.albedo;

                // 달빛: Half Lambert + 잎 뒤에서 빛이 비칠 때 끝부분이 밝아지는 투과광
                Light moon = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 moonLight = moon.color * moon.shadowAttenuation;
                float wrap = dot(N, moon.direction) * 0.5 + 0.5;
                float back = pow(saturate(dot(V, -moon.direction)), 4) * _Translucency * input.height;
                float3 color = albedo * (wrap * wrap + back) * moonLight;

                // 등롱·석등 불빛: 점광원마다 Half Lambert와 투과광을 거리 감쇠와 함께 더함
                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    float3 lampLight = lamp.color * lamp.distanceAttenuation * _LanternBoost;
                    float lampWrap = dot(N, lamp.direction) * 0.5 + 0.5;
                    float lampBack = pow(saturate(dot(V, -lamp.direction)), 4) * _Translucency * input.height;
                    color += albedo * (lampWrap * lampWrap + lampBack) * lampLight;
                LIGHT_LOOP_END

                color += albedo * SampleSH(float3(0, 1, 0)) * _Ambient * lerp(0.55, 1, input.height);
                return float4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
