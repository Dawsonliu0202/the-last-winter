Shader "ConcreteWinter/SnowWetGround"
{
    Properties
    {
        [MainTexture] _BaseMap ("Ground Pixel Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _SnowColor ("Snow Color", Color) = (0.76, 0.83, 0.90, 1)
        _TileScale ("World Tile Scale", Float) = 0.5
        _SnowMultiplier ("Local Snow Multiplier", Float) = 1.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "Opaque"
            "Queue" = "Geometry"
        }

        Pass
        {
            Name "UniversalForward"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex Vert
            #pragma fragment Frag

            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _ADDITIONAL_LIGHTS_VERTEX _ADDITIONAL_LIGHTS
            #pragma multi_compile _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile _ _FORWARD_PLUS
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            CBUFFER_START(UnityPerMaterial)
                float4 _BaseMap_ST;
                half4 _BaseColor;
                half4 _SnowColor;
                float _TileScale;
                float _SnowMultiplier;
            CBUFFER_END

            float _GlobalWetness;
            float _GlobalSnowAmount;

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS : NORMAL;
                float2 uv : TEXCOORD0;
                half4 color : COLOR; // R = RoofMask (1 = exposed sky, 0 = under shelter/bridge)
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS : TEXCOORD1;
                float2 uv : TEXCOORD2;
                half roofExposure : TEXCOORD3;
                float fogFactor : TEXCOORD4;
            };

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float SmoothValueNoise(float2 uv)
            {
                float2 id = floor(uv);
                float2 f = frac(uv);
                f = f * f * (3.0 - 2.0 * f);

                float a = Hash21(id);
                float b = Hash21(id + float2(1.0, 0.0));
                float c = Hash21(id + float2(0.0, 1.0));
                float d = Hash21(id + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float SnowDriftFbm(float2 worldXZ)
            {
                // Quantize gently to 16 px/m for pixel-art cohesion without TV-static noise
                float2 q = floor(worldXZ * 16.0) / 16.0;
                float n = SmoothValueNoise(q * 0.22) * 0.65 + SmoothValueNoise(q * 0.55 + 7.3) * 0.35;
                return n;
            }

            Varyings Vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = normInputs.normalWS;
                output.uv = posInputs.positionWS.xz * _TileScale * _BaseMap_ST.xy + _BaseMap_ST.zw;
                output.roofExposure = input.color.r;
                output.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half3 albedo = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                half wet = saturate((half)_GlobalWetness) * input.roofExposure;
                half snowAmount = saturate((half)_GlobalSnowAmount * (half)_SnowMultiplier) * input.roofExposure;

                // Continuous FBM puddle & snow accumulation (no isolated white speckles)
                float drift = SnowDriftFbm(input.positionWS.xz);
                half puddleMask = smoothstep(0.55h, 0.72h, (half)drift) * wet;
                albedo *= lerp(1.0h, 0.62h, puddleMask);

                half snowThreshold = 1.0h - snowAmount * 0.92h;
                half snowMask = smoothstep(snowThreshold - 0.08h, snowThreshold + 0.05h, (half)drift) * saturate(input.normalWS.y);
                albedo = lerp(albedo, _SnowColor.rgb, snowMask * 0.88h);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalize(input.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);

                half3 lighting = SampleSH(inputData.normalWS) * 0.65h + half3(0.08h, 0.10h, 0.13h);

                Light mainLight = GetMainLight(inputData.shadowCoord);
                half mainNdotL = saturate(dot(inputData.normalWS, mainLight.direction));
                lighting += mainLight.color * (mainLight.shadowAttenuation * mainLight.distanceAttenuation * mainNdotL);

                half3 halfVec = SafeNormalize(mainLight.direction + inputData.viewDirectionWS);
                half spec = pow(saturate(dot(inputData.normalWS, halfVec)), 28.0h) * puddleMask * (1.0h - snowMask) * 0.35h;

                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                    half addNdotL = saturate(dot(inputData.normalWS, addLight.direction));
                    lighting += addLight.color * (addLight.distanceAttenuation * addLight.shadowAttenuation * addNdotL);

                    half3 addHalf = SafeNormalize(addLight.direction + inputData.viewDirectionWS);
                    spec += pow(saturate(dot(inputData.normalWS, addHalf)), 22.0h) * puddleMask * (1.0h - snowMask) * 0.25h * addLight.distanceAttenuation;
                LIGHT_LOOP_END
                #endif

                // Soft highlight compression prevents barrel-stove light from blowing ground out to pure white
                lighting = (lighting / (1.0h + lighting * 0.32h)) * 1.22h;

                half3 finalRgb = albedo * lighting + spec * mainLight.color;
                finalRgb = MixFog(finalRgb, input.fogFactor);
                return half4(finalRgb, 1.0h);
            }
            ENDHLSL
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode" = "ShadowCaster" }

            ZWrite On
            ZTest LEqual
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}
