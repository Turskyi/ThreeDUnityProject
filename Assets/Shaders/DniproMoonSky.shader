Shader "PlayTime3D/DniproMoonSky"
{
    Properties
    {
        _ZenithColor ("Zenith Midnight Blue", Color) = (0.02, 0.05, 0.16, 1)
        _MidSkyColor ("Mid Glacier Indigo", Color) = (0.06, 0.15, 0.34, 1)
        _HorizonColor ("Horizon Frost Blue", Color) = (0.20, 0.38, 0.62, 1)
        _HorizonGlowColor ("Horizon Silver Mist", Color) = (0.56, 0.74, 0.92, 1)
        _NadirColor ("Nadir Abyss Navy", Color) = (0.01, 0.03, 0.10, 1)
        _MoonColor ("Full Moon Silver", Color) = (0.94, 0.97, 1.00, 1)
        _MoonCraterColor ("Moon Crater Tint", Color) = (0.72, 0.80, 0.92, 1)
        _MoonHaloColor ("Moon Ice Halo Color", Color) = (0.54, 0.76, 1.00, 1)
        _MoonDirection ("Moon Direction", Vector) = (0.06, 0.25, 0.97, 0)
        _MoonCosRadius ("Moon Disc Cos Radius", Range(0.96, 0.999)) = 0.9915
        _StarDensity ("Star Threshold", Range(0.90, 0.995)) = 0.954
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
            fixed4 _HorizonGlowColor;
            fixed4 _NadirColor;
            fixed4 _MoonColor;
            fixed4 _MoonCraterColor;
            fixed4 _MoonHaloColor;
            float4 _MoonDirection;
            float _MoonCosRadius;
            float _StarDensity;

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
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.56);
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

                // Midnight sapphire -> glacial cerulean -> frosty silver horizon
                float3 skyCol;
                if (h >= 0.0)
                {
                    float t1 = saturate(pow(h, 0.44));
                    float t2 = saturate(pow(h, 1.25));
                    skyCol = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, t1);
                    skyCol = lerp(skyCol, _ZenithColor.rgb, t2);
                    float frostMist = exp(-h * 8.2);
                    skyCol = lerp(skyCol, _HorizonGlowColor.rgb, frostMist * 0.46);
                }
                else
                {
                    skyCol = lerp(_HorizonColor.rgb, _NadirColor.rgb, saturate(pow(-h, 0.52)));
                }

                // Soft silver-blue high-altitude frost clouds (calm, no aurora ribbons)
                if (h > 0.01)
                {
                    float2 cloudUV = float2(atan2(dir.x, dir.z) * 3.1, h * 4.8);
                    float n1 = noise(cloudUV + float2(_Time.y * 0.009, 0.0));
                    float n2 = noise(cloudUV * 2.2 - float2(_Time.y * 0.006, 0.01 * _Time.y));
                    float wisp = smoothstep(0.46, 0.86, n1 * 0.6 + n2 * 0.4) * smoothstep(0.02, 0.25, h) * smoothstep(0.85, 0.35, h);
                    skyCol += float3(0.18, 0.28, 0.46) * wisp * 0.30;
                }

                // Crisp twinkling stars (2-layer diamond field)
                if (h > 0.02)
                {
                    float2 starUV = float2(atan2(dir.x, dir.z), asin(clamp(h, -1.0, 1.0))) * 62.0;
                    float2 cell = floor(starUV);
                    float2 local = frac(starUV) - 0.5;
                    float rnd = hash21(cell);
                    if (rnd > _StarDensity)
                    {
                        float d = abs(local.x) + abs(local.y); // crisp star diamond
                        float twinkle = 0.55 + 0.45 * sin(_Time.y * (1.8 + rnd * 4.8) + rnd * 51.7);
                        float star = smoothstep(0.22, 0.02, d) * twinkle * smoothstep(0.02, 0.18, h);
                        float3 starTint = lerp(float3(0.76, 0.90, 1.0), float3(1.0, 0.98, 0.92), frac(rnd * 13.7));
                        skyCol += starTint * star * 1.35;
                    }

                    // Faint secondary micro-star dust
                    float2 dustUV = starUV * 2.1 + float2(7.3, 19.1);
                    float2 dCell = floor(dustUV);
                    float2 dLocal = frac(dustUV) - 0.5;
                    float dRnd = hash21(dCell);
                    if (dRnd > 0.972)
                    {
                        float dDist = length(dLocal);
                        float dTwinkle = 0.6 + 0.4 * sin(_Time.y * 3.1 + dRnd * 37.0);
                        skyCol += float3(0.78, 0.88, 1.0) * smoothstep(0.14, 0.02, dDist) * dTwinkle * 0.62 * smoothstep(0.03, 0.24, h);
                    }
                }

                // Giant luminous full silver moon + atmospheric ice halo ring
                float3 moonDir = normalize(_MoonDirection.xyz);
                float moonDot = dot(dir, moonDir);
                float moonAngle = acos(clamp(moonDot, -1.0, 1.0));
                float moonRadiusAngle = acos(clamp(_MoonCosRadius, -1.0, 1.0));

                // Wide ethereal moonlight scatter + crisp ice-crystal paraselene halo ring
                float broadGlow = pow(saturate(moonDot), 5.0) * 0.28 + pow(saturate(moonDot), 28.0) * 0.44;
                float haloRing = exp(-pow((moonAngle - moonRadiusAngle * 2.35) / 0.040, 2.0)) * 0.26;
                skyCol += _MoonHaloColor.rgb * (broadGlow + haloRing);

                // Crisp giant full moon disc with soft stylized lunar maria craters
                float disc = smoothstep(_MoonCosRadius - 0.0012, _MoonCosRadius + 0.0005, moonDot);
                if (disc > 0.001)
                {
                    float3 moonRight = normalize(cross(float3(0.0, 1.0, 0.0), moonDir));
                    float3 moonUp = normalize(cross(moonDir, moonRight));
                    float2 mUV = float2(dot(dir, moonRight), dot(dir, moonUp)) / max(moonRadiusAngle, 0.001);

                    float c1 = noise(mUV * 3.2 + float2(1.7, 3.4));
                    float c2 = noise(mUV * 6.5 - float2(2.3, 1.1));
                    float maria = smoothstep(0.38, 0.72, c1 * 0.68 + c2 * 0.32);
                    float edgeShade = saturate(1.0 - dot(mUV, mUV) * 0.28);
                    float3 lunarCol = lerp(_MoonCraterColor.rgb, _MoonColor.rgb, lerp(0.32, 1.0, maria)) * (0.88 + 0.18 * edgeShade);
                    skyCol = lerp(skyCol, lunarCol, disc);
                }

                return fixed4(saturate(skyCol), 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
