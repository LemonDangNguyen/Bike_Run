Shader "BikeRun/ModernSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.10, 0.36, 0.78, 1)
        _MidColor ("Mid Sky Color", Color) = (0.36, 0.68, 0.96, 1)
        _HorizonColor ("Horizon Glow Color", Color) = (1.00, 0.76, 0.52, 1)
        _GroundColor ("Lower Haze Color", Color) = (0.28, 0.36, 0.48, 1)
        _SunColor ("Sun Core Color", Color) = (1.00, 0.95, 0.80, 1)
        _SunDir ("Sun Direction", Vector) = (0.35, 0.42, 0.84, 0)
        _SunSize ("Sun Disc Size", Range(0.005, 0.08)) = 0.028
        _SunHalo ("Sun Halo Strength", Range(0.0, 2.5)) = 1.15
        _CloudColor ("Cloud Color", Color) = (1.00, 0.97, 0.94, 1)
        _CloudAmount ("Cloud Coverage", Range(0.0, 1.0)) = 0.52
        _CloudSpeed ("Cloud Drift Speed", Range(0.0, 0.08)) = 0.014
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

            struct Attributes
            {
                float4 positionOS : POSITION;
            };

            struct Varyings
            {
                float4 positionCS : SV_POSITION;
                float3 dirWS : TEXCOORD0;
            };

            CBUFFER_START(UnityPerMaterial)
                half4 _ZenithColor;
                half4 _MidColor;
                half4 _HorizonColor;
                half4 _GroundColor;
                half4 _SunColor;
                float4 _SunDir;
                half _SunSize;
                half _SunHalo;
                half4 _CloudColor;
                half _CloudAmount;
                half _CloudSpeed;
            CBUFFER_END

            float Hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float Noise2D(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = Hash21(i);
                float b = Hash21(i + float2(1.0, 0.0));
                float c = Hash21(i + float2(0.0, 1.0));
                float d = Hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float CloudFBM(float2 uv)
            {
                float v = 0.0;
                float a = 0.52;
                v += a * Noise2D(uv); uv *= 2.07; a *= 0.5;
                v += a * Noise2D(uv); uv *= 2.03; a *= 0.5;
                v += a * Noise2D(uv); uv *= 2.01; a *= 0.5;
                v += a * Noise2D(uv);
                return v;
            }

            Varyings vert(Attributes IN)
            {
                Varyings OUT;
                OUT.positionCS = TransformObjectToHClip(IN.positionOS.xyz);
                OUT.dirWS = IN.positionOS.xyz;
                return OUT;
            }

            half4 frag(Varyings IN) : SV_Target
            {
                float3 dir = normalize(IN.dirWS);
                float y = dir.y;

                // 3-stop smooth atmospheric gradient
                half3 skyLow = lerp(_HorizonColor.rgb, _MidColor.rgb, saturate(pow(max(y, 0.0), 0.52) * 1.45));
                half3 skyUpper = lerp(skyLow, _ZenithColor.rgb, saturate(pow(max(y, 0.0), 1.35)));
                half3 col = y >= 0.0
                    ? skyUpper
                    : lerp(_HorizonColor.rgb * 0.92, _GroundColor.rgb, saturate(pow(abs(y), 0.45) * 1.4));

                // Horizon atmospheric bloom band
                float horizonBand = exp(-abs(y) * 9.0);
                col = lerp(col, _HorizonColor.rgb * 1.08, horizonBand * 0.42);

                // Sun disc + warm Mie atmospheric halo
                float3 sunDir = normalize(_SunDir.xyz);
                float sunDot = max(dot(dir, sunDir), 0.0);
                float haloWide = pow(sunDot, 6.0) * 0.45 * _SunHalo;
                float haloTight = pow(sunDot, 64.0) * 1.15 * _SunHalo;
                float sunDisc = smoothstep(1.0 - _SunSize * 0.06, 1.0 - _SunSize * 0.02, sunDot);
                col += _HorizonColor.rgb * haloWide + _SunColor.rgb * (haloTight + sunDisc * 2.6);

                // Drifting high-altitude procedural clouds
                if (y > 0.02 && _CloudAmount > 0.01)
                {
                    float2 cloudUV = dir.xz / (y + 0.18) * 1.35;
                    cloudUV += float2(_Time.y * _CloudSpeed, _Time.y * _CloudSpeed * 0.35);
                    float n = CloudFBM(cloudUV);
                    float thresh = lerp(0.76, 0.44, _CloudAmount);
                    float cloudMask = smoothstep(thresh, thresh + 0.22, n) * smoothstep(0.02, 0.24, y);
                    // Sunlit rim tint on clouds near sun
                    half3 cCol = lerp(_CloudColor.rgb * 0.88, _SunColor.rgb * 1.25, pow(sunDot, 3.0) * 0.55 + 0.25);
                    col = lerp(col, cCol, cloudMask * 0.78);
                }

                return half4(col, 1.0);
            }
            ENDHLSL
        }
    }
}
