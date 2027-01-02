Shader "PlayTime3D/EclipseReflectingPool"
{
    Properties
    {
        _DeepPoolColor ("Deep Obsidian Violet", Color) = (0.04, 0.02, 0.11, 1)
        _MidPoolColor ("Mid Twilight Plum", Color) = (0.14, 0.07, 0.25, 1)
        _RippleGoldColor ("Golden Caustic Color", Color) = (0.98, 0.68, 0.24, 1)
        _ReflectionColor ("Eclipse Reflection Color", Color) = (1.00, 0.78, 0.34, 1)
        _EclipseDirection ("Eclipse Direction", Vector) = (0.0, 0.19, 0.982, 0)
        _RippleScale ("Ripple Scale", Float) = 0.20
        _RippleSpeed ("Ripple Speed", Float) = 0.34
        _FogColor ("Fog Blend Color", Color) = (0.24, 0.13, 0.28, 1)
        _FogDensity ("Fog Density", Float) = 0.0056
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

            fixed4 _DeepPoolColor;
            fixed4 _MidPoolColor;
            fixed4 _RippleGoldColor;
            fixed4 _ReflectionColor;
            float4 _EclipseDirection;
            float _RippleScale;
            float _RippleSpeed;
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

            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    v += noise(p) * amp;
                    p = p * 2.02 + float2(7.3, 5.1);
                    amp *= 0.5;
                }
                return v;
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
                float t = _Time.y * _RippleSpeed;
                float2 wp = i.worldPos.xz * _RippleScale;

                // Stepped obsidian-violet mirror pool bands
                float n1 = fbm(wp + float2(t * 0.22, -t * 0.14));
                float n2 = fbm(wp * 1.4 - float2(t * 0.18, t * 0.16));
                float poolBand = floor(fbm(wp * 0.45 + float2(0.0, t * 0.05)) * 4.0 + 0.5) / 4.0;
                float3 col = lerp(_DeepPoolColor.rgb, _MidPoolColor.rgb, poolBand * 0.78);

                // Subtle golden-violet caustic silk filaments rippling across the unified pool
                float ridge = 1.0 - abs((n1 * 0.55 + n2 * 0.45) * 2.0 - 1.0);
                float veins = smoothstep(0.82, 0.96, ridge);
                float pulse = 0.75 + 0.25 * sin(_Time.y * 1.2 + i.worldPos.x * 0.20 + i.worldPos.z * 0.15);
                col += lerp(_MidPoolColor.rgb * 1.8, _RippleGoldColor.rgb, 0.65) * veins * pulse * 0.42;

                // Molten-gold solar eclipse reflection column stretching toward the horizon (+Z)
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);
                float3 eDir = normalize(_EclipseDirection.xyz);
                float3 halfVec = normalize(viewDir + eDir);
                float spec = pow(saturate(dot(float3(0.0, 1.0, 0.0), halfVec)), 22.0);
                float rippleMod = smoothstep(0.24, 0.80, noise(float2(wp.x * 2.6, wp.y * 0.7 - t * 0.35)));
                col += _ReflectionColor.rgb * spec * (0.40 + rippleMod * 0.70) * 0.92;

                // Delicate round golden eclipse-dust sparkles floating across the still silk water (zero squares!)
                float2 glintGrid = i.worldPos.xz * 1.45;
                float2 glintCell = floor(glintGrid);
                float2 glintLocal = frac(glintGrid) - 0.5;
                float gRnd = hash21(glintCell);
                if (gRnd > 0.945)
                {
                    float2 jitter = float2(hash21(glintCell + 3.7) - 0.5, hash21(glintCell + 9.2) - 0.5) * 0.45;
                    float d = length(glintLocal - jitter);
                    float dotGlow = smoothstep(0.14, 0.01, d);
                    float tw = 0.55 + 0.45 * sin(_Time.y * (1.8 + gRnd * 4.2) + gRnd * 58.0);
                    col += _RippleGoldColor.rgb * dotGlow * tw * 0.72;
                }

                // Seamless distance fog blend into twilight eclipse horizon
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
