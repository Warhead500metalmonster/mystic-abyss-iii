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
float4 _MA_Fx;        // x: ACES miktarı, y: PBR yansıma, z: yer kabartması, w: rüzgâr
float4 _MA_Water;     // x: su yüksekliği, y: kamera su altında mı, z: kostik gücü

TEXTURE3D(_MA_Noise3); SAMPLER(sampler_MA_Noise3); float _MA_CSh; float4 _MA_CloudCol;
// gökteki hacimsel bulutun p noktasındaki kalınlığı (VClouds.shader ile aynı alan): yere gölgesi, göle yansıması düşer
float CloudAt(float2 p)
{
    float2 q = p + float2(1, 0.45) * _Time.y * 9; float w = SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, float3(q.x, 77, q.y) / 9200, 0).r, b = SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, float3(q.x, 700, q.y) / 2300, 0).r; return b - lerp(0.62, 0.34, saturate(0.5 + (w - 0.5) * 1.1));
}
float CloudShade(float2 p)
{
    if (_MA_CSh > 0.5) return lerp(1, lerp(1.06, 0.5, smoothstep(-0.03, 0.15, CloudAt(p + _MA_SunDir.xz / max(0.25, _MA_SunDir.y) * 700))), _MA_Clouds);
    float t = _Time.y; float c = sin(p.x * 0.021 + t * 0.06 + sin(p.y * 0.013) * 2.1) + sin(p.y * 0.027 - t * 0.045 + sin(p.x * 0.017 + 1.7) * 1.8); return lerp(1, lerp(0.5, 1.06, smoothstep(-0.9, 0.5, c)), _MA_Clouds);
}
half3 SunFog(float3 ws) { float k = saturate(dot(normalize(ws - _WorldSpaceCameraPos), _MA_SunDir.xyz)); return unity_FogColor.rgb + _MA_SunGlow.rgb * (pow(k, 24) + 0.3 * pow(k, 5)); }
// ACES film eğrisi (Narkowicz). Karanlıkta eski renge yaslanır: gece ezilip siyaha gömülmez
half3 Aces(half3 c) { half3 x = c * 0.82; x = saturate(x * (2.51 * x + 0.03) / (x * (2.43 * x + 0.59) + 0.14)); half l = max(c.r, max(c.g, c.b)); return lerp(c * 0.97, x, smoothstep(0.02, 0.22, l)); }
half3 ToneOld(half3 c) { half m = max(c.r, max(c.g, c.b)); if (m > 0.6) c *= (0.6 + 0.4 * (1 - exp(-(m - 0.6) / 0.4))) / m; return c; }   // parlak yer beyaza patlamaz, rengini korur
half3 Tone(half3 c) { half3 a = ToneOld(c); return _MA_Fx.x > 0.01 ? lerp(a, Aces(c), _MA_Fx.x) : a; }
float FogK(float w) { return saturate(exp2(-unity_FogParams.y * w)); }

// su altındaki zemine düşen kırık ışık ağı
float Caustic(float2 p)
{
    p *= 0.55; float t = _Time.y * 0.7; float2 a = p + float2(sin(p.y * 1.3 + t), cos(p.x * 1.1 - t)) * 0.45; float2 b = p * 1.37 + float2(cos(p.y * 1.7 - t * 1.2), sin(p.x * 1.5 + t * 0.9)) * 0.4;
    float v = abs(sin(a.x * 2.1) * sin(a.y * 2.3)) * abs(cos(b.x * 1.9) * sin(b.y * 2.2)); return saturate(1 - v * 7) * 1.1;
}

// rüzgâr: arazide ilerleyen esinti dalgaları (0-1); bütün bitkiler aynı esintiyle yatar
static const float2 WINDD = float2(0.83, 0.557);
float Gust(float2 p) { float t = _Time.y; float a = sin(dot(p, float2(0.071, 0.047)) - t * 1.15 + sin(p.y * 0.031) * 1.6), b = sin(dot(p, float2(-0.027, 0.112)) - t * 0.61 + 1.7); return saturate(0.42 + 0.36 * a + 0.24 * b); }

