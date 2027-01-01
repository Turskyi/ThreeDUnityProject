Shader "PlayTime3D/CarpathianTwilightSky"
{
    Properties
    {
        _ZenithColor ("Zenith Cobalt", Color) = (0.04, 0.06, 0.19, 1)
        _MidSkyColor ("Mid Twilight Violet", Color) = (0.14, 0.10, 0.34, 1)
        _HorizonColor ("Horizon Amber-Violet", Color) = (0.28, 0.16, 0.42, 1)
        _HorizonGlowColor ("Horizon Glow", Color) = (0.48, 0.24, 0.36, 1)
        _NadirColor ("Nadir Deep Indigo", Color) = (0.02, 0.03, 0.10, 1)
        _MoonColor ("Moon Color", Color) = (1.00, 0.93, 0.72, 1)
        _MoonGlowColor ("Moon Halo Color", Color) = (0.42, 0.56, 0.96, 1)
        _MoonDirection ("Moon Direction", Vector) = (0.22, 0.34, 0.91, 0)
        _StarDensity ("Star Threshold", Range(0.90, 0.99)) = 0.962
        _NebulaIntensity ("Nebula Intensity", Range(0, 1)) = 0.36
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
            fixed4 _MoonGlowColor;
            float4 _MoonDirection;
            float _StarDensity;
            float _NebulaIntensity;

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

                // Deep cobalt & violet Carpathian twilight gradient
                float3 skyCol;
                if (h >= 0.0)
                {
                    float t1 = saturate(pow(h, 0.48));
                    float t2 = saturate(pow(h, 1.35));
                    skyCol = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, t1);
                    skyCol = lerp(skyCol, _ZenithColor.rgb, t2);
                    float horizonBand = exp(-h * 7.5);
                    skyCol = lerp(skyCol, _HorizonGlowColor.rgb, horizonBand * 0.48);
                }
                else
                {
                    skyCol = lerp(_HorizonColor.rgb, _NadirColor.rgb, saturate(pow(-h, 0.55)));
                }

                // Subtle swirling twilight nebula wisps (not aurora curtains)
                if (h > 0.02)
                {
                    float2 nUV = float2(atan2(dir.x, dir.z) * 2.4, h * 3.8);
                    float n1 = noise(nUV + float2(_Time.y * 0.015, 0.0));
                    float n2 = noise(nUV * 2.1 - float2(0.0, _Time.y * 0.01));
                    float neb = smoothstep(0.38, 0.85, n1 * 0.65 + n2 * 0.35) * smoothstep(0.02, 0.35, h) * smoothstep(0.95, 0.45, h);
                    float3 nebCol = lerp(float3(0.32, 0.16, 0.58), float3(0.10, 0.48, 0.66), n2);
                    skyCol += nebCol * neb * _NebulaIntensity;
                }

                // Crisp twinkling stars above horizon
                if (h > 0.02)
                {
                    float2 starUV = float2(atan2(dir.x, dir.z), asin(clamp(h, -1.0, 1.0))) * 54.0;
                    float2 cell = floor(starUV);
                    float2 local = frac(starUV) - 0.5;
                    float rnd = hash21(cell);
                    if (rnd > _StarDensity)
                    {
                        float d = length(local);
                        float twinkle = 0.62 + 0.38 * sin(_Time.y * (1.6 + rnd * 4.5) + rnd * 43.2);
                        float star = smoothstep(0.17, 0.02, d) * twinkle * smoothstep(0.02, 0.22, h);
                        float3 starTint = lerp(float3(0.76, 0.92, 1.0), float3(1.0, 0.84, 0.56), frac(rnd * 17.3));
                        skyCol += starTint * star * 1.25;
                    }
                }

                // Glowing crescent moon toward the Starlight Summit (+Z)
                float3 moonDir = normalize(_MoonDirection.xyz);
                float moonDot = dot(dir, moonDir);
                float moonHalo = pow(saturate(moonDot), 8.0) * 0.26 + pow(saturate(moonDot), 48.0) * 0.38;
                skyCol += _MoonGlowColor.rgb * moonHalo;

                float moonDisc = smoothstep(0.9968, 0.9978, moonDot);
                if (moonDisc > 0.001)
                {
                    float3 shadowDir = normalize(moonDir + float3(0.028, 0.018, 0.0));
                    float shadowDot = dot(dir, shadowDir);
                    float cutout = smoothstep(0.9970, 0.9979, shadowDot);
                    float crescent = saturate(moonDisc - cutout * 0.92);
                    skyCol = lerp(skyCol, _MoonColor.rgb, crescent);
                }

                return fixed4(saturate(skyCol), 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
