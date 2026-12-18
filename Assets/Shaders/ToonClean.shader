Shader "SENAI/ToonClean"
{
    Properties
    {
        _BaseColor ("Base Color", Color) = (1, 1, 1, 1)
        _BaseMap ("Base Map", 2D) = "white" {}
        [Toggle] _IsGround ("Is Ground (Slope)", Float) = 0
        _GrassColor ("Grass Color", Color) = (0.490, 0.769, 0.345, 1)
        _SlopeColor ("Slope Color", Color) = (0.812, 0.569, 0.365, 1)
        [Toggle] _EnableRim ("Enable Rim Light", Float) = 0
        _RimColor ("Rim Color", Color) = (1.0, 0.945, 0.741, 1)
        _RimStrength ("Rim Strength", Range(0, 1)) = 0.25
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry" }

        HLSLINCLUDE
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

        CBUFFER_START(UnityPerMaterial)
            half4 _BaseColor;
            float4 _BaseMap_ST;
            half _IsGround;
            half4 _GrassColor;
            half4 _SlopeColor;
            half _EnableRim;
            half4 _RimColor;
            half _RimStrength;
        CBUFFER_END
        ENDHLSL

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_BaseMap);
            SAMPLER(sampler_BaseMap);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                half3  normalWS   : TEXCOORD1;
                float2 uv         : TEXCOORD2;
                half   fogFactor  : TEXCOORD3;
            };

            half3 SampleToonRamp(half t)
            {
                if (t < 0.25h) return half3(0.376h, 0.400h, 0.502h);
                if (t < 0.50h) return half3(0.643h, 0.667h, 0.729h);
                if (t < 0.75h) return half3(0.910h, 0.918h, 0.925h);
                return half3(1.0h, 1.0h, 1.0h);
            }

            Varyings vert(Attributes input)
            {
                Varyings output;
                VertexPositionInputs posInputs = GetVertexPositionInputs(input.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(input.normalOS);

                output.positionCS = posInputs.positionCS;
                output.positionWS = posInputs.positionWS;
                output.normalWS = (half3)normInputs.normalWS;
                output.uv = TRANSFORM_TEX(input.uv, _BaseMap);
                output.fogFactor = (half)ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half nLen = length(input.normalWS);
                half3 n = nLen > 0.0001h ? (input.normalWS / nLen) : half3(0.0h, 1.0h, 0.0h);
                half3 baseCol;

                if (_IsGround > 0.5h)
                {
                    half slope = saturate(1.0h - max(dot(n, half3(0.0h, 1.0h, 0.0h)), 0.0h));
                    half slopeBand = smoothstep(0.20h, 0.25h, slope);
                    baseCol = lerp(_GrassColor.rgb, _SlopeColor.rgb, slopeBand);
                }
                else
                {
                    baseCol = (half3)SAMPLE_TEXTURE2D(_BaseMap, sampler_BaseMap, input.uv).rgb * _BaseColor.rgb;
                }

                float4 shadowCoord = TransformWorldToShadowCoord(input.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                half nDotL = saturate(dot(n, (half3)mainLight.direction)) * (half)mainLight.shadowAttenuation;
                half3 ramp = SampleToonRamp(nDotL);
                half3 ambient = (half3)SampleSH((float3)n);

                half3 color = baseCol * (ambient + (half3)mainLight.color * ramp);

                if (_EnableRim > 0.5h && _IsGround < 0.5h)
                {
                    half3 viewDir = (half3)normalize(GetWorldSpaceViewDir(input.positionWS));
                    half fresnel = 1.0h - max(dot(n, viewDir), 0.0h);
                    half sunWrap = max(dot(n, (half3)mainLight.direction), 0.0h);
                    half hardRim = smoothstep(0.68h, 0.74h, fresnel) * smoothstep(0.18h, 0.42h, sunWrap);
                    color += _RimColor.rgb * hardRim * _RimStrength;
                }

                color = MixFog(color, input.fogFactor);
                return half4(color, 1.0h);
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

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Shadows.hlsl"

            float3 _LightDirection;

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings ShadowVert(Attributes input)
            {
                Varyings output;
                float3 posWS = TransformObjectToWorld(input.positionOS.xyz);
                float3 normWS = TransformObjectToWorldNormal(input.normalOS);
                float4 posCS = TransformWorldToHClip(ApplyShadowBias(posWS, normWS, _LightDirection));
                #if UNITY_REVERSED_Z
                    posCS.z = min(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #else
                    posCS.z = max(posCS.z, UNITY_NEAR_CLIP_VALUE);
                #endif
                output.positionCS = posCS;
                return output;
            }

            half4 ShadowFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }

        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode" = "DepthOnly" }

            ZWrite On
            ColorMask 0

            HLSLPROGRAM
            #pragma vertex DepthVert
            #pragma fragment DepthFrag

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
            };

            Varyings DepthVert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                return output;
            }

            half4 DepthFrag(Varyings input) : SV_Target
            {
                return 0;
            }
            ENDHLSL
        }
    }
}