// Gerstner dalgaları: tepeler sivrilir, su parçacığı daire çizer. Aynı sayılar Buoy.cs'te (yüzen cisimler için)
static const float4 GW[5] = { float4(0.8, 0.6, 9.0, 0.105), float4(-0.35, 0.937, 5.3, 0.062), float4(0.97, -0.243, 3.1, 0.034), float4(0.3, -0.954, 1.9, 0.018), float4(-0.78, -0.626, 13.5, 0.07) };   // yön xz, dalga boyu, yükseklik
float3 Gerstner(float2 p, float k, out float2 slope)
{
    float3 o = 0; slope = 0; for (int i = 0; i < 5; i++) { float w = 6.2831853 / GW[i].z, a = GW[i].w * k, f = w * dot(GW[i].xy, p) - sqrt(9.81 * w) * _Time.y, s = sin(f), c = cos(f); o += float3(GW[i].x * a * 1.25 * c, a * s, GW[i].y * a * 1.25 * c); slope += GW[i].xy * (w * a * c); } return o;
}

// PBR yansıma: GGX dağılımı, Smith gölgelenmesi, Schlick Fresnel
half3 GGX(half3 n, half3 v, half3 l, half a, half3 f0)
{
    float3 h = normalize(v + l); float nl = saturate(dot(n, l)), nv = max(0.05, dot(n, v)), nh = saturate(dot(n, h)), vh = saturate(dot(v, h)), a2 = a * a, d = nh * nh * (a2 - 1) + 1, k = a * 0.5;
    return (a2 / (3.14159 * d * d + 1e-5)) / (4 * (nl * (1 - k) + k) * (nv * (1 - k) + k)) * (f0 + (1 - f0) * pow(1 - vh, 5)) * nl;
}

// piksel başına ışık: gök/yer ortamı + gölgeli güneş + küme ışıklar (meşaleler, büyü)
// rough < 0: yansıma hesaplanmaz. sp: yüzey renginden bağımsız eklenecek yansıma
half3 MALightS(float3 ws, half3 n, float4 cs, half wrap, half rough, half3 f0, out half3 sp)
{
    sp = 0; half3 v = normalize(_WorldSpaceCameraPos - ws); bool pbr = rough >= 0 && _MA_Fx.y > 0.01; half ra = max(0.045, rough * rough);
    half up = n.y * 0.5 + 0.5;
    half3 lit = lerp(_MA_Ambient.rgb * 0.5 + _MA_Ground.rgb, _MA_Ambient.rgb * 1.18, up);
    Light ml = GetMainLight(TransformWorldToShadowCoord(ws), ws, half4(1, 1, 1, 1));
    half nl = saturate(dot(n, ml.direction) * (1 - wrap) + wrap);
    half3 sunl = ml.color * CloudShade(ws.xz) * nl * ml.shadowAttenuation;
    if (_MA_Water.z > 0 && ws.y < _MA_Water.x) { float dp = _MA_Water.x - ws.y; sunl *= (1 + Caustic(ws.xz + ws.y * 0.3) * _MA_Water.z * saturate(dp * 2)) * exp(-dp * 0.06); }
    lit += sunl; if (pbr) sp += GGX(n, v, ml.direction, ra, f0) * ml.color * CloudShade(ws.xz) * ml.shadowAttenuation;
    InputData inputData = (InputData)0; inputData.positionWS = ws; inputData.normalizedScreenSpaceUV = GetNormalizedScreenSpaceUV(cs);
    uint pixelLightCount = GetAdditionalLightsCount();
    LIGHT_LOOP_BEGIN(pixelLightCount)
        Light l = GetAdditionalLight(lightIndex, ws, half4(1, 1, 1, 1));
        lit += l.color * min(l.distanceAttenuation, 0.5) * l.shadowAttenuation * saturate(dot(n, l.direction) * (pbr ? 0.88 : 0.72) + (pbr ? 0.12 : 0.28)) * (pbr ? 1.12 : 1);
        if (pbr) sp += GGX(n, v, l.direction, ra, f0) * l.color * min(l.distanceAttenuation, 0.5) * l.shadowAttenuation;
    LIGHT_LOOP_END
    if (pbr)
    {
        // çevre yansıması: gök ve yer rengi, pürüzlülüğe göre (Karis yaklaşımı)
        half nv = saturate(dot(n, v)); half3 r = reflect(-v, n); half4 q = rough * half4(-1, -0.0275, -0.572, 0.022) + half4(1, 0.0425, 1.04, -0.04); half a004 = min(q.x * q.x, exp2(-9.28 * nv)) * q.x + q.y; half2 ab = half2(-1.04, 1.04) * a004 + q.zw;
        half3 env = lerp(_MA_Ambient.rgb * 0.12 + _MA_Ground.rgb * 0.6, _MA_Ambient.rgb * 1.7 + _MA_SunGlow.rgb * 0.5, smoothstep(-0.25 - rough * 0.3, 0.35 + rough * 0.4, r.y)); env *= 1 + saturate(dot(r, _MA_SunDir.xyz)) * 0.8; sp += env * (f0 * ab.x + ab.y); sp = min(sp, 1.6) * _MA_Fx.y;
    }
    return lit;
}
half3 MALight(float3 ws, half3 n, float4 cs, half wrap) { half3 sp; return MALightS(ws, n, cs, wrap, -1, 0, sp); }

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

