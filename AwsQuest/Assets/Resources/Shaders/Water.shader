// Agua estilizada: olas en el vértice, reflejo de Fresnel y destellos del sol.
Shader "AWSQuest/Water"
{
    Properties
    {
        _Shallow ("Agua clara", Color) = (0.35, 0.85, 0.9, 0.7)
        _Deep ("Agua profunda", Color) = (0.08, 0.32, 0.62, 0.9)
        _Sky ("Reflejo", Color) = (0.8, 0.92, 1, 1)
        _Wave ("Altura de ola", Float) = 0.25
    }
    SubShader
    {
        Tags { "Queue" = "Transparent" "RenderType" = "Transparent" }
        Blend SrcAlpha OneMinusSrcAlpha
        ZWrite Off

        Pass
        {
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fog
            #include "UnityCG.cginc"
            #include "Lighting.cginc"

            fixed4 _Shallow, _Deep, _Sky;
            float _Wave;

            struct v2f
            {
                float4 pos : SV_POSITION;
                float3 wp : TEXCOORD0;
                float3 wn : TEXCOORD1;
                UNITY_FOG_COORDS(2)
            };

            float H(float2 p)
            {
                float t = _Time.y;
                return sin(p.x * 0.35 + t * 1.3) * 0.5 + sin(p.y * 0.27 - t * 1.1) * 0.35 + sin((p.x + p.y) * 0.6 + t * 2.1) * 0.15;
            }

            v2f vert(appdata_base v)
            {
                v2f o;
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float h = H(wp.xz);
                float hx = H(wp.xz + float2(0.5, 0)) - h;
                float hz = H(wp.xz + float2(0, 0.5)) - h;
                wp.y += h * _Wave;
                o.wp = wp;
                o.wn = normalize(float3(-hx * _Wave * 2, 1, -hz * _Wave * 2));
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 frag(v2f i) : SV_Target
            {
                float3 n = normalize(i.wn);
                float3 v = normalize(_WorldSpaceCameraPos - i.wp);
                float fres = pow(1 - saturate(dot(n, v)), 3);
                fixed4 col = lerp(_Shallow, _Deep, saturate(dot(n, v)));
                col.rgb = lerp(col.rgb, _Sky.rgb, fres * 0.6);
                float3 l = normalize(_WorldSpaceLightPos0.xyz);
                float spec = pow(saturate(dot(reflect(-l, n), v)), 90);
                col.rgb += smoothstep(0.4, 0.6, spec) * _LightColor0.rgb * 0.8;
                float sparkle = step(0.985, frac(sin(dot(floor(i.wp.xz * 2), float2(12.9898, 78.233))) * 43758.5 + _Time.y * 0.5));
                col.rgb += sparkle * 0.25;
                col.a = saturate(col.a + fres * 0.3);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }
    }
    Fallback Off
}
