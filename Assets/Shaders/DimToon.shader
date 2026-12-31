Shader "PlayTime3D/DimToon"
{
    Properties
    {
        _Color ("Base Color", Color) = (1, 1, 1, 1)
        _ShadowColor ("Shadow Tint", Color) = (0.62, 0.68, 0.85, 1)
        _RimColor ("Rim Color", Color) = (1, 1, 1, 0.65)
        _RimPower ("Rim Power", Range(0.5, 8.0)) = 3.0
        _RimStrength ("Rim Strength", Range(0.0, 1.0)) = 0.45
        _RampThreshold ("Toon Threshold", Range(-0.5, 0.8)) = 0.08
        _RampSmoothness ("Toon Smoothness", Range(0.005, 0.5)) = 0.06
        _SpecularStrength ("Specular Strength", Range(0.0, 1.0)) = 0.18
        _SpecularSize ("Specular Size", Range(0.01, 0.5)) = 0.08
        _OutlineColor ("Outline Color", Color) = (0.09, 0.13, 0.24, 1)
        _OutlineWidth ("Outline Width", Range(0.0, 0.08)) = 0.024
    }

    SubShader
    {
        Tags { "RenderType"="Opaque" "Queue"="Geometry" }
        LOD 200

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
            #include "AutoLight.cginc"

            fixed4 _Color;
            fixed4 _ShadowColor;
            fixed4 _RimColor;
            float _RimPower;
            float _RimStrength;
            float _RampThreshold;
            float _RampSmoothness;
            float _SpecularStrength;
            float _SpecularSize;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float3 worldPos : TEXCOORD1;
                SHADOW_COORDS(2)
            };

            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                TRANSFER_SHADOW(o);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 normal = normalize(i.worldNormal);
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos);

                float ndl = dot(normal, lightDir);
                float shadow = SHADOW_ATTENUATION(i);
                float litInput = ndl * shadow;

                float ramp = smoothstep(_RampThreshold - _RampSmoothness, _RampThreshold + _RampSmoothness, litInput);

                float3 ambient = ShadeSH9(float4(normal, 1.0)) * 0.35;
                float3 shadowBand = _Color.rgb * _ShadowColor.rgb;
                float3 litBand = _Color.rgb * (min(_LightColor0.rgb, float3(1.05, 1.05, 1.05)) * 0.90 + 0.12);
                float3 col = lerp(shadowBand, litBand, ramp) + (_Color.rgb * ambient * 0.35);

                // Crisp stylized specular highlight
                float3 halfVec = normalize(lightDir + viewDir);
                float ndh = saturate(dot(normal, halfVec));
                float specCutoff = 1.0 - _SpecularSize;
                float spec = smoothstep(specCutoff - 0.02, specCutoff + 0.02, ndh) * ramp * _SpecularStrength;
                col += spec * _LightColor0.rgb;

                // Rim highlight for strong readability against purple floors & sky
                float rimDot = 1.0 - saturate(dot(viewDir, normal));
                float rim = pow(rimDot, _RimPower) * saturate(ndl * 0.4 + 0.65);
                col += rim * _RimColor.rgb * _RimStrength;

                return fixed4(saturate(col), 1.0);
            }
            ENDCG
        }

        Pass
        {
            Name "OUTLINE"
            Cull Front
            ZWrite On

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            fixed4 _OutlineColor;
            float _OutlineWidth;

            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
            };

            struct v2f
            {
                float4 pos : SV_POSITION;
            };

            v2f vert(appdata v)
            {
                v2f o;
                float3 n = normalize(v.normal);
                float3 extruded = v.vertex.xyz + n * _OutlineWidth;
                o.pos = UnityObjectToClipPos(float4(extruded, 1.0));
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                return _OutlineColor;
            }
            ENDCG
        }

        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }

            ZWrite On
            ZTest LEqual

            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_shadowcaster
            #include "UnityCG.cginc"

            struct v2f
            {
                V2F_SHADOW_CASTER;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
                return o;
            }

            float4 frag(v2f i) : SV_Target
            {
                SHADOW_CASTER_FRAGMENT(i)
            }
            ENDCG
        }
    }

    Fallback "Diffuse"
}