// doku yönü haritası: teğet eksenleri ekran türevlerinden
half3 NormalMap(half3 n, float3 ws, float2 uv, half2 m)
{
    float3 p1 = ddx(ws), p2 = ddy(ws); float2 u1 = ddx(uv), u2 = ddy(uv); float det = u1.x * u2.y - u1.y * u2.x; if (abs(det) < 1e-12) return n;
    float s = sign(det); float3 T = (p1 * u2.y - p2 * u1.y) * s, B = (p2 * u1.x - p1 * u2.x) * s; float lt = length(T), lb = length(B); if (lt < 1e-9 || lb < 1e-9) return n; return normalize(n * sqrt(saturate(1 - dot(m, m))) + T / lt * m.x + B / lb * m.y);
}
// Kabartma derinliği (parallax occlusion): bakış ışını yükseklikte yürür, derzler gerçekten içeri çöker. real: ölçülmüş yükseklik (mavi kanal)
float2 Relief(TEXTURE2D_PARAM(t, sm), float2 uv, float3 ws, half3 n, float depth, bool hasN)
{
    float3 p1 = ddx(ws), p2 = ddy(ws); float2 u1 = ddx(uv), u2 = ddy(uv); float det = dot(cross(p1, p2), n); if (abs(det) < 1e-12) return uv;
    float3 gu = (u1.x * cross(p2, n) + u2.x * cross(n, p1)) / det, gv = (u1.y * cross(p2, n) + u2.y * cross(n, p1)) / det; float3 v = normalize(_WorldSpaceCameraPos - ws); float nv = max(0.22, dot(v, n)); float2 st = -float2(dot(v, gu), dot(v, gv)) / nv * depth;
    const int N = 16; float2 q = uv; float h = 1, ph = 1, pd = 0; [loop] for (int i = 1; i <= N; i++) { float d = i / (float)N; float4 s = SAMPLE_TEXTURE2D_GRAD(t, sm, uv + st * d, u1, u2); h = 1 - (hasN ? s.b : saturate(Lum(s.rgb) * 2.6)); if (d >= h) { float a = ph - pd, b = d - h; q = uv + st * lerp(pd, d, saturate(a / max(1e-4, a + b))); break; } ph = h; pd = d; q = uv + st * d; }
    return q;
}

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
