Shader "ConcreteWinter/LitPixelBillboard"
{
    Properties
    {
        [MainTexture] _BaseMap ("Sprite Texture", 2D) = "white" {}
        [MainColor] _BaseColor ("Tint", Color) = (1, 1, 1, 1)
        _EmissionColor ("Subtle Emission", Color) = (0, 0, 0, 0)
        _Cutoff ("Alpha Cutoff", Range(0.0, 1.0)) = 0.5
        _FlipX ("Flip X", Float) = 0.0
    }

    SubShader
    {
        Tags
        {
            "RenderPipeline" = "UniversalPipeline"
            "RenderType" = "TransparentCutout"
            "Queue" = "AlphaTest"
        }

        Cull Off
        ZWrite On

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            float4 _BaseMap_ST;
            half4 _BaseColor;
            half4 _EmissionColor;
            half _Cutoff;
            float _FlipX;
        CBUFFER_END

        TEXTURE2D(_BaseMap);
        SAMPLER(sampler_BaseMap);

        float3 ComputeYAxisBillboardWorldPos(float3 positionOS, out float3 billboardNormalWS)
        {
            float3 originWS = float3(unity_ObjectToWorld._m03, unity_ObjectToWorld._m13, unity_ObjectToWorld._m23);
            float scaleX = length(float3(unity_ObjectToWorld._m00, unity_ObjectToWorld._m10, unity_ObjectToWorld._m20));
            float scaleY = length(float3(unity_ObjectToWorld._m01, unity_ObjectToWorld._m11, unity_ObjectToWorld._m21));

            float3 viewRight = UNITY_MATRIX_I_V._m00_m10_m20;
            float3 rightXZ = float3(viewRight.x, 0.0, viewRight.z);
            float lenSq = dot(rightXZ, rightXZ);
            rightXZ = lenSq > 1e-5 ? rightXZ * rsqrt(lenSq) : float3(1.0, 0.0, 0.0);

            float3 upWS = float3(0.0, 1.0, 0.0);
            billboardNormalWS = normalize(cross(rightXZ, upWS));

            return originWS + rightXZ * (positionOS.x * scaleX) + upWS * (positionOS.y * scaleY);
        }
        ENDHLSL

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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
                half4 color : COLOR;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
                float3 positionWS : TEXCOORD1;
                float3 normalWS : TEXCOORD2;
                half4 color : COLOR;
                float fogFactor : TEXCOORD3;
            };

            Varyings Vert(Attributes input)
            {
                Varyings output;
                float3 normalWS;
                float3 positionWS = ComputeYAxisBillboardWorldPos(input.positionOS.xyz, normalWS);

                output.positionWS = positionWS;
                output.normalWS = normalWS;
                output.positionCS = TransformWorldToHClip(positionWS);

                float2 uv = input.uv;
                if (_FlipX > 0.5)
                {
                    uv.x = 1.0 - uv.x;
                }
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                output.color = input.color;
                output.fogFactor = ComputeFogFactor(output.positionCS.z);
                return output;
            }

            half4 Frag(Varyings input) : SV_Target
            {
                half4 tex = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv) * _BaseColor * input.color;
                clip(tex.a - _Cutoff);

                InputData inputData = (InputData)0;
                inputData.positionWS = input.positionWS;
                inputData.normalWS = normalize(input.normalWS);
                inputData.viewDirectionWS = GetWorldSpaceNormalizeViewDir(input.positionWS);
                inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(input.positionCS);
                inputData.shadowCoord = TransformWorldToShadowCoord(input.positionWS);

                half3 lighting = SampleSH(inputData.normalWS) * 0.70h + half3(0.10h, 0.12h, 0.15h);

                Light mainLight = GetMainLight(inputData.shadowCoord);
                half mainNdotL = saturate(abs(dot(inputData.normalWS, mainLight.direction)) * 0.65h + 0.35h);
                lighting += mainLight.color * (mainLight.shadowAttenuation * mainLight.distanceAttenuation * mainNdotL);

                #if defined(_ADDITIONAL_LIGHTS)
                uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount)
                    Light addLight = GetAdditionalLight(lightIndex, inputData.positionWS, half4(1, 1, 1, 1));
                    half addNdotL = saturate(abs(dot(inputData.normalWS, addLight.direction)) * 0.70h + 0.30h);
                    lighting += addLight.color * (addLight.distanceAttenuation * addLight.shadowAttenuation * addNdotL);
                LIGHT_LOOP_END
                #endif

                // Soft Reinhard-style tone compression prevents overexposed white blocks near barrel stoves
                lighting = (lighting / (1.0h + lighting * 0.42h)) * 1.30h;

                half3 finalRgb = tex.rgb * lighting + _EmissionColor.rgb * tex.a;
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
            Cull Off

            HLSLPROGRAM
            #pragma vertex ShadowVert
            #pragma fragment ShadowFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 dummyNormal;
                float3 positionWS = ComputeYAxisBillboardWorldPos(input.positionOS.xyz, dummyNormal);
                output.positionCS = TransformWorldToHClip(positionWS);

                float2 uv = input.uv;
                if (_FlipX > 0.5)
                {
                    uv.x = 1.0 - uv.x;
                }
                output.uv = TRANSFORM_TEX(uv, _BaseMap);
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask R
            Cull Off

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
                float2 uv : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float2 uv : TEXCOORD0;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                float3 dummyNormal;
                float3 positionWS = ComputeYAxisBillboardWorldPos(input.positionOS.xyz, dummyNormal);
                output.positionCS = TransformWorldToHClip(positionWS);
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                half alpha = SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).a * _BaseColor.a;
                clip(alpha - _Cutoff);
                return 0;
            }
            ENDHLSL
        }
    }
}
