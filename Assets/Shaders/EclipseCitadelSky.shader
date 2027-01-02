Shader "PlayTime3D/EclipseCitadelSky"
{
    Properties
    {
        _ZenithColor ("Zenith Deep Violet", Color) = (0.05, 0.02, 0.14, 1)
        _MidSkyColor ("Mid Twilight Plum", Color) = (0.20, 0.08, 0.30, 1)
        _HorizonColor ("Horizon Amethyst", Color) = (0.46, 0.19, 0.30, 1)
        _HorizonGlowColor ("Horizon Molten Gold", Color) = (0.94, 0.56, 0.20, 1)
        _NadirColor ("Nadir Obsidian Violet", Color) = (0.03, 0.01, 0.08, 1)
        _EclipseUmbraColor ("Eclipse Umbra Core", Color) = (0.04, 0.01, 0.07, 1)
        _CoronaCoreColor ("Corona White-Gold", Color) = (1.00, 0.90, 0.58, 1)
        _CoronaOuterColor ("Corona Amber-Violet", Color) = (0.95, 0.44, 0.18, 1)
        _EclipseDirection ("Eclipse Direction", Vector) = (0.0, 0.19, 0.982, 0)
        _EclipseCosRadius ("Eclipse Disc Cos Radius", Range(0.95, 0.999)) = 0.9935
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
            fixed4 _EclipseUmbraColor;
            fixed4 _CoronaCoreColor;
            fixed4 _CoronaOuterColor;
            float4 _EclipseDirection;
            float _EclipseCosRadius;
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

                // Deep royal violet zenith -> twilight plum -> molten golden-amber eclipse horizon
                float3 skyCol;
                if (h >= 0.0)
                {
                    float t1 = saturate(pow(h, 0.42));
                    float t2 = saturate(pow(h, 1.18));
                    skyCol = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, t1);
                    skyCol = lerp(skyCol, _ZenithColor.rgb, t2);
                    float horizonGold = exp(-h * 6.8);
                    skyCol = lerp(skyCol, _HorizonGlowColor.rgb, horizonGold * 0.56);
                }
                else
                {
                    skyCol = lerp(_HorizonColor.rgb, _NadirColor.rgb, saturate(pow(-h, 0.50)));
                }

                // Soft violet-amber eclipse dusk clouds sweeping high across the sky
                if (h > 0.01)
                {
                    float2 cloudUV = float2(atan2(dir.x, dir.z) * 2.8, h * 4.4);
                    float n1 = noise(cloudUV + float2(_Time.y * 0.010, 0.0));
                    float n2 = noise(cloudUV * 2.1 - float2(_Time.y * 0.007, 0.008 * _Time.y));
                    float wisp = smoothstep(0.42, 0.85, n1 * 0.62 + n2 * 0.38) * smoothstep(0.02, 0.28, h) * smoothstep(0.88, 0.32, h);
                    float3 cloudCol = lerp(float3(0.32, 0.14, 0.42), float3(0.72, 0.36, 0.18), exp(-h * 3.8));
                    skyCol += cloudCol * wisp * 0.34;
                }

                // Eclipse coordinate frame for crisp radial corona & diamond ring
                float3 eclipseDir = normalize(_EclipseDirection.xyz);
                float eDot = dot(dir, eclipseDir);
                float eAngle = acos(clamp(eDot, -1.0, 1.0));
                float rAngle = acos(clamp(_EclipseCosRadius, -1.0, 1.0));

                // Stars shine through the darkened eclipse sky, fading near the bright corona
                if (h > 0.04)
                {
                    float starMask = smoothstep(rAngle * 2.2, rAngle * 5.2, eAngle) * smoothstep(0.04, 0.22, h);
                    float2 starUV = float2(atan2(dir.x, dir.z), asin(clamp(h, -1.0, 1.0))) * 58.0;
                    float2 cell = floor(starUV);
                    float2 local = frac(starUV) - 0.5;
                    float rnd = hash21(cell);
                    if (rnd > _StarDensity)
                    {
                        float d = abs(local.x) + abs(local.y);
                        float twinkle = 0.58 + 0.42 * sin(_Time.y * (1.7 + rnd * 4.2) + rnd * 47.3);
                        float star = smoothstep(0.20, 0.02, d) * twinkle * starMask;
                        float3 starTint = lerp(float3(0.95, 0.82, 1.0), float3(1.0, 0.88, 0.54), frac(rnd * 19.7));
                        skyCol += starTint * star * 1.18;
                    }
                }

                // Broad warm golden-amber solar corona glow around the eclipse
                float broadGlow = pow(saturate(eDot), 4.5) * 0.30 + pow(saturate(eDot), 20.0) * 0.48;
                skyCol += _CoronaOuterColor.rgb * broadGlow;

                // Animated subtle coronal streamers & golden halo ring
                float3 eRight = normalize(cross(float3(0.0, 1.0, 0.0), eclipseDir));
                float3 eUp = normalize(cross(eclipseDir, eRight));
                float2 eUV = float2(dot(dir, eRight), dot(dir, eUp));
                float azim = atan2(eUV.y, eUV.x);

                float streamerWave = 0.65 + 0.35 * sin(azim * 6.0 + _Time.y * 0.22) * cos(azim * 3.0 - _Time.y * 0.14);
                float coronaRays = exp(-max(0.0, eAngle - rAngle) * 14.0) * streamerWave * smoothstep(rAngle * 0.90, rAngle * 1.02, eAngle);
                skyCol += lerp(_CoronaOuterColor.rgb, _CoronaCoreColor.rgb, 0.55) * coronaRays * 0.95;

                // Razor-bright inner corona ring + subtle outer golden eclipse ring
                float innerRim = exp(-pow((eAngle - rAngle * 1.05) / 0.014, 2.0)) * 1.25;
                float outerRing = exp(-pow((eAngle - rAngle * 2.15) / 0.036, 2.0)) * 0.28;
                skyCol += _CoronaCoreColor.rgb * innerRim;
                skyCol += _CoronaOuterColor.rgb * outerRing;

                // Diamond-ring glint on upper-right rim for unforgettable silhouette
                float2 glintCenter = normalize(float2(0.72, 0.69)) * rAngle * 1.02;
                float glintDist = length(eUV - glintCenter);
                float glint = exp(-pow(glintDist / 0.022, 2.0)) * 1.15;
                skyCol += float3(1.0, 0.96, 0.80) * glint;

                // Obsidian-violet lunar umbra disc blocking the sun
                float disc = smoothstep(_EclipseCosRadius - 0.0009, _EclipseCosRadius + 0.0006, eDot);
                skyCol = lerp(skyCol, _EclipseUmbraColor.rgb, disc);

                return fixed4(saturate(skyCol), 1.0);
            }
            ENDCG
        }
    }

    Fallback Off
}
