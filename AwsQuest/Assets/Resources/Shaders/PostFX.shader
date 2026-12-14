// Posprocesado ligero para móvil: bloom, gradación de color, saturación y viñeta.
Shader "Hidden/AWSQuest/PostFX"
{
    Properties
    {
        _MainTex ("Imagen", 2D) = "white" {}
        _Bloom ("Bloom", 2D) = "black" {}
    }
    CGINCLUDE
    #include "UnityCG.cginc"
    sampler2D _MainTex;
    float4 _MainTex_TexelSize;
    sampler2D _Bloom;
    float _Threshold, _Intensity, _Saturation, _Contrast, _Vignette;
    fixed4 _Tint;
    float2 _Dir;

    struct v2f { float4 pos : SV_POSITION; float2 uv : TEXCOORD0; };
    v2f vert(appdata_img v) { v2f o; o.pos = UnityObjectToClipPos(v.vertex); o.uv = v.texcoord; return o; }

    // 0: zonas brillantes
    fixed4 fragBright(v2f i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb;
        float l = max(c.r, max(c.g, c.b));
        float k = saturate((l - _Threshold) / max(0.0001, 1 - _Threshold));
        return fixed4(c * k * k, 1);
    }

    // 1: desenfoque separable de 9 muestras
    fixed4 fragBlur(v2f i) : SV_Target
    {
        float2 d = _Dir * _MainTex_TexelSize.xy;
        float3 c = tex2D(_MainTex, i.uv).rgb * 0.227;
        c += (tex2D(_MainTex, i.uv + d * 1.38).rgb + tex2D(_MainTex, i.uv - d * 1.38).rgb) * 0.316;
        c += (tex2D(_MainTex, i.uv + d * 3.23).rgb + tex2D(_MainTex, i.uv - d * 3.23).rgb) * 0.07;
        return fixed4(c, 1);
    }

    // 2: composición final
    fixed4 fragComposite(v2f i) : SV_Target
    {
        float3 c = tex2D(_MainTex, i.uv).rgb + tex2D(_Bloom, i.uv).rgb * _Intensity;
        float luma = dot(c, float3(0.299, 0.587, 0.114));
        c = lerp(luma.xxx, c, _Saturation);
        c = (c - 0.5) * _Contrast + 0.5;
        c *= _Tint.rgb;
        float2 q = i.uv - 0.5;
        c *= 1 - dot(q, q) * _Vignette;
        return fixed4(saturate(c), 1);
    }
    ENDCG

    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        Pass { CGPROGRAM
               #pragma vertex vert
               #pragma fragment fragBright
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert
               #pragma fragment fragBlur
               ENDCG }
        Pass { CGPROGRAM
               #pragma vertex vert
               #pragma fragment fragComposite
               ENDCG }
    }
    Fallback Off
}
