Shader "PlayTime3D/UpdraftWindRing"
{
    Properties
    {
        _Color ("Wind Color", Color) = (0.36, 0.96, 1.0, 0.58)
        _EdgeColor ("Edge Glow", Color) = (1.0, 0.86, 0.42, 0.35)
        _Speed ("Swirl Speed", Float) = 2.6
    }

    SubShader
    {
        Tags { "Queue"="Transparent" "RenderType"="Transparent" "IgnoreProjector"="True" }
        Blend SrcAlpha One
        ZWrite Off
        Cull Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _Color;
            fixed4 _EdgeColor;
            float _Speed;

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
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.uv;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float swirl = 0.55 + 0.45 * sin(i.uv.x * 18.8495 - _Time.y * _Speed);
                float edge = abs(i.uv.y - 0.5) * 2.0;
                float softEdge = smoothstep(1.0, 0.15, edge);
                fixed3 col = lerp(_Color.rgb, _EdgeColor.rgb, swirl * 0.45);
                float alpha = _Color.a * swirl * softEdge;
                return fixed4(col, saturate(alpha));
            }
            ENDCG
        }
    }

    Fallback Off
}
