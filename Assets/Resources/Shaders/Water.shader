// Göl ve nehir yüzeyi: derinliğe göre renk, kırılma, gök yansıması, güneş parıltısı, kıyı köpüğü ve halkalar
Shader "MA/Water"
{
    Properties { _Shallow ("Sığ", Color) = (0.16,0.32,0.32,1) _Deep ("Derin", Color) = (0.02,0.07,0.1,1) }
    SubShader
    {
        Tags { "RenderType"="Transparent" "RenderPipeline"="UniversalPipeline" "Queue"="Transparent-10" }
        Pass
        {
            Tags { "LightMode"="UniversalForward" }
            Cull Off ZWrite Off
            HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "MA.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareOpaqueTexture.hlsl"
            #include "Packages/com.unity.render-pipelines.universal/ShaderLibrary/DeclareDepthTexture.hlsl"
            float _MA_RT;
            CBUFFER_START(UnityPerMaterial)
                half4 _Shallow, _Deep;
            CBUFFER_END
            TEXTURE2D(_MA_Bed); SAMPLER(sampler_MA_Bed); float4 _MA_SkyTop; float4 _MA_Rip[8];   // xz: yer, w: doğduğu an, y: güç
            float _MA_Waves;
            struct V { float4 cs : SV_POSITION; float3 ws : TEXCOORD0; float3 gs : TEXCOORD1; };   // gs: dalga eğimi ve tepe
            V vert(float4 p : POSITION)
            {
                V o; float3 ws = TransformObjectToWorld(p.xyz); float dp = ws.y - SAMPLE_TEXTURE2D_LOD(_MA_Bed, sampler_MA_Bed, ws.xz / 2048 + 0.5 / 1024, 0).r;   // sığda dalga söner, kıyıyı aşmaz
                float k = _MA_Waves * saturate(dp * 0.55) * saturate((78 - distance(ws, _WorldSpaceCameraPos)) / 40); float2 sl; float3 g = Gerstner(ws.xz, k, sl); ws += g; o.gs = float3(sl, g.y); o.ws = ws; o.cs = TransformWorldToHClip(ws); return o;
            }
            float Hs(float2 p) { uint2 q = uint2(int2(round(p)) + 100000); uint h = q.x * 374761393u + q.y * 668265263u; h = (h ^ (h >> 13)) * 1274126177u; return ((h ^ (h >> 16)) & 0xffffffu) / 16777215.0; }
            float Ns(float2 p) { float2 i = floor(p), f = frac(p); f = f * f * f * (f * (f * 6 - 15) + 10); return lerp(lerp(Hs(i), Hs(i + float2(1, 0)), f.x), lerp(Hs(i + float2(0, 1)), Hs(i + 1), f.x), f.y); }
            // kayan gürültü katmanları: çizgi değil, iç içe geçen dalgacıklar
float R1(float2 q) { float v = Ns(q) * 2 - 1; return 1 - v * v; }
            float2 Rt(float2 p, float a) { float s = sin(a), c = cos(a); return float2(p.x * c - p.y * s, p.x * s + p.y * c); }
            float Wv(float2 p, float t) { return R1(Rt(p, 0.6) * 0.9 + t * float2(0.31, 0.22) + Ns(p * 0.7) * 0.8) * 0.7 + R1(Rt(p, 2.1) * 1.35 + t * float2(-0.27, 0.36) + Ns(p.yx * 0.9 + 7) * 0.7) * 0.5 + Ns(Rt(p, 1.2) * 3.3 - t * float2(0.5, 0.7)) * 0.22 - 0.7; }
            float Hgt(float2 p)
            {
                float h = Wv(p * 0.55, _Time.y) + Wv(p * 1.63 + 4.1, _Time.y * 1.35) * 0.4;
                for (int k = 0; k < 8; k++) { float a = _Time.y - _MA_Rip[k].w; if (a > 0 && a < 2.6) { float d = distance(p, _MA_Rip[k].xz), r = a * 2.1; h += sin((d - r) * 7) * exp(-abs(d - r) * 2.2) * (1 - a / 2.6) * _MA_Rip[k].y * 4; } }
                return h;
            }
            // yansıyan ışını sahnede izle: kıyıdaki ağaçlar, evler ve alevler suya düşer
            half4 Trace(float3 o, float3 r, float j)
            {
                float pt = 0; [loop] for (int k = 0; k < 20; k++)
                {
                    float t = 46 * pow((k + j) / 20.0, 1.7) + 0.2; float4 c = TransformWorldToHClip(o + r * t); if (c.w < 0.1) return 0; float2 u = c.xy / c.w; u.y *= _ProjectionParams.x; u = u * 0.5 + 0.5; if (any(u < 0) || any(u > 1)) return 0;
                    float sd = LinearEyeDepth(SampleSceneDepth(u), _ZBufferParams), df = c.w - sd; if (df > 0 && df < 0.8 + (t - pt) * 1.4) { float2 e = saturate(min(u, 1 - u) * 9); return half4(SampleSceneColor(u), e.x * e.y * saturate((46 - t) / 14)); } pt = t;
                }
                return 0;
            }
            half4 frag(V i, bool front : SV_IsFrontFace) : SV_Target
            {
                float2 p = i.ws.xz; float3 vd = normalize(_WorldSpaceCameraPos - i.ws); float dist = distance(_WorldSpaceCameraPos, i.ws);
                float e = 0.06 + dist * 0.004, h0 = Hgt(p), am = 0.12 / (1 + dist * 0.045 + dist * dist * 0.0016); float3 n = normalize(float3((h0 - Hgt(p + float2(e, 0))) / e * am, 1, (h0 - Hgt(p + float2(0, e))) / e * am) - float3(i.gs.x, 0, i.gs.y)); bool below = _WorldSpaceCameraPos.y < i.ws.y;
                float2 uv = GetNormalizedScreenSpaceUV(i.cs); float2 ruv = uv + n.xz * 0.05 * saturate(3 / dist + 0.15);
                if (below)
                {
                    // alttan bakış: ışıklı pencere ve kenarlarda iç yansıma
                    half3 up = SampleSceneColor(ruv); half w = smoothstep(0.45, 0.75, abs(vd.y) + n.x * 0.25); half3 c = lerp(_Deep.rgb * 1.2 + unity_FogColor.rgb * 0.7, up * half3(0.75, 1.0, 1.0) + 0.03, w); return half4(Quant(lerp(unity_FogColor.rgb, Tone(c), FogK(i.cs.w))), 1);
                }
                // su sütunu: dip yüksekliği dokusundan (göz boyunca kalınlık = derinlik / bakış eğimi)
                float down = max(0, i.ws.y - SAMPLE_TEXTURE2D_LOD(_MA_Bed, sampler_MA_Bed, i.ws.xz / 2048 + 0.5 / 1024, 0).r), thick = down / max(0.16, abs(vd.y)); ruv = lerp(uv, ruv, saturate(down * 2));
                half3 amb = _MA_Ambient.rgb * 1.3; Light ml = GetMainLight(TransformWorldToShadowCoord(i.ws), i.ws, half4(1, 1, 1, 1)); half3 sun = ml.color * ml.shadowAttenuation * CloudShade(p);
                half3 body = lerp(_Shallow.rgb, _Deep.rgb, saturate(down * 0.22)) * (amb + sun * 0.45); half3 c = lerp(SampleSceneColor(ruv) * lerp(1, half3(0.62, 0.86, 0.86), saturate(down)), body, saturate(1 - exp(-thick * 0.34)));
                float3 rf = reflect(-vd, n); half3 sky = lerp(unity_FogColor.rgb, _MA_SkyTop.rgb, pow(saturate(rf.y), 0.55)); if (_MA_CSh > 0.5 && rf.y > 0.02) sky = lerp(sky, _MA_CloudCol.rgb, smoothstep(-0.02, 0.2, CloudAt(p + rf.xz / max(0.08, rf.y) * 700)) * saturate(rf.y * 7) * 0.8); float fr = 0.03 + 0.75 * pow(1 - saturate(dot(n, vd)), 4.2);
                if (_MA_RT > 0.5 && rf.y > 0.01) { half4 tr = Trace(i.ws, rf, frac(52.98 * frac(dot(i.cs.xy, float2(0.0671, 0.00584))))); sky = lerp(sky, tr.rgb, tr.a); }
                c += _Shallow.rgb * sun * (saturate(i.gs.z * 5) * pow(saturate(dot(-vd, _MA_SunDir.xyz) * 0.5 + 0.5), 3) * 0.9);   // güneş dalganın sırtından geçer
                c = lerp(c, sky, fr); float sp = pow(saturate(dot(rf, _MA_SunDir.xyz)), 220); c += sun * sp * 2.2;
                InputData inputData = (InputData)0; inputData.positionWS = i.ws; inputData.normalizedScreenSpaceUV = uv; uint pixelLightCount = GetAdditionalLightsCount();
                LIGHT_LOOP_BEGIN(pixelLightCount) Light l = GetAdditionalLight(lightIndex, i.ws, half4(1, 1, 1, 1)); c += l.color * min(0.5, l.distanceAttenuation) * (pow(saturate(dot(rf, l.direction)), 24) + 0.05); LIGHT_LOOP_END
                float ln = sin(down * 17 - _Time.y * 1.5 + Ns(p * 1.3) * 5), br = Ns(p * 4.1 + _Time.y * 0.35); float fm = smoothstep(0.07, 0.0, down) * 0.8 + smoothstep(0.5, 0.05, down) * smoothstep(0.72, 0.98, ln) * smoothstep(0.3, 0.62, br); fm = saturate(fm * (0.55 + br * 0.6)); float cell = SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, float3(p.x + n.x, _Time.y * 0.35, p.y + n.z) / 5.5, 0).r; fm = saturate(fm * smoothstep(0.75, 0.42, cell) * 1.35 + smoothstep(0.14, 0.26, i.gs.z) * smoothstep(0.5, 0.34, cell) * 0.6);   // köpük ağ ağ, kabarcıklı c = lerp(c, (amb + sun * 0.6) * 0.8, fm * 0.8);
                c = lerp(half3(SunFog(i.ws)), Tone(c), FogK(i.cs.w)); return half4(Quant(c), 1);
            }
            ENDHLSL
        }
    }
}
