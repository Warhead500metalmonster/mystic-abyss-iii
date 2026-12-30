// Gök kubbesi: atmosferde Rayleigh ve Mie saçılımı. Köşe rengi oyunun kasvetli tonudur, saçılım onun üstüne karışır.
Shader "MA/Sky"
{
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #include "MA.hlsl"
            float _MA_Scat;
            struct A { float4 pos : POSITION; half4 col : COLOR; };
            struct V { float4 cs : SV_POSITION; float3 dir : TEXCOORD0; half3 col : TEXCOORD1; };
            V vert(A i) { V o; float3 ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(ws); o.dir = ws - _WorldSpaceCameraPos; o.col = i.col.rgb; return o; }
            static const float RE = 6360e3, RA = 6420e3; static const float3 BR = float3(5.8e-6, 13.5e-6, 33.1e-6); static const float BM = 9e-6;
            float Exit(float3 o, float3 d) { float b = dot(o, d), c = dot(o, o) - RA * RA; return -b + sqrt(max(0, b * b - c)); }
            static const float3 BO = float3(0.65e-6, 1.88e-6, 0.085e-6);   // ozon: alacakaranlığın mavisi
            float Oz(float h) { return max(0, 1 - abs(h - 25000) / 15000); }
            float3 Depth(float3 o, float3 d) { float L = Exit(o, d) / 4; float3 s = 0; for (int i = 0; i < 4; i++) { float h = max(0, length(o + d * L * (i + 0.5)) - RE); s += float3(exp(-h / float2(8000, 1200)), Oz(h)) * L; } return s; }
            half3 Scatter(float3 d, float3 s)
            {
                float3 o = float3(0, RE + 300, 0); float L = Exit(o, d) / 12; float3 od = 0; float3 r = 0, m = 0;
                for (int i = 0; i < 12; i++)
                {
                    float3 p = o + d * L * (i + 0.5); float h = length(p) - RE; float3 de = float3(exp(-h / float2(8000, 1200)), Oz(h)) * L; od += de; float shade = smoothstep(-0.12, 0.02, dot(normalize(p), s));
                    float3 ol = od + Depth(p, s); float3 T = exp(-(BR * ol.x + BM * 1.1 * ol.y + BO * ol.z)) * shade; r += T * de.x; m += T * de.y;
                }
                float mu = dot(d, s), g = 0.76; float pr = 0.0597 * (1 + mu * mu), pm = 0.1194 * ((1 - g * g) * (1 + mu * mu)) / ((2 + g * g) * pow(max(1e-3, 1 + g * g - 2 * g * mu), 1.5));
                return 1 - exp(-(r * BR * pr + m * BM * pm) * 11);
            }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir); half3 c = i.col; float sy = _MA_SunDir.y;
                if (_MA_Scat > 0.01 && d.y > -0.02) { float3 q = normalize(float3(d.x, max(d.y, 0.012), d.z)); half3 k = Scatter(q, _MA_SunDir.xyz); k = lerp(Lum(k).xxx, k, 0.85); c = lerp(c, k * 0.72 + c * 0.35, _MA_Scat * 0.8 * saturate(sy * 5 + 0.85) * smoothstep(-0.02, 0.1, d.y)); }
                return half4(Quant(c), 1);
            }
            ENDHLSL
        }
    }
}
