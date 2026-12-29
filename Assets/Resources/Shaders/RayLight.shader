// Işın izleme (ekran içi): yüzeylerden seken ışık, ortam kapanması, güneşe temas gölgesi ve ıslak yüzey yansıması.
// 0: ışınları izle  1: önceki karelerle birleştir  2: derinliğe saygılı yumuşatma  3: görüntüye işle  4: derinlik kopyası
Shader "Hidden/MA/RayLight"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #pragma target 4.5
        #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/Core.hlsl"
        TEXTURE2D(_RTCol); TEXTURE2D(_RTDep); TEXTURE2D(_RTGi); TEXTURE2D(_RTHist); TEXTURE2D(_RTHistD);
        float4x4 _RT_VP, _RT_IVP, _RT_PrevVP; float4 _RT_Size, _RT_Cam, _RT_PrevCam, _RT_Sun, _RT_P, _RT_Wet; float _RT_AO; float _RT_Frame, _RT_Step, _RT_Rays, _RT_Keep;
        struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
        V vert(uint id : SV_VertexID) { V o; o.p = GetFullScreenTriangleVertexPosition(id); o.uv = GetFullScreenTriangleTexCoord(id); return o; }
        float Dep(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_RTDep, sampler_PointClamp, uv, 0).r; }
        bool Sky(float d) { return d == UNITY_RAW_FAR_CLIP_VALUE; }
        float3 WPos(float2 uv, float d) { float4 c = float4(uv * 2 - 1, d, 1); c.y = -c.y; float4 w = mul(_RT_IVP, c); return w.xyz / w.w; }
        float3 W(float2 uv) { return WPos(uv, Dep(uv)); }
        // dönen: xy uv, z doğrusal derinlik
        float3 Proj(float4x4 m, float3 w) { float4 c = mul(m, float4(w, 1)); float2 q = c.xy / c.w; q.y = -q.y; return float3(q * 0.5 + 0.5, c.w); }
        float LinE(float2 uv) { float d = Dep(uv); return Sky(d) ? 1e5 : LinearEyeDepth(d, _ZBufferParams); }
        float3 Nrm(float2 uv, float3 p)
        {
            float2 e = _RT_Size.zw; float3 r = W(uv + float2(e.x, 0)) - p, l = p - W(uv - float2(e.x, 0)), u = W(uv + float2(0, e.y)) - p, d = p - W(uv - float2(0, e.y));
            float3 x = dot(r, r) < dot(l, l) ? r : l, y = dot(u, u) < dot(d, d) ? u : d; float3 n = normalize(cross(x, y) + 1e-9); return dot(n, _RT_Cam.xyz - p) < 0 ? -n : n;
        }
        float IGN(float2 p, float f) { p += 5.588238 * f; return frac(52.9829189 * frac(dot(p, float2(0.06711056, 0.00583715)))); }
        float2 R2(float n) { return frac(float2(0.7548777, 0.5698403) * n); }

        // p'den d yönünde yürü; çarptıysa uv ve uzaklık
        bool March(float3 p, float3 d, float far, int steps, float j, float thick, out float2 huv, out float t)
        {
            huv = 0; t = 0; float pt = 0; [loop] for (int i = 0; i < steps; i++)
            {
                t = far * pow(abs((i + j) / steps), 1.8) + 0.03; float3 s = Proj(_RT_VP, p + d * t); if (s.z < 0.05 || any(s.xy < 0) || any(s.xy > 1)) return false;
                float sd = LinE(s.xy), df = s.z - sd;
                if (df > 0.01 + s.z * 0.004 && df < thick + (t - pt) * 1.2)
                {
                    float a = pt, b = t; for (int k = 0; k < 3; k++) { float m = (a + b) * 0.5; float3 q = Proj(_RT_VP, p + d * m); if (q.z > LinE(q.xy) + 0.01) { b = m; s = q; } else a = m; }
                    t = b; huv = s.xy; return true;
                }
                pt = t;
            }
            return false;
        }
        ENDHLSL

        Pass { Name "Izle" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                float d = Dep(i.uv); if (Sky(d)) return half4(0, 0, 0, 1); float3 p = WPos(i.uv, d); float ed = LinearEyeDepth(d, _ZBufferParams); if (ed > _RT_P.w) return half4(0, 0, 0, 1);
                float3 n = Nrm(i.uv, p), o = p + n * (0.015 + ed * 0.004); float3 t1 = normalize(abs(n.y) < 0.9 ? cross(n, float3(0, 1, 0)) : cross(n, float3(1, 0, 0))), t2 = cross(n, t1); float2 px = i.uv * _RT_Size.xy; float ns = IGN(px, _RT_Frame % 64); int R = (int)_RT_Rays; float3 sum = 0; float ao = 0;
                for (int k = 0; k < R; k++)
                {
                    float2 u = frac(R2(k + _RT_Frame * R + 1) + float2(ns, IGN(px.yx + 17, _RT_Frame % 64))); float a = u.x * 6.2831853, r = sqrt(u.y); float3 dir = normalize(t1 * cos(a) * r + t2 * sin(a) * r + n * sqrt(1 - u.y) + n * 0.02);
                    float2 h; float t; if (March(o, dir, _RT_P.x, 11, frac(ns + k * 0.618), 0.35, h, t)) { float3 c = SAMPLE_TEXTURE2D_LOD(_RTCol, sampler_PointClamp, h, 0).rgb; float m = max(c.r, max(c.g, c.b)); sum += c * min(1, 2.2 / max(m, 1e-3)); ao += saturate(1 - t / _RT_P.y); }
                }
                float vis = 1 - ao / R;
                // güneşe kısa ışın: küçük girinti ve otların dibindeki ince gölge
                if (_RT_Sun.w > 0.01) { float nl = dot(n, _RT_Sun.xyz); if (nl > 0.05 && ed < 35) { float2 h; float t; if (March(o, _RT_Sun.xyz, 0.55, 7, ns, 0.12, h, t)) vis *= 1 - 0.5 * _RT_Sun.w * saturate(nl * 3); } }
                return half4(sum / R, vis);
            }
            ENDHLSL }

        Pass { Name "Birlestir" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D_LOD(_RTGi, sampler_PointClamp, i.uv, 0); float d = Dep(i.uv); if (Sky(d)) return c;
                float4 m1 = 0, m2 = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float4 s = SAMPLE_TEXTURE2D_LOD(_RTGi, sampler_PointClamp, i.uv + float2(x, y) * 2 * _RT_Size.zw, 0); m1 += s; m2 += s * s; } m1 /= 9; float4 sg = sqrt(max(0, m2 / 9 - m1 * m1));
                float3 p = WPos(i.uv, d), q = Proj(_RT_PrevVP, p); if (any(q.xy < 0) || any(q.xy > 1) || q.z < 0.02) return lerp(c, m1, 0.7);
                float hd = SAMPLE_TEXTURE2D_LOD(_RTHistD, sampler_PointClamp, q.xy, 0).r; if (abs(hd - q.z) > 0.03 * q.z + 0.06) return lerp(c, m1, 0.7);
                float4 h = SAMPLE_TEXTURE2D_LOD(_RTHist, sampler_LinearClamp, q.xy, 0); h = clamp(h, m1 - sg * 2.2 - 0.01, m1 + sg * 2.2 + 0.01); return lerp(c, h, _RT_Keep);
            }
            ENDHLSL }

        Pass { Name "Yumusat" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                float4 c = SAMPLE_TEXTURE2D_LOD(_RTGi, sampler_PointClamp, i.uv, 0); float d = Dep(i.uv); if (Sky(d)) return c; float3 p = WPos(i.uv, d), n = Nrm(i.uv, p); float ed = LinearEyeDepth(d, _ZBufferParams), w = 1; float k1 = 1 / (0.02 + ed * 0.012);
                for (int y = -2; y <= 2; y++) for (int x = -2; x <= 2; x++)
                {
                    if (x == 0 && y == 0) continue; float2 uv = i.uv + float2(x, y) * _RT_Step * _RT_Size.zw; float sd = Dep(uv); if (Sky(sd)) continue; float3 q = WPos(uv, sd) - p;
                    float g = exp(-abs(dot(n, q)) * k1 - (x * x + y * y) * 0.16); c += SAMPLE_TEXTURE2D_LOD(_RTGi, sampler_PointClamp, uv, 0) * g; w += g;
                }
                return c / w;
            }
            ENDHLSL }

        Pass { Name "Isle" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float Hs(float2 p) { return frac(sin(dot(p, float2(127.1, 311.7))) * 43758.5453); }
            float Vn(float2 p) { float2 c = floor(p), f = frac(p); f = f * f * (3 - 2 * f); return lerp(lerp(Hs(c), Hs(c + float2(1, 0)), f.x), lerp(Hs(c + float2(0, 1)), Hs(c + 1), f.x), f.y); }
            half4 frag(V i) : SV_Target
            {
                float4 src = SAMPLE_TEXTURE2D_LOD(_RTCol, sampler_PointClamp, i.uv, 0); float d = Dep(i.uv); if (Sky(d)) return src; float ed = LinearEyeDepth(d, _ZBufferParams); if (ed > _RT_P.w) return src;
                float4 g = SAMPLE_TEXTURE2D_LOD(_RTGi, sampler_PointClamp, i.uv, 0); float fade = saturate((_RT_P.w - ed) / (_RT_P.w * 0.35)); float3 c = src.rgb; float m = max(c.r, max(c.g, c.b));
                float3 alb = lerp(0.35, saturate(c / max(m, 0.02)), 0.8) * lerp(0.32, 0.62, saturate(m * 3)); float lit = saturate(1.6 - m);   // alevler ve parlak camlar kararmaz
                c *= lerp(1, lerp(1 - 0.62 * min(_RT_AO, 1.4), 1, saturate(g.a * g.a)), fade * lit); c += g.rgb * alb * _RT_P.z * fade;
                if (_RT_Wet.x > 0.01 && ed < 30)
                {
                    float3 p = WPos(i.uv, d), n = Nrm(i.uv, p); if (n.y > 0.8)
                    {
                        float pud = smoothstep(_RT_Wet.y, _RT_Wet.y + 0.16, Vn(p.xz * 0.42) * 0.7 + Vn(p.xz * 1.7) * 0.3), wet = _RT_Wet.x * lerp(0.35, 1, pud); float3 v = normalize(p - _RT_Cam.xyz); n = normalize(lerp(n, float3(0, 1, 0), 0.9));
                        float j = IGN(i.uv * _RT_Size.xy, _RT_Frame % 64); n = normalize(n + (float3(Vn(p.xz * 9), 0, Vn(p.zx * 9 + 31)) - float3(0.5, 0, 0.5)) * lerp(0.10, 0.02, pud)); float3 r = reflect(v, n); float f = 0.05 + 0.95 * pow(1 - saturate(dot(n, -v)), 4);
                        float2 h; float t; float3 rc = _RT_Wet.z * unity_FogColor.rgb; if (March(p + n * 0.02, r, 14, 18, j, 0.6, h, t)) { float2 e = saturate(min(h, 1 - h) * 12); rc = lerp(rc, SAMPLE_TEXTURE2D_LOD(_RTCol, sampler_PointClamp, h, 0).rgb, e.x * e.y); }
                        c = lerp(c * lerp(1, 0.72, wet * pud), rc, saturate(f * wet) * saturate((30 - ed) / 10));
                    }
                }
                return half4(c, src.a);
            }
            ENDHLSL }

        Pass { Name "Derinlik" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            float frag(V i) : SV_Target { return LinE(i.uv); }
            ENDHLSL }
    }
}
