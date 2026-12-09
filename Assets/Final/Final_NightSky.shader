Shader "Final/NightSky"
{
    Properties
    {
        [Header(Gradient)]
        _ZenithColor ("Zenith Color", Color) = (0.022, 0.04, 0.1, 1)
        _MidColor ("Mid Sky Color", Color) = (0.04, 0.07, 0.16, 1)
        _HorizonColor ("Horizon Color", Color) = (0.09, 0.12, 0.21, 1)
        _AirglowColor ("Horizon Airglow", Color) = (0.07, 0.06, 0.06, 1)
        _GroundColor ("Below Horizon Color", Color) = (0.03, 0.035, 0.05, 1)

        [Header(Milky Way)]
        _GalaxyNormal ("Galaxy Plane Normal", Vector) = (-0.3, 0.76, -0.57, 0)
        _GalaxyColor ("Galaxy Color", Color) = (0.09, 0.09, 0.12, 1)
        _GalaxyCoreColor ("Galaxy Warm Color", Color) = (0.11, 0.08, 0.06, 1)
        _GalaxyWidth ("Galaxy Width", Range(0.05, 0.5)) = 0.2

        [Header(Stars)]
        _StarDensity ("Star Density", Range(100, 600)) = 320
        _StarAmount ("Star Amount", Range(0, 0.1)) = 0.025
        _StarBrightness ("Star Brightness", Range(0, 4)) = 1.2
        _TwinkleSpeed ("Twinkle Speed", Range(0, 10)) = 3

        [Header(Moon)]
        _MoonDir ("Moon Direction", Vector) = (-0.43, 0.4, 0.81, 0)
        _MoonGlowColor ("Moon Glow Color", Color) = (0.1, 0.11, 0.16, 1)
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" "RenderPipeline"="UniversalPipeline" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _AirglowColor;
                half4 _GroundColor;
                float4 _GalaxyNormal;
                half4 _GalaxyColor;
                half4 _GalaxyCoreColor;
                half _GalaxyWidth;
                float _StarDensity;
                half _StarAmount;
                half _StarBrightness;
                half _TwinkleSpeed;
                float4 _MoonDir;
                half4 _MoonGlowColor;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 direction : TEXCOORD0;
            };

            float Hash(float3 p)
            {
                p = frac(p * 0.1031);
                p += dot(p, p.zyx + 31.32);
                return frac((p.x + p.y) * p.z);
            }

            float Noise(float3 p)
            {
                float3 i = floor(p);
                float3 f = frac(p);
                f = f * f * (3 - 2 * f);
                return lerp(lerp(lerp(Hash(i), Hash(i + float3(1, 0, 0)), f.x),
                                 lerp(Hash(i + float3(0, 1, 0)), Hash(i + float3(1, 1, 0)), f.x), f.y),
                            lerp(lerp(Hash(i + float3(0, 0, 1)), Hash(i + float3(1, 0, 1)), f.x),
                                 lerp(Hash(i + float3(0, 1, 1)), Hash(i + float3(1, 1, 1)), f.x), f.y), f.z);
            }

            float Fbm(float3 p)
            {
                float sum = 0;
                float amp = 0.5;
                for (int i = 0; i < 4; i++)
                {
                    sum += Noise(p) * amp;
                    p *= 2.03;
                    amp *= 0.5;
                }
                return sum;
            }

            half3 Stars(float3 d, float density, float amount)
            {
                float3 p = d * density;
                float3 cell = floor(p);
                float h = Hash(cell);
                if (h > amount) return 0;
                float3 center = float3(Hash(cell + 1.7), Hash(cell + 5.3), Hash(cell + 9.1)) * 0.6 + 0.2;
                float dist = length(frac(p) - center);
                float rank = h / amount;
                float core = saturate(1 - dist / lerp(0.35, 0.12, rank));
                float twinkle = 0.75 + 0.25 * sin(_Time.y * _TwinkleSpeed * (1 + rank * 2) + rank * 60);
                half3 tint = lerp(half3(0.75, 0.85, 1.0), half3(1.0, 0.86, 0.7), Hash(cell + 3.3));
                return tint * core * core * pow(1 - rank, 2) * twinkle;
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.direction = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                float3 d = normalize(input.direction);
                float y = saturate(d.y);

                half3 sky = lerp(_HorizonColor.rgb, _MidColor.rgb, smoothstep(0.0, 0.35, y));
                sky = lerp(sky, _ZenithColor.rgb, smoothstep(0.3, 1.0, y));
                sky += _AirglowColor.rgb * exp(-y * 14);

                float visible = smoothstep(0.0, 0.2, d.y);

                float plane = dot(d, normalize(_GalaxyNormal.xyz));
                float band = exp(-plane * plane / (_GalaxyWidth * _GalaxyWidth));
                float clouds = Fbm(d * 4.0);
                float dust = Fbm(d * 7.0 + 11.0);
                float lanes = 1 - 0.75 * smoothstep(0.45, 0.65, dust) * exp(-plane * plane / (_GalaxyWidth * _GalaxyWidth * 0.15));
                half3 galaxyTint = lerp(_GalaxyColor.rgb, _GalaxyCoreColor.rgb, smoothstep(0.4, 0.7, Fbm(d * 2.0 + 5.0)));
                sky += galaxyTint * band * (0.35 + clouds) * lanes * visible;

                float3 moonDir = normalize(_MoonDir.xyz);
                float moonDot = saturate(dot(d, moonDir));
                sky += _MoonGlowColor.rgb * (pow(moonDot, 6) + 0.6 * pow(moonDot, 60));

                half3 stars = Stars(d, _StarDensity, _StarAmount * (1 + band * 2.5))
                            + Stars(d.zxy, _StarDensity * 0.55, _StarAmount * 0.35) * 1.6;
                float moonWash = 1 - 0.8 * pow(moonDot, 30);
                sky += stars * _StarBrightness * visible * moonWash;

                sky = lerp(sky, _GroundColor.rgb, saturate(-d.y * 4));
                return half4(sky, 1);
            }
            ENDHLSL
        }
    }
}
