Shader "SENAI/WobblyOutline"
{
    Properties
    {
        _InkColor ("Ink Color", Color) = (0.133, 0.094, 0.078, 1)
        _FallbackThickness ("Fallback Thickness", Float) = 0.048
        _WobbleAmp ("Wobble Amplitude", Float) = 0.42
        _FallbackFreq ("Fallback Frequency", Float) = 1.0
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+1" }

        Pass
        {
            Name "Outline"
            Tags { "LightMode" = "UniversalForward" }
            Cull Front
            ZWrite On

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _InkColor;
                float _FallbackThickness;
                float _WobbleAmp;
                float _FallbackFreq;
            CBUFFER_END

            float _ToonThicknessScale;
            float _ToonWobbleScale;

            struct Attributes
            {
                float4 positionOS    : POSITION;
                float3 normalOS      : NORMAL;
                float2 outlineParams : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half   fogFactor  : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float baseThick = input.outlineParams.x > 0.00001 ? input.outlineParams.x : _FallbackThickness;
                float freq = input.outlineParams.y > 0.00001 ? input.outlineParams.y : _FallbackFreq;

                float3 pScaled = input.positionOS.xyz * freq;
                float w1 = sin(pScaled.x * 3.1 + pScaled.y * 4.2) * cos(pScaled.z * 3.7);
                float w2 = sin(pScaled.y * 8.5 - pScaled.x * 6.3 + pScaled.z * 5.1) * 0.45;
                float wobbleFactor = max(0.28, 1.0 + (w1 + w2) * _WobbleAmp * _ToonWobbleScale);

                float nLen = length(input.normalOS);
                float3 extrudeDir = nLen > 0.0001 ? (input.normalOS / nLen) : float3(0.0, 1.0, 0.0);
                float3 extruded = input.positionOS.xyz + extrudeDir * (baseThick * _ToonThicknessScale * wobbleFactor);

                VertexPositionInputs posInputs = GetVertexPositionInputs(extruded);
                output.positionCS = posInputs.positionCS;
                output.fogFactor = (half)ComputeFogFactor(posInputs.positionCS.z);
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 col = MixFog(_InkColor.rgb, input.fogFactor);
                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}