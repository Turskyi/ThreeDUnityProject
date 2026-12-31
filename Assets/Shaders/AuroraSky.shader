Shader "PlayTime3D/AuroraSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.09, 0.05, 0.24, 1)
        _MidSkyColor ("Mid Sky Color", Color) = (0.04, 0.20, 0.30, 1)
        _HorizonColor ("Horizon Color", Color) = (0.10, 0.34, 0.42, 1)
        _NadirColor ("Nadir Color", Color) = (0.05, 0.09, 0.19, 1)
        _AuroraColorA ("Aurora Emerald", Color) = (0.14, 0.96, 0.68, 1)
        _AuroraColorB ("Aurora Violet", Color) = (0.64, 0.30, 0.98, 1)
        _AuroraColorC ("Aurora Cyan", Color) = (0.18, 0.80, 1.00, 1)
        _SunColor ("Sun Glow Color", Color) = (1.00, 0.78, 0.36, 1)
        _SunDirection ("Sun Direction", Vector) = (0.28, 0.22, 0.93, 0)
        _AuroraSpeed ("Aurora Speed", Float) = 0.28
        _AuroraIntensity ("Aurora Intensity", Range(0, 2)) = 1.05
    }

    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ZenithColor;
            fixed4 _MidSkyColor;
            fixed4 _HorizonColor;
            fixed4 _NadirColor;
            fixed4 _AuroraColorA;
            fixed4 _AuroraColorB;
            fixed4 _AuroraColorC;
            fixed4 _SunColor;
            float4 _SunDirection;
            float _AuroraSpeed;
            float _AuroraIntensity;

            struct appdata
            {
                float4 vertex : POSITION;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1.0, 0.0));
                float c = hash21(i + float2(0.0, 1.0));
                float d = hash21(i + float2(1.0, 1.0));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float h = dir.y;

                // Deep teal & mystic purple gradient
                float3 skyCol;
                if (h >= 0.0)
                {
                    float t1 = saturate(pow(h, 0.55));
                    float t2 = saturate(pow(h, 1.45));
                    skyCol = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, t1);
                    skyCol = lerp(skyCol, _ZenithColor.rgb, t2);
                }
                else
                {
                    skyCol = lerp(_HorizonColor.rgb, _NadirColor.rgb, saturate(pow(-h, 0.6)));
                }

                // Warm low solar halo toward Aurora Summit (+Z)
                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(dir, sunDir));
                float sunGlow = pow(sunDot, 10.0) * 0.42 + pow(sunDot, 120.0) * 0.95;
                skyCol += _SunColor.rgb * sunGlow;

                // Crisp twinkling stars above horizon
                if (h > 0.03)
                {
                    float2 starUV = float2(atan2(dir.x, dir.z), asin(clamp(h, -1.0, 1.0))) * 46.0;
                    float2 cell = floor(starUV);
                    float2 local = frac(starUV) - 0.5;
                    float rnd = hash21(cell);
                    if (rnd > 0.968)
                    {
                        float d = length(local);
                        float twinkle = 0.65 + 0.35 * sin(_Time.y * (1.8 + rnd * 4.0) + rnd * 31.4);
                        float star = smoothstep(0.18, 0.02, d) * twinkle * smoothstep(0.03, 0.25, h);
                        skyCol += lerp(float3(0.82, 0.96, 1.0), float3(1.0, 0.91, 0.72), frac(rnd * 13.7)) * star * 1.15;
                    }
                }

                // Layered rippling Aurora Borealis curtains
                float bandMask = smoothstep(0.03, 0.24, h) * smoothstep(0.92, 0.34, h);
                if (bandMask > 0.001)
                {
                    float az = atan2(dir.x, dir.z);
                    float t = _Time.y * _AuroraSpeed;

                    float wave1 = sin(az * 2.5 + t * 0.8 + sin(az * 5.0 - t * 0.4) * 0.5) * 0.08 + 0.26;
                    float curtain1 = exp(-pow((h - wave1) * 7.5, 2.0));
                    float streaks1 = noise(float2(az * 9.0 + t * 0.5, h * 3.0 - t * 0.15));
                    float a1 = curtain1 * (0.45 + 0.9 * streaks1) * bandMask;

                    float wave2 = sin(az * 3.2 - t * 0.65 + 1.4) * 0.09 + 0.40;
                    float curtain2 = exp(-pow((h - wave2) * 6.2, 2.0));
                    float streaks2 = noise(float2(az * 12.0 - t * 0.35, h * 2.5 + t * 0.1));
                    float a2 = curtain2 * (0.4 + 0.85 * streaks2) * bandMask;

                    float3 col1 = lerp(_AuroraColorA.rgb, _AuroraColorC.rgb, smoothstep(0.16, 0.42, h));
                    float3 col2 = lerp(_AuroraColorC.rgb, _AuroraColorB.rgb, smoothstep(0.28, 0.58, h));
                    skyCol += (col1 * a1 * 0.85 + col2 * a2 * 0.78) * _AuroraIntensity;
                }

                return fixed4(saturate(skyCol), 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
