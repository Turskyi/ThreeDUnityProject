Shader "PlayTime3D/BioluminescentLake"
{
    Properties
    {
        _DeepColor ("Deep Lake Color", Color) = (0.03, 0.08, 0.20, 1)
        _ShallowColor ("Shallow Teal Color", Color) = (0.05, 0.32, 0.44, 1)
        _GlowCyan ("Biolum Cyan Glow", Color) = (0.14, 0.92, 0.96, 1)
        _GlowAmber ("Biolum Amber Glow", Color) = (1.00, 0.68, 0.22, 1)
        _RippleScale ("Ripple Scale", Float) = 0.18
        _RippleSpeed ("Ripple Speed", Float) = 0.38
        _GlowStrength ("Glow Strength", Range(0, 1.5)) = 0.85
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

            fixed4 _DeepColor;
            fixed4 _ShallowColor;
            fixed4 _GlowCyan;
            fixed4 _GlowAmber;
            float _RippleScale;
            float _RippleSpeed;
            float _GlowStrength;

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

            float fbm(float2 p)
            {
                float v = 0.0;
                float amp = 0.5;
                for (int k = 0; k < 3; k++)
                {
                    v += noise(p) * amp;
                    p = p * 2.05 + float2(9.1, 4.7);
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

                // Continuous world-space bioluminescent ripple veins across the unified lake
                float n1 = fbm(wp + float2(t * 0.25, t * 0.18));
                float n2 = fbm(wp * 1.45 - float2(t * 0.20, -t * 0.14));
                float pool = fbm(wp * 0.42 + float2(0.0, t * 0.06));

                // Base deep cobalt-indigo stepped toon bands
                float band = floor(pool * 4.0 + 0.5) / 4.0;
                float3 col = lerp(_DeepColor.rgb, _ShallowColor.rgb, band * 0.72);

                // Delicate glowing cyan caustic filaments
                float ridge = 1.0 - abs((n1 * 0.58 + n2 * 0.42) * 2.0 - 1.0);
                float veins = smoothstep(0.80, 0.95, ridge);
                float pulse = 0.80 + 0.20 * sin(_Time.y * 1.4 + i.worldPos.x * 0.25 + i.worldPos.z * 0.18);
                col += _GlowCyan.rgb * veins * pulse * _GlowStrength * 0.72;

                // Sparse warm amber bioluminescent spores shimmering on the surface
                float sporeField = noise(wp * 4.2 + float2(t * 0.12, -t * 0.08));
                float spore = smoothstep(0.90, 0.97, sporeField);
                float amberPulse = 0.6 + 0.4 * sin(_Time.y * 2.1 + i.worldPos.z * 0.4);
                col += _GlowAmber.rgb * spore * amberPulse * _GlowStrength * 0.48;

                // Distance fog blend matching twilight atmosphere so lake meets horizon seamlessly
                float dist = length(_WorldSpaceCameraPos - i.worldPos);
                float fog = saturate(exp(-pow(dist * 0.0068, 2.0)));
                col = lerp(float3(0.08, 0.08, 0.24), col, fog);

                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
