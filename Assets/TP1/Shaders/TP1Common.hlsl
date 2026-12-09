// Iluminación compartida por los shaders propios del TP1 (URP 17, Forward+).
// Sol con sombras suaves, luces adicionales por el cluster loop, SSAO,
// luz envolvente (wrap), translucidez a contraluz y un brillo especular simple.
#ifndef TP1_COMMON_INCLUDED
#define TP1_COMMON_INCLUDED

#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float tp1Hash(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }

float tp1Noise(float2 p)
{
    float2 i = floor(p), f = frac(p);
    f = f * f * (3 - 2 * f);
    return lerp(lerp(tp1Hash(i), tp1Hash(i + float2(1, 0)), f.x),
                lerp(tp1Hash(i + float2(0, 1)), tp1Hash(i + 1), f.x), f.y);
}

// Normal de un relieve procedural: inclina la normal según la pendiente del ruido.
float3 tp1BumpNormal(float3 normalWS, float2 xz, float scale, float strength)
{
    const float e = 0.08;
    float h  = tp1Noise(xz * scale);
    float hx = tp1Noise((xz + float2(e, 0)) * scale);
    float hz = tp1Noise((xz + float2(0, e)) * scale);
    float3 g = float3(hx - h, 0, hz - h) / e;
    return normalize(normalWS - g * strength);
}

struct TP1Surface
{
    float3 positionWS;
    float3 normalWS;
    half3  albedo;
    half   ambient;       // cuánto aporta la luz del cielo (SH)
    half   shadowFloor;   // luz que queda dentro de la sombra del sol
    half   wrap;          // 0 = Lambert, >0 la luz envuelve la forma
    half   translucency;  // brillo a contraluz (pasto, hojas)
    half   specular;      // intensidad del brillo
    half   smoothness;    // 0..1, tamaño del brillo
};

TP1Surface TP1DefaultSurface(float3 positionWS, float3 normalWS, half3 albedo)
{
    TP1Surface s;
    s.positionWS = positionWS; s.normalWS = normalWS; s.albedo = albedo;
    s.ambient = 0.9h; s.shadowFloor = 0.0h; s.wrap = 0.0h;
    s.translucency = 0.0h; s.specular = 0.0h; s.smoothness = 0.3h;
    return s;
}

half3 TP1Direct(TP1Surface s, Light l, float3 n, float3 v, half atten)
{
    half ndl = dot(n, l.direction);
    half diffuse = saturate((ndl + s.wrap) / (1.0h + s.wrap));
    half back = pow(saturate(dot(v, -l.direction)), 4.0h) * s.translucency;
    float3 h = SafeNormalize(l.direction + v);
    half spec = pow(saturate(dot(n, h)), exp2(10.0h * s.smoothness + 1.0h)) * s.specular * saturate(ndl * 4.0h);
    return (s.albedo * (diffuse + back) + spec) * l.color * atten;
}

half3 TP1Shade(TP1Surface s, float4 positionCS)
{
    float2 screenUV = GetNormalizedScreenSpaceUV(positionCS);
    half indirectAO = 1.0h, directAO = 1.0h;
#if defined(_SCREEN_SPACE_OCCLUSION)
    AmbientOcclusionFactor aoFactor = GetScreenSpaceAmbientOcclusion(screenUV);
    indirectAO = aoFactor.indirectAmbientOcclusion;
    directAO = aoFactor.directAmbientOcclusion;
#endif
    float3 n = normalize(s.normalWS);
    float3 v = GetWorldSpaceNormalizeViewDir(s.positionWS);

    half3 color = SampleSH(n) * s.ambient * indirectAO * s.albedo;

    Light mainLight = GetMainLight(TransformWorldToShadowCoord(s.positionWS));
    color += TP1Direct(s, mainLight, n, v, lerp(s.shadowFloor, 1.0h, mainLight.shadowAttenuation) * directAO);

#if defined(_ADDITIONAL_LIGHTS)
    InputData inputData = (InputData)0;
    inputData.positionWS = s.positionWS;
    inputData.normalWS = n;
    inputData.viewDirectionWS = v;
    inputData.normalizedScreenSpaceUV = screenUV;
    uint lightCount = GetAdditionalLightsCount();
  #if USE_CLUSTER_LIGHT_LOOP
    [loop] for (uint d = 0; d < min(URP_FP_DIRECTIONAL_LIGHTS_COUNT, MAX_VISIBLE_LIGHTS); d++)
    {
        Light dl = GetAdditionalLight(d, s.positionWS, half4(1, 1, 1, 1));
        color += TP1Direct(s, dl, n, v, dl.distanceAttenuation * dl.shadowAttenuation);
    }
  #endif
    LIGHT_LOOP_BEGIN(lightCount)
        Light al = GetAdditionalLight(lightIndex, s.positionWS, half4(1, 1, 1, 1));
        color += TP1Direct(s, al, n, v, al.distanceAttenuation * al.shadowAttenuation);
    LIGHT_LOOP_END
#endif
    return color;
}

// ---------- Passes de sombra y profundidad ----------
// Cada shader puede definir TP1_DISPLACE(positionWS, uv) antes de incluir este archivo
// para que la sombra y la profundidad sigan su animación de vértices.
#ifndef TP1_DISPLACE
#define TP1_DISPLACE(w, uv) (w)
#endif

struct TP1DepthAttributes { float4 positionOS : POSITION; float3 normalOS : NORMAL; float2 uv : TEXCOORD0; };
struct TP1DepthVaryings   { float4 positionCS : SV_POSITION; float3 normalWS : TEXCOORD0; };

float3 _LightDirection;
float3 _LightPosition;

TP1DepthVaryings TP1ShadowVert(TP1DepthAttributes a)
{
    TP1DepthVaryings o;
    float3 w = TP1_DISPLACE(TransformObjectToWorld(a.positionOS.xyz), a.uv);
    float3 n = TransformObjectToWorldNormal(a.normalOS);
#if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 lightDir = normalize(_LightPosition - w);
#else
    float3 lightDir = _LightDirection;
#endif
    o.positionCS = ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(w, n, lightDir)));
    o.normalWS = n;
    return o;
}

TP1DepthVaryings TP1DepthVert(TP1DepthAttributes a)
{
    TP1DepthVaryings o;
    float3 w = TP1_DISPLACE(TransformObjectToWorld(a.positionOS.xyz), a.uv);
    o.positionCS = TransformWorldToHClip(w);
    o.normalWS = TransformObjectToWorldNormal(a.normalOS);
    return o;
}

half4 TP1ShadowFrag(TP1DepthVaryings i) : SV_Target { return 0; }
half4 TP1DepthFrag(TP1DepthVaryings i) : SV_Target { return i.positionCS.z; }

half4 TP1DepthNormalsFrag(TP1DepthVaryings i) : SV_Target
{
#if defined(_GBUFFER_NORMALS_OCT)
    float3 n = normalize(i.normalWS);
    float2 oct = saturate(PackNormalOctQuadEncode(n) * 0.5 + 0.5);
    return half4(PackFloat2To888(oct), 0);
#else
    return half4(NormalizeNormalPerPixel(i.normalWS), 0);
#endif
}

#endif
