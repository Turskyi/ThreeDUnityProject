Shader "PlayTime3D/GraniteAbyssSky"
{
    Properties
    {
        _ZenithColor ("Zenith Deep Indigo", Color) = (0.03, 0.02, 0.11, 1)
        _MidSkyColor ("Mid Cosmic Indigo", Color) = (0.10, 0.07, 0.28, 1)
        _HorizonColor ("Horizon Starlight Violet", Color) = (0.28, 0.14, 0.44, 1)
        _HorizonGoldColor ("Horizon Stellar Gold", Color) = (0.92, 0.62, 0.26, 1)
        _NadirColor ("Nadir Deep Void", Color) = (0.02, 0.01, 0.08, 1)
        _NebulaViolet ("Nebula Violet Ribbon", Color) = (0.56, 0.20, 0.78, 1)
        _NebulaMagenta ("Nebula Magenta Core", Color) = (0.86, 0.30, 0.68, 1)
        _NebulaGold ("Nebula Warm Starlight", Color) = (1.00, 0.78, 0.36, 1)
        _StarDirA ("Primary Starburst Direction", Vector) = (-0.28, 0.34, 0.898, 0)
        _StarDirB ("Secondary Starburst Direction", Vector) = (0.34, 0.26, 0.904, 0)
        _StarDensity ("Star Threshold", Range(0.88, 0.995)) = 0.942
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
            fixed4 _HorizonGoldColor;
            fixed4 _NadirColor;
            fixed4 _NebulaViolet;
            fixed4 _NebulaMagenta;
            fixed4 _NebulaGold;
            float4 _StarDirA;
            float4 _StarDirB;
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

            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += noise(p) * amp;
                    p = p * 2.04 + float2(3.7, 9.2);
                    amp *= 0.5;
                }
                return v;
            }

            float starburst(float3 dir, float3 starDir, float sharpness, float spikeWidth)
            {
                float d = dot(dir, starDir);
                float halo = pow(saturate(d), sharpness);
                float core = pow(saturate(d), sharpness * 18.0);

                float3 right = normalize(cross(float3(0.0, 1.0, 0.0), starDir));
                float3 up = normalize(cross(starDir, right));
                float2 uv = float2(dot(dir, right), dot(dir, up));
                float angle = atan2(uv.y, uv.x);
                float dist = length(uv);
                float spikes = exp(-dist * spikeWidth) * pow(saturate(abs(cos(angle * 2.0))), 16.0);
                return halo * 0.42 + core * 1.10 + spikes * 0.58 * step(0.85, d);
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

                // Deep indigo cosmic zenith -> royal cosmic indigo -> soft violet & golden horizon
                float3 skyCol;
                if (h >= 0.0)
                {
                    float t1 = saturate(pow(h, 0.46));
                    float t2 = saturate(pow(h, 1.15));
                    skyCol = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, t1);
                    skyCol = lerp(skyCol, _ZenithColor.rgb, t2);
                    float horizonGold = exp(-h * 7.6) * (0.55 + 0.45 * saturate(dir.z));
                    skyCol = lerp(skyCol, _HorizonGoldColor.rgb, horizonGold * 0.34);
                }
                else
                {
                    skyCol = lerp(_HorizonColor.rgb, _NadirColor.rgb, saturate(pow(-h, 0.48)));
                }

                // Swirling diagonal galactic nebula band arching high across the sky
                float az = atan2(dir.x, dir.z);
                float bandCoord = dir.y - (dir.x * 0.28 + 0.22);
                float bandMask = exp(-bandCoord * bandCoord * 7.8) * smoothstep(-0.18, 0.14, h);
                float2 nebUV = float2(az * 2.6 + _Time.y * 0.008, h * 3.8);
                float n1 = fbm(nebUV + float2(1.4, -0.7));
                float n2 = fbm(nebUV * 1.9 - float2(_Time.y * 0.006, 2.3));
                float wisp = smoothstep(0.32, 0.84, n1 * 0.62 + n2 * 0.38);
                float core = smoothstep(0.58, 0.90, n1 * 0.50 + n2 * 0.50);

                float3 nebCol = lerp(_NebulaViolet.rgb, _NebulaMagenta.rgb, saturate(n2 * 1.15));
                nebCol = lerp(nebCol, _NebulaGold.rgb, core * 0.52);
                skyCol += nebCol * bandMask * wisp * 0.72;

                // Secondary subtle lower-sky purple dust clouds for parallax richness
                float2 lowUV = float2(az * 3.4 - _Time.y * 0.005, h * 5.2 + 4.1);
                float lowWisp = smoothstep(0.44, 0.82, fbm(lowUV)) * exp(-abs(h - 0.10) * 10.0);
                skyCol += lerp(_NebulaViolet.rgb, _HorizonGoldColor.rgb, 0.25) * lowWisp * 0.26;

                // Multi-layer twinkling starfield (cool star-blue, lavender, and warm gold)
                if (h > -0.15)
                {
                    float fade = smoothstep(-0.15, 0.16, h);
                    float2 starUV1 = float2(az, asin(clamp(h, -1.0, 1.0))) * 54.0;
                    float2 c1 = floor(starUV1);
                    float2 l1 = frac(starUV1) - 0.5;
                    float r1 = hash21(c1);
                    if (r1 > _StarDensity)
                    {
                        float2 jitter = float2(hash21(c1 + 4.1) - 0.5, hash21(c1 + 8.3) - 0.5) * 0.42;
                        float d1 = length(l1 - jitter);
                        float tw1 = 0.62 + 0.38 * sin(_Time.y * (1.5 + r1 * 4.5) + r1 * 41.0);
                        float s1 = smoothstep(0.14, 0.015, d1) * tw1 * fade;
                        float3 tint1 = lerp(float3(0.76, 0.86, 1.0), float3(1.0, 0.88, 0.56), frac(r1 * 23.1));
                        skyCol += tint1 * s1 * 1.15;
                    }

                    // Finer secondary star layer for deep-space richness
                    float2 starUV2 = float2(az + 0.5, asin(clamp(h, -1.0, 1.0)) + 0.2) * 96.0;
                    float2 c2 = floor(starUV2);
                    float2 l2 = frac(starUV2) - 0.5;
                    float r2 = hash21(c2 + 19.7);
                    if (r2 > 0.968)
                    {
                        float d2 = length(l2);
                        float tw2 = 0.55 + 0.45 * sin(_Time.y * (2.2 + r2 * 3.8) + r2 * 67.0);
                        float s2 = smoothstep(0.16, 0.02, d2) * tw2 * fade;
                        skyCol += float3(0.92, 0.82, 1.0) * s2 * 0.72;
                    }
                }

                // Twin distant golden-lavender starburst beacon stars framing the granite summit
                float3 sA = normalize(_StarDirA.xyz);
                float3 sB = normalize(_StarDirB.xyz);
                skyCol += float3(1.00, 0.88, 0.56) * starburst(dir, sA, 22.0, 12.0) * 0.82;
                skyCol += float3(0.86, 0.70, 1.00) * starburst(dir, sB, 28.0, 15.0) * 0.62;

                return fixed4(saturate(skyCol), 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
