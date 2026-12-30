// Hacimsel sis ve gerçek god rays: yarı çözünürlükte bakış ışını boyunca gölge haritası ve meşaleler örneklenir.
// 0: ışını yürü  1: derinliğe saygılı yumuşatma  2: görüntüye karıştır
Shader "Hidden/MA/Volumetric"
{
    SubShader
    {
        Cull Off ZWrite Off ZTest Always
        HLSLINCLUDE
        #pragma target 4.5
        #include "MA.hlsl"
        TEXTURE2D(_VFDep); TEXTURE2D(_VFTex);
        float4x4 _VF_IVP; float4 _VF_Size, _VF_Cam, _VF_A, _VF_B, _VF_Col; float _VF_Step;   // A: yoğunluk, alçalma, taban y, adım  B: güneş, meşale, uzaklık, kare
        struct V { float4 p : SV_POSITION; float2 uv : TEXCOORD0; };
        V vert(uint id : SV_VertexID) { V o; o.p = GetFullScreenTriangleVertexPosition(id); o.uv = GetFullScreenTriangleTexCoord(id); return o; }
        float Raw(float2 uv) { return SAMPLE_TEXTURE2D_LOD(_VFDep, sampler_PointClamp, uv, 0).r; }
        float Lin(float2 uv) { return LinearEyeDepth(Raw(uv), _ZBufferParams); }
        ENDHLSL
        Pass { Name "Yuru" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            half4 frag(V i) : SV_Target
            {
                float4 c = float4(i.uv * 2 - 1, Raw(i.uv), 1); c.y = -c.y; float4 w = mul(_VF_IVP, c); float3 e = w.xyz / w.w, o = _VF_Cam.xyz, d = e - o; float L = length(d); d /= L; L = min(L, _VF_B.z); if (_VF_Col.w > 0.5 && d.y < -1e-4 && o.y > _MA_Water.x) L = min(L, (o.y - _MA_Water.x) / -d.y); /* su yüzeyinde dur */ int N = (int)_VF_A.w;
                float j = frac(52.9829189 * frac(dot(floor(i.uv * _VF_Size.xy) + 5.588238 * _VF_B.w, float2(0.06711056, 0.00583715)))); Light m0 = GetMainLight(); float mu = saturate(dot(d, m0.direction)), ph = 0.12 + 1.5 * pow(mu, 9) + 0.5 * pow(mu, 3); float3 sum = 0; float T = 1, pt = 0;
                InputData inputData = (InputData)0; inputData.normalizedScreenSpaceUV = i.uv;
                [loop] for (int k = 0; k < N; k++)
                {
                    float t = L * pow(abs((k + j) / N), 1.5), nt = L * pow(abs((k + 1.0) / N), 1.5), st = nt - pt; pt = nt; float3 p = o + d * t;
                    float n = SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, (p + float3(0.6, 0.05, 0.35) * _Time.y) / 34, 0).r * 0.7 + SAMPLE_TEXTURE3D_LOD(_MA_Noise3, sampler_MA_Noise3, (p + float3(1.1, 0, 0.7) * _Time.y) / 11, 0).r * 0.3; float de = _VF_A.x * exp(-max(0, p.y - _VF_A.z) * _VF_A.y) * saturate(0.35 + (n - 0.42) * 2.6); float a = exp(-de * st);
                    float3 li = _VF_Col.rgb; float sh = MainLightRealtimeShadow(TransformWorldToShadowCoord(p)); li += m0.color * CloudShade(p.xz) * sh * ph * _VF_B.x;
                    #if defined(_ADDITIONAL_LIGHTS)
                    inputData.positionWS = p; uint pixelLightCount = GetAdditionalLightsCount();
                    LIGHT_LOOP_BEGIN(pixelLightCount) Light l = GetAdditionalLight(lightIndex, p); li += l.color * min(l.distanceAttenuation, 0.35) * _VF_B.y; LIGHT_LOOP_END
                    #endif
                    sum += T * (1 - a) * li; T *= a;
                }
                return half4(sum, T);
            }
            ENDHLSL }
        Pass { Name "Yumusat" HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                float z = Lin(i.uv), w = 0; float4 s = 0; for (int y = -1; y <= 1; y++) for (int x = -1; x <= 1; x++) { float2 u = i.uv + float2(x, y) * _VF_Step * _VF_Size.zw; float g = exp(-abs(Lin(u) - z) / (0.15 + z * 0.08)) * (x == 0 && y == 0 ? 1 : 0.75); s += SAMPLE_TEXTURE2D_LOD(_VFTex, sampler_LinearClamp, u, 0) * g; w += g; } return s / w;
            }
            ENDHLSL }
        Pass { Name "Karistir" Blend One SrcAlpha, Zero One HLSLPROGRAM
            #pragma vertex vert
            #pragma fragment frag
            half4 frag(V i) : SV_Target
            {
                float z = Lin(i.uv), w = 1e-4; float4 s = 0; for (int k = 0; k < 4; k++) { float2 u = i.uv + (float2(k & 1, k >> 1) - 0.5) * _VF_Size.zw; float g = 1 / (0.02 + abs(Lin(u) - z) / z); s += SAMPLE_TEXTURE2D_LOD(_VFTex, sampler_LinearClamp, u, 0) * g; w += g; } return s / w;
            }
            ENDHLSL }
    }
}
