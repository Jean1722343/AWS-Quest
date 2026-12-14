// Iluminación estilo anime (cel shading) compartida por los shaders de AWS Quest.
#ifndef AWSQUEST_TOON_CORE
#define AWSQUEST_TOON_CORE

#include "UnityCG.cginc"
#include "Lighting.cginc"
#include "AutoLight.cginc"

sampler2D _MainTex;
fixed4 _Color;
fixed4 _ShadeColor;
fixed4 _RimColor;
fixed4 _Emission;
float _Wind;
float _UseVC;
float _Flash;
float _Fade;   // 0 opaco; hacia 1, el objeto se disuelve con un tramado (cuando tapa a Cody)

struct appdata
{
    float4 vertex : POSITION;
    float3 normal : NORMAL;
    fixed4 color : COLOR;
    float2 uv : TEXCOORD0;
    UNITY_VERTEX_INPUT_INSTANCE_ID
};

#ifndef UNITY_PASS_SHADOWCASTER
struct v2f
{
    float4 pos : SV_POSITION;
    float3 wn : TEXCOORD0;
    float3 wp : TEXCOORD1;
    fixed4 col : COLOR;
    SHADOW_COORDS(2)
    UNITY_FOG_COORDS(3)
    float2 uv : TEXCOORD4;
};

// Balanceo con el viento: se mueve más cuanto más alto está el vértice respecto al origen del objeto.
float3 WindOffset(float3 wp)
{
    float3 origin = mul(unity_ObjectToWorld, float4(0, 0, 0, 1)).xyz;
    float h = max(wp.y - origin.y, 0);
    float t = _Time.y;
    float s = sin(t * 1.6 + origin.x * 0.21 + origin.z * 0.17) + 0.4 * sin(t * 3.1 + origin.z * 0.4);
    return float3(s, 0, s * 0.6) * h * h * 0.012 * _Wind;
}

v2f vert(appdata v)
{
    v2f o;
    UNITY_SETUP_INSTANCE_ID(v);
    float3 wp = mul(unity_ObjectToWorld, v.vertex).xyz;
    wp += WindOffset(wp);
    o.wp = wp;
    o.pos = mul(UNITY_MATRIX_VP, float4(wp, 1));
    o.wn = UnityObjectToWorldNormal(v.normal);
    o.col = v.color;
    o.uv = v.uv;
    TRANSFER_SHADOW(o);
    UNITY_TRANSFER_FOG(o, o.pos);
    return o;
}

fixed4 frag(v2f i) : SV_Target
{
    // Transparencia por tramado: descarta píxeles según un patrón, sin problemas de orden ni de rendimiento
    if (_Fade > 0.001)
    {
        float noise = frac(52.9829189 * frac(dot(floor(i.pos.xy), float2(0.06711056, 0.00583715))));
        clip(noise - _Fade);
    }
    float3 n = normalize(i.wn);
    float3 l = normalize(_WorldSpaceLightPos0.xyz);
    float3 vdir = normalize(_WorldSpaceCameraPos - i.wp);
    fixed atten = SHADOW_ATTENUATION(i);

    float ndl = dot(n, l);
    float lit = smoothstep(0.0, 0.06, ndl) * smoothstep(0.25, 0.55, atten);

    fixed3 albedo = _Color.rgb * lerp(fixed3(1, 1, 1), i.col.rgb, _UseVC) * tex2D(_MainTex, i.uv).rgb;
    fixed3 c = lerp(albedo * _ShadeColor.rgb, albedo * _LightColor0.rgb, lit);
    c += albedo * ShadeSH9(float4(n, 1)) * 0.38;

    // Borde iluminado (rim) y brillo especular en bandas, típicos del estilo anime.
    float rim = pow(1 - saturate(dot(n, vdir)), 3);
    c += _RimColor.rgb * _RimColor.a * smoothstep(0.45, 0.5, rim) * (0.35 + 0.65 * lit);
    float3 h = normalize(l + vdir);
    c += smoothstep(0.965, 0.985, dot(n, h)) * lit * 0.22 * _LightColor0.rgb;

    c += _Emission.rgb;
    c = lerp(c, fixed3(1, 1, 1), _Flash);

    fixed4 col = fixed4(c, 1);
    UNITY_APPLY_FOG(i.fogCoord, col);
    return col;
}

#endif

// Sombras proyectadas.
struct v2s { V2F_SHADOW_CASTER; };

v2s vertShadow(appdata_base v)
{
    v2s o;
    UNITY_SETUP_INSTANCE_ID(v);
    TRANSFER_SHADOW_CASTER_NORMALOFFSET(o)
    return o;
}

float4 fragShadow(v2s i) : SV_Target
{
    SHADOW_CASTER_FRAGMENT(i)
}

#endif
