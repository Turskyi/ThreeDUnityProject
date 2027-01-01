Shader "PlayTime3D/FlowingRiver"
{
    Properties
    {
        _Color ("Deep Water Color", Color) = (0.05, 0.40, 0.52, 1)
        _ShallowColor ("Shallow Water Color", Color) = (0.14, 0.68, 0.74, 1)
        _SunGlitterColor ("Sun Glitter Color", Color) = (1.0, 0.94, 0.74, 1)
        _FoamColor ("Foam Color", Color) = (0.95, 0.99, 1.0, 1)
        _FlowDir ("Flow Direction (uv/s)", Vector) = (0.0, -0.35, 0, 0)
        _FlowSpeed ("Flow Speed", Float) = 0.9
        _RippleScale ("Ripple Scale", Float) = 0.55
        _FoamAmount ("Foam Amount", Range(0, 1)) = 0.42
        _FoamSpeed ("Foam Speed", Float) = 1.8
        _WaterfallMode ("Waterfall Mode", Float) = 0
        _WaterfallScroll ("Waterfall Scroll", Vector) = (0, 2.4, 0, 0)
        _FlowTime ("Flow Time", Float) = 0
    }
    SubShader
    {
        Tags { "Queue"="Geometry" "RenderType"="Opaque" }
        Cull Off
        Pass
        {
            Name "FORWARD"
            Tags { "LightMode"="ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _Color;
            fixed4 _ShallowColor;
            fixed4 _SunGlitterColor;
            fixed4 _FoamColor;
            float4 _FlowDir;
            float _FlowSpeed;
            float _RippleScale;
            float _FoamAmount;
            float _FoamSpeed;
            float _WaterfallMode;
            float4 _WaterfallScroll;
            float _FlowTime;
            struct appdata
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                float4 uv : TEXCOORD0;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 worldNormal : TEXCOORD0;
                float2 uv : TEXCOORD1;
                float3 worldPos : TEXCOORD2;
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
                    p = p * 2.07 + float2(11.7, 3.3);
                    amp *= 0.5;
                }
                return v;
            }
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.worldNormal = UnityObjectToWorldNormal(v.normal);
                o.uv = v.uv.xy;
                o.worldPos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float t = _Time.y;
                float2 flow = _FlowDir.xy * _FlowSpeed * t;
                float2 wuv = i.uv * _RippleScale + flow;
                // Two crossing ripple layers give a crisp cartoon "rushing" surface
                float n1 = fbm(wuv * 3.8 + float2(0.0, t * 0.35));
                float n2 = fbm(wuv * 6.2 - float2(t * 0.22, 0.0));
                float n = n1 * 0.62 + n2 * 0.38;
                // Fake normal from noise gradient for the sun shimmer
                float2 eps = float2(0.015, 0.0);
                float nx = fbm(wuv * 3.8 + float2(eps.x, 0.0)) - n1;
                float nz = fbm(wuv * 3.8 + float2(0.0, eps.x)) - n1;
                float3 ripNorm = normalize(float3(-nx * 7.0, 1.0, -nz * 7.0));
                float3 lightDir = normalize(_WorldSpaceLightPos0.xyz);
                float3 viewDir = normalize(_WorldSpaceCameraPos - i.worldPos + 1e-5);
                float shallow = saturate(fbm(i.uv * 1.4 + float2(0.0, t * 0.12)) * 1.1 + 0.12);
                float3 waterCol = lerp(_Color.rgb, _ShallowColor.rgb, shallow * 0.75);
                // Toon stepped brightness bands
                float lit = saturate(0.72 + 0.34 * dot(ripNorm, lightDir));
                float band = floor(lit * 4.0 + 0.5) / 4.0;
                waterCol *= lerp(0.82, 1.14, band);
                // Sparkling sun shimmer streaks
                float3 halfVec = normalize(lightDir + viewDir);
                float spec = saturate(dot(ripNorm, halfVec));
                float glint = smoothstep(0.965, 0.992, spec) * 0.9;
                waterCol += _SunGlitterColor.rgb * glint;
                // Cartoon foam lines: ridge noise highlights + streaks along the flow
                float ridge = 1.0 - abs(n * 2.0 - 1.0);
                float foam = smoothstep(0.80, 0.94, ridge) * _FoamAmount;
                float streak = smoothstep(0.74, 0.9, fbm(float2(i.uv.x * 8.0 * _RippleScale, i.uv.y * 1.6 * _RippleScale - t * _FoamSpeed * 0.6))) * _FoamAmount * 0.4;
                float3 outCol = lerp(waterCol, _FoamColor.rgb, saturate(foam + streak));
                if (_WaterfallMode > 0.5)
                {
                    // Vertical streaks for roaring waterfall ribbons
                    float2 part = i.uv * float2(12.0, 2.2);
                    float2 sFlow = _WaterfallScroll.xy * t;
                    float w1 = fbm(float2(part.x, part.y - sFlow.y));
                    float w2 = fbm(float2(part.x * 2.1 + 3.0, part.y * 1.7 - sFlow.y * 1.4));
                    float fall = smoothstep(0.35, 0.80, w1 * 0.65 + w2 * 0.45);
                    float3 fallCol = lerp(_ShallowColor.rgb, _FoamColor.rgb, fall * 0.85);
                    fallCol *= lerp(0.85, 1.18, band);
                    outCol = fallCol;
                }
                // Soft world-space morning tint
                outCol *= float3(1.02, 1.0, 0.98);
                return fixed4(saturate(outCol), 1.0);
            }
            ENDCG
        }
    }
    Fallback "Diffuse"
}