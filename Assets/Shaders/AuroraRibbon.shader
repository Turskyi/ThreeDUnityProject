Shader "PlayTime3D/AuroraRibbon"
{
    Properties
    {
        _ColorBottom ("Bottom Color", Color) = (0.14, 0.98, 0.72, 0.55)
        _ColorTop ("Top Color", Color) = (0.64, 0.28, 1.00, 0.0)
        _Speed ("Wave Speed", Float) = 0.45
        _Intensity ("Intensity", Range(0.2, 2.5)) = 1.2
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Cull Off
        ZWrite Off
        Blend SrcAlpha One

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _ColorBottom;
            fixed4 _ColorTop;
            float _Speed;
            float _Intensity;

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

            v2f vert(appdata v)
            {
                v2f o;
                float4 pos = v.vertex;
                float wave = sin(v.uv.x * 12.566 + _Time.y * _Speed) * 0.45 +
                             sin(v.uv.x * 6.283 - _Time.y * _Speed * 0.7) * 0.35;
                pos.z += wave * (0.3 + v.uv.y * 0.7);
                o.pos = UnityObjectToClipPos(pos);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float edgeFade = smoothstep(0.0, 0.18, i.uv.x) * smoothstep(1.0, 0.82, i.uv.x);
                float bottomFade = smoothstep(0.0, 0.18, i.uv.y);
                float topFade = smoothstep(1.0, 0.12, i.uv.y);

                float shimmer = 0.55 + 0.45 * sin(i.uv.x * 26.0 + _Time.y * (_Speed * 1.9)) *
                                (0.6 + 0.4 * cos(i.uv.x * 11.0 - _Time.y * _Speed));
                float alpha = edgeFade * bottomFade * topFade * shimmer * _ColorBottom.a;
                float3 col = lerp(_ColorBottom.rgb, _ColorTop.rgb, pow(i.uv.y, 0.85)) * _Intensity;

                return fixed4(col, saturate(alpha));
            }
            ENDCG
        }
    }

    Fallback Off
}
