// Cel shading con contorno negro (técnica de casco invertido). Para personajes.
Shader "AWSQuest/ToonOutline"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _ShadeColor ("Color de sombra", Color) = (0.62, 0.64, 0.86, 1)
        _RimColor ("Color de borde", Color) = (1, 1, 1, 0.5)
        _Emission ("Emisión", Color) = (0, 0, 0, 0)
        _Wind ("Viento", Float) = 0
        _UseVC ("Usar color de vértice", Float) = 0
        _Flash ("Destello", Float) = 0
        _Outline ("Grosor del contorno", Float) = 0.03
        _OutlineColor ("Color del contorno", Color) = (0.08, 0.07, 0.12, 1)
    }
    SubShader
    {
        Tags { "RenderType" = "Opaque" "Queue" = "Geometry" }

        Pass
        {
            Tags { "LightMode" = "ForwardBase" }
            CGPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile_fwdbase
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "ToonCore.cginc"
            ENDCG
        }

        Pass
        {
            Name "OUTLINE"
            Tags { "LightMode" = "Always" }
            Cull Front
            CGPROGRAM
            #pragma vertex vertOutline
            #pragma fragment fragOutline
            #pragma multi_compile_fog
            #pragma multi_compile_instancing
            #include "UnityCG.cginc"

            float _Outline;
            fixed4 _OutlineColor;
            float _Flash;

            struct appdataO
            {
                float4 vertex : POSITION;
                float3 normal : NORMAL;
                UNITY_VERTEX_INPUT_INSTANCE_ID
            };

            struct v2fO
            {
                float4 pos : SV_POSITION;
                UNITY_FOG_COORDS(0)
            };

            v2fO vertOutline(appdataO v)
            {
                v2fO o;
                UNITY_SETUP_INSTANCE_ID(v);
                float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
                float3 wn = UnityObjectToWorldNormal(v.normal);
                float dist = distance(wp, _WorldSpaceCameraPos);
                wp += wn * _Outline * clamp(dist * 0.06, 0.6, 2.5);
                o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
                UNITY_TRANSFER_FOG(o, o.pos);
                return o;
            }

            fixed4 fragOutline(v2fO i) : SV_Target
            {
                fixed4 col = lerp(_OutlineColor, fixed4(1, 1, 1, 1), _Flash);
                UNITY_APPLY_FOG(i.fogCoord, col);
                return col;
            }
            ENDCG
        }

        Pass
        {
            Tags { "LightMode" = "ShadowCaster" }
            CGPROGRAM
            #pragma vertex vertShadow
            #pragma fragment fragShadow
            #pragma multi_compile_shadowcaster
            #pragma multi_compile_instancing
            #include "ToonCore.cginc"
            ENDCG
        }
    }
    Fallback Off
}
