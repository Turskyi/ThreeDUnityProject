Shader "PlayTime3D/RiverMist"
{
    Properties
    {
        _Color ("Mist Color", Color) = (0.92, 0.97, 1.0, 0.32)
        _Tiling ("Noise Tiling", Float) = 2.4
        _Speed ("Drift Speed", Float) = 0.06
        _Softness ("Edge Softness", Range(0.05, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off
        Cull Off
        Pass
        {
            Name "MIST"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            float _Tiling;
            float _Speed;
            float _Softness;
            struct appdata
            {
                float4 vertex : POSITION;
                float2 uv : TEXCOORD0;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float2 uv : TEXCOORD0;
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
                    p = p * 2.07 + float2(7.3, 4.1);
                    amp *= 0.5;
                }
                return v;
            }
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv.xy;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float2 uvp = i.uv * _Tiling;
                uvp.x += _Time.y * _Speed;
                float n = fbm(uvp + float2(0.0, _Time.y * _Speed * 0.35));
                // Vignette so mist cards fade out at their borders instead of showing as hard rectangles
                float2 center = abs(i.uv - 0.5) * 2.0;
                float edge = saturate(1.0 - pow(center.x, 2.2)) * saturate(1.0 - pow(center.y, 1.6));
                float puff = smoothstep(0.30, 0.85, n);
                float alpha = puff * edge * _Color.a;
                fixed3 col = _Color.rgb * (0.92 + 0.16 * n);
                return fixed4(col, saturate(alpha));
            }
            ENDCG
        }
    }
    Fallback Off
}