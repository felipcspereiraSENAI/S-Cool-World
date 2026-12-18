Shader "SENAI/WobblyCreases"
{
    Properties
    {
        _InkColor ("Ink Color", Color) = (0.133, 0.094, 0.078, 1)
    }

    SubShader
    {
        Tags { "RenderType" = "Opaque" "RenderPipeline" = "UniversalPipeline" "Queue" = "Geometry+2" }

        Pass
        {
            Name "Creases"
            Tags { "LightMode" = "UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _InkColor;
            CBUFFER_END

            float _ToonWobbleScale;

            struct Attributes
            {
                float4 positionOS   : POSITION;
                float3 wobbleOffset : TEXCOORD1;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                half   fogFactor  : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                float3 pos = input.positionOS.xyz + input.wobbleOffset * _ToonWobbleScale;
                VertexPositionInputs posInputs = GetVertexPositionInputs(pos);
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