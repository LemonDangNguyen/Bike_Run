Shader "BikeRun/PbrMetallic3D"
{
    Properties
    {
        _BaseColor ("Base Metal / Enamel Color", Color) = (1.0, 0.80, 0.20, 1.0)
        _ShadowTint ("Deep Shadow / Cavity Tint", Color) = (0.38, 0.18, 0.03, 1.0)
        _SpecTint ("Specular Highlight Tint", Color) = (1.0, 0.95, 0.76, 1.0)
        _RimColor ("Grazing Fresnel Rim Accent", Color) = (1.0, 0.88, 0.42, 1.0)
        _Metallic ("Metallic", Range(0.0, 1.0)) = 0.96
        _Smoothness ("Smoothness", Range(0.05, 0.99)) = 0.88
        _EnvReflect ("Environment Reflection Strength", Range(0.0, 2.5)) = 1.35
        _BrushStrength ("Micro-Brushed Grain Strength", Range(0.0, 0.5)) = 0.14
        _BrushFreq ("Micro-Brushed Frequency", Range(4.0, 120.0)) = 48.0
        _RimStrength ("Fresnel Rim Accent Strength", Range(0.0, 1.5)) = 0.25
        _EmissionBoost ("Selective Emissive Core Boost", Range(0.0, 3.0)) = 0.0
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
            #pragma multi_compile_instancing

            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

            struct Attributes
            {
                float4 positionOS : POSITION;
                float3 normalOS   : NORMAL;
                float2 uv         : TEXCOORD0;
                half4  color      : COLOR;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 positionWS : TEXCOORD0;
                float3 normalWS   : TEXCOORD1;
                float3 posOS      : TEXCOORD2;
                float2 uv         : TEXCOORD3;
                half4  vcol       : COLOR;
                float  fogFactor  : TEXCOORD4;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor;
                half4 _ShadowTint;
                half4 _SpecTint;
                half4 _RimColor;
                half  _Metallic;
                half  _Smoothness;
                half  _EnvReflect;
                half  _BrushStrength;
                half  _BrushFreq;
                half  _RimStrength;
                half  _EmissionBoost;
            CBUFFER_END

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                UNITY_SETUP_INSTANCE_ID(IN);
                UNITY_TRANSFER_INSTANCE_ID(IN, OUT);

                VertexPositionInputs posInputs = GetVertexPositionInputs(IN.positionOS.xyz);
                VertexNormalInputs normInputs = GetVertexNormalInputs(IN.normalOS);

                OUT.positionCS = posInputs.positionCS;
                OUT.positionWS = posInputs.positionWS;
                OUT.normalWS = normInputs.normalWS;
                OUT.posOS = IN.positionOS.xyz;
                OUT.uv = IN.uv;
                // Default white if mesh does not supply vertex colors
                OUT.vcol = (dot(IN.color.rgb, half3(1, 1, 1)) < 0.001 && IN.color.a < 0.001)
                    ? half4(1, 1, 1, 1)
                    : IN.color;
                OUT.fogFactor = ComputeFogFactor(posInputs.positionCS.z);
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                UNITY_SETUP_INSTANCE_ID(IN);

                float3 N = normalize(IN.normalWS);
                float3 V = normalize(GetWorldSpaceViewDir(IN.positionWS));

                // Micro-brushed radial / linear metallic grain so flat metal facets look machined & tangible (never rubber!)
                if (_BrushStrength > 0.001)
                {
                    float radialAng = atan2(IN.posOS.y, IN.posOS.x);
                    float concentric = length(IN.posOS.xy) * (_BrushFreq * 0.85);
                    float grain = sin(radialAng * _BrushFreq) * 0.55 + sin(concentric) * 0.45;
                    float3 tangentDir = normalize(cross(N, float3(0.0, 1.0, 0.15)) + float3(0.001, 0.0, 0.0));
                    N = normalize(N + tangentDir * (grain * _BrushStrength * 0.32));
                }

                half3 baseCol = _BaseColor.rgb * IN.vcol.rgb;
                half cavityAO = saturate(lerp(0.35, 1.0, IN.vcol.a));

                float4 shadowCoord = TransformWorldToShadowCoord(IN.positionWS);
                Light mainLight = GetMainLight(shadowCoord);
                float3 L = normalize(mainLight.direction);
                float3 H = normalize(L + V);

                float NdotL = saturate(dot(N, L));
                float NdotV = saturate(dot(N, V));
                float NdotH = saturate(dot(N, H));
                float VdotH = saturate(dot(V, H));

                float shadowAtten = lerp(0.32, 1.0, mainLight.shadowAttenuation);

                // Physical Conductor vs Dielectric split:
                // True metals have low diffuse and colored F0 specular + strong HDRI sky/horizon reflection!
                half3 f0 = lerp(half3(0.04, 0.04, 0.04), baseCol, _Metallic);
                half3 fresnel = f0 + (1.0 - f0) * pow(1.0 - VdotH, 5.0);
                half3 viewFresnel = f0 + (1.0 - f0) * pow(1.0 - NdotV, 4.0);

                // Deep 3D sculptural shading between lit facet and rich warm/cool shadow tint
                half3 shadowSideCol = _ShadowTint.rgb * IN.vcol.rgb;
                half diffuseTerm = NdotL * shadowAtten;
                half3 shAmbient = SampleSH(N);
                half3 diffuseLit = lerp(shadowSideCol * (0.45 + shAmbient * 0.55), baseCol * (mainLight.color * 0.95 + shAmbient * 0.35), diffuseTerm);
                half3 nonMetalPart = diffuseLit * (1.0 - _Metallic * 0.72);

                // Real 2K HDRI Environment Reflection Cubemap (Sky_SunnyBlue / Sunset / Crisp)
                half perceptualRoughness = saturate(1.0 - _Smoothness);
                float3 R = reflect(-V, N);
                half3 envSample = GlossyEnvironmentReflection(R, perceptualRoughness, cavityAO);
                half3 envMetal = envSample * lerp(viewFresnel, baseCol, 0.62) * _EnvReflect;

                // Dual-lobe GGX-inspired Metallic Glint:
                // 1) Broad satin anisotropic metallic sheen across bevels
                // 2) Razor-sharp diamond sun glint on spinning facets
                float broadPow = exp2(lerp(3.0, 7.0, _Smoothness));
                float sharpPow = exp2(lerp(6.0, 10.5, _Smoothness));
                float broadSpec = pow(NdotH, broadPow) * (0.35 + _Smoothness * 0.55);
                float sharpSpec = pow(NdotH, sharpPow) * (0.55 + _Smoothness * 1.65);

                half3 sunSpec = mainLight.color * (fresnel * broadSpec + _SpecTint.rgb * sharpSpec) * shadowAtten * (0.35 + 0.65 * NdotL);

                // Subtle grazing-angle edge accent (never flattens front normals!)
                half rimMask = pow(1.0 - NdotV, 3.6) * _RimStrength;
                half3 rimGlow = _RimColor.rgb * rimMask;

                half3 color = (nonMetalPart + envMetal + sunSpec) * cavityAO + rimGlow + baseCol * _EmissionBoost;
                color = MixFog(color, IN.fogFactor);
                return half4(color, 1.0);
            }
            ENDHLSL
        }

        UsePass "Universal Render Pipeline/Lit/ShadowCaster"
        UsePass "Universal Render Pipeline/Lit/DepthOnly"
    }
}
