// Cartel holográfico de servicio: cuadro redondeado del color de la categoría, icono blanco,
// borde brillante, líneas de escaneo animadas y parpadeo suave. Doble cara.
Shader "AWSQuest/Hologram"
{
    Properties
    {
        _MainTex ("Icono", 2D) = "white" {}
        _Color ("Cuadro", Color) = (1, 0.5, 0, 0.9)
        _Glow ("Brillo del borde", Color) = (1, 0.8, 0.4, 1)
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" "IgnoreProjector" = "True" }
        Pass
        {
            Blend SrcAlpha OneMinusSrcAlpha
            ZWrite Off
            Cull Off
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "UnityCG.cginc"
            sampler2D _MainTex;
            fixed4 _Color, _Glow;

            struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; float3 wpos : TEXCOORD1; };

            v2f vert(appdata_base v)
            {
                v2f o;
                o.pos = UnityObjectToClipPos(v.vertex);
                o.uv = v.texcoord.xy;
                o.wpos = mul(unity_ObjectToWorld, v.vertex).xyz;
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float2 d = abs(i.uv - 0.5) * 2.0;
                // Esquinas redondeadas
                float2 q = max(d - 0.72, 0.0);
                float corner = length(q);
                if (corner > 0.28) discard;
                // El icono ocupa el centro del cuadro
                float2 iuv = (i.uv - 0.5) * 1.35 + 0.5;
                float icon = 0;
                if (iuv.x > 0 && iuv.x < 1 && iuv.y > 0 && iuv.y < 1) icon = tex2D(_MainTex, iuv).a;
                float edge = max(max(d.x, d.y), corner / 0.28);
                float rim = smoothstep(0.86, 0.99, edge);
                float scan = 0.88 + 0.12 * sin(i.wpos.y * 9.0 - _Time.y * 5.0);
                float shimmer = 0.92 + 0.08 * sin(_Time.y * 2.7 + i.wpos.x);
                float sweep = smoothstep(0.08, 0.0, abs(frac(i.uv.y * 0.5 - _Time.y * 0.25) - 0.5) - 0.42);
                fixed3 c = lerp(_Color.rgb * (0.85 + 0.25 * (1 - i.uv.y)), fixed3(1, 1, 1), icon);
                c += _Glow.rgb * rim * 1.3 + sweep * 0.25;
                c *= scan * shimmer;
                return fixed4(c, max(_Color.a, icon));
            }
            ENDCG
        }
    }
    Fallback Off
}
