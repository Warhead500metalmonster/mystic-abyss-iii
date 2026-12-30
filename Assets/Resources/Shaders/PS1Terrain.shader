// Arazi: 6 katman (çimen, orman, toprak, kaya, kum, kar). Geçişler doku parlaklığına göre piksel piksel keskin kesilir.
Shader "MA/PS1Terrain"
{
    Properties
    {
        _Grass ("Çimen", 2D) = "white" {}
        _Dirt ("Toprak", 2D) = "white" {}
        _Rock ("Kaya", 2D) = "white" {}
        _Sand ("Kum", 2D) = "white" {}
        _Forest ("Orman", 2D) = "white" {}
        _Snow ("Kar", 2D) = "white" {}
        _Cobble ("Taş döşeme", 2D) = "white" {}
        _Tile ("Karo (m)", Float) = 3
    }
    SubShader
    {
        Tags { "RenderType"="Opaque" "RenderPipeline"="UniversalPipeline" "Queue"="Geometry" }
        Pass
        {
            Name "ForwardLit"
            Tags { "LightMode"="UniversalForward" }
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex vtess
            #pragma hull hull
            #pragma domain dom
            #pragma fragment frag
            #pragma multi_compile _ _MAIN_LIGHT_SHADOWS _MAIN_LIGHT_SHADOWS_CASCADE
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHTS
            #pragma multi_compile_fragment _ _ADDITIONAL_LIGHT_SHADOWS
            #pragma multi_compile_fragment _ _SHADOWS_SOFT
            #pragma multi_compile_fragment _ _CLUSTER_LIGHT_LOOP
            #include "MA.hlsl"
            #include "MATerrain.hlsl"
            // aynı dokunun iki ölçekte örneği: karo tekrarı göze batmaz
            half3 Two(TEXTURE2D_PARAM(t, sm), float2 uv) { half3 a = SAMPLE_TEXTURE2D(t, sm, uv).rgb; half3 b = SAMPLE_TEXTURE2D(t, sm, float2(uv.y, -uv.x) * 0.217 + 0.37).rgb; return a * (0.55 + 0.9 * saturate(Lum(b) * 1.35)); }

            half4 frag(V i) : SV_Target
            {
                float3 n = normalize(i.n); float2 uv = i.uv;
                half3 g = Two(TEXTURE2D_ARGS(_Grass, sampler_Grass), uv), f = Two(TEXTURE2D_ARGS(_Forest, sampler_Grass), uv), d = Two(TEXTURE2D_ARGS(_Dirt, sampler_Grass), uv), s = Two(TEXTURE2D_ARGS(_Sand, sampler_Grass), uv);
                g *= half3(1.5, 1.42, 1.3); f = lerp(f * 1.5, g, 0.42); d *= 1.12;
                half3 w = SAMPLE_TEXTURE2D(_Snow, sampler_Grass, uv).rgb, b0 = SAMPLE_TEXTURE2D(_Cobble, sampler_Grass, uv * 1.15).rgb;
                // yamaçta doku uzamasın: kaya üç yönden sarılır
                float3 tb = pow(abs(n), 4); tb /= tb.x + tb.y + tb.z; float rs = 0.33;
                half3 r = SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.zy * rs * 0.5).rgb * tb.x + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.xz * rs * 0.5).rgb * tb.y + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.xy * rs * 0.5).rgb * tb.z;
                half3 r2 = SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.zy * 0.037).rgb * tb.x + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.xz * 0.037).rgb * tb.y + SAMPLE_TEXTURE2D(_Rock, sampler_Grass, i.ws.xy * 0.037).rgb * tb.z; r *= 0.5 + Lum(r2) * 2.2;
                // doku parlaklığı eşiği: yumuşak bulanıklık yerine piksel sınırı
                float k = 0.8;
                float b = i.w0.x + (0.17 - Lum(g)) * k;        half3 c = g; half h = Lum(g);
                float id = 0; float t = i.w0.y + (Lum(f) - 0.16) * k;        if (t > b) { b = t; c = f; h = Lum(f); id = 1; }
                t = i.w0.z + (Lum(d) - 0.11) * k * 1.4;        if (t > b) { b = t; c = d; h = Lum(d) * 1.6; id = 2; }
                t = i.w0.w + (Lum(r) - 0.14) * k * 1.5;        if (t > b) { b = t; c = r; h = Lum(r) * 1.6; id = 3; }
                t = i.w1.x + (Lum(s) - 0.25) * k * 0.6;        if (t > b) { b = t; c = s; h = Lum(s); id = 4; }
                t = i.w1.y + (Lum(w) - 0.6) * k * 0.5;         if (t > b) { b = t; c = w; h = Lum(w); id = 5; }
                t = i.w1.z + (Lum(b0) - 0.12) * k * 1.6;       if (t > b) { b = t; c = b0; h = Lum(b0) * 2; id = 6; }
                float dist = distance(i.ws, _WorldSpaceCameraPos); half fade = saturate(1.3 - dist * 0.035), rg = 0.86; float nf = saturate(1.8 - dist * 0.03);
                [branch] if (_MA_Fx.y > 0.01 && nf > 0)
                {
                    float3 a = abs(n); float2 q = id == 3 ? RockUV(i.ws, n) : id == 6 ? uv * 1.15 : uv; half4 nm = SAMPLE_TEXTURE2D_ARRAY_GRAD(_NArr, sampler_NArr, q, id, ddx(uv), ddy(uv)); half2 m = (nm.rg * 2 - 1) * nf * 1.15;
                    n = normalize(n + (id != 3 || a.y >= max(a.x, a.z) ? float3(m.x, 0, m.y) : a.x > a.z ? float3(0, m.y, m.x) : float3(m.x, m.y, 0))); c *= lerp(1, 0.6 + 0.5 * smoothstep(0, 0.6, nm.b), nf); rg = lerp(rg, nm.a * 0.95, nf);
                }
                else if (fade > 0) { float3 p1 = ddx(i.ws), p2 = ddy(i.ws); float3 c1 = cross(p2, n), c2 = cross(n, p1); float det = dot(p1, c1); float3 gr = sign(det) * (ddx(h) * c1 + ddy(h) * c2); n = normalize(abs(det) * n - gr * 0.055 * fade); }
                // suya yakın yer ıslak ve koyu
                half wet = saturate(1 - abs(i.ws.y - _MA_Water.x - 0.1) * 1.6) * step(0.5, _MA_Water.w); c *= 1 - 0.38 * wet;
                half3 sp; c = c * i.col * MALightS(i.ws, n, i.cs, 0.06, lerp(rg, 0.3, wet), 0.04, sp) + sp * (0.55 + wet);
                c = lerp(i.fog.rgb, Tone(c), i.fog.a);
                return half4(Quant(c), 1);
            }
            ENDHLSL
        }
        Pass
        {
            Name "ShadowCaster"
            Tags { "LightMode"="ShadowCaster" }
            ZWrite On ZTest LEqual ColorMask 0
            HLSLPROGRAM
            #pragma vertex v3
            #pragma fragment f3
            #pragma multi_compile_vertex _ _CASTING_PUNCTUAL_LIGHT_SHADOW
            #include "MA.hlsl"
            float4 v3(float4 p : POSITION, float3 n : NORMAL) : SV_POSITION { return ShadowClip(TransformObjectToWorld(p.xyz), normalize(TransformObjectToWorldNormal(n))); }
            half f3() : SV_Target { return 0; }
            ENDHLSL
        }
        Pass
        {
            Name "DepthOnly"
            Tags { "LightMode"="DepthOnly" }
            ZWrite On ColorMask R
            HLSLPROGRAM
            #pragma target 5.0
            #pragma vertex vtess
            #pragma hull hull
            #pragma domain dom
            #pragma fragment f2
            #include "MA.hlsl"
            #include "MATerrain.hlsl"
            half f2() : SV_Target { return 0; }
            ENDHLSL
        }
    }
}
