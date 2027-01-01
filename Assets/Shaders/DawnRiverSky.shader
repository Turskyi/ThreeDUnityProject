Shader "PlayTime3D/DawnRiverSky"
{
    Properties
    {
        _ZenithColor ("Zenith Color", Color) = (0.16, 0.46, 0.86, 1)
        _MidSkyColor ("Mid Sky Color", Color) = (0.40, 0.68, 0.95, 1)
        _HorizonColor ("Horizon Color", Color) = (0.99, 0.83, 0.62, 1)
        _NadirColor ("Nadir Color", Color) = (0.30, 0.56, 0.70, 1)
        _CloudColor ("Cloud Color", Color) = (1.0, 0.93, 0.84, 1)
        _CloudShadeColor ("Cloud Shade Color", Color) = (0.80, 0.78, 0.90, 1)
        _SunColor ("Sun Glow Color", Color) = (1.0, 0.86, 0.58, 1)
        _SunDirection ("Sun Direction", Vector) = (-0.42, 0.30, 0.86, 0)
        _CloudSpeed ("Cloud Speed", Float) = 0.016
        _CloudAmount ("Cloud Amount", Range(0, 1)) = 0.50
        _MistAmount ("Morning Mist", Range(0, 1)) = 0.55
    }
    SubShader
    {
        Tags { "Queue"="Background" "RenderType"="Background" "PreviewType"="Skybox" }
        Cull Off
        ZWrite Off
        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            fixed4 _ZenithColor;
            fixed4 _MidSkyColor;
            fixed4 _HorizonColor;
            fixed4 _NadirColor;
            fixed4 _CloudColor;
            fixed4 _CloudShadeColor;
            fixed4 _SunColor;
            float4 _SunDirection;
            float _CloudSpeed;
            float _CloudAmount;
            float _MistAmount;
            struct appdata
            {
                float4 vertex : POSITION;
            };
            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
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
                for (int k = 0; k < 4; k++)
                {
                    v += noise(p) * amp;
                    p = p * 2.03 + float2(17.3, 9.1);
                    amp *= 0.5;
                }
                return v;
            }
            v2f vert(appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = normalize(v.vertex.xyz);
                return o;
            }
            fixed4 frag(v2f i) : SV_Target
            {
                float3 dir = normalize(i.dir);
                float h = dir.y;
                float3 skyCol;
                if (h >= 0.0)
                {
                    float t1 = saturate(pow(h, 0.52));
                    float t2 = saturate(pow(h, 1.65));
                    skyCol = lerp(_HorizonColor.rgb, _MidSkyColor.rgb, t1);
                    skyCol = lerp(skyCol, _ZenithColor.rgb, t2);
                }
                else
                {
                    skyCol = lerp(_HorizonColor.rgb, _NadirColor.rgb, saturate(pow(-h, 0.6)));
                }
                float3 sunDir = normalize(_SunDirection.xyz);
                float sunDot = saturate(dot(dir, sunDir));
                // Low morning sun, broad warm halo
                float halo = pow(sunDot, 12.0) * 0.42 + pow(sunDot, 180.0) * 0.85 + pow(sunDot, 900.0) * 1.4;
                skyCol += _SunColor.rgb * halo;
                // Stylized cotton clouds, warm undersides lit by the dawn sun
                if (h > 0.015)
                {
                    float2 cloudUV = float2(atan2(dir.x, dir.z) * 2.6, h * 6.6);
                    cloudUV.x += _Time.y * _CloudSpeed;
                    float c = fbm(cloudUV * 2.1);
                    float detail = fbm(cloudUV * 5.2 + 3.4);
                    float density = smoothstep(0.50 - _CloudAmount * 0.26, 0.80, c * 0.70 + detail * 0.40);
                    float horizonFade = smoothstep(0.015, 0.15, h) * smoothstep(0.96, 0.52, h);
                    float cloudMask = density * horizonFade * _CloudAmount;
                    float lit = smoothstep(0.32, 0.84, detail);
                    float3 cloudCol = lerp(_CloudShadeColor.rgb, _CloudColor.rgb, lit);
                    cloudCol += _SunColor.rgb * pow(sunDot, 5.0) * 0.28;
                    skyCol = lerp(skyCol, cloudCol, saturate(cloudMask * 0.92));
                }
                // Low morning mist belt hugging the horizon
                float mistBand = saturate(1.0 - abs(h) * 7.5);
                float mistNoise = fbm(float2(atan2(dir.x, dir.z) * 3.4 + _Time.y * 0.02, h * 4.0));
                float mist = mistBand * mistNoise * _MistAmount;
                skyCol = lerp(skyCol, _HorizonColor.rgb * 1.06, saturate(mist * 0.55));
                return fixed4(saturate(skyCol), 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}