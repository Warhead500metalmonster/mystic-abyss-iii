// Hacimsel bulut: bakış ışını bulut katmanının içinde yürür, her adımda güneşe doğru yoğunluk ölçülür. Kalın yer kararır, kenar parlar.
Shader "MA/VClouds"
{
    Properties { _BaseColor ("Renk", Color) = (1,1,1,1) _Cover ("Kapalılık", Range(0,1)) = 0.5 }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Background" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off Blend One OneMinusSrcAlpha
            HLSLPROGRAM
            #pragma target 4.0
            #pragma vertex vert
            #pragma fragment frag
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
            CBUFFER_START(UnityPerMaterial)
                half4 _BaseColor; float _Cover;
            CBUFFER_END
            float4 _MA_SunDir, _MA_SunGlow; float _MA_VSteps; TEXTURE3D(_MA_Noise3); SAMPLER(sampler_MA_Noise3);
            struct A { float4 pos : POSITION; half4 col : COLOR; };
            struct V { float4 cs : SV_POSITION; half a : TEXCOORD1; float3 dir : TEXCOORD2; };
            V vert(A i) { V o; float3 ws = TransformObjectToWorld(i.pos.xyz); o.cs = TransformWorldToHClip(ws); o.a = i.col.a; o.dir = ws - _WorldSpaceCameraPos; return o; }
            static const float LO = 520, HI = 1080;
            float D(float3 p, bool fine)
            {
                float h = saturate((p.y - LO) / (HI - LO)); float3 q = p + float3(1, 0, 0.45) * _Time.y * 9; float w = SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, float3(q.x, 77, q.z) / 9200, 0).r, b = SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, q / 2300, 0).r;
                float cov = lerp(0.62, 0.34, saturate(_Cover + (w - 0.5) * 1.1)); float d = b * smoothstep(0, 0.16, h) * smoothstep(1, 0.42, h) - cov; if (d <= 0) return 0;
                if (fine) { float e = SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, q / 520 + float3(0, -_Time.y * 0.004, 0), 0).r * 0.65 + SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, q / 170 + float3(0, -_Time.y * 0.009, 0), 0).r * 0.35; d -= (1 - e) * 0.24 * (1 - 0.45 * h); } return saturate(d * 5);
            }
            float HG(float m, float g) { return (1 - g * g) / pow(max(1e-3, 1 + g * g - 2 * g * m), 1.5); }
            half4 frag(V i) : SV_Target
            {
                float3 d = normalize(i.dir); if (d.y < 0.03) return 0; float t0 = LO / d.y, t1 = HI / d.y; int N = (int)_MA_VSteps; float L = min(t1 - t0, 2600) / N; float j = frac(52.9829189 * frac(dot(floor(i.cs.xy), float2(0.06711056, 0.00583715))));
                float3 s = normalize(float3(_MA_SunDir.x, max(0.22, abs(_MA_SunDir.y)), _MA_SunDir.z)); float m = dot(d, _MA_SunDir.xyz), ph = lerp(HG(m, -0.15), HG(m, 0.62), 0.35); float T = 1, li = 0, hs = 0; float3 o = float3(_WorldSpaceCameraPos.x, 0, _WorldSpaceCameraPos.z);
                [loop] for (int k = 0; k < N; k++)
                {
                    float3 p = o + d * (t0 + (k + j) * L); float de = D(p, true); if (de <= 0.003) continue; float a = exp(-de * L * 0.011), sh = 0; for (int n = 1; n <= 4; n++) sh += D(p + s * (n * n * 16.0), false) * (n * 2 - 1) * 16;
                    float e = exp(-sh * 0.016) * 0.75 + exp(-sh * 0.0042) * 0.25; li += T * (1 - a) * e * (1 - 0.45 * exp(-de * 9)); hs += T * (1 - a) * saturate((p.y - LO) / (HI - LO)); T *= a; if (T < 0.03) { T = 0; break; }
                }
                float al = 1 - T; half3 c = _BaseColor.rgb * (al * 0.4 + hs * 0.24 + li * 0.85) + (_BaseColor.rgb * 0.14 + _MA_SunGlow.rgb * 2.2) * li * ph;
                // yüksekte ince tüy bulutlar
                float2 cq = (o.xz + d.xz / d.y * 2600 + float2(1, 0.45) * _Time.y * 14) / 7000; float ci = SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, float3(cq.x * 0.7 + cq.y * 0.5, 0.31, cq.y * 2.6 - cq.x * 1.7), 0).r * SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, float3(cq * 0.6, 0.7).xzy, 0).r; ci = smoothstep(0.2, 0.46, ci) * 0.4 * (1 - al); c += (_BaseColor.rgb * 1.25 + _MA_SunGlow.rgb * (0.4 + ph * 0.5)) * ci; al += ci; al *= i.a * saturate((d.y - 0.03) * 9); c *= i.a * saturate((d.y - 0.03) * 9);
                return half4(saturate(c), saturate(al));
            }
            ENDHLSL
        }
    }
}
