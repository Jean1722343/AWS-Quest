Shader "AWSQuest/Toon"
{
    Properties
    {
        _MainTex ("Textura", 2D) = "white" {}
        _Color ("Color", Color) = (1, 1, 1, 1)
        _ShadeColor ("Color de sombra", Color) = (0.62, 0.64, 0.86, 1)
        _RimColor ("Color de borde", Color) = (1, 1, 1, 0.35)
        _Emission ("Emisión", Color) = (0, 0, 0, 0)
        _Wind ("Viento", Float) = 0
        _UseVC ("Usar color de vértice", Float) = 0
        _Flash ("Destello", Float) = 0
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
