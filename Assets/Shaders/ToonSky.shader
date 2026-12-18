Shader "SENAI/ToonSky"
{
    Properties
    {
        _TopColor ("Top Color", Color) = (0.325, 0.651, 0.831, 1)
        _HorizonColor ("Horizon Color", Color) = (0.988, 0.910, 0.773, 1)
        _SunDir ("Sun Direction", Vector) = (0.65, 0.85, 0.45, 0)
    }

    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"

            CBUFFER_START(UnityPerMaterial)
                half4 _TopColor;
                half4 _HorizonColor;
                float4 _SunDir;
            CBUFFER_END

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dir        : TEXCOORD0;
            };

            Varyings vert(Attributes input)
            {
                Varyings output;
                output.positionCS = TransformObjectToHClip(input.positionOS.xyz);
                output.dir = input.positionOS.xyz;
                return output;
            }

            half4 frag(Varyings input) : SV_Target
            {
                half3 dir = (half3)normalize(input.dir);
                half h = clamp(dir.y * 1.45h, 0.0h, 1.0h);
                half3 col = lerp(_HorizonColor.rgb, _TopColor.rgb, pow(h, 0.68h));

                half3 sunD = (half3)normalize(_SunDir.xyz);
                half sunDot = max(dot(dir, sunD), 0.0h);
                half sunDisc = smoothstep(0.993h, 0.995h, sunDot);
                half sunHalo = smoothstep(0.93h, 0.99h, sunDot) * 0.22h;
                col += half3(1.0h, 0.96h, 0.80h) * (sunDisc * 0.65h + sunHalo);

                return half4(col, 1.0h);
            }
            ENDHLSL
        }
    }
}