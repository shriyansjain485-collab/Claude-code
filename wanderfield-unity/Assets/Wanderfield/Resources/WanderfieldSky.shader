// Sky for Wanderfield: gradient atmosphere, sun and moon discs, twinkling stars and drifting clouds.
// Plain unlit CG so it works as a skybox in both URP and the built-in render pipeline.
Shader "Wanderfield/Sky"
{
    Properties
    {
        _ZenithColor ("Zenith", Color) = (0.22, 0.45, 0.85, 1)
        _HorizonColor ("Horizon", Color) = (0.70, 0.82, 0.95, 1)
        _GroundColor ("Ground", Color) = (0.30, 0.32, 0.34, 1)
        _SunColor ("Sun", Color) = (1, 0.95, 0.85, 1)
        _SunDir ("Sun Direction", Vector) = (0, 1, 0, 0)
        _MoonDir ("Moon Direction", Vector) = (0, -1, 0, 0)
        _SunSize ("Sun Size (cosine)", Float) = 0.9995
        _StarAlpha ("Stars", Range(0, 1)) = 0
        _CloudCover ("Cloud Cover", Range(0, 1)) = 0.4
        _CloudColor ("Cloud Color", Color) = (1, 1, 1, 1)
        _CloudShade ("Cloud Shade", Color) = (0.6, 0.65, 0.72, 1)
        _Exposure ("Exposure", Float) = 1
    }
    SubShader
    {
        Tags { "Queue" = "Background" "RenderType" = "Background" "PreviewType" = "Skybox" }
        Cull Off
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"

            float4 _ZenithColor, _HorizonColor, _GroundColor, _SunColor, _SunDir, _MoonDir, _CloudColor, _CloudShade;
            float _SunSize, _StarAlpha, _CloudCover, _Exposure;

            struct appdata { float4 vertex : POSITION; };
            struct v2f { float4 pos : SV_POSITION; float3 dir : TEXCOORD0; };

            v2f vert (appdata v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash21 (float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float vnoise (float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3.0 - 2.0 * f);
                float a = hash21(i);
                float b = hash21(i + float2(1, 0));
                float c = hash21(i + float2(0, 1));
                float d = hash21(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm (float2 p)
            {
                float s = 0.0;
                float a = 0.5;
                for (int k = 0; k < 5; k++)
                {
                    s += a * vnoise(p);
                    p = p * 2.03 + 17.1;
                    a *= 0.5;
                }
                return s;
            }

            float3 stars (float3 d)
            {
                float3 ad = abs(d);
                float2 uv;
                float face;
                if (ad.x > ad.y && ad.x > ad.z) { uv = d.yz / ad.x; face = d.x > 0 ? 0.0 : 1.0; }
                else if (ad.y > ad.z)           { uv = d.xz / ad.y; face = d.y > 0 ? 2.0 : 3.0; }
                else                            { uv = d.xy / ad.z; face = d.z > 0 ? 4.0 : 5.0; }
                float2 g = uv * 90.0 + face * 37.0;
                float2 cell = floor(g);
                float2 f = frac(g) - 0.5;
                float h = hash21(cell);
                if (h < 0.93) return float3(0, 0, 0);
                float2 off = (float2(hash21(cell + 3.1), hash21(cell + 7.7)) - 0.5) * 0.7;
                float dist = length(f - off);
                float twinkle = 0.75 + 0.25 * sin(_Time.y * (2.0 + h * 5.0) + h * 40.0);
                float b = smoothstep(0.08, 0.0, dist) * ((h - 0.93) / 0.07) * twinkle;
                float3 tint = lerp(float3(0.75, 0.85, 1.0), float3(1.0, 0.9, 0.75), hash21(cell + 1.3));
                return tint * b * 2.2;
            }

            float4 frag (v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float3 sun = normalize(_SunDir.xyz);
                float3 moon = normalize(_MoonDir.xyz);
                float y = d.y;

                float t = pow(saturate(y) + 1e-4, 0.45);
                float3 col = lerp(_HorizonColor.rgb, _ZenithColor.rgb, saturate(t));

                float sd = saturate(dot(d, sun));
                col += _SunColor.rgb * (pow(sd, 8.0) * 0.35 + pow(sd, 64.0) * 0.6) * saturate(sun.y + 0.25);

                col = lerp(col, _GroundColor.rgb, smoothstep(0.0, -0.08, y));

                col += stars(d) * _StarAlpha * saturate(y * 4.0);

                float sunDisk = smoothstep(_SunSize, _SunSize + 0.0004, sd);
                col += _SunColor.rgb * sunDisk * 18.0 * saturate(y * 10.0 + 0.3);

                float md = dot(d, moon);
                float moonDisk = smoothstep(0.9993, 0.9996, md);
                col += float3(0.85, 0.88, 0.95) * moonDisk * 1.6 * saturate(moon.y * 10.0);
                col += float3(0.40, 0.45, 0.60) * pow(saturate(md), 200.0) * 0.25 * saturate(moon.y * 5.0);

                if (y > 0.0)
                {
                    float2 cuv = d.xz / (y + 0.12) * 1.3 + _Time.y * float2(0.006, 0.003);
                    float n = fbm(cuv * 1.2);
                    float cover = smoothstep(1.0 - _CloudCover, 1.0 - _CloudCover + 0.35, n);
                    float shade = fbm(cuv * 1.2 + sun.xz * 0.06);
                    float3 cc = lerp(_CloudColor.rgb, _CloudShade.rgb, saturate((shade - n) * 3.0 + 0.4));
                    cc += _SunColor.rgb * pow(sd, 6.0) * 0.5 * saturate(sun.y + 0.2);
                    col = lerp(col, cc, cover * saturate(y * 6.0) * 0.95);
                }

                return float4(col * _Exposure, 1.0);
            }
            ENDCG
        }
    }
    Fallback Off
}
