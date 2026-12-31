Shader "PlayTime3D/DimToonSoft"
{
    Properties
    {
        _Color ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowColor ("Shadow Tint", Color) = (0.72, 0.76, 0.88, 1)
        _RampThreshold ("Toon Threshold", Range(-0.5, 0.8)) = 0.05
        _RampSmoothness ("Toon Smoothness", Range(0.01, 0.5)) = 0.08
        _EmissiveBoost ("Emissive Boost", Range(0.0, 1.0)) = 0.1
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry+1" }
        LOD 150

        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Color;
            fixed4 _ShadowColor;
            float _RampThreshold;
            float _RampSmoothness;
            float _EmissiveBoost;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 normal = normalize(i.worldNormal);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float ndl = dot(normal, lightDir);
                float ramp = smoothstep(_RampThreshold - _RampSmoothness, _RampThreshold + _RampSmoothness, ndl);

                float3 shadowBand = _Color.rgb * _ShadowColor.rgb;
                float3 litBand = _Color.rgb * (_LightColor0.rgb + 0.25);
                float3 col = lerp(shadowBand, litBand, ramp) + (_Color.rgb * _EmissiveBoost);
                return fixed4(col, 1.0);
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
