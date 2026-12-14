// Cielo estilizado: degradado, sol y nubes procedurales animadas.
Shader "AWSQuest/Sky"
{
    Properties
    {
        _Top ("Cénit", Color) = (0.22, 0.48, 0.92, 1)
        _Horizon ("Horizonte", Color) = (0.78, 0.9, 1, 1)
        _Bottom ("Suelo", Color) = (0.55, 0.62, 0.72, 1)
        _SunColor ("Sol", Color) = (1, 0.92, 0.75, 1)
        _CloudColor ("Nubes", Color) = (1, 1, 1, 1)
        _CloudShade ("Sombra de nubes", Color) = (0.72, 0.78, 0.92, 1)
        _CloudAmount ("Cantidad de nubes", Range(0, 1)) = 0.5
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

            fixed4 _Top, _Horizon, _Bottom, _SunColor, _CloudColor, _CloudShade;
            float _CloudAmount;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 dir : TEXCOORD0;
            };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.dir = v.vertex.xyz;
                return o;
            }

            float hash(float2 p)
            {
                p = frac(p * float2(123.34, 456.21));
                p += dot(p, p + 45.32);
                return frac(p.x * p.y);
            }

            float noise(float2 p)
            {
                float2 i = floor(p);
                float2 f = frac(p);
                f = f * f * (3 - 2 * f);
                float a = hash(i), b = hash(i + float2(1, 0)), c = hash(i + float2(0, 1)), d = hash(i + float2(1, 1));
                return lerp(lerp(a, b, f.x), lerp(c, d, f.x), f.y);
            }

            float fbm(float2 p)
            {
                float v = 0, a = 0.5;
                for (int k = 0; k < 4; k++)
                {
                    v += a * noise(p);
                    p *= 2.03;
                    a *= 0.5;
                }
                return v;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 d = normalize(i.dir);
                float y = d.y;
                fixed3 col = y > 0
                    ? lerp(_Horizon.rgb, _Top.rgb, pow(saturate(y), 0.55))
                    : lerp(_Horizon.rgb, _Bottom.rgb, saturate(-y * 4));

                float3 sd = normalize(_WorldSpaceLightPos0.xyz);
                float s = saturate(dot(d, sd));
                col += _SunColor.rgb * (smoothstep(0.9975, 0.999, s) * 1.5 + pow(s, 48) * 0.35 + pow(s, 6) * 0.08);

                if (y > 0)
                {
                    float2 uv = d.xz / (y + 0.18);
                    float t = _Time.x;
                    float n = fbm(uv * 0.55 + float2(t * 0.6, t * 0.25));
                    float detail = fbm(uv * 1.3 - float2(t * 0.4, 0));
                    float cover = smoothstep(1 - _CloudAmount * 0.9, 1.05 - _CloudAmount * 0.6, n);
                    fixed3 cloud = lerp(_CloudShade.rgb, _CloudColor.rgb, smoothstep(0.35, 0.75, detail));
                    col = lerp(col, cloud, cover * saturate(y * 5) * 0.92);
                }
                return fixed4(col, 1);
            }
            ENDCG
        }
    }
    Fallback Off
}
