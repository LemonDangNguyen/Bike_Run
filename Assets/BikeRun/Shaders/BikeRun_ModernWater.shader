Shader "BikeRun/ModernWater"
{
    Properties
    {
        _ShallowColor ("Shallow Turquoise", Color) = (0.06, 0.72, 0.86, 1)
        _DeepColor ("Deep Ocean Cobalt", Color) = (0.02, 0.24, 0.52, 1)
        _FoamColor ("Wave Crest Sparkle", Color) = (0.90, 0.98, 1.00, 1)
        _WaveSpeed ("Wave Speed", Range(0.1, 3.0)) = 0.85
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }

        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }

            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float  fogFactor  : TEXCOORD1;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ShallowColor;
                half4 _DeepColor;
                half4 _FoamColor;
                half _WaveSpeed;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float2 p = IN.positionWS.xz * 0.14;
                float t = _Time.y * _WaveSpeed;

                float w1 = sin(p.x * 1.4 + t * 1.6) * cos(p.y * 1.1 - t * 1.2);
                float w2 = sin(p.x * 2.9 - p.y * 2.1 + t * 2.3) * 0.5;
                float w3 = cos(p.x * 5.2 + p.y * 4.7 - t * 3.1) * 0.25;

                float3 N = normalize(float3((w1 + w2) * 0.16, 1.0, (w2 - w3) * 0.16));
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                Light mainLight = GetMainLight();

                float fresnel = pow(1.0 - saturate(dot(N, V)), 3.2);
                half3 waterCol = lerp(_DeepColor.rgb, _ShallowColor.rgb, saturate(0.45 + w1 * 0.25 + fresnel * 0.65));

                // Sun glint sparkles dancing across waves!
                float3 H = normalize(mainLight.direction + V);
                float glint = pow(saturate(dot(N, H)), 110.0) * 2.2;
                float crest = smoothstep(0.62, 0.92, w1 + w2);

                half3 col = waterCol * (0.65 + 0.45 * saturate(dot(N, mainLight.direction)))
                          + _FoamColor.rgb * (crest * 0.28 + glint);
                col = MixFog(col, IN.fogFactor);
                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
