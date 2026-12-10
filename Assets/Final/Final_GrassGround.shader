Shader "Final/GrassGround"
{
    Properties
    {
        _GrassColor ("Grass Color", Color) = (0.24, 0.36, 0.15, 1)
        _GapColor ("Gap Color", Color) = (0.12, 0.19, 0.08, 1)
        _DryColor ("Dry Color", Color) = (0.34, 0.31, 0.16, 1)
        _PatchScale ("Patch Scale", Float) = 0.22
        _Height ("Lit Height", Range(0, 1)) = 0.7
        _Translucency ("Translucency", Range(0, 1)) = 0.4
        _Ambient ("Ambient", Range(0, 2)) = 1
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

            // 멀리 있는 바닥: 풀잎과 같은 조명식(Half Lambert² + 투과광 + 하늘빛)에 멀리서 본 풀밭의 평균 색을 써서
            // 풀밭이 성기게 끝나는 자리에서 바닥과 밝기·색이 이어지게 함, 색은 풀 키처럼 노이즈로 군데군데 다르게 함
            CBUFFER_START(UnityPerMaterial)
            float4 _GrassColor;
            float4 _GapColor;
            float4 _DryColor;
            float _PatchScale;
            float _Height;
            float _Translucency;
            float _Ambient;
            float _LanternBoost;
            CBUFFER_END

            struct Attributes
            {
                float3 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float  fog        : TEXCOORD1;
            };

            float Hash(float2 p)
            {
                return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453);
            }

            float ValueNoise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(Hash(i), Hash(i + float2(1, 0)), f.x),
                            lerp(Hash(i + float2(0, 1)), Hash(i + float2(1, 1)), f.x), f.y);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionWS = TransformObjectToWorld(input.positionOS);
                output.positionCS = TransformWorldToHClip(output.positionWS);
                output.fog = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            float4 frag(Varyings input) : SV_Target
            {
                float2 xz = input.positionWS.xz;
                float patch = ValueNoise(xz * _PatchScale + float2(17, 5));
                float dry = saturate(ValueNoise(xz * 0.4) * 1.4 - 0.45) * 0.75;
                float3 grass = lerp(_GrassColor.rgb, _DryColor.rgb, dry);
                float3 albedo = lerp(_GapColor.rgb, grass, 0.45 + 0.55 * patch);

                float3 N = float3(0, 1, 0);
                float3 V = normalize(GetCameraPositionWS() - input.positionWS);

                Light moon = GetMainLight(TransformWorldToShadowCoord(input.positionWS));
                float3 moonLight = moon.color * moon.shadowAttenuation;
                float wrap = dot(N, moon.direction) * 0.5 + 0.5;
                float back = pow(saturate(dot(V, -moon.direction)), 4) * _Translucency * _Height;
                float3 color = albedo * (wrap * wrap + back) * moonLight;

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                uint lightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(lightCount)
                    Light lamp = GetAdditionalLight(lightIndex, input.positionWS);
                    float3 lampLight = lamp.color * lamp.distanceAttenuation * _LanternBoost;
                    float lampWrap = dot(N, lamp.direction) * 0.5 + 0.5;
                    color += albedo * lampWrap * lampWrap * lampLight;
                LIGHT_LOOP_END

                color += albedo * SampleSH(N) * _Ambient * lerp(0.55, 1, _Height);
                return float4(MixFog(color, input.fog), 1);
            }
            ENDHLSL
        }
    }
}
