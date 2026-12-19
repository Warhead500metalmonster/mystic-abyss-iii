#ifndef MA_INCLUDED
#define MA_INCLUDED
// Oyunun ortak ışık ve sis hesapları. Bütün yüzeyler buradan geçer, böylece aynı havada durur.
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
#include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Lighting.hlsl"

float4 _MA_Ambient;   // C# tarafından ayarlanır
float4 _MA_Ground;    // yerden seken ışığın rengi
float4 _MA_Player;
float4 _MA_SnapRes;   // xy: titreme ızgarası (piksel)
float _MA_Clouds, _MA_LightQ; float4 _MA_SunDir, _MA_SunGlow;
float4 _MA_Water;     // x: su yüksekliği, y: kamera su altında mı, z: kostik gücü

float CloudShade(float2 p) { float t = _Time.y; float c = sin(p.x * 0.021 + t * 0.06 + sin(p.y * 0.013) * 2.1) + sin(p.y * 0.027 - t * 0.045 + sin(p.x * 0.017 + 1.7) * 1.8); return lerp(1, lerp(0.5, 1.06, smoothstep(-0.9, 0.5, c)), _MA_Clouds); }
half3 SunFog(float3 ws) { float k = saturate(dot(normalize(ws - _WorldSpaceCameraPos), _MA_SunDir.xyz)); return unity_FogColor.rgb + _MA_SunGlow.rgb * (pow(k, 24) + 0.3 * pow(k, 5)); }
half3 Tone(half3 c) { half m = max(c.r, max(c.g, c.b)); if (m > 0.6) c *= (0.6 + 0.4 * (1 - exp(-(m - 0.6) / 0.4))) / m; return c; }   // parlak yer beyaza patlamaz, rengini korur
float FogK(float w) { return saturate(exp2(-unity_FogParams.y * w)); }

// su altındaki zemine düşen kırık ışık ağı
float Caustic(float2 p)
{
    p *= 0.55; float t = _Time.y * 0.7; float2 a = p + float2(sin(p.y * 1.3 + t), cos(p.x * 1.1 - t)) * 0.45; float2 b = p * 1.37 + float2(cos(p.y * 1.7 - t * 1.2), sin(p.x * 1.5 + t * 0.9)) * 0.4;
    float v = abs(sin(a.x * 2.1) * sin(a.y * 2.3)) * abs(cos(b.x * 1.9) * sin(b.y * 2.2)); return saturate(1 - v * 7) * 1.1;
}

// piksel başına ışık: gök/yer ortamı + gölgeli güneş + küme ışıklar (meşaleler, büyü)
half3 MALight(float3 ws, half3 n, float4 cs, half wrap)
{
    half up = n.y * 0.5 + 0.5;
    half3 lit = lerp(_MA_Ambient.rgb * 0.5 + _MA_Ground.rgb, _MA_Ambient.rgb * 1.18, up);
    Light ml = GetMainLight(TransformWorldToShadowCoord(ws), ws, half4(1, 1, 1, 1));
    half nl = saturate(dot(n, ml.direction) * (1 - wrap) + wrap);
    half3 sunl = ml.color * CloudShade(ws.xz) * nl * ml.shadowAttenuation;
    if (_MA_Water.z > 0 && ws.y < _MA_Water.x) { float dp = _MA_Water.x - ws.y; sunl *= (1 + Caustic(ws.xz + ws.y * 0.3) * _MA_Water.z * saturate(dp * 2)) * exp(-dp * 0.06); }
    lit += sunl;
    InputData inputData = (InputData)0; inputData.positionWS = ws; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light l = GetAdditionalLight(lightIndex, ws, half4(1, 1, 1, 1));
        lit += l.color * min(l.distanceAttenuation, 0.5) * l.shadowAttenuation * saturate(dot(n, l.direction) * 0.72 + 0.28);
    LIGHT_LOOP_END
    return lit;
}

// ince yaprak: güneşe doğru bakarken ışık içinden geçer, gölgede de bütünüyle kararmaz
half3 LeafLight(half3 lit, float3 ws)
{
    Light ml = GetMainLight(); half3 v = normalize(ws - _WorldSpaceCameraPos); half thr = saturate(dot(v, ml.direction)); thr = thr * thr * 0.55;
    return lit * 1.08 + _MA_Ambient.rgb * 0.28 + ml.color * half3(0.95, 1.0, 0.5) * (0.06 + thr * 0.5);
}

// doku parlaklığından kabartma: taş aralıkları meşalede gölgelenir
half3 Bump(half3 n, float3 ws, float2 uv, half2 dh)
{
    float3 p1 = ddx(ws), p2 = ddy(ws); float2 u1 = ddx(uv), u2 = ddy(uv); float det = u1.x * u2.y - u1.y * u2.x; if (abs(det) < 1e-12) return n;
    float s = sign(det); float3 T = (p1 * u2.y - p2 * u1.y) * s, B = (p2 * u1.x - p1 * u2.x) * s; float lt = length(T), lb = length(B); if (lt < 1e-9 || lb < 1e-9) return n;
    return normalize(n - T / lt * dh.x - B / lb * dh.y);
}
half Lum(half3 c) { return dot(c, half3(0.3, 0.59, 0.11)); }

// hafif renk derinliği azaltma, algısal (gama) uzayda: koyu tonlar ezilmez
half3 Quant(half3 c) { c = sqrt(saturate(c)); c = floor(c * 63.0 + 0.5) / 63.0; return c * c; }

float3 _LightDirection; float3 _LightPosition;
float4 ShadowClip(float3 ws, float3 n)
{
    #if _CASTING_PUNCTUAL_LIGHT_SHADOW
    float3 ld = normalize(_LightPosition - ws);
    #else
    float3 ld = _LightDirection;
    #endif
    return ApplyShadowClamping(TransformWorldToHClip(ApplyShadowBias(ws, n, ld)));
}
#endif
