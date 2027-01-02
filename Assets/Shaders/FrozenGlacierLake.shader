Shader "PlayTime3D/FrozenGlacierLake"
{
    Properties
    {
        _DeepIceColor ("Deep Abyssal Ice", Color) = (0.08, 0.22, 0.44, 1)
        _SurfaceIceColor ("Surface Glacier Ice", Color) = (0.42, 0.72, 0.92, 1)
        _FrostRidgeColor ("Frost Crack & Ridge Color", Color) = (0.88, 0.96, 1.00, 1)
        _MoonReflectionColor ("Moonlight Sheen Color", Color) = (0.84, 0.93, 1.00, 1)
        _MoonDirection ("Moon Direction", Vector) = (0.06, 0.25, 0.97, 0)
        _PlateScale ("Ice Plate Scale", Float) = 0.16
        _SparkleStrength ("Sparkle Strength", Range(0, 1.5)) = 0.80
        _FogColor ("Fog Blend Color", Color) = (0.14, 0.26, 0.46, 1)
        _FogDensity ("Fog Density", Float) = 0.0062
    }

    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        LOD 200

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _DeepIceColor;
            fixed4 _SurfaceIceColor;
            fixed4 _FrostRidgeColor;
            fixed4 _MoonReflectionColor;
            float4 _MoonDirection;
            float _PlateScale;
            float _SparkleStrength;
            fixed4 _FogColor;
            float _FogDensity;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldPos : TEXCOORD0;
                float3 worldNormal : TEXCOORD1;
            };

            float hash21(float2 p)
            {
                p = frac(p * float2(127.1, 311.7));
                p += dot(p, p + 34.23);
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

            float voronoiEdge(float2 p)
            {
                float2 n = floor(p);
                float2 f = frac(p);
                float md1 = 8.0;
                float md2 = 8.0;
                for (int j = -1; j <= 1; j++)
                {
                    for (int i = -1; i <= 1; i++)
                    {
                        float2 g = float2(i, j);
                        float2 o = float2(hash21(n + g), hash21(n + g + 17.3));
                        float2 r = g + o - f;
                        float d = dot(r, r);
                        if (d < md1)
                        {
                            md2 = md1;
                            md1 = d;
                        }
                        else if (d < md2)
                        {
                            md2 = d;
                        }
                    }
                }
                return sqrt(md2) - sqrt(md1);
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 wp = i.worldPos.xz * _PlateScale;

                // Faceted crystalline ice plates & deep glacial fracture seams
                float edge = voronoiEdge(wp);
                float seam = 1.0 - smoothstep(0.02, 0.14, edge);
                float subNoise = noise(wp * 1.9 + float2(2.3, -1.4));
                float depthBand = floor(subNoise * 4.0 + 0.5) / 4.0;

                float3 col = lerp(_DeepIceColor.rgb, _SurfaceIceColor.rgb, 0.35 + depthBand * 0.55);

                // Crisp icy stress cracks
                col = lerp(col, _FrostRidgeColor.rgb, seam * 0.62);

                // Fine snow-frost patches
                float snowPatch = smoothstep(0.68, 0.88, noise(wp * 0.85 - float2(4.1, 7.2)));
                col = lerp(col, _FrostRidgeColor.rgb * 0.92, snowPatch * 0.32);

                // Moonlight specular river across the frozen sheet
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 moonDir = normalize(_MoonDirection.xyz);
                float3 halfVec = normalize(viewDir + moonDir);
                float spec = pow(saturate(dot(float3(0.0, 1.0, 0.0), halfVec)), 28.0);
                float sheenBands = smoothstep(0.28, 0.82, noise(float2(wp.x * 1.8, wp.y * 0.65 + _Time.y * 0.05)));
                col += _MoonReflectionColor.rgb * spec * (0.45 + sheenBands * 0.55) * 0.72;

                // Delicate twinkling ice-crystal glint sparkles
                float2 glintCell = floor(i.worldPos.xz * 2.2);
                float gRnd = hash21(glintCell);
                if (gRnd > 0.955)
                {
                    float tw = 0.5 + 0.5 * sin(_Time.y * (2.5 + gRnd * 5.0) + gRnd * 62.0);
                    col += _FrostRidgeColor.rgb * smoothstep(0.65, 0.98, tw) * _SparkleStrength * 0.65;
                }

                // Seamless exponential distance fog blend matching moonlit glacier sky
                float dist = length(_WorldSpaceCameraPos - i.worldPos);
                float fog = saturate(exp(-pow(dist * _FogDensity, 2.0)));
                col = lerp(_FogColor.rgb, col, fog);

                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
