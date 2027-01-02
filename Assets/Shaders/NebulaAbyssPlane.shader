Shader "PlayTime3D/NebulaAbyssPlane"
{
    Properties
    {
        _DeepVoidColor ("Deep Cosmic Void", Color) = (0.03, 0.02, 0.11, 1)
        _NebulaPurple ("Nebula Swirl Purple", Color) = (0.28, 0.11, 0.46, 1)
        _NebulaMagenta ("Nebula Accent Magenta", Color) = (0.58, 0.20, 0.56, 1)
        _StardustGold ("Stardust Gold Glow", Color) = (0.98, 0.74, 0.34, 1)
        _NebulaScale ("Nebula Noise Scale", Float) = 0.048
        _DriftSpeed ("Nebula Drift Speed", Float) = 0.20
        _FogColor ("Fog Blend Color", Color) = (0.19, 0.10, 0.32, 1)
        _FogDensity ("Fog Density", Float) = 0.0046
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

            fixed4 _DeepVoidColor;
            fixed4 _NebulaPurple;
            fixed4 _NebulaMagenta;
            fixed4 _StardustGold;
            float _NebulaScale;
            float _DriftSpeed;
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
                for (int k = 0; k < 4; k++)
                {
                    v += noise(p) * amp;
                    p = p * 2.03 + float2(6.1, 4.7);
                    amp *= 0.5;
                }
                return v;
            }

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y * _DriftSpeed;
                float2 wp = i.worldPos.xz * _NebulaScale;

                // Domain-warped swirling purple & magenta cosmic dust clouds
                float2 warp = float2(
                    fbm(wp * 1.1 + float2(t * 0.16, -t * 0.10)),
                    fbm(wp * 1.1 + float2(-t * 0.12, t * 0.18) + 3.7)
                );
                float cloud = fbm(wp + warp * 1.35 + float2(0.0, -t * 0.14));
                float ridge = fbm(wp * 1.75 - warp * 0.9 + float2(t * 0.10, t * 0.08));

                float3 col = lerp(_DeepVoidColor.rgb, _NebulaPurple.rgb, smoothstep(0.24, 0.72, cloud));
                col = lerp(col, _NebulaMagenta.rgb, smoothstep(0.56, 0.88, cloud * 0.6 + ridge * 0.4) * 0.68);

                // Luminous golden stardust currents threading beneath the granite canyon
                float laneGlow = exp(-i.worldPos.x * i.worldPos.x * 0.0022);
                float vein = smoothstep(0.76, 0.94, 1.0 - abs(ridge * 2.0 - 1.0));
                float pulse = 0.74 + 0.26 * sin(_Time.y * 0.9 + i.worldPos.z * 0.08);
                col += _StardustGold.rgb * vein * (0.28 + 0.42 * laneGlow) * pulse * 0.56;

                // Soft drifting round starlight motes deep below (zero squares!)
                float2 starGrid = i.worldPos.xz * 0.62;
                float2 cell = floor(starGrid);
                float2 local = frac(starGrid) - 0.5;
                float rnd = hash21(cell);
                if (rnd > 0.915)
                {
                    float2 jitter = float2(hash21(cell + 2.9) - 0.5, hash21(cell + 7.4) - 0.5) * 0.48;
                    float d = length(local - jitter);
                    float mote = smoothstep(0.14, 0.012, d);
                    float tw = 0.50 + 0.50 * sin(_Time.y * (1.4 + rnd * 3.8) + rnd * 51.0);
                    float3 mCol = lerp(float3(0.76, 0.74, 1.0), _StardustGold.rgb, frac(rnd * 17.3));
                    col += mCol * mote * tw * 0.88;
                }

                // Seamless distance fog blend into cosmic horizon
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
