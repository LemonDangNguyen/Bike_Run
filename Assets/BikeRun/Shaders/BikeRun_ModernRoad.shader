Shader "BikeRun/ModernRoad"
{
    Properties
    {
        _AsphaltMap ("Asphalt Albedo (PolyHaven)", 2D) = "gray" {}
        _AsphaltNormal ("Asphalt Normal (PolyHaven)", 2D) = "bump" {}
        _RoadColor ("Road Daylight Tint", Color) = (0.36, 0.38, 0.42, 1)
        _AmbientFillColor ("Balanced Sky Ambient Fill", Color) = (0.38, 0.44, 0.52, 1)
        _CurbColorA ("Curb Stripe A", Color) = (0.82, 0.22, 0.18, 1)
        _CurbColorB ("Curb Stripe B", Color) = (0.86, 0.87, 0.89, 1)
        _LineColor ("Lane Line Color", Color) = (0.86, 0.84, 0.74, 1)
        _Wetness ("Subtle Satin Sheen", Range(0.0, 1.0)) = 0.28
        _TexTile ("Texture Tiling", Range(0.05, 1.0)) = 0.22
        _ShowMarkings ("Show Racing Markings", Range(0.0, 1.0)) = 1.0
        _SkyReflectColor ("Sky Sheen Tint", Color) = (0.52, 0.64, 0.78, 1)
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
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE _MAIN_LIGHT_SHADOWS_SCREEN
            #pragma multi_compile _ _SHADOWS_SOFT
            #pragma multi_compile_fog

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            TEXTURE2D(_AsphaltMap);     SAMPLER(sampler_AsphaltMap);
            TEXTURE2D(_AsphaltNormal);  SAMPLER(sampler_AsphaltNormal);

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float4 tangentOS  : TANGENT;
                float2 uv         : TEXCOORD0;
            };

            struct Varyings
            {
                float4 positionCS  : SV_POSITION;
                float3 positionWS  : TEXCOORD0;
                float3 normalWS    : TEXCOORD1;
                float2 uv          : TEXCOORD2;
                float  fogFactor   : TEXCOORD3;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _RoadColor;
                half4 _AmbientFillColor;
                half4 _CurbColorA;
                half4 _CurbColorB;
                half4 _LineColor;
                half _Wetness;
                half _TexTile;
                half _ShowMarkings;
                half4 _SkyReflectColor;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);
                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.uv = IN.uv;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float u = saturate(IN.uv.x);
                float distM = IN.uv.y;
                float fromCenter = abs(u - 0.5) * 2.0;

                // Natural eye-comfortable asphalt PBR albedo (never dark coal, never glaring white!)
                float2 texUV = float2(u * 15.6, distM) * _TexTile;
                half3 texSample = SAMPLE_TEXTURE2D(_AsphaltMap, sampler_AsphaltMap, texUV).rgb;
                half3 asphaltBase = lerp(half3(0.35, 0.37, 0.40), texSample * 1.15, 0.72) * _RoadColor.rgb * 1.15;

                // Subtle tire-wear racing groove
                float wheelTrack = exp(-pow((fromCenter - 0.34) * 5.0, 2.0));
                half3 albedo = asphaltBase * (1.0 - wheelTrack * 0.12);

                half3 nMap = UnpackNormal(SAMPLE_TEXTURE2D(_AsphaltNormal, sampler_AsphaltNormal, texUV));
                float3 N = normalize(IN.normalWS + float3(nMap.x, 0.0, nMap.y) * 0.38);

                half smoothness = lerp(0.22, 0.56, _Wetness);

                if (_ShowMarkings > 0.5)
                {
                    float centerLine = (1.0 - smoothstep(0.012, 0.022, fromCenter)) * step(0.46, frac(distM / 13.0));
                    float edgeLine = smoothstep(0.84, 0.855, fromCenter) * (1.0 - smoothstep(0.885, 0.90, fromCenter));
                    float paintMask = saturate(centerLine + edgeLine);
                    albedo = lerp(albedo, _LineColor.rgb, paintMask * 0.88);

                    float curbMask = smoothstep(0.905, 0.92, fromCenter);
                    float stripeToggle = step(0.5, frac(distM / 4.2));
                    half3 curbCol = lerp(_CurbColorA.rgb, _CurbColorB.rgb, stripeToggle);
                    albedo = lerp(albedo, curbCol, curbMask);
                    smoothness = lerp(smoothness, 0.35, curbMask);
                }

                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));
                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);

                float NdotL = saturate(dot(N, mainLight.direction));
                float shadow = lerp(0.38, 1.0, mainLight.shadowAttenuation);

                // Controlled soft satin specular (capped so sun never glares white into camera!)
                float3 H = normalize(mainLight.direction + V);
                float specPow = lerp(20.0, 72.0, smoothness);
                float spec = min(0.32, pow(saturate(dot(N, H)), specPow) * (0.12 + _Wetness * 0.34)) * mainLight.shadowAttenuation;
                float fresnel = pow(1.0 - saturate(dot(N, V)), 4.2) * (0.06 + _Wetness * 0.16);

                half3 ambient = max(SampleSH(N), _AmbientFillColor.rgb) * albedo;
                half3 diffuse = albedo * mainLight.color * (NdotL * shadow * 0.78);
                half3 specular = mainLight.color * spec + _SkyReflectColor.rgb * fresnel;

                // Soft highlight roll-off prevents road from ever exceeding 0.95 luminance (zero Bloom glare!)
                half3 finalCol = ambient + diffuse + specular;
                finalCol = finalCol / (1.0 + finalCol * 0.22);
                finalCol = MixFog(finalCol, IN.fogFactor);

                return half4(finalCol, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
    }
}
